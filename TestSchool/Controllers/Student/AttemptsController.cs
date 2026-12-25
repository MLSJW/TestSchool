using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TestSchool.Application.DTO;
using TestSchool.Application.Services;
using TestSchool.Domain.Enums;
using TestSchool.Extensions;
using TestSchool.Infrastructure.Persistence.Seed;

namespace TestSchool.Controllers.Student
{
    [ApiController, Authorize(Roles = AppRoles.Student), Route("api/student/assignments")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public sealed class AttemptsController(Attempts attempts) : ControllerBase
    {
        [HttpGet]
        public Task<AssignmentDto[]> List(CancellationToken cancellationToken) => attempts.ListAsync(User.AccountId(), cancellationToken);
        [HttpPost("{id:long}/begin")]
        public Task<AttemptDto> Begin(long id, CancellationToken cancellationToken) => attempts.BeginAsync(User.AccountId(), id, cancellationToken);
        [HttpGet("{id:long}/attempt")]
        public Task<AttemptDto> Get(long id, CancellationToken cancellationToken) => attempts.GetAsync(User.AccountId(), id, cancellationToken);
        [HttpPost("{id:long}/tasks/{task:long}/begin")]
        public Task<AttemptDto> StartTask(long id, long task, StartTaskRequest request, CancellationToken cancellationToken) => attempts.StartTaskAsync(User.AccountId(), id, task, request.Difficulty!.Value, cancellationToken);
        [HttpPost("{id:long}/tasks/{task:long}/answer/{difficulty}")]
        public Task<AttemptDto> Submit(long id, long task, DifficultyLevel difficulty, AnswerRequest request, CancellationToken cancellationToken) => attempts.SubmitAsync(User.AccountId(), id, task, difficulty, request.Answer, cancellationToken);
        [HttpGet("{id:long}/tasks/{task:long}/image/{difficulty}")]
        public async Task<IActionResult> Image(long id, long task, DifficultyLevel difficulty, CancellationToken cancellationToken) => PhysicalFile(await attempts.TaskImageAsync(User.AccountId(), id, task, difficulty, cancellationToken), "image/png");
        [HttpPost("{id:long}/finish")]
        public Task<AttemptDto> Finish(long id, CancellationToken cancellationToken) => attempts.FinishAsync(User.AccountId(), id, cancellationToken);
        [HttpPost("{id:long}/visibility")]
        public Task<AttemptDto> VisibilityLost(long id, FocusLossRequest input, CancellationToken cancellationToken) => attempts.RecordFocusLossAsync(User.AccountId(), id, input, cancellationToken);
        [HttpGet("{id:long}/result")]
        public Task<ResultDto> Result(long id, CancellationToken cancellationToken) => attempts.ResultAsync(User.AccountId(), id, false, cancellationToken);
    }
}
