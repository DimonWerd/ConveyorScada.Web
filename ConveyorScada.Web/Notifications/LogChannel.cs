namespace ConveyorScada.Web.Notifications;

public class LogChannel : INotificationChannel
{
    private readonly ILogger<LogChannel> _logger;

    public LogChannel(ILogger<LogChannel> logger)
    {
        _logger = logger;
    }

    public string Name => "Журнал";
    public bool IsConfigured => true;

    public Task<bool> SendAsync(string message)
    {
        _logger.LogWarning("СПОВІЩЕННЯ: {Message}", message);
        return Task.FromResult(true);
    }
}