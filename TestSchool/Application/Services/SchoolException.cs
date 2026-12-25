using Microsoft.AspNetCore.Identity;

namespace TestSchool.Application.Services
{
    public sealed class SchoolException(int status, string message) : Exception(message)
    {
        public int Status { get; } = status;

        public static SchoolException Missing() => new(404, "Запись не найдена.");
        public static SchoolException Invalid(string message) => new(400, message);
        public static SchoolException Conflict(string message) => new(409, message);
        public static void Check(IdentityResult result)
        {
            if (!result.Succeeded)
            {
                throw Invalid(string.Join(" ", result.Errors.Select(x => x.Description)));
            }
        }
    }
}
