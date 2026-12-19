
using Microsoft.EntityFrameworkCore;
using TestSchool.Domain.Entities;
using TestSchool.Infrastructure.Persistence;
using TestSchool.Infrastructure.Persistence.Seed;

namespace TestSchool
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

            builder.Services.AddIdentity<ApplicationUser, ApplicationRole>().AddEntityFrameworkStores<AppDbContext>();

            builder.Services.AddControllers();
            builder.Services.AddOpenApi();

            var app = builder.Build();

            await RoleSeeder.RoleSeedAync(app.Services);
            await UserSeeder.UserSeedAsync(app.Services);

            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
            }

            app.UseHttpsRedirection();

            app.UseAuthorization();


            app.MapControllers();

            app.Run();
        }
    }
}
