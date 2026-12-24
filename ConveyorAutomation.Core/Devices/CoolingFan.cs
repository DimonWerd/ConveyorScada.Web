namespace ConveyorAutomation.Devices;

/// <summary>Вентилятор охолодження приводу.</summary>
public class CoolingFan : IActuator
{
    public bool IsOn { get; private set; }

    public void TurnOn() => IsOn = true;

    public void TurnOff() => IsOn = false;
}
