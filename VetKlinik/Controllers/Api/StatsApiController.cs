using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models.Enums;

namespace VetKlinik.Controllers.Api
{
    [ApiController]
    [Route("api/stats")]
    public class StatsApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public StatsApiController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetSummary()
        {
            var today = DateTime.Today;

            return Ok(new
            {
                platform = "VetKlinik REST API v1",
                serverTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                counts = new
                {
                    activeClinics = await _context.Clinics.CountAsync(c => c.IsActive),
                    activeServices = await _context.Services.CountAsync(s => s.IsActive),
                    activeVeterinarians = await _context.Veterinarians.CountAsync(v => v.IsActive),
                    registeredPets = await _context.Pets.CountAsync(),
                    totalAppointments = await _context.Appointments.CountAsync(),
                    pendingAppointments = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Bekliyor),
                    upcomingVaccines30Days = await _context.Vaccinations.CountAsync(v =>
                        v.NextDueDate.HasValue &&
                        v.NextDueDate.Value.Date >= today &&
                        v.NextDueDate.Value.Date <= today.AddDays(30))
                }
            });
        }
    }
}
