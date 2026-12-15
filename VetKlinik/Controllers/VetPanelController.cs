using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.Enums;
using VetKlinik.Models.ViewModels;

namespace VetKlinik.Controllers
{
    [Authorize(Roles = Roles.Veteriner)]
    public class VetPanelController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public VetPanelController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private async Task<Veterinarian?> GetCurrentVetAsync()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return null;

            return await _context.Veterinarians
                .Include(v => v.User)
                .Include(v => v.Clinic)
                .Include(v => v.Availabilities)
                .FirstOrDefaultAsync(v => v.UserId == userId);
        }

        public async Task<IActionResult> Index(string filter = "all")
        {
            var vet = await GetCurrentVetAsync();
            if (vet == null)
            {
                TempData["Error"] = "Hesabınıza bağlı bir veteriner hekim profili bulunamadı.";
                return RedirectToAction("Index", "Home");
            }

            var all = await _context.Appointments
                .Include(a => a.Clinic)
                .Include(a => a.Pet)
                .Include(a => a.Service)
                .Where(a => a.VeterinarianId == vet.Id)
                .OrderByDescending(a => a.StartDateTime)
                .ToListAsync();

            var ownerIds = all.Where(a => a.Pet != null).Select(a => a.Pet!.OwnerId).Distinct().ToList();
            var owners = await _context.Users
                .Where(u => ownerIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id);

            var today = DateTime.Today;

            IEnumerable<Appointment> filtered = filter switch
            {
                "pending" => all.Where(a => a.Status == AppointmentStatus.Bekliyor).OrderBy(a => a.StartDateTime),
                "today" => all.Where(a => a.StartDateTime.Date == today).OrderBy(a => a.StartDateTime),
                "approved" => all.Where(a => a.Status == AppointmentStatus.Onaylandi).OrderBy(a => a.StartDateTime),
                "completed" => all.Where(a => a.Status == AppointmentStatus.Tamamlandi),
                _ => all
            };

            var model = new VetPanelIndexViewModel
            {
                Veterinarian = vet,
                ActiveFilter = filter,
                PendingCount = all.Count(a => a.Status == AppointmentStatus.Bekliyor),
                TodayCount = all.Count(a => a.StartDateTime.Date == today && AppointmentUiHelper.IsActiveForConflict(a.Status)),
                ApprovedCount = all.Count(a => a.Status == AppointmentStatus.Onaylandi),
                CompletedCount = all.Count(a => a.Status == AppointmentStatus.Tamamlandi),
                Appointments = filtered.ToList(),
                OwnersById = owners
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var vet = await GetCurrentVetAsync();
            if (vet == null) return Forbid();

            var appointment = await _context.Appointments
                .Include(a => a.Pet)
                .FirstOrDefaultAsync(a => a.Id == id && a.VeterinarianId == vet.Id);

            if (appointment == null) return NotFound();

            if (appointment.Status != AppointmentStatus.Bekliyor)
            {
                TempData["Warning"] = "Sadece onay bekleyen randevular onaylanabilir.";
                return RedirectToAction(nameof(Index));
            }

            bool hasApprovedConflict = await _context.Appointments.AnyAsync(a =>
                a.Id != appointment.Id &&
                a.VeterinarianId == vet.Id &&
                a.Status == AppointmentStatus.Onaylandi &&
                appointment.StartDateTime < a.EndDateTime &&
                appointment.EndDateTime > a.StartDateTime);

            if (hasApprovedConflict)
            {
                TempData["Error"] = "Aynı saat aralığında zaten onaylanmış başka bir randevunuz var.";
                return RedirectToAction(nameof(Index));
            }

            appointment.Status = AppointmentStatus.Onaylandi;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"{appointment.Pet?.Name} için {appointment.StartDateTime:dd.MM.yyyy HH:mm} randevusu onaylandı.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id)
        {
            var vet = await GetCurrentVetAsync();
            if (vet == null) return Forbid();

            var appointment = await _context.Appointments
                .Include(a => a.Pet)
                .FirstOrDefaultAsync(a => a.Id == id && a.VeterinarianId == vet.Id);

            if (appointment == null) return NotFound();

            if (appointment.Status == AppointmentStatus.Tamamlandi)
            {
                TempData["Error"] = "Tamamlanmış bir randevu reddedilemez.";
                return RedirectToAction(nameof(Index));
            }

            appointment.Status = AppointmentStatus.Reddedildi;
            await _context.SaveChangesAsync();

            TempData["Warning"] = $"{appointment.Pet?.Name} için randevu reddedildi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Examine(int id)
        {
            var vet = await GetCurrentVetAsync();
            if (vet == null) return Forbid();

            var appointment = await _context.Appointments
                .Include(a => a.Clinic)
                .Include(a => a.Service)
                .Include(a => a.Pet).ThenInclude(p => p!.Vaccinations)
                .FirstOrDefaultAsync(a => a.Id == id && a.VeterinarianId == vet.Id);

            if (appointment == null) return NotFound();

            var owner = appointment.Pet != null
                ? await _context.Users.FirstOrDefaultAsync(u => u.Id == appointment.Pet.OwnerId)
                : null;

            var pastAppointments = await _context.Appointments
                .Include(a => a.Service)
                .Include(a => a.Veterinarian).ThenInclude(v => v!.User)
                .Where(a => a.PetId == appointment.PetId && a.Id != appointment.Id)
                .OrderByDescending(a => a.StartDateTime)
                .Take(6)
                .ToListAsync();

            var model = new VetExamineViewModel
            {
                Appointment = appointment,
                Owner = owner,
                Vaccinations = appointment.Pet?.Vaccinations.OrderByDescending(v => v.DateAdministered).ToList() ?? new(),
                PastAppointments = pastAppointments
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Examine(
            int id,
            string? examinationNote,
            bool markCompleted = false,
            string? newVaccineName = null,
            DateTime? nextDueDate = null)
        {
            var vet = await GetCurrentVetAsync();
            if (vet == null) return Forbid();

            var appointment = await _context.Appointments
                .Include(a => a.Pet)
                .FirstOrDefaultAsync(a => a.Id == id && a.VeterinarianId == vet.Id);

            if (appointment == null) return NotFound();

            appointment.ExaminationNote = examinationNote?.Trim();

            if (markCompleted)
                appointment.Status = AppointmentStatus.Tamamlandi;

            if (!string.IsNullOrWhiteSpace(newVaccineName))
            {
                _context.Vaccinations.Add(new Vaccination
                {
                    PetId = appointment.PetId,
                    VaccineName = newVaccineName.Trim(),
                    DateAdministered = DateTime.Today,
                    NextDueDate = nextDueDate?.Date,
                    Notes = $"Muayenede uygulandı ({vet.User?.FullName})"
                });
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = markCompleted
                ? $"{appointment.Pet?.Name} muayenesi tamamlandı ve notlar kaydedildi."
                : "Muayene notu güncellendi.";

            return RedirectToAction(nameof(Examine), new { id = appointment.Id });
        }
    }
}
