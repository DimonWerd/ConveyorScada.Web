using ConveyorScada.Web.Data;
using ConveyorScada.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace ConveyorScada.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly LiveValuesCache _cache;
        private readonly ApplicationDbContext _db;   // нове поле

        public HomeController(LiveValuesCache cache, ApplicationDbContext db)   // новий параметр
        {
            _cache = cache;
            _db = db;   // новий рядок
        }

        public IActionResult Index() => View();

        /// <summary>Поточні значення для мнемосхеми (сторінка опитує цей метод щосекунди).</summary>
        public IActionResult Data()
        {
            return Json(new
            {
                sensors = _cache.GetAll(),
                state = _cache.State,
                serverTimeUtc = DateTimeOffset.UtcNow
            });
        }

        /// <summary>Зберігає поточні показання всіх сенсорів з кешу в базу даних.</summary>
        [HttpPost]
        public IActionResult Save()
        {
            foreach (var r in _cache.GetAll().Values)
            {
                _db.SensorSamples.Add(new SensorSample
                {
                    Topic = r.Topic,
                    Value = r.Value,
                    Unit = r.Unit,
                    MeasuredAtUtc = r.MeasuredAtUtc
                });
            }
            _db.SaveChanges();
            return RedirectToAction("History");
        }

        /// <summary>Остані 50 збережених записів.</summary>
        public IActionResult History()
        {
            var samples = _db.SensorSamples
                .OrderByDescending(s => s.Id)
                .Take(50)
                .ToList();
            return View(samples);
        }
    }
}
