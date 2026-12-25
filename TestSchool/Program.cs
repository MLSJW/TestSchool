using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using TestSchool.Application.Services;
using TestSchool.BackgroundServices;
using TestSchool.Domain.Entities;
using TestSchool.Infrastructure.FileStorage;
using TestSchool.Infrastructure.Persistence;
using TestSchool.Infrastructure.Persistence.Seed;
using TestSchool.Middleware;

namespace TestSchool
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var resetTeacherPassword = args is ["--reset-teacher-password"];
            var builder = WebApplication.CreateBuilder(resetTeacherPassword ? [] : args);

            builder.Services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

            builder.Services
                .AddIdentity<ApplicationUser, ApplicationRole>()
                .AddEntityFrameworkStores<AppDbContext>()
                .AddDefaultTokenProviders();

            builder.Services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero);
            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.Cookie.Name = "SchoolTest.Session";
                options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = 401;
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.StatusCode = 403;
                    return Task.CompletedTask;
                };
            });
            builder.Services.AddAntiforgery(options =>
            {
                options.HeaderName = "X-CSRF-Token";
                options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
            });
            builder.Services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = 429;
                options.AddFixedWindowLimiter("login", limiter =>
                {
                    limiter.PermitLimit = 45;
                    limiter.Window = TimeSpan.FromMinutes(1);
                });
            });
            builder.Services.AddProblemDetails();
            builder.Services.AddExceptionHandler<SchoolExceptionHandler>();

            builder.Services
                .AddControllers()
                .AddJsonOptions(options => options.JsonSerializerOptions.Converters
                    .Add(new JsonStringEnumConverter(allowIntegerValues: false)));

            builder.Services.AddOpenApi();
            builder.Services.AddScoped<StudentAccounts>();
            builder.Services.AddScoped<QuestionBank>();
            builder.Services.AddScoped<TeacherTests>();
            builder.Services.AddScoped<Attempts>();
            builder.Services.AddScoped<PuzzleGame>();
            builder.Services.AddSingleton<PuzzleImages>();
            builder.Services.AddSingleton(TimeProvider.System);
            builder.Services.AddHostedService<AttemptDeadlineWorker>();
            builder.Services.Configure<ForwardedHeadersOptions>(options => options.ForwardedHeaders = ForwardedHeaders.XForwardedProto);
            var app = builder.Build();
            if (resetTeacherPassword)
            {
                Environment.ExitCode = await TeacherPasswordReset.RunAsync(app.Services);
                return;
            }

            await RoleSeeder.RoleSeedAync(app.Services);
            await UserSeeder.UserSeedAsync(app.Services);
            app.UseForwardedHeaders();
            app.UseExceptionHandler();
            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
            }
            else
            {
                app.UseHttpsRedirection();
            }

            app.UseAuthentication();
            app.UseAuthorization();
            app.UseRateLimiter();
            app.UseMiddleware<ApiAntiforgery>();
            app.MapControllers();
            await app.RunAsync();
        }
    }
}
