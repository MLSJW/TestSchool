namespace TestSchool.Domain.Entities
{
    public class PuzzlePiece
    {
        public long Id { get; set; }
        public long PuzzleSessionId { get; set; }
        public int PieceNumber { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public bool IsPlaced { get; set; }
        public string ImagePath { get; set; } = string.Empty;
    }
}
