using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models.Enums;
using VetKlinik.Models.ViewModels;

namespace VetKlinik.Controllers
{
    [Authorize(Roles = Roles.Admin)]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var clinics = await _context.Clinics
                .Include(c => c.Services)
                .Include(c => c.Veterinarians)
                .OrderBy(c => c.Name)
                .ToListAsync();

            var allAppointments = await _context.Appointments
                .Include(a => a.Clinic)
                .Include(a => a.Pet)
                .Include(a => a.Service)
                .Include(a => a.Veterinarian).ThenInclude(v => v!.User)
                .OrderByDescending(a => a.StartDateTime)
                .ToListAsync();

            var clinicLabels = clinics.Select(c => c.Name).ToList();
            var clinicCounts = clinics.Select(c => allAppointments.Count(a => a.ClinicId == c.Id)).ToList();

            var statusGroups = new (string Label, Func<AppointmentStatus, bool> Predicate)[]
            {
                ("Onay Bekliyor", s => s == AppointmentStatus.Bekliyor),
                ("Onaylandı", s => s == AppointmentStatus.Onaylandi),
                ("Tamamlandı", s => s == AppointmentStatus.Tamamlandi),
                ("Reddedildi / İptal", s => s == AppointmentStatus.Reddedildi || AppointmentUiHelper.IsCancelled(s))
            };

            var topServices = allAppointments
                .Where(a => AppointmentUiHelper.IsActiveForConflict(a.Status) && a.Service != null)
                .GroupBy(a => new { a.ServiceId, ServiceName = a.Service!.Name, ClinicName = a.Clinic?.Name ?? "-" })
                .Select(g => new TopServiceStatItem
                {
                    ServiceName = g.Key.ServiceName,
                    ClinicName = g.Key.ClinicName,
                    Count = g.Count(),
                    Revenue = g.Sum(x => x.Price)
                })
                .OrderByDescending(x => x.Count)
                .ThenByDescending(x => x.Revenue)
                .Take(5)
                .ToList();

            var model = new AdminDashboardViewModel
            {
                ClinicCount = clinics.Count,
                ActiveClinicCount = clinics.Count(c => c.IsActive),
                ServiceCount = await _context.Services.CountAsync(),
                VetCount = await _context.Veterinarians.CountAsync(),
                PetCount = await _context.Pets.CountAsync(),
                AppointmentCount = allAppointments.Count,
                PendingAppointmentCount = allAppointments.Count(a => a.Status == AppointmentStatus.Bekliyor),
                CompletedRevenue = allAppointments
                    .Where(a => a.Status == AppointmentStatus.Tamamlandi)
                    .Sum(a => a.Price),
                ProjectedRevenue = allAppointments
                    .Where(a => a.Status == AppointmentStatus.Tamamlandi || a.Status == AppointmentStatus.Onaylandi)
                    .Sum(a => a.Price),
                ClinicChartLabels = clinicLabels,
                ClinicChartCounts = clinicCounts,
                StatusChartLabels = statusGroups.Select(g => g.Label).ToList(),
                StatusChartCounts = statusGroups.Select(g => allAppointments.Count(a => g.Predicate(a.Status))).ToList(),
                TopServices = topServices,
                RecentAppointments = allAppointments.Take(6).ToList(),
                Clinics = clinics
            };

            return View(model);
        }
    }
}
