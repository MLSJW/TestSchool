using System.ComponentModel.DataAnnotations;
using TestSchool.Domain.Enums;

namespace TestSchool.Application.DTO
{
    public record TopicRequest([Required, StringLength(150)] string Name);
    public record TopicDto(long Id, string Name);
    public record BankItemRequest([Range(1, long.MaxValue)] long TopicId, [Required, EnumDataType(typeof(DifficultyLevel))] DifficultyLevel? Difficulty, [StringLength(8000)] string? Condition, [Required, StringLength(2000)] string CorrectAnswer);
    public record BankItemDto(long Id, long TopicId, DifficultyLevel Difficulty, string Condition, string CorrectAnswer, bool HasImage);
    public record TaskSettings([Range(1, long.MaxValue)] long TopicId, [Range(1, 14400)] int EasyTimeLimit, [Range(1, 14400)] int MediumTimeLimit, [Range(1, 14400)] int HardTimeLimit, [Range(0, 10000)] int EasyPoints, [Range(0, 10000)] int MediumPoints, [Range(0, 10000)] int HardPoints);
    public record TestRequest([Required, StringLength(200)] string Title, [Range(1, 14400)] int TotalTimeLimit, [Range(1, 100)] int ParticipantCount, [Range(1, long.MaxValue)] long PuzzleId, [Required, MinLength(1), MaxLength(100)] TaskSettings[] Tasks);
    public record AssignmentRequest([Range(1, long.MaxValue)] long StudentId, [Required, MinLength(1), MaxLength(3)] DifficultyLevel[] AllowedDifficulties);
    public record PublishRequest([Required, MinLength(1), MaxLength(100)] AssignmentRequest[] Assignments);
    public record TestSummary(long Id, string Title, int TotalTimeLimit, int ParticipantCount, bool Published);
    public record AssignmentDto(long AssignmentId, string Title, DifficultyLevel[] AllowedDifficulties, AttemptStatus? Status);
    public record TeacherAssignmentDto(long AssignmentId, long StudentId, string Name, string Title, DifficultyLevel[] AllowedDifficulties, AttemptStatus? Status, int Points);
    public record AnswerRequest([Required, StringLength(2000)] string Answer);
    public record FocusLossRequest(Guid EventId, int Round, string? Source = null);
    public record StartTaskRequest([Required] DifficultyLevel? Difficulty);
    public record OptionDto(DifficultyLevel Difficulty, TaskOptionStatus Status, int TimeLimit, int MaxPoints, string? StudentAnswer);
    public record TestTaskDto(long Id, int Number, string Topic, OptionDto[] Options);
    public record ActiveTaskDto(long TaskId, int Number, DifficultyLevel Difficulty, string Condition, bool HasImage, DateTimeOffset Deadline);
    public record AttemptDto(AttemptStatus Status, DateTimeOffset? Deadline, DateTimeOffset ServerTime, int FocusRound, int FocusLossCount, TestTaskDto[] Tasks, ActiveTaskDto? ActiveTask);
    public record ResultTaskDto(long TaskId, int Number, string Topic, DifficultyLevel Difficulty, string? StudentAnswer, string? CorrectAnswer, bool? IsCorrect, int Points, int MaxPoints, bool HasImage, string? Condition);
    public record ResultDto(string Title, AttemptStatus Status, int Total, int Correct, int Incorrect, int Unanswered, int Points, DateTimeOffset ServerTime, ResultTaskDto[] Tasks);
    public record AnswerPointsRequest([Range(1, 10000)] int Points);
}
