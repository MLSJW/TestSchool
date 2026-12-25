using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TestSchool.Application.DTO;
using TestSchool.Application.Services;
using TestSchool.Extensions;
using TestSchool.Infrastructure.Persistence.Seed;

namespace TestSchool.Controllers.Teacher
{
    [ApiController, Authorize(Roles = AppRoles.Teacher), Route("api/teacher/students")]
    public sealed class StudentsController(StudentAccounts accounts) : ControllerBase
    {
        [HttpGet]
        public Task<StudentDto[]> List(CancellationToken cancellationToken) => accounts.ListAsync(User.AccountId(), cancellationToken);
        [HttpPost]
        public async Task<ActionResult<StudentDto>> Create(StudentRequest request, CancellationToken cancellationToken) => StatusCode(201, await accounts.CreateAsync(User.AccountId(), request, cancellationToken));
        [HttpPost("import"), RequestSizeLimit(StudentAccounts.MaxCsvBytes + 65536)]
        public async Task<IActionResult> Import([FromForm] IFormFile file, CancellationToken cancellationToken) => Ok(new { count = await accounts.ImportAsync(User.AccountId(), file, cancellationToken) });
        [HttpPut("{id:long}")]
        public Task<StudentDto> Update(long id, StudentUpdate request, CancellationToken cancellationToken) => accounts.UpdateAsync(User.AccountId(), id, request, cancellationToken);
        [HttpDelete("{id:long}")]
        public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
        {
            await accounts.DeleteAsync(User.AccountId(), id, cancellationToken);
            return NoContent();
        }

        [HttpPut("{id:long}/password")]
        public async Task<IActionResult> Reset(long id, PasswordRequest request, CancellationToken cancellationToken)
        {
            await accounts.ResetAsync(User.AccountId(), id, request.Password, cancellationToken);
            return NoContent();
        }
    }
}
