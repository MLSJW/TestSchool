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
    public sealed class BankController(QuestionBank bank) : ControllerBase
    {
        [HttpGet("topics")]
        public Task<TopicDto[]> Topics(CancellationToken cancellationToken) => bank.TopicsAsync(User.AccountId(), cancellationToken);
        [HttpPost("topics")]
        public Task<TopicDto> AddTopic(TopicRequest input, CancellationToken cancellationToken) => bank.SaveTopicAsync(User.AccountId(), null, input, cancellationToken);
        [HttpPut("topics/{id:long}")]
        public Task<TopicDto> UpdateTopic(long id, TopicRequest input, CancellationToken cancellationToken) => bank.SaveTopicAsync(User.AccountId(), id, input, cancellationToken);
        [HttpDelete("topics/{id:long}")]
        public async Task<IActionResult> DeleteTopic(long id, CancellationToken cancellationToken)
        {
            await bank.DeleteTopicAsync(User.AccountId(), id, cancellationToken);
            return NoContent();
        }

        [HttpGet("bank")]
        public Task<BankItemDto[]> Items([FromQuery] long? topic, CancellationToken cancellationToken) => bank.ItemsAsync(User.AccountId(), topic, cancellationToken);
        [HttpPost("bank")]
        public Task<BankItemDto> AddItem(BankItemRequest input, CancellationToken cancellationToken) => bank.AddItemAsync(User.AccountId(), input, null, cancellationToken);
        [HttpPost("bank/with-image"), RequestSizeLimit(PuzzleImages.MaxUploadBytes + 65536)]
        public Task<BankItemDto> AddItemWithImage([FromForm] BankItemRequest input, IFormFile image, CancellationToken cancellationToken) => bank.AddItemAsync(User.AccountId(), input, image, cancellationToken);
        [HttpPost("bank/import"), RequestSizeLimit(QuestionBank.MaxCsvBytes + 65536)]
        public async Task<IActionResult> Import([FromForm] long topicId, IFormFile file, CancellationToken cancellationToken) => Ok(new { count = await bank.ImportAsync(User.AccountId(), topicId, file, cancellationToken) });
        [HttpDelete("bank/{id:long}")]
        public async Task<IActionResult> DeleteItem(long id, CancellationToken cancellationToken)
        {
            await bank.DeleteItemAsync(User.AccountId(), id, cancellationToken);
            return NoContent();
        }

        [HttpDelete("bank")]
        public async Task<IActionResult> Clear([FromQuery] long? topic, CancellationToken cancellationToken) => Ok(new { count = await bank.ArchiveAsync(User.AccountId(), null, topic, cancellationToken) });
        [HttpGet("bank/{id:long}/image"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Image(long id, CancellationToken cancellationToken) => PhysicalFile(await bank.ImageAsync(User.AccountId(), id, cancellationToken), "image/png");
    }
}
