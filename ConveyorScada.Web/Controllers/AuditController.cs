using System.Globalization;
using System.Text;
using ConveyorScada.Web.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConveyorScada.Web.Controllers;

[Authorize]
public class AuditController : Controller
{
    private readonly ApplicationDbContext _db;

    public AuditController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? category, DateTime? from, DateTime? to)
    {
        var query = BuildQuery(category, from, to);
        var events = await query
            .OrderByDescending(e => e.Id)
            .Take(200)
            .ToListAsync();

        ViewBag.SelectedCategory = category ?? "";
        ViewBag.From = from?.ToString("yyyy-MM-dd") ?? "";
        ViewBag.To = to?.ToString("yyyy-MM-dd") ?? "";
        return View(events);
    }

    [HttpGet]
    public async Task<IActionResult> ExportCsv(string? category, DateTime? from, DateTime? to)
    {
        var events = await BuildQuery(category, from, to)
            .OrderByDescending(e => e.Id)
            .Take(1000)
            .ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("Час;Категорія;Джерело;Повідомлення");
        foreach (var e in events)
        {
            string time = e.TimeUtc.ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss", CultureInfo.InvariantCulture);
            string msg = e.Message.Replace(";", ",").Replace("\r", " ").Replace("\n", " ");
            sb.AppendLine($"{time};{e.Category};{e.Source};{msg}");
        }

        byte[] preamble = Encoding.UTF8.GetPreamble();
        byte[] body = Encoding.UTF8.GetBytes(sb.ToString());
        byte[] result = preamble.Concat(body).ToArray();
        return File(result, "text/csv; charset=utf-8", "audit-journal.csv");
    }

    private IQueryable<AuditEvent> BuildQuery(string? category, DateTime? from, DateTime? to)
    {
        var query = _db.AuditEvents.AsQueryable();

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(e => e.Category == category);
        }

        if (from.HasValue)
        {
            var fromUtc = new DateTimeOffset(DateTime.SpecifyKind(from.Value.Date, DateTimeKind.Local)).ToUniversalTime();
            query = query.Where(e => e.TimeUtc >= fromUtc);
        }

        if (to.HasValue)
        {
            var toUtc = new DateTimeOffset(DateTime.SpecifyKind(to.Value.Date.AddDays(1), DateTimeKind.Local)).ToUniversalTime();
            query = query.Where(e => e.TimeUtc < toUtc);
        }

        return query;
    }
}