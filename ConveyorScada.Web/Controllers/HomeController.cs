using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ConveyorScada.Web.Controllers
{
    public class HomeController : Controller
    {
        // Без атрибутів: доступ визначає FallbackPolicy (потрібен вхід)
        public IActionResult Index() => View();

        [AllowAnonymous]
        public IActionResult Privacy()
        {
            return View();
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View();
        }
    }
}
