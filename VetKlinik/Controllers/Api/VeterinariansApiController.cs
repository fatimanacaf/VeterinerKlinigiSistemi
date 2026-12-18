using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api
{
    [ApiController]
    [Route("api/veterinarians")]
    public class VeterinariansApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly AppointmentService _appointmentService;

        public VeterinariansApiController(ApplicationDbContext context, AppointmentService appointmentService)
        {
            _context = context;
            _appointmentService = appointmentService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(
            [FromQuery] int? clinicId = null,
            [FromQuery] int? serviceId = null,
            [FromQuery] string? specialty = null,
            [FromQuery] string? date = null)
        {
            DateTime? filterDate = null;
            if (!string.IsNullOrWhiteSpace(date))
            {
                if (!DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
                    return BadRequest(new { error = "Tarih formatı yyyy-MM-dd olmalıdır. Örn: 2026-12-19" });

                filterDate = parsed.Date;
            }

            var query = _context.Veterinarians
                .Where(v => v.IsActive && v.Clinic != null && v.Clinic.IsActive)
                .Include(v => v.User)
                .Include(v => v.Clinic)
                .Include(v => v.VeterinarianServices).ThenInclude(vs => vs.Service)
                .Include(v => v.Availabilities)
                .AsQueryable();

            if (clinicId.HasValue)
                query = query.Where(v => v.ClinicId == clinicId.Value);

            if (serviceId.HasValue)
                query = query.Where(v => v.VeterinarianServices.Any(vs => vs.ServiceId == serviceId.Value));

            if (!string.IsNullOrWhiteSpace(specialty))
            {
                var term = specialty.Trim().ToLower();
                query = query.Where(v => v.Specialty.ToLower().Contains(term));
            }

            var vets = await query
                .OrderBy(v => v.Clinic!.Name)
                .ThenBy(v => v.User!.FullName)
                .ToListAsync();

            if (filterDate.HasValue)
            {
                var targetDay = filterDate.Value.DayOfWeek;
                vets = vets.Where(v => v.Availabilities.Any(a => a.DayOfWeek == targetDay)).ToList();
            }

            var result = vets.Select(v => new
            {
                v.Id,
                FullName = v.User?.FullName ?? "Veteriner Hekim",
                Email = v.User?.Email,
                v.Specialty,
                v.Bio,
                Clinic = new { v.ClinicId, Name = v.Clinic?.Name },
                Services = v.VeterinarianServices
                    .Where(vs => vs.Service != null && vs.Service.IsActive)
                    .Select(vs => new
                    {
                        vs.Service!.Id,
                        vs.Service.Name,
                        vs.Service.DurationMinutes,
                        vs.Service.Price
                    }),
                Availabilities = v.Availabilities
                    .OrderBy(a => a.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)a.DayOfWeek)
                    .ThenBy(a => a.StartTime)
                    .Select(a => new
                    {
                        DayOfWeek = a.DayOfWeek.ToString(),
                        StartTime = a.StartTime.ToString(@"hh\:mm"),
                        EndTime = a.EndTime.ToString(@"hh\:mm")
                    })
            });

            return Ok(new
            {
                filterDate = filterDate?.ToString("yyyy-MM-dd"),
                count = vets.Count,
                data = result
            });
        }

        [HttpGet("{id:int}/available-slots")]
        public async Task<IActionResult> GetAvailableSlots(int id, [FromQuery] string date, [FromQuery] int? serviceId = null)
        {
            if (!DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var selectedDate))
                return BadRequest(new { error = "Geçerli bir tarih giriniz (yyyy-MM-dd)." });

            var (found, error, dto) = await _appointmentService.GetVetAvailableSlotsAsync(id, selectedDate, serviceId);
            if (!found)
                return NotFound(new { error });
            if (error != null)
                return BadRequest(new { error });

            return Ok(dto);
        }
    }
}
