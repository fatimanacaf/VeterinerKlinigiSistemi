using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models.ViewModels;

namespace VetKlinik.Controllers.Api
{
    [ApiController]
    [Route("api/veterinarians")]
    public class VeterinariansApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public VeterinariansApiController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Ornek: GET /api/veterinarians?clinicId=1&specialty=Cerrahi&date=2026-12-17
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
                    return BadRequest(new { error = "Tarih formatı yyyy-MM-dd olmalıdır. Örn: 2026-12-17" });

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

        // Ornek: GET /api/veterinarians/1/available-slots?date=2026-12-17&serviceId=1
        [HttpGet("{id:int}/available-slots")]
        public async Task<IActionResult> GetAvailableSlots(int id, [FromQuery] string date, [FromQuery] int? serviceId = null)
        {
            if (!DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var selectedDate))
                return BadRequest(new { error = "Geçerli bir tarih giriniz (yyyy-MM-dd)." });

            var vet = await _context.Veterinarians
                .Include(v => v.User)
                .Include(v => v.Clinic)
                .Include(v => v.Availabilities)
                .FirstOrDefaultAsync(v => v.Id == id && v.IsActive);

            if (vet == null || vet.Clinic == null)
                return NotFound(new { error = "Veteriner hekim bulunamadı." });

            int durationMinutes = 30;
            string serviceName = "Standart Muayene (30 dk)";

            if (serviceId.HasValue)
            {
                var service = await _context.Services
                    .FirstOrDefaultAsync(s => s.Id == serviceId.Value && s.ClinicId == vet.ClinicId && s.IsActive);

                if (service == null)
                    return BadRequest(new { error = "Seçilen hizmet bu klinikte bulunamadı." });

                durationMinutes = service.DurationMinutes;
                serviceName = service.Name;
            }

            var windows = vet.Availabilities
                .Where(a => a.DayOfWeek == selectedDate.DayOfWeek)
                .OrderBy(a => a.StartTime)
                .ToList();

            var dayStart = selectedDate.Date;
            var dayEnd = dayStart.AddDays(1);

            var appointments = (await _context.Appointments
                .Where(a => a.VeterinarianId == vet.Id && a.StartDateTime >= dayStart && a.StartDateTime < dayEnd)
                .ToListAsync())
                .Where(a => AppointmentUiHelper.IsActiveForConflict(a.Status))
                .ToList();

            var step = TimeSpan.FromMinutes(30);
            var duration = TimeSpan.FromMinutes(durationMinutes);
            var availableSlots = new List<object>();

            foreach (var w in windows)
            {
                var start = w.StartTime < vet.Clinic.OpeningTime ? vet.Clinic.OpeningTime : w.StartTime;
                var end = w.EndTime > vet.Clinic.ClosingTime ? vet.Clinic.ClosingTime : w.EndTime;

                for (var t = start; t.Add(duration) <= end; t = t.Add(step))
                {
                    var slotStart = selectedDate.Date.Add(t);
                    var slotEnd = slotStart.Add(duration);

                    if (slotStart <= DateTime.Now) continue;

                    bool busy = appointments.Any(a => slotStart < a.EndDateTime && slotEnd > a.StartDateTime);
                    if (!busy)
                    {
                        availableSlots.Add(new
                        {
                            start = t.ToString(@"hh\:mm"),
                            end = t.Add(duration).ToString(@"hh\:mm")
                        });
                    }
                }
            }

            return Ok(new
            {
                veterinarianId = vet.Id,
                veterinarianName = vet.User?.FullName,
                clinicName = vet.Clinic.Name,
                service = serviceName,
                durationMinutes,
                date = selectedDate.ToString("yyyy-MM-dd"),
                availableCount = availableSlots.Count,
                slots = availableSlots
            });
        }
    }
}
