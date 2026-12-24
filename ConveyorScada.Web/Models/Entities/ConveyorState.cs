namespace Models.Entities
{
    /// <summary>Стан конвеєра (тема conveyor/1/state).</summary>
    public class ConveyorState
    {
        public string State { get; set; } = "";
        public bool MotorRunning { get; set; }
        public bool Emergency { get; set; }
        public int TotalCargo { get; set; }
        public bool AutoMode { get; set; } = true;
        public double NominalSpeed { get; set; } = 1.0;
        public double FanOnLevel { get; set; } = 35;
        public double FanOffLevel { get; set; } = 30;
        public double BeaconOnLevel { get; set; } = 6.1;
        public double BeaconOffLevel { get; set; } = 5.0;
        public DateTimeOffset MeasuredAtUtc { get; set; }
    }
}