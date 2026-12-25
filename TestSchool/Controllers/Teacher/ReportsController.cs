using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TestSchool.Application.DTO;
using TestSchool.Application.Services;
using TestSchool.Domain.Enums;
using TestSchool.Extensions;
using TestSchool.Infrastructure.Persistence.Seed;

namespace TestSchool.Controllers.Teacher
{
    [ApiController, Authorize(Roles = AppRoles.Teacher), Route("api/teacher/assignments")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public sealed class ReportsController(Attempts attempts) : ControllerBase
    {
        [HttpGet("{id:long}/result")]
        public Task<ResultDto> Result(long id, CancellationToken cancellationToken) => attempts.ResultAsync(User.AccountId(), id, true, cancellationToken);
        [HttpGet("{id:long}/tasks/{task:long}/image/{difficulty}")]
        public async Task<IActionResult> Image(long id, long task, DifficultyLevel difficulty, CancellationToken cancellationToken) => PhysicalFile(await attempts.ReportImageAsync(User.AccountId(), id, task, difficulty, cancellationToken), "image/png");
        [HttpPut("{id:long}/tasks/{task:long}/points/{difficulty}")]
        public async Task<IActionResult> AddPoint(long id, long task, DifficultyLevel difficulty, AnswerPointsRequest request, CancellationToken cancellationToken)
        {
            await attempts.AddAnswerPointAsync(User.AccountId(), id, task, difficulty, request.Points, cancellationToken);
            return NoContent();
        }

        [HttpPost("{id:long}/resume")]
        public async Task<IActionResult> Resume(long id, CancellationToken cancellationToken)
        {
            await attempts.ResumeAsync(User.AccountId(), id, cancellationToken);
            return NoContent();
        }
    }
}
