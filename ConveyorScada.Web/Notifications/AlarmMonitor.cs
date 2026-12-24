using ConveyorScada.Web.Data;
using ConveyorScada.Web.Services;
using Models.Entities;

namespace ConveyorScada.Web.Notifications;

public class AlarmMonitor
{
    private static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(1);

    private readonly AlarmSettingsService _alarms;
    private readonly NotificationService _notifications;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly Dictionary<string, AlarmState> _states = new();
    private readonly object _lock = new();

    public AlarmMonitor(
        AlarmSettingsService alarms,
        NotificationService notifications,
        IServiceScopeFactory scopeFactory)
    {
        _alarms = alarms;
        _notifications = notifications;
        _scopeFactory = scopeFactory;
    }

    public async Task CheckAsync(SensorReading reading)
    {
        AlarmSetting? sensor = FindSensor(reading.Topic);
        if (sensor == null)
            return;

        string? message = null;
        string? category = null;

        lock (_lock)
        {
            AlarmState state = GetState(reading.Topic);
            bool exceeded = reading.Value > sensor.Max;
            string time = DateTime.Now.ToString("HH:mm:ss");

            if (exceeded)
            {
                state.Active = true;
                DateTime now = DateTime.UtcNow;

                if (!state.AlarmSent && now - state.LastAlarmSentUtc >= Cooldown)
                {
                    state.AlarmSent = true;
                    state.LastAlarmSentUtc = now;
                    category = "Аварія";
                    message = "АВАРІЯ " + time + "\n"
                        + sensor.Name + ": " + reading.Value.ToString("F1")
                        + " " + reading.Unit + " (поріг " + sensor.Max + ")";
                }
            }
            else if (state.Active)
            {
                state.Active = false;

                if (state.AlarmSent)
                {
                    state.AlarmSent = false;
                    category = "Норма";
                    message = "НОРМА " + time + "\n"
                        + sensor.Name + ": " + reading.Value.ToString("F1")
                        + " " + reading.Unit + " (поріг " + sensor.Max + ")";
                }
            }
        }

        if (message != null && category != null)
        {
            await _notifications.SendAsync(message);

            try
            {
                using IServiceScope scope = _scopeFactory.CreateScope();
                ApplicationDbContext db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                db.AuditEvents.Add(new AuditEvent
                {
                    TimeUtc = DateTimeOffset.UtcNow,
                    Category = category,
                    Source = "AlarmMonitor",
                    Message = message.Replace('\n', ' ')
                });
                await db.SaveChangesAsync();
            }
            catch
            {
                // Помилка запису в журнал БД не має зупиняти прийом телеметрії
            }
        }
    }

    private AlarmSetting? FindSensor(string topic)
    {
        foreach (AlarmSetting sensor in _alarms.GetSensors())
        {
            if (sensor.Topic == topic)
                return sensor;
        }
        return null;
    }

    private AlarmState GetState(string topic)
    {
        if (!_states.TryGetValue(topic, out AlarmState? state))
        {
            state = new AlarmState();
            _states[topic] = state;
        }
        return state;
    }

    private class AlarmState
    {
        public bool Active { get; set; }
        public bool AlarmSent { get; set; }
        public DateTime LastAlarmSentUtc { get; set; } = DateTime.MinValue;
    }
}