using TestSchool.Domain.Enums;

namespace TestSchool.Domain.Entities
{
    public class TestAttempt
    {
        public long Id { get; set; }
        public long TestAssignmentId { get; set; }
        public DateTimeOffset StartedAt { get; set; }
        public DateTimeOffset OverallDeadlineAt { get; set; }
        public DateTimeOffset? CompletedAt { get; set; }
        public AttemptStatus Status { get; set; }
        public int FocusRound { get; set; }
    }
}
