namespace Models.Entities
{
    /// <summary>Останній стан виконавчого механізму, отриманий з MQTT.</summary>
    public class ActuatorState
    {
        public string Topic { get; set; } = "";
        public bool IsOn { get; set; }
        public string Reason { get; set; } = "";
        public DateTimeOffset ChangedAtUtc { get; set; }
    }
}
