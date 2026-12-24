using System.Globalization;
using ConveyorAutomation.Devices;
using ConveyorAutomation.Sensors;

namespace ConveyorAutomation.Systems;

/// <summary>
/// Правило керування механізмом за показами датчика з гістерезисом.
/// </summary>
public class ActuatorRule
{
    public string Name { get; }
    public IActuator Actuator { get; }
    public Sensor ControlSensor { get; }

    public double OnLevel { get; private set; }
    public double OffLevel { get; private set; }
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

    public bool UpdateLevels(double onLevel, double offLevel)
    {
        if (OnWhenAbove && onLevel <= offLevel) return false;
        if (!OnWhenAbove && onLevel >= offLevel) return false;

        OnLevel = onLevel;
        OffLevel = offLevel;
        return true;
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