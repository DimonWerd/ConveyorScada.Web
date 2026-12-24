namespace ConveyorAutomation.Devices;

/// <summary>Виконавчий механізм, який можна ввімкнути й вимкнути.</summary>
public interface IActuator
{
    bool IsOn { get; }
    void TurnOn();
    void TurnOff();
}
