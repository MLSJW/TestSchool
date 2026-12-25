using TestSchool.Domain.Enums;

namespace TestSchool.Domain.Entities
{
    public class TaskItem
    {
        public long Id { get; set; }
        public long TopicId { get; set; }
        public DifficultyLevel Difficulty { get; set; }
        public string CorrectAnswer { get; set; } = string.Empty;
        public string Condition { get; set; } = string.Empty;
        public string? ImagePath { get; set; }
        public bool IsArchived { get; set; }
        public Topic Topic { get; set; } = null!;
    }
}
