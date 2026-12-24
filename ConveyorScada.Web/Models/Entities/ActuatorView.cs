namespace Models.Entities
{
    /// <summary>Як механізм малюється на мнемосхемі: назва, тема, вигляд (fan або beacon) і координати.</summary>
    public class ActuatorView
    {
        public string Name { get; set; } = "";
        public string Topic { get; set; } = "";
        public string Kind { get; set; } = "";
        public int X { get; set; }
        public int Y { get; set; }
    }
}
