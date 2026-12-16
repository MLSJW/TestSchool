using TestSchool.Domain.Enums;

namespace TestSchool.Domain.Entities
{
    internal class TaskItem
    {
        public long Id { get; set; }
        public long TopicId { get; set; }
        public DifficultyLevel Difficulty { get; set; }
        public string CorrectAnswer { get; set; }
        public string Condition { get; set; }
    }
}
