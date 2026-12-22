namespace ConveyorAutomation.Telemetry;

/// <summary>Пороги аварійного підсвічування індикаторів на мнемосхемі.</summary>
public static class AlarmLimits
{
    public const double BeltSpeed        = 1.2;    // м/с   (номінальна 1,0; аварійна зупинка від 1,5)
    public const double MotorTemperature = 35.0;   // C     (під навантаженням прямує до ~37,5)
    public const double MotorCurrent     = 6.1;    // A     (на номінальній швидкості ~6,0 із шумом)
}
