namespace TestSchool.Domain.Entities
{
    public class TestTask
    {
        public long Id { get; set; }
        public long TestId { get; set; }
        public long? TopicId { get; set; }
        public int TaskNumber { get; set; }
        public int EasyTimeLimit { get; set; }
        public int MediumTimeLimit { get; set; }
        public int HardTimeLimit { get; set; }
        public int EasyPoints { get; set; }
        public int MediumPoints { get; set; }
        public int HardPoints { get; set; }
    }
}
