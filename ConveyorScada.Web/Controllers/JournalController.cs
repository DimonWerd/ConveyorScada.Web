using ConveyorScada.Web.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConveyorScada.Web.Controllers
{
    [Authorize]   // у лабораторній роботі 11 доступ буде обмежено роллю Admin
    public class JournalController : Controller
    {
        private readonly ApplicationDbContext _db;

        public JournalController(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<IActionResult> Index()
        {
            List<LoginEvent> events = await _db.LoginEvents
                .OrderByDescending(e => e.Id)
                .Take(100)
                .ToListAsync();
            return View(events);
        }
    }
}
