using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TestSchool.Application.DTO;
using TestSchool.Application.Services;
using TestSchool.Extensions;
using TestSchool.Infrastructure.FileStorage;
using TestSchool.Infrastructure.Persistence.Seed;

namespace TestSchool.Controllers.Teacher
{
    [ApiController, Authorize(Roles = AppRoles.Teacher), Route("api/teacher")]
    public sealed class TestsController(TeacherTests tests, PuzzleGame game) : ControllerBase
    {
        [HttpGet("images")]
        public Task<PuzzleImageDto[]> Images(CancellationToken cancellationToken) => tests.ImagesAsync(User.AccountId(), cancellationToken);
        [HttpPost("images"), RequestSizeLimit(PuzzleImages.MaxUploadBytes + 65536)]
        public Task<PuzzleImageDto> Upload([FromForm] string name, IFormFile file, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(name) || name.Length > 150)
            {
                throw SchoolException.Invalid("Введите название изображения до 150 символов.");
            }

            return tests.UploadAsync(User.AccountId(), name, file, cancellationToken);
        }

        [HttpGet("tests")]
        public Task<TestSummary[]> List(CancellationToken cancellationToken) => tests.ListAsync(User.AccountId(), cancellationToken);
        [HttpPost("tests")]
        public Task<TestSummary> Create(TestRequest input, CancellationToken cancellationToken) => tests.CreateAsync(User.AccountId(), input, cancellationToken);
        [HttpDelete("tests/{id:long}")]
        public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
        {
            await tests.DeleteAsync(User.AccountId(), id, cancellationToken);
            return NoContent();
        }

        [HttpPost("tests/{id:long}/publish")]
        public async Task<IActionResult> Publish(long id, PublishRequest input, CancellationToken cancellationToken)
        {
            await tests.PublishAsync(User.AccountId(), id, input, cancellationToken);
            return NoContent();
        }

        [HttpGet("tests/{id:long}/results")]
        public Task<TeacherAssignmentDto[]> Results(long id, CancellationToken cancellationToken) => tests.ResultsAsync(User.AccountId(), id, cancellationToken);
        [HttpGet("tests/{id:long}/puzzle"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public Task<TeacherPuzzleDto> Puzzle(long id, CancellationToken cancellationToken) => game.TeacherBoardAsync(User.AccountId(), id, cancellationToken);
        [HttpGet("tests/{id:long}/puzzle/pieces/{piece:long}/image"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> PuzzleImage(long id, long piece, CancellationToken cancellationToken) => PhysicalFile(await game.TeacherImageAsync(User.AccountId(), id, piece, cancellationToken), "image/png");
        [HttpGet("students/{id:long}/results")]
        public Task<TeacherAssignmentDto[]> StudentResults(long id, CancellationToken cancellationToken) => tests.StudentResultsAsync(User.AccountId(), id, cancellationToken);
    }
}
