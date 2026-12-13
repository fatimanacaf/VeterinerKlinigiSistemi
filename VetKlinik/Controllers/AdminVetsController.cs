using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.ViewModels;

namespace VetKlinik.Controllers
{
    [Authorize(Roles = Roles.Admin)]
    public class AdminVetsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminVetsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index(int? clinicId)
        {
            ViewBag.Clinics = await _context.Clinics.OrderBy(c => c.Name).ToListAsync();
            ViewBag.SelectedClinicId = clinicId;

            var query = _context.Veterinarians
                .Include(v => v.User)
                .Include(v => v.Clinic)
                .Include(v => v.VeterinarianServices).ThenInclude(vs => vs.Service)
                .Include(v => v.Availabilities)
                .AsQueryable();

            if (clinicId.HasValue)
                query = query.Where(v => v.ClinicId == clinicId.Value);

            var vets = await query
                .OrderByDescending(v => v.IsActive)
                .ThenBy(v => v.Clinic!.Name)
                .ThenBy(v => v.User!.FullName)
                .ToListAsync();

            return View(vets);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await PopulateFormDataAsync();
            return View(new VetCreateViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(VetCreateViewModel model)
        {
            if (await _userManager.FindByEmailAsync(model.Email) != null)
                ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresi ile kayıtlı bir kullanıcı zaten var.");

            if (!ModelState.IsValid)
            {
                await PopulateFormDataAsync(model.ClinicId);
                return View(model);
            }

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                FullName = model.FullName,
                PhoneNumber = model.PhoneNumber,
                EmailConfirmed = true
            };

            var createResult = await _userManager.CreateAsync(user, model.Password);
            if (!createResult.Succeeded)
            {
                foreach (var err in createResult.Errors)
                    ModelState.AddModelError(string.Empty, err.Description);

                await PopulateFormDataAsync(model.ClinicId);
                return View(model);
            }

            await _userManager.AddToRoleAsync(user, Roles.Veteriner);

            var vet = new Veterinarian
            {
                ClinicId = model.ClinicId,
                UserId = user.Id,
                Specialty = model.Specialty,
                Bio = model.Bio,
                IsActive = true
            };

            _context.Veterinarians.Add(vet);
            await _context.SaveChangesAsync();

            // Sadece secilen klinige ait secilmis hizmetleri eslestir
            if (model.SelectedServiceIds.Any())
            {
                var validServiceIds = await _context.Services
                    .Where(s => s.ClinicId == model.ClinicId && model.SelectedServiceIds.Contains(s.Id))
                    .Select(s => s.Id)
                    .ToListAsync();

                foreach (var serviceId in validServiceIds)
                {
                    _context.VeterinarianServices.Add(new VeterinarianService
                    {
                        VeterinarianId = vet.Id,
                        ServiceId = serviceId
                    });
                }
            }

            if (model.CreateDefaultAvailability)
            {
                DayOfWeek[] workDays =
                {
                    DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
                    DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday
                };

                foreach (var day in workDays)
                {
                    _context.VetAvailabilities.Add(new VetAvailability
                    {
                        VeterinarianId = vet.Id,
                        DayOfWeek = day,
                        StartTime = new TimeSpan(9, 0, 0),
                        EndTime = new TimeSpan(17, 0, 0)
                    });
                }
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = $"'{model.FullName}' veteriner hekim olarak eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var vet = await _context.Veterinarians
                .Include(v => v.User)
                .Include(v => v.VeterinarianServices)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vet == null) return NotFound();

            var model = new VetEditViewModel
            {
                Id = vet.Id,
                FullName = vet.User?.FullName ?? string.Empty,
                Email = vet.User?.Email ?? string.Empty,
                PhoneNumber = vet.User?.PhoneNumber,
                ClinicId = vet.ClinicId,
                Specialty = vet.Specialty,
                Bio = vet.Bio,
                IsActive = vet.IsActive,
                SelectedServiceIds = vet.VeterinarianServices.Select(vs => vs.ServiceId).ToList()
            };

            await PopulateFormDataAsync(vet.ClinicId);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, VetEditViewModel model)
        {
            if (id != model.Id) return BadRequest();

            var vet = await _context.Veterinarians
                .Include(v => v.User)
                .Include(v => v.VeterinarianServices)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vet == null) return NotFound();

            if (!ModelState.IsValid)
            {
                model.Email = vet.User?.Email ?? string.Empty;
                await PopulateFormDataAsync(model.ClinicId);
                return View(model);
            }

            if (vet.User != null)
            {
                vet.User.FullName = model.FullName;
                vet.User.PhoneNumber = model.PhoneNumber;
            }

            vet.ClinicId = model.ClinicId;
            vet.Specialty = model.Specialty;
            vet.Bio = model.Bio;
            vet.IsActive = model.IsActive;

            _context.VeterinarianServices.RemoveRange(vet.VeterinarianServices);

            if (model.SelectedServiceIds.Any())
            {
                var validServiceIds = await _context.Services
                    .Where(s => s.ClinicId == model.ClinicId && model.SelectedServiceIds.Contains(s.Id))
                    .Select(s => s.Id)
                    .ToListAsync();

                foreach (var serviceId in validServiceIds)
                {
                    _context.VeterinarianServices.Add(new VeterinarianService
                    {
                        VeterinarianId = vet.Id,
                        ServiceId = serviceId
                    });
                }
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = $"'{model.FullName}' bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Availabilities(int id)
        {
            var vet = await _context.Veterinarians
                .Include(v => v.User)
                .Include(v => v.Clinic)
                .Include(v => v.Availabilities)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vet == null) return NotFound();

            var ordered = vet.Availabilities
                .OrderBy(a => a.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)a.DayOfWeek)
                .ThenBy(a => a.StartTime)
                .ToList();

            var model = new VetAvailabilityPageViewModel
            {
                Veterinarian = vet,
                Availabilities = ordered
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddAvailability(int veterinarianId, DayOfWeek dayOfWeek, TimeSpan startTime, TimeSpan endTime)
        {
            var vet = await _context.Veterinarians
                .Include(v => v.Clinic)
                .Include(v => v.Availabilities)
                .FirstOrDefaultAsync(v => v.Id == veterinarianId);

            if (vet == null) return NotFound();

            if (endTime <= startTime)
            {
                TempData["Error"] = "Bitiş saati başlangıç saatinden sonra olmalıdır.";
                return RedirectToAction(nameof(Availabilities), new { id = veterinarianId });
            }

            bool overlaps = vet.Availabilities.Any(a =>
                a.DayOfWeek == dayOfWeek &&
                startTime < a.EndTime &&
                endTime > a.StartTime);

            if (overlaps)
            {
                TempData["Error"] = "Seçilen gün ve saat aralığı mevcut bir çalışma dilimiyle çakışıyor.";
                return RedirectToAction(nameof(Availabilities), new { id = veterinarianId });
            }

            _context.VetAvailabilities.Add(new VetAvailability
            {
                VeterinarianId = veterinarianId,
                DayOfWeek = dayOfWeek,
                StartTime = startTime,
                EndTime = endTime
            });

            await _context.SaveChangesAsync();
            TempData["Success"] = "Yeni çalışma saati eklendi.";
            return RedirectToAction(nameof(Availabilities), new { id = veterinarianId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAvailability(int id, int veterinarianId)
        {
            var slot = await _context.VetAvailabilities
                .FirstOrDefaultAsync(a => a.Id == id && a.VeterinarianId == veterinarianId);

            if (slot != null)
            {
                _context.VetAvailabilities.Remove(slot);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Çalışma saati silindi.";
            }

            return RedirectToAction(nameof(Availabilities), new { id = veterinarianId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(int id)
        {
            var vet = await _context.Veterinarians.Include(v => v.User).FirstOrDefaultAsync(v => v.Id == id);
            if (vet == null) return NotFound();

            vet.IsActive = !vet.IsActive;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"'{vet.User?.FullName}' durumu {(vet.IsActive ? "Aktif" : "Pasif")} yapıldı.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var vet = await _context.Veterinarians
                .Include(v => v.User)
                .Include(v => v.Appointments)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vet == null) return NotFound();

            if (vet.Appointments.Any())
            {
                vet.IsActive = false;
                await _context.SaveChangesAsync();
                TempData["Warning"] = $"'{vet.User?.FullName}' hekimine ait randevular bulunduğu için silinmedi, pasif duruma alındı.";
                return RedirectToAction(nameof(Index));
            }

            _context.Veterinarians.Remove(vet);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"'{vet.User?.FullName}' veteriner kaydı silindi.";
            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateFormDataAsync(int? selectedClinicId = null)
        {
            var clinics = await _context.Clinics.OrderBy(c => c.Name).ToListAsync();
            var services = await _context.Services.Include(s => s.Clinic).Where(s => s.IsActive).OrderBy(s => s.Name).ToListAsync();

            ViewBag.ClinicList = new SelectList(clinics, "Id", "Name", selectedClinicId);
            ViewBag.AllServices = services;
        }
    }
}
