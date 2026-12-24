using ConveyorScada.Web.Data;
using ConveyorScada.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConveyorScada.Web.Controllers
{
    [Authorize]
    public class SchemeController : Controller
    {
        private readonly LiveValuesCache _cache;
        private readonly ActuatorStateCache _actuatorCache;
        private readonly ApplicationDbContext _db;
        private readonly AlarmSettingsService _alarms;

        public SchemeController(LiveValuesCache cache, ActuatorStateCache actuatorCache,
            ApplicationDbContext db, AlarmSettingsService alarms)
        {
            _cache = cache;
            _actuatorCache = actuatorCache;
            _db = db;
            _alarms = alarms;
        }

        public IActionResult Index()
        {
            ViewBag.Actuators = ActuatorCatalog.All;
            return View();
        }

        /// <summary>Поточні стани виконавчих механізмів (сторінка опитує цей метод щосекунди).</summary>
        [HttpGet]
        public IActionResult Actuators()
        {
            return Json(_actuatorCache.GetAll());
        }

        /// <summary>Поточні значення для мнемосхеми (сторінка опитує цей метод щосекунди).</summary>
        public IActionResult Current()
        {
            return Json(new
            {
                sensors = _cache.GetAll(),
                state = _cache.State,
                limits = _alarms.GetLimits(),
                serverTimeUtc = DateTimeOffset.UtcNow
            });
        }

        /// <summary>Зберігає поточні показання всіх сенсорів з кешу в базу даних.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "CanSaveReadings")]
        public async Task<IActionResult> Save()
        {
            string userName = User.Identity?.Name ?? "unknown";
            foreach (var r in _cache.GetAll().Values)
            {
                _db.SensorSamples.Add(new SensorSample
                {
                    Topic = r.Topic,
                    Value = r.Value,
                    Unit = r.Unit,
                    MeasuredAtUtc = r.MeasuredAtUtc,
                    SavedBy = userName
                });
            }
            await _db.SaveChangesAsync();
            return RedirectToAction("History");
        }

        /// <summary>Останні 50 збережених записів.</summary>
        public async Task<IActionResult> History()
        {
            var samples = await _db.SensorSamples
                .OrderByDescending(s => s.Id)
                .Take(50)
                .ToListAsync();
            return View(samples);
        }
    }
}
