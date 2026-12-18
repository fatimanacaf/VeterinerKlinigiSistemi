using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models.DTOs;
using VetKlinik.Models.Enums;
using VetKlinik.Models.ViewModels;

namespace VetKlinik.Controllers.Api
{
    [ApiController]
    [Route("api/reports")]
    [Authorize(Roles = Roles.Admin + "," + Roles.Veteriner)]
    public class ReportsApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ReportsApiController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Ornek: GET /api/reports/services?clinicId=1&from=2026-12-01&to=2026-12-31
        [HttpGet("services")]
        public async Task<IActionResult> GetServiceRevenueReport(
            [FromQuery] int? clinicId = null,
            [FromQuery] string? from = null,
            [FromQuery] string? to = null)
        {
            var query = _context.Appointments
                .Include(a => a.Service)
                .Include(a => a.Clinic)
                .AsQueryable();

            if (clinicId.HasValue)
                query = query.Where(a => a.ClinicId == clinicId.Value);

            if (!string.IsNullOrWhiteSpace(from))
            {
                if (!DateTime.TryParseExact(from, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fromDate))
                    return BadRequest(new { error = "Başlangıç tarihi yyyy-MM-dd formatında olmalıdır." });
                query = query.Where(a => a.StartDateTime >= fromDate.Date);
            }

            if (!string.IsNullOrWhiteSpace(to))
            {
                if (!DateTime.TryParseExact(to, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var toDate))
                    return BadRequest(new { error = "Bitiş tarihi yyyy-MM-dd formatında olmalıdır." });
                query = query.Where(a => a.StartDateTime < toDate.Date.AddDays(1));
            }

            var items = await query.ToListAsync();

            var report = items
                .Where(a => a.Service != null)
                .GroupBy(a => new
                {
                    a.ServiceId,
                    ServiceName = a.Service!.Name,
                    a.ClinicId,
                    ClinicName = a.Clinic?.Name ?? "-"
                })
                .Select(g => new ServiceReportItemDto
                {
                    ServiceId = g.Key.ServiceId,
                    ServiceName = g.Key.ServiceName,
                    ClinicId = g.Key.ClinicId,
                    ClinicName = g.Key.ClinicName,
                    AppointmentCount = g.Count(),
                    ActiveCount = g.Count(x => AppointmentUiHelper.IsActiveForConflict(x.Status)),
                    CompletedCount = g.Count(x => x.Status == AppointmentStatus.Tamamlandi),
                    ProjectedRevenue = g.Where(x => x.Status == AppointmentStatus.Onaylandi || x.Status == AppointmentStatus.Tamamlandi).Sum(x => x.Price),
                    CompletedRevenue = g.Where(x => x.Status == AppointmentStatus.Tamamlandi).Sum(x => x.Price)
                })
                .OrderByDescending(r => r.ProjectedRevenue)
                .ThenByDescending(r => r.AppointmentCount)
                .ToList();

            return Ok(new
            {
                count = report.Count,
                totalAppointments = items.Count,
                totalProjectedRevenue = report.Sum(r => r.ProjectedRevenue),
                totalCompletedRevenue = report.Sum(r => r.CompletedRevenue),
                data = report
            });
        }
    }
}
