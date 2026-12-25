using Microsoft.EntityFrameworkCore;
using TestSchool.Application.DTO;
using TestSchool.Domain.Entities;
using TestSchool.Domain.Enums;
using TestSchool.Infrastructure.FileStorage;
using TestSchool.Infrastructure.Persistence;

namespace TestSchool.Application.Services
{
    public sealed class TeacherTests(AppDbContext database, PuzzleImages images)
    {
        public async Task<PuzzleImageDto> UploadAsync(long teacher, string name, IFormFile file, CancellationToken cancellationToken)
        {
            var path = await images.SaveOriginalAsync(file, cancellationToken);
            var puzzle = new Puzzle
            {
                TeacherId = teacher,
                Name = name.Trim(),
                Path = path
            };
            try
            {
                database.Puzzles.Add(puzzle);
                await database.SaveChangesAsync(cancellationToken);
            }
            catch
            {
                images.Delete(path);
                throw;
            }

            return new PuzzleImageDto(puzzle.Id, puzzle.Name);
        }

        public Task<PuzzleImageDto[]> ImagesAsync(long teacher, CancellationToken cancellationToken) =>
            database.Puzzles
                .Where(x => x.TeacherId == teacher)
                .OrderBy(x => x.Id)
                .Select(x => new PuzzleImageDto(x.Id, x.Name))
                .ToArrayAsync(cancellationToken);

        public Task<TestSummary[]> ListAsync(long teacher, CancellationToken cancellationToken) => (
            from test in database.Tests
            join session in database.PuzzleSessions on test.Id equals session.TestId
            where test.TeacherId == teacher && !test.IsArchived
            orderby test.Id descending
            select new TestSummary(
                test.Id,
                test.Title,
                test.TotalTimeLimit,
                session.PieceCount,
                database.TestAssignments.Any(x => x.TestId == test.Id)))
            .ToArrayAsync(cancellationToken);

        public async Task<TestSummary> CreateAsync(long teacher, TestRequest input, CancellationToken cancellationToken)
        {
            if (input.Tasks.Any(x => x is null))
            {
                throw SchoolException.Invalid("Заполните настройки каждого задания.");
            }

            var topicIds = input.Tasks
                .Select(x => x.TopicId)
                .Distinct()
                .ToArray();

            if (await database.Topics
                .CountAsync(x => x.TeacherId == teacher && topicIds.Contains(x.Id), cancellationToken) != topicIds.Length)
            {
                throw SchoolException.Invalid("Выберите темы из своего банка заданий.");
            }

            if (!await database.Puzzles.AnyAsync(x => x.Id == input.PuzzleId && x.TeacherId == teacher, cancellationToken))
            {
                throw SchoolException.Invalid("Выберите одно из своих изображений.");
            }

            await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
            var test = new Test
            {
                TeacherId = teacher,
                Title = input.Title.Trim(),
                TotalTimeLimit = input.TotalTimeLimit
            };
            database.Tests.Add(test);
            await database.SaveChangesAsync(cancellationToken);
            for (var index = 0; index < input.Tasks.Length; index++)
            {
                var task = input.Tasks[index];
                database.TestTasks.Add(new TestTask
                {
                    TestId = test.Id,
                    TopicId = task.TopicId,
                    TaskNumber = index + 1,
                    EasyTimeLimit = task.EasyTimeLimit,
                    MediumTimeLimit = task.MediumTimeLimit,
                    HardTimeLimit = task.HardTimeLimit,
                    EasyPoints = task.EasyPoints,
                    MediumPoints = task.MediumPoints,
                    HardPoints = task.HardPoints
                });
            }

            database.PuzzleSessions.Add(new PuzzleSession
            {
                TestId = test.Id,
                PuzzleId = input.PuzzleId,
                PieceCount = input.ParticipantCount
            });

            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new TestSummary(test.Id, test.Title, test.TotalTimeLimit, input.ParticipantCount, false);
        }

        public async Task PublishAsync(long teacher, long id, PublishRequest input, CancellationToken cancellationToken)
        {
            if (input.Assignments.Any(x => x is null))
            {
                throw SchoolException.Invalid("Заполните данные каждого назначения.");
            }

            await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
            await database.TestAsync(id, cancellationToken);
            await EnsureOwnerAsync(teacher, id, cancellationToken);
            var session = await database.PuzzleSessions.SingleAsync(x => x.TestId == id, cancellationToken);
            if (await database.TestAssignments.AnyAsync(x => x.TestId == id, cancellationToken))
            {
                throw SchoolException.Conflict("Работа уже назначена.");
            }

            var students = input.Assignments
                .Select(x => x.StudentId)
                .Distinct()
                .ToArray();

            if (students.Length != input.Assignments.Length || students.Length != session.PieceCount)
            {
                throw SchoolException.Invalid($"Выберите ровно {session.PieceCount} разных учеников.");
            }

            if (await database.Users.CountAsync(x => x.TeacherId == teacher
                && x.IsActive
                && !x.IsArchived
                && students.Contains(x.Id), cancellationToken) != students.Length)
            {
                throw SchoolException.Invalid("Выберите активных учеников из своего списка.");
            }

            foreach (var assignment in input.Assignments)
            {
                var allowed = assignment.AllowedDifficulties;
                if (allowed.Length == 0
                    || allowed.Any(level => !Enum.IsDefined(level))
                    || allowed
                        .Distinct()
                        .Count() != allowed.Length)
                {
                    throw SchoolException.Invalid("Выберите от одного до трёх разных уровней для каждого ученика.");
                }
            }

            var levels = input.Assignments
                .SelectMany(x => x.AllowedDifficulties)
                .Distinct()
                .ToArray();

            await CheckBankAsync(id, levels, cancellationToken);
            var puzzle = await database.Puzzles.SingleAsync(x => x.Id == session.PuzzleId, cancellationToken);
            var pieces = await images.CutAsync(puzzle, session, cancellationToken);
            try
            {
                database.PuzzlePieces.AddRange(pieces);
                foreach (var assignment in input.Assignments)
                {
                    database.TestAssignments.Add(new TestAssignment
                    {
                        TestId = id,
                        StudentId = assignment.StudentId,
                        AllowedLevels = DifficultyAccess.Write(assignment.AllowedDifficulties),
                        AssignedAt = DateTimeOffset.UtcNow
                    });
                }

                await database.SaveChangesAsync(cancellationToken);
            }
            catch
            {
                foreach (var piece in pieces)
                {
                    images.Delete(piece.ImagePath);
                }

                throw;
            }

            await transaction.CommitAsync(cancellationToken);
        }

        public async Task DeleteAsync(long teacher, long id, CancellationToken cancellationToken)
        {
            await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
            await database.TestAsync(id, cancellationToken);

            var test = await database.Tests
                .SingleOrDefaultAsync(x => x.Id == id && x.TeacherId == teacher && !x.IsArchived, cancellationToken)
                ?? throw SchoolException.Missing();

            test.IsArchived = true;
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        public async Task<TeacherAssignmentDto[]> ResultsAsync(long teacher, long testId, CancellationToken cancellationToken)
        {
            await EnsureOwnerAsync(teacher, testId, cancellationToken);
            return await ResultsQuery(teacher, testId, null)
                .ToArrayAsync(cancellationToken);
        }

        public async Task<TeacherAssignmentDto[]> StudentResultsAsync(long teacher, long studentId, CancellationToken cancellationToken)
        {
            if (!await database.Users.AnyAsync(x => x.TeacherId == teacher && x.Id == studentId, cancellationToken))
            {
                throw SchoolException.Missing();
            }

            return await ResultsQuery(teacher, null, studentId)
                .ToArrayAsync(cancellationToken);
        }

        private IQueryable<TeacherAssignmentDto> ResultsQuery(long teacher, long? testId, long? studentId) =>
            from assignment in database.TestAssignments
            join student in database.Users on assignment.StudentId equals student.Id
            join test in database.Tests on assignment.TestId equals test.Id
            join attempt in database.TestAttempts on assignment.Id equals attempt.TestAssignmentId into attempts
            from attempt in attempts.DefaultIfEmpty()
            where test.TeacherId == teacher
                && !test.IsArchived
                && student.TeacherId == teacher
                && (testId == null || test.Id == testId)
                && (studentId == null || student.Id == studentId)
            orderby assignment.Id
            select new TeacherAssignmentDto(
                assignment.Id,
                student.Id,
                student.LastName + " " + student.FirstName,
                test.Title,
                DifficultyAccess.Read(assignment.AllowedLevels),
                (AttemptStatus?)attempt.Status,
                database.AttemptTaskOptions
                    .Where(x => x.AttemptId == attempt.Id)
                    .Sum(x => x.AwardedPoints));

        private async Task EnsureOwnerAsync(long teacher, long id, CancellationToken cancellationToken)
        {
            if (!await database.Tests.AnyAsync(x => x.Id == id && x.TeacherId == teacher && !x.IsArchived, cancellationToken))
            {
                throw SchoolException.Missing();
            }
        }

        private async Task CheckBankAsync(long testId, DifficultyLevel[] levels, CancellationToken cancellationToken)
        {
            var taskTopics = await database.TestTasks
                .Where(x => x.TestId == testId)
                .Select(x => x.TopicId)
                .ToArrayAsync(cancellationToken);

            foreach (var group in taskTopics.GroupBy(x => x))
            {
                var topic = await database.Topics.SingleAsync(x => x.Id == group.Key, cancellationToken);
                foreach (var level in levels)
                {
                    var count = await database.TaskItems
                        .CountAsync(x => !x.IsArchived && x.TopicId == topic.Id && x.Difficulty == level, cancellationToken);
                    if (count < group.Count())
                    {
                        throw SchoolException.Invalid($"В теме «{topic.TopicName}» уровня {level} нужно минимум {group.Count()} заданий.");
                    }
                }
            }
        }
    }
}
