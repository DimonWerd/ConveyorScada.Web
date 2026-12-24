namespace ConveyorAutomation.Devices;

/// <summary>Сигналізація перевантаження приводу (маяк).</summary>
public class OverloadBeacon : IActuator
{
    public bool IsOn { get; private set; }

    public void TurnOn() => IsOn = true;

    public void TurnOff() => IsOn = false;
}
