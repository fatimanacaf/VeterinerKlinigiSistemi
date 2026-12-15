using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;

namespace VetKlinik.Controllers.Api
{
    [ApiController]
    [Route("api/clinics")]
    public class ClinicsApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ClinicsApiController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? search = null)
        {
            var query = _context.Clinics
                .Where(c => c.IsActive)
                .Include(c => c.Services.Where(s => s.IsActive))
                .Include(c => c.Veterinarians.Where(v => v.IsActive))
                    .ThenInclude(v => v.User)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(c =>
                    c.Name.ToLower().Contains(term) ||
                    c.Address.ToLower().Contains(term) ||
                    (c.Description != null && c.Description.ToLower().Contains(term)));
            }

            var clinics = await query
                .OrderBy(c => c.Name)
                .ToListAsync();

            var result = clinics.Select(c => new
            {
                c.Id,
                c.Name,
                c.Address,
                c.Phone,
                c.Email,
                OpeningTime = c.OpeningTime.ToString(@"hh\:mm"),
                ClosingTime = c.ClosingTime.ToString(@"hh\:mm"),
                c.Description,
                ServiceCount = c.Services.Count,
                VeterinarianCount = c.Veterinarians.Count,
                Services = c.Services.OrderBy(s => s.Name).Select(s => new
                {
                    s.Id,
                    s.Name,
                    s.DurationMinutes,
                    s.Price
                }),
                Veterinarians = c.Veterinarians.Select(v => new
                {
                    v.Id,
                    FullName = v.User != null ? v.User.FullName : "Veteriner Hekim",
                    v.Specialty
                })
            });

            return Ok(new
            {
                count = clinics.Count,
                data = result
            });
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var clinic = await _context.Clinics
                .Where(c => c.Id == id && c.IsActive)
                .Include(c => c.Services.Where(s => s.IsActive))
                .Include(c => c.Veterinarians.Where(v => v.IsActive))
                    .ThenInclude(v => v.User)
                .FirstOrDefaultAsync();

            if (clinic == null)
                return NotFound(new { error = "Klinik bulunamadı." });

            return Ok(new
            {
                clinic.Id,
                clinic.Name,
                clinic.Address,
                clinic.Phone,
                clinic.Email,
                OpeningTime = clinic.OpeningTime.ToString(@"hh\:mm"),
                ClosingTime = clinic.ClosingTime.ToString(@"hh\:mm"),
                clinic.Description,
                Services = clinic.Services.OrderBy(s => s.Name).Select(s => new
                {
                    s.Id,
                    s.Name,
                    s.Description,
                    s.DurationMinutes,
                    s.Price
                }),
                Veterinarians = clinic.Veterinarians.Select(v => new
                {
                    v.Id,
                    FullName = v.User != null ? v.User.FullName : "Veteriner Hekim",
                    v.Specialty,
                    v.Bio
                })
            });
        }
    }
}
