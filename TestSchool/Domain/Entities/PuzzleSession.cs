using TestSchool.Domain.Enums;

namespace TestSchool.Domain.Entities
{
    public class PuzzleSession
    {
        public long Id { get; set; }
        public long TestId { get; set; }
        public long PuzzleId { get; set; }
        public int PieceCount { get; set; }
        public PuzzleSessionStatus Status { get; set; }
    }
}
