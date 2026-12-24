using ConveyorScada.Web.Notifications;
using Models.Entities;
using System.Text.Json;
using MQTTnet;

namespace ConveyorScada.Web.Services
{
    public class MqttListener : BackgroundService
    {
        private static readonly JsonSerializerOptions JsonOptions =
        new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        private readonly LiveValuesCache _cache;
        private readonly ActuatorStateCache _actuatorCache;
        private readonly AlarmMonitor _alarms;
        private readonly IConfiguration _config;
        private readonly ILogger<MqttListener> _logger;

        public MqttListener(
            LiveValuesCache cache,
            ActuatorStateCache actuatorCache,
            AlarmMonitor alarms,
            IConfiguration config,
            ILogger<MqttListener> logger)
        {
            _cache = cache;
            _actuatorCache = actuatorCache;
            _alarms = alarms;
            _config = config;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken
        stoppingToken)
        {
            MqttClientFactory factory = new MqttClientFactory();
            using IMqttClient client = factory.CreateMqttClient();
            client.ApplicationMessageReceivedAsync += OnMessageReceivedAsync;
            MqttClientOptions options = new MqttClientOptionsBuilder()
            .WithTcpServer(_config["Mqtt:Host"],
            int.Parse(_config["Mqtt:Port"]!))
            .Build();
            // якщо брокер ще не запущений, пробуємо знову кожні 5 секунд
            while (!client.IsConnected && !stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await client.ConnectAsync(options, stoppingToken);
                    _logger.LogInformation("Підключено до MQTT-брокера");
                }
                catch (Exception ex)
                {
                    _logger.LogWarning("Брокер недоступний ({Message}), повтор через 5 с", ex.Message);

                    await Task.Delay(5000, stoppingToken);
                }
            }
            MqttClientSubscribeOptions subscribeOptions =
            factory.CreateSubscribeOptionsBuilder()
            .WithTopicFilter(_config["Mqtt:TopicFilter"]!)
            .Build();
            await client.SubscribeAsync(subscribeOptions, stoppingToken);
            _logger.LogInformation("Підписано на {Filter}",
            _config["Mqtt:TopicFilter"]);
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        private async Task OnMessageReceivedAsync(MqttApplicationMessageReceivedEventArgs e)
        {
            try
            {
                string topic = e.ApplicationMessage.Topic;
                string json = e.ApplicationMessage.ConvertPayloadToString();

                if (topic.Contains("/commands/"))
                {
                    return;
                }

                // Стан виконавчих механізмів приходить в окремих темах (фільтр conveyor/1/# їх уже охоплює)
                if (topic.Contains("/actuators/"))
                {
                    ActuatorPayload? actuatorPayload =
                        JsonSerializer.Deserialize<ActuatorPayload>(json, JsonOptions);
                    if (actuatorPayload is not null)
                    {
                        _actuatorCache.Update(new ActuatorState
                        {
                            Topic = topic,
                            IsOn = actuatorPayload.IsOn,
                            Reason = actuatorPayload.Reason,
                            ChangedAtUtc = actuatorPayload.ChangedAtUtc
                        });
                    }
                    return;
                }

                // тема стану конвеєра має інший формат JSON, ніж показання сенсорів
                if (topic == _config["Mqtt:StateTopic"])
                {
                    ConveyorState? state = JsonSerializer.Deserialize<ConveyorState>(json, JsonOptions);
                    if (state is not null)
                    {
                        _cache.UpdateState(state);
                    }
                    return;
                }

                MqttPayload? payload = JsonSerializer.Deserialize<MqttPayload>
                (json, JsonOptions);
                if (payload is not null)
                {
                    SensorReading reading = new SensorReading
                    {
                        Topic = topic,
                        Value = payload.Value,
                        Unit = payload.Unit,
                        MeasuredAtUtc = payload.MeasuredAtUtc
                    };
                    _cache.Update(reading);
                    await _alarms.CheckAsync(reading);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Не вдалося обробити повідомлення");
            }
        }

        private class ActuatorPayload
        {
            public bool IsOn { get; set; }
            public string Reason { get; set; } = "";
            public DateTimeOffset ChangedAtUtc { get; set; }
        }

        private class MqttPayload
        {
            public double Value { get; set; }
            public string Unit { get; set; } = "";
            public DateTimeOffset MeasuredAtUtc { get; set; }
        }
    }
}
