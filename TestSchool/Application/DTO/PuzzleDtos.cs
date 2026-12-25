using TestSchool.Domain.Enums;

namespace TestSchool.Application.DTO
{
    public record PuzzleImageDto(long Id, string Name);
    public record PuzzleSlot(int X, int Y, int Width, int Height);
    public record PlacedPieceDto(long Id, int X, int Y, int Width, int Height);
    public record OwnPieceDto(long Id, int Width, int Height);
    public record PuzzleState(PuzzleSessionStatus Status, int Awarded, int Participants, int Width, int Height, PuzzleSlot[] Slots, PlacedPieceDto[] Placed, OwnPieceDto? OwnPiece);
    public record TeacherPuzzleDto(string Title, PuzzleState Puzzle);
    public record PlacePieceRequest(int X, int Y);
}
