using Microsoft.AspNetCore.Identity;
using TestSchool.Domain.Entities;

namespace TestSchool.Infrastructure.Persistence.Seed
{
    public static class UserSeeder
    {
        public static async Task UserSeedAsync(IServiceProvider serviceProvider) 
        {
            using var scope = serviceProvider.CreateScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();

            var name = config["SeedAdmin:Login"];
            var password = config["SeedAdmin:Password"];

            var admin = await userManager.FindByNameAsync(name);

            if(admin is null)
            {
                admin = new ApplicationUser { UserName = name };
                var result = await userManager.CreateAsync(admin, password);
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException("Не удалось создать администратора");
                }
            }

            if(!await userManager.IsInRoleAsync(admin, AppRoles.Admin))
            {
                var roleResult = await userManager.AddToRoleAsync(admin, AppRoles.Admin);
                if (!roleResult.Succeeded)
                {
                    throw new InvalidOperationException("Не удалось назначить роль");
                }
            }
        }

    }
}
