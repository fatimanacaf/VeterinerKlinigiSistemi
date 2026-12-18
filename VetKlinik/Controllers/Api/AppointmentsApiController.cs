using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.DTOs;
using VetKlinik.Models.ViewModels;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api
{
    public class CreateAppointmentApiRequest
    {
        [Required] public int PetId { get; set; }
        public int? ClinicId { get; set; }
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
        private readonly AppointmentService _appointmentService;

        public AppointmentsApiController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            AppointmentService appointmentService)
        {
            _context = context;
            _userManager = userManager;
            _appointmentService = appointmentService;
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

            var result = list.Select(a => new AppointmentSummaryDto
            {
                Id = a.Id,
                StartDateTime = a.StartDateTime.ToString("yyyy-MM-dd HH:mm"),
                EndDateTime = a.EndDateTime.ToString("yyyy-MM-dd HH:mm"),
                DurationMinutes = a.DurationMinutes,
                Price = a.Price,
                Status = a.Status.ToString(),
                StatusLabel = AppointmentUiHelper.GetStatusText(a.Status),
                Clinic = a.Clinic?.Name,
                PetId = a.Pet?.Id,
                PetName = a.Pet?.Name,
                PetSpecies = a.Pet?.Species,
                Service = a.Service?.Name,
                Veterinarian = a.Veterinarian?.User?.FullName,
                ExaminationNote = a.ExaminationNote
            }).ToList();

            return Ok(new
            {
                scope,
                count = result.Count,
                data = result
            });
        }

        [HttpPost]
        [Authorize(Roles = Roles.Uye)]
        public async Task<IActionResult> Create([FromBody] CreateAppointmentApiRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = _userManager.GetUserId(User) ?? string.Empty;
            var outcome = await _appointmentService.CreateAppointmentAsync(
                userId,
                request.PetId,
                request.ServiceId,
                request.VeterinarianId,
                request.StartDateTime,
                request.ClinicId);

            if (!outcome.Success)
                return StatusCode(outcome.StatusCode, new { error = outcome.Message });

            return CreatedAtAction(nameof(GetAll), new { id = outcome.Appointment!.Id }, new
            {
                message = outcome.Message,
                appointment = outcome.Appointment
            });
        }
    }
}
