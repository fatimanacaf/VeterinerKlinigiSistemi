using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;

namespace VetKlinik.Controllers
{
    public class ClinicsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ClinicsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var clinic = await _context.Clinics
                .Where(c => c.Id == id && c.IsActive)
                .Include(c => c.Services.Where(s => s.IsActive))
                .Include(c => c.Veterinarians.Where(v => v.IsActive))
                    .ThenInclude(v => v.User)
                .Include(c => c.Veterinarians.Where(v => v.IsActive))
                    .ThenInclude(v => v.Availabilities)
                .Include(c => c.Veterinarians.Where(v => v.IsActive))
                    .ThenInclude(v => v.VeterinarianServices)
                        .ThenInclude(vs => vs.Service)
                .FirstOrDefaultAsync();

            if (clinic == null) return NotFound();

            return View(clinic);
        }
    }
}
