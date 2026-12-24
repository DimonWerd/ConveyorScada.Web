using System.Globalization;
using ConveyorScada.Web.Data;
using ConveyorScada.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConveyorScada.Web.Controllers
{
    [Authorize(Policy = "CanConfigure")]
    public class SettingsController : Controller
    {
        private readonly AlarmSettingsService _alarms;
        private readonly ApplicationDbContext _db;

        public SettingsController(AlarmSettingsService alarms, ApplicationDbContext db)
        {
            _alarms = alarms;
            _db = db;
        }

        public IActionResult Index()
        {
            return View(_alarms.GetSensors());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateMax(string topic, string max)
        {
            if (!double.TryParse(max?.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
            {
                TempData["Message"] = "Threshold must be a number.";
                return RedirectToAction("Index");
            }

            if (value < -50 || value > 150)
            {
                TempData["Message"] = "Threshold must be between -50 and 150.";
                return RedirectToAction("Index");
            }

            _alarms.UpdateMax(topic, value);
            _db.AuditEvents.Add(new AuditEvent
            {
                TimeUtc = DateTimeOffset.UtcNow,
                Category = "Уставка",
                Source = User.Identity?.Name ?? "unknown",
                Message = $"Поріг тривоги {topic} -> {value}"
            });
            await _db.SaveChangesAsync();

            TempData["Message"] = "Threshold saved by " + User.Identity?.Name;
            return RedirectToAction("Index");
        }
    }
}