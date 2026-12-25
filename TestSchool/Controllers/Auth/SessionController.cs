using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TestSchool.Application.DTO;
using TestSchool.Domain.Entities;
using TestSchool.Infrastructure.Persistence.Seed;

namespace TestSchool.Controllers.Auth
{
    [ApiController, Route("api/auth"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public sealed class SessionController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn, ILogger<SessionController> logger) : ControllerBase
    {
        [HttpGet("csrf")]
        public object Csrf([FromServices] IAntiforgery antiforgery) => new
        {
            token = antiforgery.GetAndStoreTokens(HttpContext).RequestToken
        };
        [HttpPost("login"), EnableRateLimiting("login")]
        public async Task<ActionResult<SessionDto>> Login(LoginRequest request)
        {
            var user = await users.FindByNameAsync(request.Login.Trim());
            if (user is null)
            {
                return LoginRejected(null, "UserNotFound");
            }

            if (!user.IsActive)
            {
                return LoginRejected(user.Id, "Inactive");
            }

            var role = await users.IsInRoleAsync(user, AppRoles.Teacher) ? AppRoles.Teacher : await users.IsInRoleAsync(user, AppRoles.Student) ? AppRoles.Student : null;
            if (role is null)
            {
                return LoginRejected(user.Id, "MissingRole");
            }

            var result = await signIn.PasswordSignInAsync(user, request.Password, isPersistent: false, lockoutOnFailure: true);
            if (!result.Succeeded)
            {
                return LoginRejected(user.Id, result.ToString());
            }

            return new SessionDto(user.UserName!, role);
        }

        private UnauthorizedObjectResult LoginRejected(long? accountId, string reason)
        {
            logger.LogInformation("SchoolTest login rejected: {Reason}; account ID: {AccountId}", reason, accountId);
            return Unauthorized(new ProblemDetails { Title = "Не удалось войти. Проверьте логин и пароль. После нескольких ошибок подождите 5 минут и попробуйте снова." });
        }

        [Authorize, HttpGet("me")]
        public ActionResult<SessionDto> Me()
        {
            var role = User.IsInRole(AppRoles.Teacher) ? AppRoles.Teacher : User.IsInRole(AppRoles.Student) ? AppRoles.Student : null;
            return role is null ? Forbid() : new SessionDto(User.Identity!.Name!, role);
        }

        [Authorize, HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            await signIn.SignOutAsync();
            return NoContent();
        }
    }
}
