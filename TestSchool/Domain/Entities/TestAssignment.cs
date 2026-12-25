namespace TestSchool.Domain.Entities
{
    public class TestAssignment
    {
        public long Id { get; set; }
        public long TestId { get; set; }
        public long? StudentId { get; set; }
        public int AllowedLevels { get; set; } = Domain.Enums.DifficultyAccess.All;
        public DateTimeOffset AssignedAt { get; set; }
    }
}
