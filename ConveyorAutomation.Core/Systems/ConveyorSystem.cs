using ConveyorAutomation.Devices;
using ConveyorAutomation.Sensors;

namespace ConveyorAutomation.Systems;

/// <summary>Система керування конвеєром: об'єднує сенсори та привід і реалізує логіку керування.</summary>
public class ConveyorSystem
{
    private const int IdleTicksToStop = 3;

    private int _idleTicks;

    public ConveyorMotor Motor { get; }
    public CargoSensor CargoSensor { get; }
    public SpeedSensor SpeedSensor { get; }
    public MotorTemperatureSensor TemperatureSensor { get; }
    public MotorCurrentSensor CurrentSensor { get; }

    public bool AutoMode { get; set; } = true;
    public double NominalSpeed { get; set; } = 1.0;       // м/с
    public double OverspeedLimit { get; set; } = 1.5;     // м/с
    public string State { get; private set; } = "Зупинено";

    public ConveyorSystem(
        ConveyorMotor motor,
        CargoSensor cargoSensor,
        SpeedSensor speedSensor,
        MotorTemperatureSensor temperatureSensor,
        MotorCurrentSensor currentSensor)
    {
        Motor = motor;
        CargoSensor = cargoSensor;
        SpeedSensor = speedSensor;
        TemperatureSensor = temperatureSensor;
        CurrentSensor = currentSensor;
    }

    /// <summary>Один цикл керування: опитування сенсорів і прийняття рішення.</summary>
    public void Update()
    {
        Motor.Update();

        double cargo = CargoSensor.Read();
        double speed = SpeedSensor.Read();
        TemperatureSensor.Read();
        CurrentSensor.Read();

        if (Motor.IsEmergencyStopped)
        {
            State = "АВАРІЯ";
            return;
        }

        // Захист: перевищення допустимої швидкості діє в будь-якому режимі
        if (speed > OverspeedLimit)
        {
            Motor.EmergencyStop();
            State = "АВАРІЯ: перевищення швидкості";
            return;
        }

        if (AutoMode)
        {
            if (cargo > 0)
            {
                _idleTicks = 0;
                if (!Motor.IsRunning)
                    Motor.Start(NominalSpeed);
            }
            else
            {
                _idleTicks++;
                if (_idleTicks >= IdleTicksToStop && Motor.IsRunning)
                    Motor.Stop();
            }
        }
        else if (Motor.IsRunning && Math.Abs(Motor.TargetSpeed - NominalSpeed) > 0.001)
        {
            Motor.Start(NominalSpeed);
        }

        State = Motor.IsRunning
            ? (AutoMode ? "Працює (Авто)" : "Працює (Ручний)")
            : (AutoMode ? "Зупинено (Авто)" : "Зупинено (Ручний)");
    }

    public void ManualStart()
    {
        if (Motor.IsEmergencyStopped) return;
        Motor.Start(NominalSpeed);
        State = "Працює (Ручний)";
    }

    public void ManualStop()
    {
        Motor.Stop();
        if (!Motor.IsEmergencyStopped)
            State = "Зупинено (Ручний)";
    }

    public void EmergencyStop()
    {
        Motor.EmergencyStop();
        State = "АВАРІЯ: зупинка оператором";
    }

    public void ResetEmergency()
    {
        Motor.ResetEmergency();
        _idleTicks = 0;
        State = AutoMode ? "Зупинено (Авто)" : "Зупинено (Ручний)";
    }
}