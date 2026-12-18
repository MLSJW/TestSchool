namespace TestSchool.Domain.Entities
{
    public class PuzzleAward
    {
        public long Id { get; set; }
        public long TestAttemptedId { get; set; }
        public long PuzzlePieceId { get; set; }
        public DateTimeOffset AwardedAt { get; set; }
    }
}
