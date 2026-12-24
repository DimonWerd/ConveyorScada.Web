namespace ConveyorScada.Web.Notifications;

public class NotificationService
{
    private readonly List<INotificationChannel> _channels;

    public NotificationService(IEnumerable<INotificationChannel> channels)
    {
        _channels = new List<INotificationChannel>(channels);
    }

    public IReadOnlyList<INotificationChannel> Channels => _channels;

    public async Task<int> SendAsync(string message)
    {
        int delivered = 0;
        foreach (INotificationChannel channel in _channels)
        {
            if (!channel.IsConfigured)
                continue;

            if (await channel.SendAsync(message))
                delivered++;
        }
        return delivered;
    }
}