using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TestSchool.Application.DTO;
using TestSchool.Application.Services;
using TestSchool.Extensions;
using TestSchool.Infrastructure.Persistence.Seed;

namespace TestSchool.Controllers.Student
{
    [ApiController, Authorize(Roles = AppRoles.Student), Route("api/student/assignments/{id:long}/puzzle")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public sealed class PuzzleController(PuzzleGame game) : ControllerBase
    {
        [HttpGet]
        public Task<PuzzleState> Get(long id, CancellationToken cancellationToken) => game.GetAsync(User.AccountId(), id, cancellationToken);
        [HttpGet("pieces/{piece:long}/image")]
        public async Task<IActionResult> Image(long id, long piece, CancellationToken cancellationToken) => PhysicalFile(await game.ImageAsync(User.AccountId(), id, piece, cancellationToken), "image/png");
        [HttpPut("pieces/{piece:long}")]
        public Task<PuzzleState> Place(long id, long piece, PlacePieceRequest input, CancellationToken cancellationToken) => game.PlaceAsync(User.AccountId(), id, piece, input, cancellationToken);
    }
}
