using ConveyorScada.Web.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConveyorScada.Web.Controllers;

[Authorize(Policy = "CanConfigure")]
public class NotificationsController : Controller
{
    private readonly NotificationService _notifications;

    public NotificationsController(NotificationService notifications)
    {
        _notifications = notifications;
    }

    public IActionResult Index()
    {
        return View(_notifications.Channels);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Test()
    {
        string text = "Тестове повідомлення SCADA конвеєра. Надіслав: "
            + User.Identity?.Name;

        int configured = 0;
        foreach (INotificationChannel channel in _notifications.Channels)
        {
            if (channel.IsConfigured)
                configured++;
        }

        int delivered = await _notifications.SendAsync(text);
        TempData["Message"] = $"Доставлено через {delivered} з {configured} налаштованих каналів.";
        return RedirectToAction("Index");
    }
}