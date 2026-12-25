using System.Text;
using Microsoft.AspNetCore.Identity;
using TestSchool.Domain.Entities;

namespace TestSchool.Infrastructure.Persistence.Seed
{
    internal static class TeacherPasswordReset
    {
        public static async Task<int> RunAsync(IServiceProvider services)
        {
            if (Console.IsInputRedirected || Console.IsOutputRedirected)
            {
                Console.Error.WriteLine("Run the password reset from an interactive terminal.");
                return 1;
            }

            await using var scope = services.CreateAsyncScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
            var login = config["SeedTeacher:Login"]?.Trim();
            var teacher = string.IsNullOrEmpty(login) ? null : await users.FindByNameAsync(login);
            if (teacher is null || !teacher.IsActive || !await users.IsInRoleAsync(teacher, AppRoles.Teacher))
            {
                Console.Error.WriteLine("No active teacher matching SeedTeacher:Login was found.");
                return 1;
            }

            var password = ReadPassword($"New password for {teacher.UserName}: ");
            var confirmation = ReadPassword("Repeat new password: ");
            if (password.Length == 0 || !string.Equals(password, confirmation, StringComparison.Ordinal))
            {
                Console.Error.WriteLine("Passwords are empty or do not match.");
                return 1;
            }

            var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await using var transaction = await database.Database.BeginTransactionAsync();
            var token = await users.GeneratePasswordResetTokenAsync(teacher);
            if (!Check(await users.ResetPasswordAsync(teacher, token, password)))
            {
                return 1;
            }

            if (teacher.LockoutEnabled && !Check(await users.SetLockoutEndDateAsync(teacher, null)))
            {
                return 1;
            }

            if (!Check(await users.ResetAccessFailedCountAsync(teacher)))
            {
                return 1;
            }

            await transaction.CommitAsync();
            Console.WriteLine("Teacher password changed.");
            return 0;
        }

        private static string ReadPassword(string prompt)
        {
            Console.Write(prompt);
            var value = new StringBuilder();
            while (true)
            {
                var key = Console.ReadKey(intercept: true);
                if (key.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine();
                    return value.ToString();
                }

                if (key.Key == ConsoleKey.Backspace && value.Length > 0)
                {
                    value.Length--;
                }
                else if (!char.IsControl(key.KeyChar))
                {
                    value.Append(key.KeyChar);
                }
            }
        }

        private static bool Check(IdentityResult result)
        {
            foreach (var error in result.Errors)
            {
                Console.Error.WriteLine(error.Description);
            }

            return result.Succeeded;
        }
    }
}
