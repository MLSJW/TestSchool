using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using TestSchool.Application.DTO;
using TestSchool.Domain.Entities;
using TestSchool.Domain.Enums;
using TestSchool.Infrastructure.FileStorage;
using TestSchool.Infrastructure.Persistence;

namespace TestSchool.Application.Services
{
    public sealed class Attempts(AppDbContext database, PuzzleGame puzzle, PuzzleImages images, TimeProvider clock)
    {
        public Task<AssignmentDto[]> ListAsync(long studentId, CancellationToken cancellationToken) => (
            from assignment in database.TestAssignments
            join test in database.Tests on assignment.TestId equals test.Id
            join attempt in database.TestAttempts on assignment.Id equals attempt.TestAssignmentId into attempts
            from attempt in attempts.DefaultIfEmpty()
            where assignment.StudentId == studentId && !test.IsArchived
            orderby assignment.Id descending
            select new AssignmentDto(
                assignment.Id,
                test.Title,
                DifficultyAccess.Read(assignment.AllowedLevels),
                (AttemptStatus?)attempt.Status))
            .ToArrayAsync(cancellationToken);

        public async Task<AttemptDto> BeginAsync(long studentId, long assignmentId, CancellationToken cancellationToken)
        {
            await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
            await database.AssignmentAsync(assignmentId, cancellationToken);
            var assignment = await OwnedAssignmentAsync(studentId, assignmentId, cancellationToken);
            var attempt = await database.TestAttempts
                .SingleOrDefaultAsync(x => x.TestAssignmentId == assignmentId, cancellationToken);
            var tasks = await TasksAsync(assignment.TestId, cancellationToken);
            if (attempt is null)
            {
                var test = await database.Tests.SingleAsync(x => x.Id == assignment.TestId, cancellationToken);
                var variants = await PickVariantsAsync(assignment, tasks, cancellationToken);
                var now = clock.GetUtcNow();
                attempt = new TestAttempt
                {
                    TestAssignmentId = assignment.Id,
                    StartedAt = now,
                    OverallDeadlineAt = now.AddSeconds(test.TotalTimeLimit)
                };
                database.TestAttempts.Add(attempt);
                await database.SaveChangesAsync(cancellationToken);
                foreach (var option in variants)
                {
                    option.AttemptId = attempt.Id;
                }

                database.AttemptTaskOptions.AddRange(variants);
                await database.SaveChangesAsync(cancellationToken);
            }
            else if (attempt.Status == AttemptStatus.ResumePending)
            {
                var timeLimit = await database.Tests
                    .Where(x => x.Id == assignment.TestId)
                    .Select(x => x.TotalTimeLimit)
                    .SingleAsync(cancellationToken);

                attempt.OverallDeadlineAt = clock.GetUtcNow()
                    .AddSeconds(timeLimit);
                attempt.Status = AttemptStatus.InProgress;
            }

            var state = await LoadAsync(assignment, attempt, tasks, cancellationToken);
            var current = clock.GetUtcNow();
            ExpireTask(state, current);
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return View(state, current);
        }

        public async Task<AttemptDto> GetAsync(long studentId, long assignmentId, CancellationToken cancellationToken)
        {
            await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
            var state = await LockAndLoadAsync(studentId, assignmentId, cancellationToken);
            var now = clock.GetUtcNow();
            ExpireTask(state, now);
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return View(state, now);
        }

        public async Task<AttemptDto> StartTaskAsync(long studentId, long assignmentId, long taskId, DifficultyLevel difficulty, CancellationToken cancellationToken)
        {
            await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
            await database.StudentAsync(studentId, cancellationToken);
            var state = await LockAndLoadAsync(studentId, assignmentId, cancellationToken);
            var now = clock.GetUtcNow();
            ExpireTask(state, now);
            var option = FindOption(state, taskId, difficulty);
            if (state.Attempt.Status == AttemptStatus.InProgress && state.Attempt.OverallDeadlineAt <= now)
            {
                throw SchoolException.Conflict("Общее время истекло. Завершите работу или обратитесь к учителю.");
            }

            if (state.Attempt.Status == AttemptStatus.InProgress && option.Status != TaskOptionStatus.Active)
            {
                if (option.Status != TaskOptionStatus.Available || state.Options.Any(x => x.Status == TaskOptionStatus.Active))
                {
                    throw SchoolException.Conflict("Дождитесь завершения активного задания или выберите доступный вариант.");
                }

                if (await HasActiveTaskInAnotherWorkAsync(studentId, assignmentId, now, cancellationToken))
                {
                    throw SchoolException.Conflict("У вас есть активное задание в другой работе.");
                }

                await database.SaveChangesAsync(cancellationToken);

                var task = state.Tasks
                    .Single(x => x.Task.Id == taskId).Task;

                option.Status = TaskOptionStatus.Active;
                option.StartedAt = now;
                var deadline = now.AddSeconds(TimeLimit(task, difficulty));
                option.DeadlineAt = deadline < state.Attempt.OverallDeadlineAt ? deadline : state.Attempt.OverallDeadlineAt;
            }

            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return View(state, now);
        }

        public async Task<AttemptDto> SubmitAsync(long studentId, long assignmentId, long taskId, DifficultyLevel difficulty, string answer, CancellationToken cancellationToken)
        {
            await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
            var state = await LockAndLoadAsync(studentId, assignmentId, cancellationToken);
            var now = clock.GetUtcNow();
            ExpireTask(state, now);
            var option = FindOption(state, taskId, difficulty);
            if (state.Attempt.Status == AttemptStatus.InProgress && option.Status == TaskOptionStatus.Active)
            {
                option.SubmittedAt = now;
                SaveAnswer(option, answer);
                option.Status = TaskOptionStatus.Completed;
            }
            else if (option.Status is not (TaskOptionStatus.Completed or TaskOptionStatus.TimeExpired)
                && state.Attempt.Status == AttemptStatus.InProgress)
            {
                throw SchoolException.Conflict("Сначала начните этот вариант задания.");
            }

            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return View(state, now);
        }

        public async Task<string> TaskImageAsync(long studentId, long assignmentId, long taskId, DifficultyLevel difficulty, CancellationToken cancellationToken)
        {
            var now = clock.GetUtcNow();
            var path = await (
                from assignment in database.TestAssignments
                join test in database.Tests on assignment.TestId equals test.Id
                join attempt in database.TestAttempts on assignment.Id equals attempt.TestAssignmentId
                join option in database.AttemptTaskOptions on attempt.Id equals option.AttemptId
                where assignment.Id == assignmentId
                    && assignment.StudentId == studentId
                    && !test.IsArchived
                    && option.TestTaskId == taskId
                    && option.Difficulty == difficulty
                    && option.StartedAt != null
                    && ((attempt.Status != AttemptStatus.InProgress && attempt.Status != AttemptStatus.ResumePending)
                        || option.Status == TaskOptionStatus.Completed
                        || (option.Status == TaskOptionStatus.Active
                            && option.DeadlineAt > now
                            && attempt.OverallDeadlineAt > now))
                select option.ImagePathSnapshot)
                .SingleOrDefaultAsync(cancellationToken);

            if (path is null || !File.Exists(images.FullPath(path)))
            {
                throw SchoolException.Missing();
            }

            return images.FullPath(path);
        }

        public async Task<string> ReportImageAsync(long teacherId, long assignmentId, long taskId, DifficultyLevel difficulty, CancellationToken cancellationToken)
        {
            await TeacherAssignmentAsync(teacherId, assignmentId, cancellationToken);
            var path = await (
                from attempt in database.TestAttempts
                join option in database.AttemptTaskOptions on attempt.Id equals option.AttemptId
                where attempt.TestAssignmentId == assignmentId
                    && option.TaskItemId != null
                    && option.TestTaskId == taskId
                    && option.Difficulty == difficulty
                select option.ImagePathSnapshot)
                .SingleOrDefaultAsync(cancellationToken);

            if (path is null || !File.Exists(images.FullPath(path)))
            {
                throw SchoolException.Missing();
            }

            return images.FullPath(path);
        }

        public async Task<AttemptDto> FinishAsync(long studentId, long assignmentId, CancellationToken cancellationToken)
        {
            await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
            var state = await LockAndLoadAsync(studentId, assignmentId, cancellationToken);
            var now = clock.GetUtcNow();
            ExpireTask(state, now);
            if (state.Attempt.Status == AttemptStatus.InProgress)
            {
                await CompleteAsync(state, AttemptStatus.Completed, now, cancellationToken);
            }

            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return View(state, now);
        }

        public async Task<AttemptDto> RecordFocusLossAsync(long studentId, long assignmentId, FocusLossRequest focusEvent, CancellationToken cancellationToken)
        {
            if (focusEvent.EventId == Guid.Empty)
            {
                throw SchoolException.Invalid("Не указан номер события.");
            }

            await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
            var state = await LockAndLoadAsync(studentId, assignmentId, cancellationToken);
            var attempt = state.Attempt;
            var now = clock.GetUtcNow();
            ExpireTask(state, now);
            if (attempt.Status == AttemptStatus.InProgress
                && attempt.OverallDeadlineAt > now
                && focusEvent.Round == attempt.FocusRound
                && !await database.Violations.AnyAsync(x => x.AttemptId == attempt.Id
                    && x.FocusRound == focusEvent.Round
                    && x.FocusEventId == focusEvent.EventId, cancellationToken))
            {
                database.Violations.Add(new Violation
                {
                    AttemptId = attempt.Id,
                    FocusRound = focusEvent.Round,
                    FocusEventId = focusEvent.EventId,
                    CreatedAt = now,
                    Description = focusEvent.Source switch
                    {
                        "page-hidden" => "Страница скрылась (visibilitychange)",
                        "window-blur" => "Окно потеряло фокус (blur)",
                        "both" => "Страница скрылась и окно потеряло фокус (visibilitychange + blur)",
                        _ => "Уход со вкладки или потеря фокуса"
                    }
                });

                state.FocusLossCount++;
                if (state.FocusLossCount >= 3)
                {
                    await CompleteAsync(state, AttemptStatus.Locked, now, cancellationToken);
                }
            }

            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return View(state, now);
        }

        public async Task ResumeAsync(long teacherId, long assignmentId, CancellationToken cancellationToken)
        {
            await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
            await database.AssignmentAsync(assignmentId, cancellationToken);
            var assignment = await TeacherAssignmentAsync(teacherId, assignmentId, cancellationToken);
            var state = await LoadAsync(assignment, null, null, cancellationToken);
            if (state.Attempt.Status == AttemptStatus.ResumePending)
            {
                return;
            }

            state.Attempt.Status = AttemptStatus.ResumePending;
            state.Attempt.CompletedAt = null;
            state.Attempt.FocusRound++;
            foreach (var option in state.Options)
            {
                if (option.SubmittedAt != null || option.IsAnswerRevealed || option.Status == TaskOptionStatus.Completed)
                {
                    continue;
                }

                option.Status = TaskOptionStatus.Available;
                option.DeadlineAt = null;
            }

            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        public async Task UpdateExpiredAsync(CancellationToken cancellationToken)
        {
            var now = clock.GetUtcNow();
            var assignmentIds = await database.TestAttempts
                .AsNoTracking()
                .Where(attempt => attempt.Status == AttemptStatus.InProgress
                    && database.TestAssignments.Any(assignment => assignment.Id == attempt.TestAssignmentId
                        && database.Tests.Any(test => test.Id == assignment.TestId && !test.IsArchived))
                    && database.AttemptTaskOptions.Any(option => option.AttemptId == attempt.Id
                        && option.Status == TaskOptionStatus.Active
                        && (option.DeadlineAt <= now || attempt.OverallDeadlineAt <= now)))
                .OrderBy(attempt => attempt.OverallDeadlineAt)
                .Select(attempt => attempt.TestAssignmentId)
                .Take(100)
                .ToArrayAsync(cancellationToken);

            foreach (var assignmentId in assignmentIds)
            {
                await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
                await database.AssignmentAsync(assignmentId, cancellationToken);
                var assignment = await database.TestAssignments
                    .SingleAsync(x => x.Id == assignmentId, cancellationToken);
                var state = await LoadAsync(assignment, null, null, cancellationToken);
                ExpireTask(state, clock.GetUtcNow());
                await database.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                database.ChangeTracker.Clear();
            }
        }

        public async Task AddAnswerPointAsync(long teacherId, long assignmentId, long taskId, DifficultyLevel difficulty, int points, CancellationToken cancellationToken)
        {
            await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
            await database.AssignmentAsync(assignmentId, cancellationToken);
            var assignment = await TeacherAssignmentAsync(teacherId, assignmentId, cancellationToken);
            var state = await LoadAsync(assignment, null, null, cancellationToken);
            var option = FindOption(state, taskId, difficulty);
            if (option.SubmittedAt is null)
            {
                throw SchoolException.Conflict("Баллы можно добавить только за отправленный ответ.");
            }

            if (points != option.AwardedPoints && (points != option.AwardedPoints + 1 || points > option.MaxPoints))
            {
                throw SchoolException.Conflict("Баллы изменились или достигли максимума. Обновите отчёт.");
            }

            if (points != option.AwardedPoints)
            {
                option.AwardedPoints = points;
                option.IsCorrect = points == option.MaxPoints;
            }

            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        public async Task<ResultDto> ResultAsync(long user, long assignmentId, bool teacher, CancellationToken cancellationToken)
        {
            await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
            await database.AssignmentAsync(assignmentId, cancellationToken);
            var assignment = teacher
                ? await TeacherAssignmentAsync(user, assignmentId, cancellationToken)
                : await OwnedAssignmentAsync(user, assignmentId, cancellationToken);
            var state = await LoadAsync(assignment, null, null, cancellationToken);
            var now = clock.GetUtcNow();
            ExpireTask(state, now);
            if (!teacher && state.Attempt.Status is AttemptStatus.InProgress or AttemptStatus.ResumePending)
            {
                throw SchoolException.Conflict("Результат будет доступен после завершения работы.");
            }

            var title = await database.Tests
                .Where(x => x.Id == assignment.TestId)
                .Select(x => x.Title)
                .SingleAsync(cancellationToken);

            var rows = new List<ResultTaskDto>();
            foreach (var row in state.Tasks)
            {
                foreach (var option in state.Options
                    .Where(x => x.TestTaskId == row.Task.Id)
                    .OrderBy(x => x.Difficulty))
                {
                    var showCondition = teacher || option.StartedAt != null;
                    rows.Add(new ResultTaskDto(
                        row.Task.Id,
                        row.Task.TaskNumber,
                        row.Topic,
                        option.Difficulty,
                        option.StudentAnswer,
                        teacher ? option.AnswerSnapshot : null,
                        option.IsCorrect,
                        option.AwardedPoints,
                        option.MaxPoints,
                        showCondition && option.ImagePathSnapshot != null,
                        showCondition ? option.ConditionSnapshot : null));
                }
            }

            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new ResultDto(
                title,
                state.Attempt.Status,
                rows.Count,
                rows.Count(x => x.IsCorrect == true),
                rows.Count(x => x.IsCorrect == false),
                rows.Count(x => x.IsCorrect == null),
                rows.Sum(x => x.Points),
                now,
                rows.ToArray());
        }

        private async Task<TestAssignment> OwnedAssignmentAsync(long studentId, long assignmentId, CancellationToken cancellationToken) => await (
            from assignment in database.TestAssignments
            join test in database.Tests on assignment.TestId equals test.Id
            where assignment.Id == assignmentId && assignment.StudentId == studentId && !test.IsArchived
            select assignment)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw SchoolException.Missing();

        private async Task<TestAssignment> TeacherAssignmentAsync(long teacherId, long assignmentId, CancellationToken cancellationToken) => await (
            from assignment in database.TestAssignments
            join test in database.Tests on assignment.TestId equals test.Id
            where assignment.Id == assignmentId && test.TeacherId == teacherId && !test.IsArchived
            select assignment)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw SchoolException.Missing();

        private async Task<AttemptState> LockAndLoadAsync(long studentId, long assignmentId, CancellationToken cancellationToken)
        {
            await database.AssignmentAsync(assignmentId, cancellationToken);
            return await LoadAsync(await OwnedAssignmentAsync(studentId, assignmentId, cancellationToken), null, null, cancellationToken);
        }

        private async Task<AttemptState> LoadAsync(TestAssignment assignment, TestAttempt? attempt, TaskRow[]? tasks, CancellationToken cancellationToken)
        {
            attempt ??= await database.TestAttempts
                .SingleOrDefaultAsync(x => x.TestAssignmentId == assignment.Id, cancellationToken)
                ?? throw SchoolException.Missing();

            tasks ??= await TasksAsync(assignment.TestId, cancellationToken);

            var options = await database.AttemptTaskOptions
                .Where(x => x.AttemptId == attempt.Id && x.TaskItemId != null)
                .ToArrayAsync(cancellationToken);

            var focusLossCount = await database.Violations
                .CountAsync(x => x.AttemptId == attempt.Id && x.FocusRound == attempt.FocusRound, cancellationToken);

            return new AttemptState(assignment, attempt, tasks, options)
            {
                FocusLossCount = focusLossCount
            };
        }

        private Task<TaskRow[]> TasksAsync(long testId, CancellationToken cancellationToken) => (
            from task in database.TestTasks.AsNoTracking()
            join topic in database.Topics on task.TopicId equals topic.Id
            where task.TestId == testId
            orderby task.TaskNumber
            select new TaskRow(task, topic.TopicName))
            .ToArrayAsync(cancellationToken);

        private Task<bool> HasActiveTaskInAnotherWorkAsync(long studentId, long assignment, DateTimeOffset now, CancellationToken cancellationToken) => (
            from assigned in database.TestAssignments
            join test in database.Tests on assigned.TestId equals test.Id
            join attempt in database.TestAttempts on assigned.Id equals attempt.TestAssignmentId
            join option in database.AttemptTaskOptions on attempt.Id equals option.AttemptId
            where assigned.StudentId == studentId
                && assigned.Id != assignment
                && !test.IsArchived
                && attempt.Status == AttemptStatus.InProgress
                && attempt.OverallDeadlineAt > now
                && option.Status == TaskOptionStatus.Active
                && option.DeadlineAt > now
            select option.Id)
            .AnyAsync(cancellationToken);

        private async Task<List<AttemptTaskOption>> PickVariantsAsync(TestAssignment assignment, TaskRow[] tasks, CancellationToken cancellationToken)
        {
            if (tasks.Length == 0)
            {
                throw SchoolException.Conflict("В работе нет заданий.");
            }

            var levels = DifficultyAccess.Read(assignment.AllowedLevels);
            var options = new List<AttemptTaskOption>();
            foreach (var group in tasks.GroupBy(x => x.Task.TopicId))
            {
                var topicTasks = group.ToArray();
                foreach (var difficulty in levels)
                {
                    var bankItemIds = await database.TaskItems
                        .Where(item => !item.IsArchived && item.TopicId == group.Key && item.Difficulty == difficulty)
                        .Select(item => item.Id)
                        .ToArrayAsync(cancellationToken);

                    if (bankItemIds.Length < topicTasks.Length)
                    {
                        throw SchoolException.Conflict($"В теме «{topicTasks[0].Topic}» не хватает вариантов.");
                    }

                    Random.Shared.Shuffle(bankItemIds);

                    var selectedItemIds = bankItemIds
                        .Take(topicTasks.Length)
                        .ToArray();

                    var itemsById = await database.TaskItems
                        .AsNoTracking()
                        .Where(item => selectedItemIds.Contains(item.Id))
                        .ToDictionaryAsync(item => item.Id, cancellationToken);

                    for (var index = 0; index < topicTasks.Length; index++)
                    {
                        var item = itemsById[selectedItemIds[index]];
                        var task = topicTasks[index].Task;

                        options.Add(new AttemptTaskOption
                        {
                            TestTaskId = task.Id,
                            TaskItemId = item.Id,
                            Difficulty = difficulty,
                            ConditionSnapshot = item.Condition,
                            ImagePathSnapshot = item.ImagePath,
                            AnswerSnapshot = item.CorrectAnswer,
                            MaxPoints = Points(task, difficulty)
                        });
                    }
                }
            }

            return options;
        }

        private static void ExpireTask(AttemptState state, DateTimeOffset now)
        {
            if (state.Attempt.Status != AttemptStatus.InProgress)
            {
                return;
            }

            var active = state.Options.SingleOrDefault(x => x.Status == TaskOptionStatus.Active);
            if (active is not null && (active.DeadlineAt <= now || state.Attempt.OverallDeadlineAt <= now))
            {
                active.Status = TaskOptionStatus.TimeExpired;
            }
        }

        private async Task CompleteAsync(AttemptState state, AttemptStatus status, DateTimeOffset finishedAt, CancellationToken cancellationToken)
        {
            state.Attempt.Status = status;
            state.Attempt.CompletedAt = finishedAt;
            foreach (var option in state.Options)
            {
                if (option.Status is TaskOptionStatus.Active or TaskOptionStatus.Available)
                {
                    option.Status = TaskOptionStatus.Locked;
                }

                if (status == AttemptStatus.Locked && option.SubmittedAt != null)
                {
                    option.IsAnswerRevealed = true;
                }
            }

            await database.SaveChangesAsync(cancellationToken);
            await puzzle.AwardAsync(state.Assignment.TestId, state.Attempt.Id, cancellationToken);
        }

        private static AttemptTaskOption FindOption(AttemptState state, long taskId, DifficultyLevel difficulty) =>
            state.Options
                .SingleOrDefault(x => x.TestTaskId == taskId && x.Difficulty == difficulty)
                ?? throw SchoolException.Missing();

        private static AttemptDto View(AttemptState state, DateTimeOffset now)
        {
            var tasks = state.Tasks
                .Select(x => new TestTaskDto(
                    x.Task.Id,
                    x.Task.TaskNumber,
                    x.Topic,
                    state.Options
                        .Where(option => option.TestTaskId == x.Task.Id)
                        .OrderBy(option => option.Difficulty)
                        .Select(option => new OptionDto(
                            option.Difficulty,
                            option.Status,
                            TimeLimit(x.Task, option.Difficulty),
                            option.MaxPoints,
                            option.StudentAnswer))
                        .ToArray()))
                .ToArray();

            var active = state.Options.SingleOrDefault(x => x.Status == TaskOptionStatus.Active);
            ActiveTaskDto? activeTask = null;
            if (active is not null)
            {
                var number = state.Tasks
                    .Single(x => x.Task.Id == active.TestTaskId).Task.TaskNumber;

                activeTask = new ActiveTaskDto(
                    active.TestTaskId,
                    number,
                    active.Difficulty,
                    active.ConditionSnapshot!,
                    active.ImagePathSnapshot != null,
                    active.DeadlineAt!.Value);
            }

            var deadline = state.Attempt.Status == AttemptStatus.ResumePending ? (DateTimeOffset?)null : state.Attempt.OverallDeadlineAt;
            return new AttemptDto(state.Attempt.Status, deadline, now, state.Attempt.FocusRound, state.FocusLossCount, tasks, activeTask);
        }

        private static string Normalize(string answer) => Regex.Replace(answer.Trim(), @"\s+", " ");

        private static void SaveAnswer(AttemptTaskOption option, string answer)
        {
            option.StudentAnswer = answer;
            var actual = Normalize(answer);
            var expected = Normalize(option.AnswerSnapshot!);
            option.IsCorrect = string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase);
            if (option.IsCorrect == false
                && actual.Length >= 2
                && (actual[0], actual[^1]) is ('"', '"') or ('«', '»') or ('“', '”') or ('„', '“'))
            {
                option.IsCorrect = string.Equals(actual[1..^1].Trim(), expected, StringComparison.OrdinalIgnoreCase);
            }

            option.AwardedPoints = option.IsCorrect == true ? option.MaxPoints : 0;
        }

        private static int TimeLimit(TestTask task, DifficultyLevel difficulty) => difficulty switch
        {
            DifficultyLevel.Easy => task.EasyTimeLimit,
            DifficultyLevel.Medium => task.MediumTimeLimit,
            _ => task.HardTimeLimit
        };
        private static int Points(TestTask task, DifficultyLevel difficulty) => difficulty switch
        {
            DifficultyLevel.Easy => task.EasyPoints,
            DifficultyLevel.Medium => task.MediumPoints,
            _ => task.HardPoints
        };
        private sealed record TaskRow(TestTask Task, string Topic);
        private sealed record AttemptState(TestAssignment Assignment, TestAttempt Attempt, TaskRow[] Tasks, AttemptTaskOption[] Options)
        {
            public int FocusLossCount { get; set; }
        }
    }
}
