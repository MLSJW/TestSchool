using Microsoft.AspNetCore.Identity;
using TestSchool.Domain.Entities;

namespace TestSchool.Infrastructure.Persistence.Seed
{
    public static class UserSeeder
    {
        public static async Task UserSeedAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            await SeedAsync(scope.ServiceProvider, "SeedAdmin", AppRoles.Admin);
            await SeedAsync(scope.ServiceProvider, "SeedTeacher", AppRoles.Teacher);
        }

        private static async Task SeedAsync(IServiceProvider services, string section, string role)
        {
            var config = services.GetRequiredService<IConfiguration>();
            var login = config[$"{section}:Login"]?.Trim();
            if (string.IsNullOrEmpty(login))
            {
                return;
            }

            var users = services.GetRequiredService<UserManager<ApplicationUser>>();
            var account = await users.FindByNameAsync(login);
            if (account is not null && role == AppRoles.Teacher)
            {
                if (!await users.IsInRoleAsync(account, role))
                {
                    throw new InvalidOperationException($"{section}:Login уже занят другой учётной записью.");
                }

                return;
            }

            await using var transaction = await services
                .GetRequiredService<AppDbContext>()
                .Database
                .BeginTransactionAsync();

            if (account is null)
            {
                var password = config[$"{section}:Password"];
                if (string.IsNullOrEmpty(password))
                {
                    throw new InvalidOperationException($"Для первоначальной учётной записи требуется {section}:Password.");
                }

                account = new ApplicationUser
                {
                    UserName = login,
                    IsActive = true,
                    CreatedAt = DateTimeOffset.UtcNow
                };
                Check(await users.CreateAsync(account, password), section);
            }

            if (!await users.IsInRoleAsync(account, role))
            {
                Check(await users.AddToRoleAsync(account, role), section);
            }

            await transaction.CommitAsync();
        }

        private static void Check(IdentityResult result, string section)
        {
            if (!result.Succeeded)
            {
                throw new InvalidOperationException($"{section}: {string.Join(", ", result.Errors.Select(x => x.Code))}");
            }
        }
    }
}
