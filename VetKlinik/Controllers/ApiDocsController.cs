using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;

namespace VetKlinik.Controllers
{
    public class ApiDocsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ApiDocsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.Clinics = await _context.Clinics
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                .ToListAsync();

            ViewBag.Vets = await _context.Veterinarians
                .Where(v => v.IsActive)
                .Include(v => v.User)
                .OrderBy(v => v.User!.FullName)
                .ToListAsync();

            var nextWorkDay = DateTime.Today.AddDays(1);
            if (nextWorkDay.DayOfWeek == DayOfWeek.Sunday) nextWorkDay = nextWorkDay.AddDays(1);
            ViewBag.DefaultDate = nextWorkDay.ToString("yyyy-MM-dd");

            return View();
        }
    }
}
