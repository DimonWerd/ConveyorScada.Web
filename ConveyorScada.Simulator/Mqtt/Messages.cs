namespace ConveyorScada.Simulator.Mqtt;

public record SensorReadingMessage(string Sensor, double Value, string Unit, DateTime MeasuredAtUtc);

public record ConveyorStateMessage(
    string State,
    bool MotorRunning,
    bool Emergency,
    int TotalCargo,
    bool AutoMode,
    double NominalSpeed,
    double FanOnLevel,
    double FanOffLevel,
    double BeaconOnLevel,
    double BeaconOffLevel,
    DateTime MeasuredAtUtc);

public record ActuatorStateMessage(bool IsOn, string Reason, DateTime ChangedAtUtc);

public record ModeCommandMessage(bool AutoMode);
public record MotorCommandMessage(string Action);
public record ActuatorCommandMessage(bool IsOn);
public record SetpointsCommandMessage(
    double NominalSpeed,
    double FanOnLevel,
    double FanOffLevel,
    double BeaconOnLevel,
    double BeaconOffLevel);