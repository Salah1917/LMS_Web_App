using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Lms.Modules.Progress.Services;

/// <summary>
/// Periodically flushes buffered position updates.
/// </summary>
public sealed class ProgressFlushService(
    IProgressBuffer buffer,
    IOptions<ProgressOptions> options,
    ILogger<ProgressFlushService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(options.Value.FlushInterval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await buffer.FlushAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Progress flush failed.");
            }
        }
    }
}