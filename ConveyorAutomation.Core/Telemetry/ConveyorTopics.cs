namespace ConveyorAutomation.Telemetry;

/// <summary>
/// MQTT-теми конвеєра. Єдине місце, де вони описані: ними користуються
/// і симулятор, і SCADA-вебзастосунок.
/// </summary>
public static class ConveyorTopics
{
    public const string Base = "conveyor/1";

    public const string InputCargo = Base + "/sensors/input/cargo";
    public const string BeltSpeed = Base + "/sensors/belt/speed";
    public const string MotorTemperature = Base + "/sensors/motor/temperature";
    public const string MotorCurrent = Base + "/sensors/motor/current";

    public const string State = Base + "/state";

    // стани виконавчих механізмів (публікуються з прапорцем retain)
    public const string CoolingFanState = Base + "/actuators/cooling-fan/state";
    public const string OverloadBeaconState = Base + "/actuators/overload-beacon/state";

    // команди керування з вебінтерфейсу в симулятор
    public const string CommandMode = Base + "/commands/mode";
    public const string CommandMotor = Base + "/commands/motor";
    public const string CommandFan = Base + "/commands/cooling-fan";
    public const string CommandBeacon = Base + "/commands/overload-beacon";
    public const string CommandSetpoints = Base + "/commands/setpoints";
    public const string CommandsFilter = Base + "/commands/#";

    /// <summary>Фільтр для підписки на всі теми конвеєра.</summary>
    public const string Filter = Base + "/#";
}