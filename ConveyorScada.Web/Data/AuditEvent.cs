namespace ConveyorScada.Web.Data;

/// <summary>Запис журналу аварій, змін уставок та команд керування.</summary>
public class AuditEvent
{
    public int Id { get; set; }
    public DateTimeOffset TimeUtc { get; set; }
    public string Category { get; set; } = "";   // Аварія, Норма, Команда, Уставка
    public string Source { get; set; } = "";     // Користувач або AlarmMonitor
    public string Message { get; set; } = "";
}