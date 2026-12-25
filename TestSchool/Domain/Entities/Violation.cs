namespace TestSchool.Domain.Entities
{
    public class Violation
    {
        public long Id { get; set; }
        public long AttemptId { get; set; }
        public int FocusRound { get; set; }
        public Guid? FocusEventId { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public string Description { get; set; } = string.Empty;
    }
}
