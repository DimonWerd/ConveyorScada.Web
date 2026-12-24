using System.Globalization;
using ConveyorAutomation.Devices;
using ConveyorAutomation.Sensors;

namespace ConveyorAutomation.Systems;

/// <summary>
/// Правило керування механізмом за показами датчика з гістерезисом:
/// механізм вмикається на одному рівні, а вимикається на іншому, тому на межі не "дребезжить".
/// </summary>
public class ActuatorRule
{
    public string Name { get; }
    public IActuator Actuator { get; }
    public Sensor ControlSensor { get; }

    /// <summary>Рівень, при якому механізм вмикається.</summary>
    public double OnLevel { get; }

    /// <summary>Рівень, при якому механізм вимикається.</summary>
    public double OffLevel { get; }

    /// <summary>true: вмикати, коли значення НЕ НИЖЧЕ за OnLevel; false: коли НЕ ВИЩЕ.</summary>
    public bool OnWhenAbove { get; }

    public ActuatorRule(string name, IActuator actuator, Sensor controlSensor,
        double onLevel, double offLevel, bool onWhenAbove)
    {
        Name = name;
        Actuator = actuator;
        ControlSensor = controlSensor;
        OnLevel = onLevel;
        OffLevel = offLevel;
        OnWhenAbove = onWhenAbove;
    }

    /// <summary>Повертає причину, якщо стан механізму змінився, інакше null.</summary>
    public string? Evaluate()
    {
        double value = ControlSensor.LastValue;

        if (!Actuator.IsOn && ShouldTurnOn(value))
        {
            Actuator.TurnOn();
            return $"{ControlSensor.Name} = {Format(value)}, {(OnWhenAbove ? "вище" : "нижче")} {Format(OnLevel)}";
        }

        if (Actuator.IsOn && ShouldTurnOff(value))
        {
            Actuator.TurnOff();
            return $"{ControlSensor.Name} = {Format(value)}, повернулось в норму ({Format(OffLevel)})";
        }

        return null;
    }

    private bool ShouldTurnOn(double value) => OnWhenAbove ? value >= OnLevel : value <= OnLevel;

    private bool ShouldTurnOff(double value) => OnWhenAbove ? value <= OffLevel : value >= OffLevel;

    private static string Format(double v) => Math.Round(v, 1).ToString(CultureInfo.InvariantCulture);
}
