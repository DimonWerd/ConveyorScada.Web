using System.Text;
using System.Text.Json;
using MQTTnet;
using MQTTnet.Protocol;

namespace ConveyorScada.Web.Services;

/// <summary>Сервіс публікації команд керування та уставок із вебінтерфейсу в MQTT-брокер.</summary>
public class MqttCommandPublisher : IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly IMqttClient _client;
    private readonly MqttClientOptions _options;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public MqttCommandPublisher(IConfiguration config)
    {
        string host = config["Mqtt:Host"] ?? "127.0.0.1";
        int port = int.TryParse(config["Mqtt:Port"], out int p) ? p : 1883;

        _client = new MqttClientFactory().CreateMqttClient();
        _options = new MqttClientOptionsBuilder()
            .WithTcpServer(host, port)
            .WithClientId("conveyor-web-commands")
            .WithCleanSession()
            .Build();
    }

    public async Task<bool> PublishAsync<T>(string topic, T payload)
    {
        await _lock.WaitAsync();
        try
        {
            if (!_client.IsConnected)
            {
                await _client.ConnectAsync(_options);
            }

            string json = JsonSerializer.Serialize(payload, JsonOptions);
            var msg = new MqttApplicationMessageBuilder()
                .WithTopic(topic)
                .WithPayload(Encoding.UTF8.GetBytes(json))
                .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
                .Build();

            await _client.PublishAsync(msg);
            return true;
        }
        catch
        {
            return false;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_client.IsConnected)
        {
            await _client.DisconnectAsync();
        }
        _client.Dispose();
        _lock.Dispose();
    }
}