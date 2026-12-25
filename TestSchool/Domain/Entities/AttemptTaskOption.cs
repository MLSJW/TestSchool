using TestSchool.Domain.Enums;

namespace TestSchool.Domain.Entities
{
    public class AttemptTaskOption
    {
        public long Id { get; set; }
        public long AttemptId { get; set; }
        public long TestTaskId { get; set; }
        public long? TaskItemId { get; set; }
        public DifficultyLevel Difficulty { get; set; }
        public string? ConditionSnapshot { get; set; }
        public string? ImagePathSnapshot { get; set; }
        public string? AnswerSnapshot { get; set; }
        public TaskOptionStatus Status { get; set; }
        public DateTimeOffset? StartedAt { get; set; }
        public DateTimeOffset? DeadlineAt { get; set; }
        public DateTimeOffset? SubmittedAt { get; set; }
        public DateTimeOffset? RevisedAt { get; set; }
        public bool IsAnswerRevealed { get; set; }
        public string? StudentAnswer { get; set; }
        public bool? IsCorrect { get; set; }
        public int AwardedPoints { get; set; }
        public int MaxPoints { get; set; }
    }
}
