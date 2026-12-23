using ConveyorAutomation.Telemetry;

namespace ConveyorScada.Web.Services
{
    /// <summary>Один сенсор з порогом тривоги.</summary>
    public class AlarmSetting
    {
        public string Topic { get; set; } = "";
        public string Name { get; set; } = "";
        public string Unit { get; set; } = "";
        public double Max { get; set; }
    }

    /// <summary>
    /// Пороги тривоги в пам'яті застосунку (Singleton). Початкові значення беруться з AlarmLimits,
    /// налагоджувач змінює їх на сторінці Settings. Після перезапуску пороги повертаються до початкових.
    /// </summary>
    public class AlarmSettingsService
    {
        private readonly object _lock = new();
        private readonly List<AlarmSetting> _sensors = new()
        {
            new AlarmSetting { Topic = ConveyorTopics.BeltSpeed,        Name = "Швидкість стрічки",   Unit = "m/s", Max = AlarmLimits.BeltSpeed },
            new AlarmSetting { Topic = ConveyorTopics.MotorTemperature, Name = "Температура приводу", Unit = "C",   Max = AlarmLimits.MotorTemperature },
            new AlarmSetting { Topic = ConveyorTopics.MotorCurrent,     Name = "Струм приводу",       Unit = "A",   Max = AlarmLimits.MotorCurrent },
        };

        public IReadOnlyList<AlarmSetting> GetSensors()
        {
            lock (_lock)
            {
                return _sensors
                    .Select(s => new AlarmSetting { Topic = s.Topic, Name = s.Name, Unit = s.Unit, Max = s.Max })
                    .ToList();
            }
        }

        public double GetMax(string topic)
        {
            lock (_lock)
            {
                return _sensors.FirstOrDefault(s => s.Topic == topic)?.Max ?? 0;
            }
        }

        /// <summary>Пороги за темою (віддаються на сторінку разом із показаннями).</summary>
        public Dictionary<string, double> GetLimits()
        {
            lock (_lock)
            {
                return _sensors.ToDictionary(s => s.Topic, s => s.Max);
            }
        }

        public bool UpdateMax(string topic, double max)
        {
            lock (_lock)
            {
                foreach (AlarmSetting sensor in _sensors)
                {
                    if (sensor.Topic == topic)
                    {
                        sensor.Max = max;
                        return true;
                    }
                }
                return false;
            }
        }
    }
}
