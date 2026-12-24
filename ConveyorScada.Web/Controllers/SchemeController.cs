using System.Globalization;
using System.Text;
using System.Text.Json;
using ConveyorAutomation.Devices;
using ConveyorAutomation.Telemetry;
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
        private readonly MqttCommandPublisher _commands;

        public SchemeController(
            LiveValuesCache cache,
            ActuatorStateCache actuatorCache,
            ApplicationDbContext db,
            AlarmSettingsService alarms,
            MqttCommandPublisher commands)
        {
            _cache = cache;
            _actuatorCache = actuatorCache;
            _db = db;
            _alarms = alarms;
            _commands = commands;
        }

        public IActionResult Index()
        {
            ViewBag.Actuators = ActuatorCatalog.All;
            ViewBag.State = _cache.State;
            return View();
        }

        [HttpGet]
        public IActionResult Actuators() => Json(_actuatorCache.GetAll());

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

        public async Task<IActionResult> History(string? topic, DateTime? from, DateTime? to)
        {
            var query = BuildHistoryQuery(topic, from, to);

            var samples = await query
                .OrderByDescending(s => s.Id)
                .Take(200)
                .ToListAsync();

            var chartItems = samples
                .OrderBy(s => s.MeasuredAtUtc)
                .GroupBy(s => s.Topic)
                .Select(g => new
                {
                    topic = g.Key,
                    points = g.Select(p => new
                    {
                        t = p.MeasuredAtUtc.ToLocalTime().ToString("dd.MM HH:mm:ss"),
                        v = p.Value
                    })
                })
                .ToList();

            ViewBag.SelectedTopic = topic ?? "";
            ViewBag.From = from?.ToString("yyyy-MM-dd") ?? "";
            ViewBag.To = to?.ToString("yyyy-MM-dd") ?? "";
            ViewBag.ChartJson = JsonSerializer.Serialize(chartItems);
            return View(samples);
        }

        [HttpGet]
        public async Task<IActionResult> ExportCsv(string? topic, DateTime? from, DateTime? to)
        {
            var samples = await BuildHistoryQuery(topic, from, to)
                .OrderByDescending(s => s.Id)
                .Take(1000)
                .ToListAsync();

            var sb = new StringBuilder();
            sb.AppendLine("Час;Топік;Значення;Одиниця;Хто зберіг");
            foreach (var s in samples)
            {
                string time = s.MeasuredAtUtc.ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss", CultureInfo.InvariantCulture);
                string val = s.Value.ToString(CultureInfo.InvariantCulture);
                sb.AppendLine($"{time};{s.Topic};{val};{s.Unit};{s.SavedBy}");
            }

            byte[] result = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
            return File(result, "text/csv; charset=utf-8", "sensor-history.csv");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "CanConfigure")]
        public async Task<IActionResult> SetMode(bool autoMode)
        {
            bool ok = await _commands.PublishAsync(ConveyorTopics.CommandMode, new { autoMode });
            if (ok)
            {
                await LogAuditAsync("Команда", $"Перемикання режиму -> {(autoMode ? "Автоматичний" : "Ручний")}");
            }
            TempData[ok ? "Message" : "Error"] = ok
                ? $"Режим перемкнено на: {(autoMode ? "Автоматичний" : "Ручний")}"
                : "Не вдалося надіслати команду: брокер MQTT недоступний.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "CanSaveReadings")]
        public async Task<IActionResult> MotorCommand(string actionName)
        {
            string[] allowed = { "start", "stop", "estop", "reset" };
            if (!allowed.Contains(actionName))
            {
                TempData["Error"] = "Невідома команда для приводу.";
                return RedirectToAction("Index");
            }

            bool isAuto = _cache.State?.AutoMode ?? true;
            if ((actionName == "start" || actionName == "stop") && isAuto)
            {
                TempData["Error"] = "Спочатку перемкніть конвеєр у ручний режим.";
                return RedirectToAction("Index");
            }

            bool ok = await _commands.PublishAsync(ConveyorTopics.CommandMotor, new { action = actionName });
            if (ok)
            {
                await LogAuditAsync("Команда", $"Привід конвеєра -> {actionName}");
            }
            TempData[ok ? "Message" : "Error"] = ok
                ? $"Команду «{actionName}» надіслано."
                : "Помилка зв’язку з MQTT-брокером.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "CanSaveReadings")]
        public async Task<IActionResult> ActuatorCommand(string target, bool isOn)
        {
            if (_cache.State?.AutoMode ?? true)
            {
                TempData["Error"] = "Ручне керування механізмами доступне лише в ручному режимі.";
                return RedirectToAction("Index");
            }

            string? topic = target switch
            {
                "fan" => ConveyorTopics.CommandFan,
                "beacon" => ConveyorTopics.CommandBeacon,
                _ => null
            };
            if (topic is null)
            {
                TempData["Error"] = "Невідомий виконавчий механізм.";
                return RedirectToAction("Index");
            }

            bool ok = await _commands.PublishAsync(topic, new { isOn });
            if (ok)
            {
                await LogAuditAsync("Команда", $"Механізм {target} -> {(isOn ? "УВІМК" : "ВИМК")}");
            }
            TempData[ok ? "Message" : "Error"] = ok
                ? $"Команду механізму ({target} -> {(isOn ? "УВІМК" : "ВИМК")}) надіслано."
                : "Помилка зв’язку з MQTT-брокером.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "CanConfigure")]
        public async Task<IActionResult> UpdateSetpoints(
            string nominalSpeed, string fanOn, string fanOff, string beaconOn, string beaconOff)
        {
            if (!TryParseInv(nominalSpeed, out double speed) ||
                !TryParseInv(fanOn, out double fOn) ||
                !TryParseInv(fanOff, out double fOff) ||
                !TryParseInv(beaconOn, out double bOn) ||
                !TryParseInv(beaconOff, out double bOff))
            {
                TempData["Error"] = "Усі уставки мають бути числами.";
                return RedirectToAction("Index");
            }

            if (speed < 0.1 || speed > ConveyorMotor.MaxSpeed)
            {
                TempData["Error"] = $"Швидкість має бути в межах 0.1 – {ConveyorMotor.MaxSpeed} м/с.";
                return RedirectToAction("Index");
            }
            if (fOn <= fOff || fOff < 0 || fOn > 100)
            {
                TempData["Error"] = "Для вентилятора поріг вмикання має бути більшим за поріг вимикання (0..100 °C).";
                return RedirectToAction("Index");
            }
            if (bOn <= bOff || bOff < 0 || bOn > 20)
            {
                TempData["Error"] = "Для перевантаження поріг вмикання має бути більшим за поріг вимикання (0..20 A).";
                return RedirectToAction("Index");
            }

            bool ok = await _commands.PublishAsync(ConveyorTopics.CommandSetpoints, new
            {
                nominalSpeed = speed,
                fanOnLevel = fOn,
                fanOffLevel = fOff,
                beaconOnLevel = bOn,
                beaconOffLevel = bOff
            });

            if (ok)
            {
                await LogAuditAsync("Уставка",
                    $"V={speed} м/с, Охолодження={fOn}/{fOff} °C, Перевантаження={bOn}/{bOff} A");
            }

            TempData[ok ? "Message" : "Error"] = ok
                ? "Уставки надіслано у симулятор."
                : "Помилка зв’язку з MQTT-брокером.";
            return RedirectToAction("Index");
        }

        private IQueryable<SensorSample> BuildHistoryQuery(string? topic, DateTime? from, DateTime? to)
        {
            var query = _db.SensorSamples.AsQueryable();

            if (!string.IsNullOrWhiteSpace(topic))
            {
                query = query.Where(s => s.Topic == topic);
            }
            if (from.HasValue)
            {
                var fromUtc = new DateTimeOffset(DateTime.SpecifyKind(from.Value.Date, DateTimeKind.Local)).ToUniversalTime();
                query = query.Where(s => s.MeasuredAtUtc >= fromUtc);
            }
            if (to.HasValue)
            {
                var toUtc = new DateTimeOffset(DateTime.SpecifyKind(to.Value.Date.AddDays(1), DateTimeKind.Local)).ToUniversalTime();
                query = query.Where(s => s.MeasuredAtUtc < toUtc);
            }
            return query;
        }

        private async Task LogAuditAsync(string category, string message)
        {
            _db.AuditEvents.Add(new AuditEvent
            {
                TimeUtc = DateTimeOffset.UtcNow,
                Category = category,
                Source = User.Identity?.Name ?? "unknown",
                Message = message
            });
            await _db.SaveChangesAsync();
        }

        private static bool TryParseInv(string? raw, out double value) =>
            double.TryParse(raw?.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }
}