using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers
{
    [Authorize(Roles = Roles.Admin)]
    public class AdminServicesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminServicesController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(int? clinicId)
        {
            var clinics = await _context.Clinics.OrderBy(c => c.Name).ToListAsync();
            ViewBag.Clinics = clinics;
            ViewBag.SelectedClinicId = clinicId;

            var query = _context.Services
                .Include(s => s.Clinic)
                .Include(s => s.VeterinarianServices)
                .AsQueryable();

            if (clinicId.HasValue)
                query = query.Where(s => s.ClinicId == clinicId.Value);

            var services = await query
                .OrderBy(s => s.Clinic!.Name)
                .ThenBy(s => s.Name)
                .ToListAsync();

            return View(services);
        }

        [HttpGet]
        public async Task<IActionResult> Create(int? clinicId)
        {
            await PopulateClinicsAsync(clinicId);
            return View(new Service
            {
                ClinicId = clinicId ?? 0,
                DurationMinutes = 30,
                Price = 500,
                IsActive = true
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Service service)
        {
            if (!ModelState.IsValid)
            {
                await PopulateClinicsAsync(service.ClinicId);
                return View(service);
            }

            _context.Services.Add(service);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"'{service.Name}' hizmeti başarıyla eklendi.";
            return RedirectToAction(nameof(Index), new { clinicId = service.ClinicId });
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var service = await _context.Services.FindAsync(id);
            if (service == null) return NotFound();

            await PopulateClinicsAsync(service.ClinicId);
            return View(service);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Service service)
        {
            if (id != service.Id) return BadRequest();

            if (!ModelState.IsValid)
            {
                await PopulateClinicsAsync(service.ClinicId);
                return View(service);
            }

            _context.Update(service);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"'{service.Name}' hizmeti güncellendi.";
            return RedirectToAction(nameof(Index), new { clinicId = service.ClinicId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var service = await _context.Services
                .Include(s => s.Appointments)
                .Include(s => s.VeterinarianServices)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (service == null) return NotFound();

            if (service.Appointments.Any())
            {
                service.IsActive = false;
                await _context.SaveChangesAsync();
                TempData["Warning"] = $"'{service.Name}' hizmetine bağlı randevu kaydı olduğu için silinmedi, pasif duruma alındı.";
                return RedirectToAction(nameof(Index));
            }

            if (service.VeterinarianServices.Any())
                _context.VeterinarianServices.RemoveRange(service.VeterinarianServices);

            _context.Services.Remove(service);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"'{service.Name}' hizmeti silindi.";
            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateClinicsAsync(int? selectedId = null)
        {
            var clinics = await _context.Clinics.OrderBy(c => c.Name).ToListAsync();
            ViewBag.ClinicList = new SelectList(clinics, "Id", "Name", selectedId);
        }
    }
}
