using Microsoft.EntityFrameworkCore;
using TestSchool.Application.DTO;
using TestSchool.Domain.Entities;
using TestSchool.Domain.Enums;
using TestSchool.Infrastructure.FileStorage;
using TestSchool.Infrastructure.Persistence;

namespace TestSchool.Application.Services
{
    public sealed class PuzzleGame(AppDbContext database, PuzzleImages images, TimeProvider clock)
    {
        public async Task AwardAsync(long testId, long attemptId, CancellationToken cancellationToken)
        {
            var sessionId = await database.PuzzleSessions
                .Where(session => session.TestId == testId)
                .Select(session => (long?)session.Id)
                .SingleOrDefaultAsync(cancellationToken);

            if (sessionId is null)
            {
                return;
            }

            await database.SessionAsync(sessionId.Value, cancellationToken);
            var session = await database.PuzzleSessions.SingleAsync(x => x.Id == sessionId, cancellationToken);
            if (session.Status == PuzzleSessionStatus.WaitingForStudents)
            {
                session.Status = PuzzleSessionStatus.Assembling;
            }

            if (await database.PuzzleAwards.AnyAsync(x => x.TestAttemptedId == attemptId, cancellationToken))
            {
                return;
            }

            var availablePieceIds = await database.PuzzlePieces
                .Where(piece => piece.PuzzleSessionId == sessionId
                    && !database.PuzzleAwards.Any(award => award.PuzzlePieceId == piece.Id))
                .Select(piece => piece.Id)
                .ToArrayAsync(cancellationToken);

            if (availablePieceIds.Length == 0)
            {
                throw SchoolException.Conflict("Для текущей попытки не осталось фрагментов.");
            }

            database.PuzzleAwards.Add(new PuzzleAward
            {
                TestAttemptedId = attemptId,
                PuzzlePieceId = availablePieceIds[Random.Shared.Next(availablePieceIds.Length)],
                AwardedAt = clock.GetUtcNow()
            });
        }

        public async Task<PuzzleState> GetAsync(long student, long assignment, CancellationToken cancellationToken)
        {
            var access = await AccessAsync(student, assignment, cancellationToken);
            var session = await database.PuzzleSessions
                .AsNoTracking()
                .SingleAsync(x => x.Id == access.SessionId, cancellationToken);

            return await BoardAsync(session, access.PieceId, cancellationToken);
        }

        public async Task<TeacherPuzzleDto> TeacherBoardAsync(long teacher, long testId, CancellationToken cancellationToken)
        {
            var work = await TeacherSessionAsync(teacher, testId, cancellationToken);
            return new TeacherPuzzleDto(work.Title, await BoardAsync(work.Session, null, cancellationToken));
        }

        private async Task<PuzzleState> BoardAsync(PuzzleSession session, long? ownPieceId, CancellationToken cancellationToken)
        {
            var pieces = await database.PuzzlePieces
                .AsNoTracking()
                .Where(piece => piece.PuzzleSessionId == session.Id)
                .ToArrayAsync(cancellationToken);

            var awardedCount = await (
                from award in database.PuzzleAwards
                join piece in database.PuzzlePieces on award.PuzzlePieceId equals piece.Id
                where piece.PuzzleSessionId == session.Id
                select award.Id)
                .CountAsync(cancellationToken);

            var ownPiece = pieces.SingleOrDefault(piece => piece.Id == ownPieceId && !piece.IsPlaced);
            var status = session.Status == PuzzleSessionStatus.Completed ? session.Status : PuzzleSessionStatus.Assembling;
            var slots = pieces
                .OrderBy(piece => piece.Y)
                .ThenBy(piece => piece.X)
                .Select(piece => new PuzzleSlot(piece.X, piece.Y, piece.Width, piece.Height))
                .ToArray();

            var placedPieces = pieces
                .Where(piece => piece.IsPlaced)
                .Select(piece => new PlacedPieceDto(piece.Id, piece.X, piece.Y, piece.Width, piece.Height))
                .ToArray();

            return new PuzzleState(
                status,
                awardedCount,
                session.PieceCount,
                pieces.Max(piece => piece.X + piece.Width),
                pieces.Max(piece => piece.Y + piece.Height),
                slots,
                placedPieces,
                ownPiece is null ? null : new OwnPieceDto(ownPiece.Id, ownPiece.Width, ownPiece.Height));
        }

        public async Task<string> ImageAsync(long student, long assignment, long pieceId, CancellationToken cancellationToken)
        {
            var access = await AccessAsync(student, assignment, cancellationToken);
            return await PieceImageAsync(access.SessionId, pieceId, access.PieceId, cancellationToken);
        }

        public async Task<string> TeacherImageAsync(long teacher, long testId, long pieceId, CancellationToken cancellationToken)
        {
            var work = await TeacherSessionAsync(teacher, testId, cancellationToken);
            return await PieceImageAsync(work.Session.Id, pieceId, null, cancellationToken);
        }

        private async Task<string> PieceImageAsync(long sessionId, long pieceId, long? ownPieceId, CancellationToken cancellationToken)
        {
            var path = await database.PuzzlePieces
                .Where(x => x.PuzzleSessionId == sessionId && x.Id == pieceId && (x.IsPlaced || x.Id == ownPieceId))
                .Select(x => x.ImagePath)
                .SingleOrDefaultAsync(cancellationToken);

            if (path is null || !File.Exists(images.FullPath(path)))
            {
                throw SchoolException.Missing();
            }

            return images.FullPath(path);
        }

        public async Task<PuzzleState> PlaceAsync(long student, long assignment, long pieceId, PlacePieceRequest input, CancellationToken cancellationToken)
        {
            var access = await AccessAsync(student, assignment, cancellationToken);
            if (access.PieceId != pieceId)
            {
                throw SchoolException.Missing();
            }

            await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
            await database.SessionAsync(access.SessionId, cancellationToken);
            var session = await database.PuzzleSessions.SingleAsync(x => x.Id == access.SessionId, cancellationToken);
            var piece = await database.PuzzlePieces
                .SingleAsync(x => x.Id == pieceId && x.PuzzleSessionId == session.Id, cancellationToken);

            if (piece.X != input.X || piece.Y != input.Y)
            {
                throw SchoolException.Invalid("Этот фрагмент подходит в другую ячейку.");
            }

            if (!piece.IsPlaced)
            {
                piece.IsPlaced = true;
                if (!await database.PuzzlePieces
                    .AnyAsync(x => x.PuzzleSessionId == session.Id && x.Id != pieceId && !x.IsPlaced, cancellationToken))
                {
                    session.Status = PuzzleSessionStatus.Completed;
                }
                else
                {
                    session.Status = PuzzleSessionStatus.Assembling;
                }

                await database.SaveChangesAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            return await GetAsync(student, assignment, cancellationToken);
        }

        private async Task<PuzzleAccess> AccessAsync(long student, long id, CancellationToken cancellationToken) => await (
            from assignment in database.TestAssignments
            join test in database.Tests on assignment.TestId equals test.Id
            join attempt in database.TestAttempts on assignment.Id equals attempt.TestAssignmentId
            join session in database.PuzzleSessions on assignment.TestId equals session.TestId
            join award in database.PuzzleAwards on attempt.Id equals award.TestAttemptedId
            where assignment.Id == id
                && assignment.StudentId == student
                && !test.IsArchived
                && attempt.Status != AttemptStatus.InProgress
                && attempt.Status != AttemptStatus.ResumePending
            select new PuzzleAccess(session.Id, award.PuzzlePieceId))
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw SchoolException.Missing();

        private async Task<TeacherPuzzleSession> TeacherSessionAsync(long teacherId, long testId, CancellationToken cancellationToken)
        {
            return await (
                from test in database.Tests.AsNoTracking()
                join session in database.PuzzleSessions.AsNoTracking() on test.Id equals session.TestId
                where test.Id == testId && test.TeacherId == teacherId && !test.IsArchived
                    && database.PuzzlePieces.Any(piece => piece.PuzzleSessionId == session.Id)
                select new TeacherPuzzleSession(test.Title, session))
                .SingleOrDefaultAsync(cancellationToken) ?? throw SchoolException.Missing();
        }

        private sealed record PuzzleAccess(long SessionId, long PieceId);

        private sealed record TeacherPuzzleSession(string Title, PuzzleSession Session);
    }
}
