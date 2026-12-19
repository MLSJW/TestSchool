using Microsoft.AspNetCore.Identity;

namespace TestSchool.Infrastructure.Persistence.Seed
{
    public static class AppRoles
    {
        public const string Admin = "Admin";
        public const string Teacher = "Teacher";
        public const string Student = "Student";

        public static readonly string[] All = [Admin, Teacher, Student];
    }
    public static class RoleSeeder
    {
        public static async Task RoleSeedAync (IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();

            foreach(var role in AppRoles.All)
            {
                if (await roleManager.RoleExistsAsync(role))
                {
                    continue;
                }

                var result = await roleManager.CreateAsync(new ApplicationRole { Name = role });

                if (!result.Succeeded)
                {
                    throw new InvalidOperationException("Не удалось создать роль");
                }
            }
        }
    }
}
