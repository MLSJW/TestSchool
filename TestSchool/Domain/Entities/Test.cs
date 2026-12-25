namespace TestSchool.Domain.Entities
{
    public class Test
    {
        public long Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public int TotalTimeLimit { get; set; }
        public long? TeacherId { get; set; }
        public bool IsArchived { get; set; }
    }
}
