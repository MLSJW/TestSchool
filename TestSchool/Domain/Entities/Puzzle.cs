namespace TestSchool.Domain.Entities
{
    public class Puzzle
    {
        public long Id { get; set; }
        public long? TeacherId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Path { get; set; } = string.Empty;
    }
}
