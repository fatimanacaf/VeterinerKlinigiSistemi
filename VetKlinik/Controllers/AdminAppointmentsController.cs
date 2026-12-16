using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models.Enums;
using VetKlinik.Models.ViewModels;

namespace VetKlinik.Controllers
{
    [Authorize(Roles = Roles.Admin)]
    public class AdminAppointmentsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminAppointmentsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(int? clinicId = null, string status = "all", string? search = null)
        {
            var clinics = await _context.Clinics.OrderBy(c => c.Name).ToListAsync();

            var all = await _context.Appointments
                .Include(a => a.Clinic)
                .Include(a => a.Pet)
                .Include(a => a.Service)
                .Include(a => a.Veterinarian).ThenInclude(v => v!.User)
                .OrderByDescending(a => a.StartDateTime)
                .ToListAsync();

            var ownerIds = all.Where(a => a.Pet != null).Select(a => a.Pet!.OwnerId).Distinct().ToList();
            var ownersById = await _context.Users
                .Where(u => ownerIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id);

            ViewBag.Clinics = clinics;
            ViewBag.SelectedClinicId = clinicId;
            ViewBag.ActiveStatus = status;
            ViewBag.Search = search;
            ViewBag.OwnersById = ownersById;

            ViewBag.TotalCount = all.Count;
            ViewBag.PendingCount = all.Count(a => a.Status == AppointmentStatus.Bekliyor);
            ViewBag.ApprovedCount = all.Count(a => a.Status == AppointmentStatus.Onaylandi);
            ViewBag.CompletedCount = all.Count(a => a.Status == AppointmentStatus.Tamamlandi);
            ViewBag.ActiveRevenue = all
                .Where(a => a.Status == AppointmentStatus.Onaylandi || a.Status == AppointmentStatus.Tamamlandi)
                .Sum(a => a.Price);

            IEnumerable<VetKlinik.Models.Appointment> filtered = all;

            if (clinicId.HasValue)
                filtered = filtered.Where(a => a.ClinicId == clinicId.Value);

            filtered = status switch
            {
                "pending" => filtered.Where(a => a.Status == AppointmentStatus.Bekliyor),
                "approved" => filtered.Where(a => a.Status == AppointmentStatus.Onaylandi),
                "completed" => filtered.Where(a => a.Status == AppointmentStatus.Tamamlandi),
                "rejected" => filtered.Where(a => a.Status == AppointmentStatus.Reddedildi || AppointmentUiHelper.IsCancelled(a.Status)),
                _ => filtered
            };

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                filtered = filtered.Where(a =>
                {
                    ownersById.TryGetValue(a.Pet?.OwnerId ?? string.Empty, out var owner);
                    return (a.Pet?.Name?.ToLower().Contains(term) ?? false) ||
                           (a.Service?.Name?.ToLower().Contains(term) ?? false) ||
                           (a.Clinic?.Name?.ToLower().Contains(term) ?? false) ||
                           (a.Veterinarian?.User?.FullName?.ToLower().Contains(term) ?? false) ||
                           (owner?.FullName?.ToLower().Contains(term) ?? false);
                });
            }

            return View(filtered.ToList());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string newStatus)
        {
            var appointment = await _context.Appointments
                .Include(a => a.Pet)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (appointment == null) return NotFound();

            if (newStatus == "Onaylandi")
            {
                bool conflict = await _context.Appointments.AnyAsync(a =>
                    a.Id != appointment.Id &&
                    a.VeterinarianId == appointment.VeterinarianId &&
                    a.Status == AppointmentStatus.Onaylandi &&
                    appointment.StartDateTime < a.EndDateTime &&
                    appointment.EndDateTime > a.StartDateTime);

                if (conflict)
                {
                    TempData["Error"] = "Aynı hekim için bu saat aralığında zaten onaylı bir randevu bulunuyor.";
                    return RedirectToAction(nameof(Index));
                }

                appointment.Status = AppointmentStatus.Onaylandi;
                TempData["Success"] = $"{appointment.Pet?.Name} randevusu onaylandı.";
            }
            else if (newStatus == "Tamamlandi")
            {
                appointment.Status = AppointmentStatus.Tamamlandi;
                TempData["Success"] = $"{appointment.Pet?.Name} randevusu tamamlandı olarak işaretlendi.";
            }
            else if (newStatus == "Reddedildi")
            {
                appointment.Status = AppointmentStatus.Reddedildi;
                TempData["Warning"] = $"{appointment.Pet?.Name} randevusu reddedildi.";
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
    }
}
