using TestSchool.Application.Services;

namespace TestSchool.BackgroundServices
{
    public sealed class AttemptDeadlineWorker(IServiceScopeFactory scopes, ILogger<AttemptDeadlineWorker> logger) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    await using var scope = scopes.CreateAsyncScope();
                    await scope.ServiceProvider
                        .GetRequiredService<Attempts>()
                        .UpdateExpiredAsync(stoppingToken);
                }
                catch (Exception exception)when (!stoppingToken.IsCancellationRequested)
                {
                    logger.LogError(exception, "Не удалось обновить истёкшие попытки.");
                }
            }
        }
    }
}
