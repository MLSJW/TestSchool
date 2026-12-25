namespace TestSchool.Domain.Entities
{
    public class Topic
    {
        public long Id { get; set; }
        public long? TeacherId { get; set; }
        public string TopicName { get; set; } = string.Empty;
    }
}
