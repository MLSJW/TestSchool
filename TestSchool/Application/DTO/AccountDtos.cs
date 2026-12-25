using System.ComponentModel.DataAnnotations;

namespace TestSchool.Application.DTO
{
    public record LoginRequest([Required, StringLength(256)] string Login, [Required, StringLength(256)] string Password);
    public record StudentRequest([Required, StringLength(256)] string Login, [Required, StringLength(100)] string FirstName, [Required, StringLength(100)] string LastName, [Required, StringLength(256)] string Password);
    public record StudentUpdate([Required, StringLength(100)] string FirstName, [Required, StringLength(100)] string LastName, bool IsActive);
    public record PasswordRequest([Required, StringLength(256)] string Password);
    public record StudentDto(long Id, string Login, string FirstName, string LastName, bool IsActive);
    public record SessionDto(string Login, string Role);
}
