using ConveyorAutomation.Systems;

namespace ConveyorScada.Simulator.Mqtt;

/// <summary>Правило керування механізмом + MQTT-тема його стану.</summary>
public class ActuatorMqttConfig
{
    public string Name { get; }
    public ActuatorRule Rule { get; }
    public string Topic { get; }

    /// <summary>Останній стан, який було опубліковано в MQTT (null - ще нічого не публікували).</summary>
    public bool? PublishedState { get; set; }

    public ActuatorMqttConfig(string name, ActuatorRule rule, string topic)
    {
        Name = name;
        Rule = rule;
        Topic = topic;
    }
}
