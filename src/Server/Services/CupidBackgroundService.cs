using Shared.Contracts;

namespace Server.Services;

/// <summary>
/// Hosted background timer that fires the cupid once per interval (req. 2: "svakih minut").
/// Interval is configurable via <c>Cupid:IntervalSeconds</c> (default 60) so it can be lowered
/// for demos/testing.
/// </summary>
public sealed class CupidBackgroundService : BackgroundService
{
    private readonly ICupidService _cupid;
    private readonly ILogger<CupidBackgroundService> _logger;
    private readonly TimeSpan _interval;

    public CupidBackgroundService(ICupidService cupid, IConfiguration config, ILogger<CupidBackgroundService> logger)
    {
        _cupid = cupid;
        _logger = logger;
        var seconds = config.GetValue<int?>("Cupid:IntervalSeconds") ?? 60;
        _interval = TimeSpan.FromSeconds(Math.Max(1, seconds));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Kupidon je budan. Interval slanja: {Interval}.", _interval);
        using var timer = new PeriodicTimer(_interval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await _cupid.SendLettersTickAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Greška tokom slanja pisama.");
            }
        }
    }
}
