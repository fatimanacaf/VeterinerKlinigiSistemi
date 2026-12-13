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
            var model = new AdminDashboardViewModel
            {
                ClinicCount = await _context.Clinics.CountAsync(),
                ActiveClinicCount = await _context.Clinics.CountAsync(c => c.IsActive),
                ServiceCount = await _context.Services.CountAsync(),
                VetCount = await _context.Veterinarians.CountAsync(),
                PetCount = await _context.Pets.CountAsync(),
                AppointmentCount = await _context.Appointments.CountAsync(),
                PendingAppointmentCount = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Bekliyor),
                RecentAppointments = await _context.Appointments
                    .Include(a => a.Clinic)
                    .Include(a => a.Pet)
                    .Include(a => a.Service)
                    .Include(a => a.Veterinarian).ThenInclude(v => v!.User)
                    .OrderByDescending(a => a.StartDateTime)
                    .Take(6)
                    .ToListAsync(),
                Clinics = await _context.Clinics
                    .Include(c => c.Services)
                    .Include(c => c.Veterinarians)
                    .OrderBy(c => c.Name)
                    .ToListAsync()
            };

            return View(model);
        }
    }
}
