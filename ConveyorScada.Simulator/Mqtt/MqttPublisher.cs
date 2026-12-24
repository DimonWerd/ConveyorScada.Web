using System.Text;
using System.Text.Json;
using MQTTnet;
using MQTTnet.Protocol;

namespace ConveyorScada.Simulator.Mqtt;

/// <summary>Обгортка над MQTTnet 5: підключення, публікація JSON і прийом команд.</summary>
public class MqttPublisher : IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly IMqttClient _client;
    private readonly MqttClientOptions _options;

    public event Action<string, string>? CommandReceived;

    public MqttPublisher(string host = "127.0.0.1", int port = 1883, string clientId = "conveyor-simulator")
    {
        _client = new MqttClientFactory().CreateMqttClient();
        _client.ApplicationMessageReceivedAsync += e =>
        {
            string topic = e.ApplicationMessage.Topic;
            string payload = e.ApplicationMessage.ConvertPayloadToString();
            CommandReceived?.Invoke(topic, payload);
            return Task.CompletedTask;
        };

        _options = new MqttClientOptionsBuilder()
            .WithTcpServer(host, port)
            .WithClientId(clientId)
            .WithCleanSession()
            .Build();
    }

    public bool IsConnected => _client.IsConnected;

    public async Task ConnectAndSubscribeAsync(string commandFilter, CancellationToken ct = default)
    {
        await _client.ConnectAsync(_options, ct);
        var sub = new MqttClientFactory().CreateSubscribeOptionsBuilder()
            .WithTopicFilter(commandFilter)
            .Build();
        await _client.SubscribeAsync(sub, ct);
    }

    public Task<string> PublishReadingAsync(SensorMqttConfig config, CancellationToken ct = default)
    {
        var message = new SensorReadingMessage(
            config.SensorId,
            Math.Round(config.Sensor.LastValue, 2),
            config.Unit,
            DateTime.UtcNow);

        return PublishJsonAsync(config.Topic, message, retain: false, ct);
    }

    public async Task<string> PublishJsonAsync<T>(string topic, T payload, bool retain, CancellationToken ct = default)
    {
        string json = JsonSerializer.Serialize(payload, JsonOptions);

        var message = new MqttApplicationMessageBuilder()
            .WithTopic(topic)
            .WithPayload(Encoding.UTF8.GetBytes(json))
            .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
            .WithRetainFlag(retain)
            .Build();

        await _client.PublishAsync(message, ct);
        return json;
    }

    public async ValueTask DisposeAsync()
    {
        if (_client.IsConnected)
        {
            await _client.DisconnectAsync(new MqttClientDisconnectOptions
            {
                Reason = MqttClientDisconnectOptionsReason.NormalDisconnection
            });
        }

        _client.Dispose();
    }
}