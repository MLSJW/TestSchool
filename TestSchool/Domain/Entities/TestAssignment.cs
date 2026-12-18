namespace TestSchool.Domain.Entities
{
    public class TestAssignment
    {
        public long Id { get; set; }
        public long TestId { get; set; }
        public DateTimeOffset AssignedAt { get; set; }
    }
}
