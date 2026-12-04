namespace NckhManagement.Api.Services.Completion;

/// <summary>Idempotent polling; separate scope per topic so a failed transaction never contaminates another topic.</summary>
public sealed class CompletionWorker(IServiceScopeFactory scopes, ILogger<CompletionWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        do
        {
            try
            {
                int[] ids;
                using (var scope = scopes.CreateScope()) ids = await scope.ServiceProvider.GetRequiredService<CompletionService>().Candidates(stoppingToken);
                foreach (var id in ids)
                {
                    if (stoppingToken.IsCancellationRequested) return;
                    try { using var scope = scopes.CreateScope(); await scope.ServiceProvider.GetRequiredService<CompletionService>().Tick(id, stoppingToken); }
                    catch (Exception ex) when (!stoppingToken.IsCancellationRequested) { logger.LogWarning(ex, "Completion workflow failed for topic {TopicId}", id); }
                }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested) { logger.LogWarning(ex, "Completion workflow sweep failed"); }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
