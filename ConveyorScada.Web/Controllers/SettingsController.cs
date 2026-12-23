using System.Globalization;
using ConveyorScada.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConveyorScada.Web.Controllers
{
    [Authorize(Policy = "CanConfigure")]
    public class SettingsController : Controller
    {
        private readonly AlarmSettingsService _alarms;

        public SettingsController(AlarmSettingsService alarms)
        {
            _alarms = alarms;
        }

        public IActionResult Index()
        {
            return View(_alarms.GetSensors());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateMax(string topic, string max)
        {
            // число з форми приходить із крапкою; приймаємо й кому, незалежно від мови сервера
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
            TempData["Message"] = "Threshold saved by " + User.Identity?.Name;
            return RedirectToAction("Index");
        }
    }
}
