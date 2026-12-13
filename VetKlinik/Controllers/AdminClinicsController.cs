using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers
{
    [Authorize(Roles = Roles.Admin)]
    public class AdminClinicsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminClinicsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var clinics = await _context.Clinics
                .Include(c => c.Services)
                .Include(c => c.Veterinarians)
                .OrderByDescending(c => c.IsActive)
                .ThenBy(c => c.Name)
                .ToListAsync();

            return View(clinics);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new Clinic
            {
                OpeningTime = new TimeSpan(9, 0, 0),
                ClosingTime = new TimeSpan(19, 0, 0),
                IsActive = true
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Clinic clinic)
        {
            if (clinic.ClosingTime <= clinic.OpeningTime)
                ModelState.AddModelError(nameof(clinic.ClosingTime), "Kapanış saati açılış saatinden sonra olmalıdır.");

            if (!ModelState.IsValid)
                return View(clinic);

            _context.Clinics.Add(clinic);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"'{clinic.Name}' kliniği başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var clinic = await _context.Clinics.FindAsync(id);
            if (clinic == null) return NotFound();

            return View(clinic);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Clinic clinic)
        {
            if (id != clinic.Id) return BadRequest();

            if (clinic.ClosingTime <= clinic.OpeningTime)
                ModelState.AddModelError(nameof(clinic.ClosingTime), "Kapanış saati açılış saatinden sonra olmalıdır.");

            if (!ModelState.IsValid)
                return View(clinic);

            _context.Update(clinic);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"'{clinic.Name}' kliniği güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(int id)
        {
            var clinic = await _context.Clinics.FindAsync(id);
            if (clinic == null) return NotFound();

            clinic.IsActive = !clinic.IsActive;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"'{clinic.Name}' durumu {(clinic.IsActive ? "Aktif" : "Pasif")} olarak değiştirildi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var clinic = await _context.Clinics
                .Include(c => c.Appointments)
                .Include(c => c.Veterinarians)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (clinic == null) return NotFound();

            if (clinic.Appointments.Any() || clinic.Veterinarians.Any())
            {
                clinic.IsActive = false;
                await _context.SaveChangesAsync();
                TempData["Warning"] = $"'{clinic.Name}' kliniğine bağlı hekim veya randevular bulunduğu için kalıcı silinmedi, pasif duruma alındı.";
                return RedirectToAction(nameof(Index));
            }

            _context.Clinics.Remove(clinic);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"'{clinic.Name}' kliniği silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}
