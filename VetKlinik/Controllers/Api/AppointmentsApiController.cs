using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.Enums;
using VetKlinik.Models.ViewModels;

namespace VetKlinik.Controllers.Api
{
    public class CreateAppointmentApiRequest
    {
        [Required] public int PetId { get; set; }
        [Required] public int ClinicId { get; set; }
        [Required] public int ServiceId { get; set; }
        [Required] public int VeterinarianId { get; set; }
        [Required] public DateTime StartDateTime { get; set; }
    }

    [ApiController]
    [Route("api/appointments")]
    [Authorize]
    public class AppointmentsApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AppointmentsApiController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(
            [FromQuery] string? status = null,
            [FromQuery] int? clinicId = null,
            [FromQuery] string? from = null,
            [FromQuery] string? to = null)
        {
            var userId = _userManager.GetUserId(User);

            var query = _context.Appointments
                .Include(a => a.Clinic)
                .Include(a => a.Pet)
                .Include(a => a.Service)
                .Include(a => a.Veterinarian).ThenInclude(v => v!.User)
                .AsQueryable();

            string scope;
            if (User.IsInRole(Roles.Admin))
            {
                scope = "admin-all";
            }
            else if (User.IsInRole(Roles.Veteriner))
            {
                scope = "veterinarian";
                query = query.Where(a => a.Veterinarian != null && a.Veterinarian.UserId == userId);
            }
            else
            {
                scope = "member";
                query = query.Where(a => a.Pet != null && a.Pet.OwnerId == userId);
            }

            if (clinicId.HasValue)
                query = query.Where(a => a.ClinicId == clinicId.Value);

            if (!string.IsNullOrWhiteSpace(from) &&
                DateTime.TryParseExact(from, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fromDate))
            {
                query = query.Where(a => a.StartDateTime >= fromDate.Date);
            }

            if (!string.IsNullOrWhiteSpace(to) &&
                DateTime.TryParseExact(to, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var toDate))
            {
                query = query.Where(a => a.StartDateTime < toDate.Date.AddDays(1));
            }

            var list = await query
                .OrderByDescending(a => a.StartDateTime)
                .ToListAsync();

            if (!string.IsNullOrWhiteSpace(status))
            {
                var st = status.Trim().ToLower();
                list = list.Where(a =>
                    a.Status.ToString().ToLower().Contains(st) ||
                    AppointmentUiHelper.GetStatusText(a.Status).ToLower().Contains(st)).ToList();
            }

            var result = list.Select(a => new
            {
                a.Id,
                StartDateTime = a.StartDateTime.ToString("yyyy-MM-dd HH:mm"),
                EndDateTime = a.EndDateTime.ToString("yyyy-MM-dd HH:mm"),
                a.DurationMinutes,
                a.Price,
                Status = a.Status.ToString(),
                StatusLabel = AppointmentUiHelper.GetStatusText(a.Status),
                Clinic = a.Clinic?.Name,
                Pet = a.Pet == null ? null : new { a.Pet.Id, a.Pet.Name, a.Pet.Species },
                Service = a.Service?.Name,
                Veterinarian = a.Veterinarian?.User?.FullName,
                a.ExaminationNote
            });

            return Ok(new
            {
                scope,
                count = list.Count,
                data = result
            });
        }

        [HttpPost]
        [Authorize(Roles = Roles.Uye)]
        public async Task<IActionResult> Create([FromBody] CreateAppointmentApiRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = _userManager.GetUserId(User);
            var pet = await _context.Pets.FirstOrDefaultAsync(p => p.Id == request.PetId && p.OwnerId == userId);
            if (pet == null)
                return BadRequest(new { error = "Size ait geçerli bir evcil hayvan bulunamadı." });

            var clinic = await _context.Clinics.FirstOrDefaultAsync(c => c.Id == request.ClinicId && c.IsActive);
            if (clinic == null)
                return BadRequest(new { error = "Seçilen klinik aktif değil." });

            var service = await _context.Services
                .FirstOrDefaultAsync(s => s.Id == request.ServiceId && s.ClinicId == request.ClinicId && s.IsActive);
            if (service == null)
                return BadRequest(new { error = "Seçilen hizmet bu klinikte bulunamadı." });

            var vet = await _context.Veterinarians
                .Include(v => v.User)
                .Include(v => v.Availabilities)
                .Include(v => v.VeterinarianServices)
                .FirstOrDefaultAsync(v => v.Id == request.VeterinarianId && v.ClinicId == request.ClinicId && v.IsActive);

            if (vet == null || !vet.VeterinarianServices.Any(vs => vs.ServiceId == request.ServiceId))
                return BadRequest(new { error = "Seçilen hekim bu hizmeti vermemektedir." });

            var start = request.StartDateTime;
            var end = start.AddMinutes(service.DurationMinutes);

            if (start <= DateTime.Now)
                return BadRequest(new { error = "Geçmiş tarih/saat için randevu alınamaz." });

            if (start.TimeOfDay < clinic.OpeningTime || end.TimeOfDay > clinic.ClosingTime || end.Date != start.Date)
                return BadRequest(new { error = "Seçilen saat klinik çalışma saatleri dışında." });

            bool vetWorks = vet.Availabilities.Any(a =>
                a.DayOfWeek == start.DayOfWeek &&
                start.TimeOfDay >= a.StartTime &&
                end.TimeOfDay <= a.EndTime);

            if (!vetWorks)
                return Conflict(new { error = "Hekim seçilen gün ve saatte müsait değil." });

            var dayStart = start.Date;
            var dayEnd = dayStart.AddDays(1);

            var sameDay = await _context.Appointments
                .Where(a => a.StartDateTime >= dayStart && a.StartDateTime < dayEnd &&
                            (a.VeterinarianId == vet.Id || a.PetId == pet.Id))
                .ToListAsync();

            bool conflict = sameDay.Any(a =>
                AppointmentUiHelper.IsActiveForConflict(a.Status) &&
                start < a.EndDateTime &&
                end > a.StartDateTime);

            if (conflict)
                return Conflict(new { error = "Seçilen saatte hekim veya evcil hayvan için çakışan başka bir randevu bulunuyor." });

            var appointment = new Appointment
            {
                ClinicId = clinic.Id,
                PetId = pet.Id,
                ServiceId = service.Id,
                VeterinarianId = vet.Id,
                StartDateTime = start,
                EndDateTime = end,
                DurationMinutes = service.DurationMinutes,
                Price = service.Price,
                Status = AppointmentStatus.Bekliyor,
                CreatedAt = DateTime.Now
            };

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetAll), new { id = appointment.Id }, new
            {
                message = "Randevu talebi API üzerinden başarıyla oluşturuldu.",
                appointment = new
                {
                    appointment.Id,
                    Pet = pet.Name,
                    Clinic = clinic.Name,
                    Service = service.Name,
                    Veterinarian = vet.User?.FullName,
                    StartDateTime = appointment.StartDateTime.ToString("yyyy-MM-dd HH:mm"),
                    EndDateTime = appointment.EndDateTime.ToString("yyyy-MM-dd HH:mm"),
                    appointment.Price,
                    Status = appointment.Status.ToString()
                }
            });
        }
    }
}
