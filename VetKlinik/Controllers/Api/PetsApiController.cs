using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.ViewModels;

namespace VetKlinik.Controllers.Api
{
    [ApiController]
    [Route("api/pets")]
    [Authorize]
    public class PetsApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public PetsApiController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? species = null, [FromQuery] string? search = null)
        {
            var userId = _userManager.GetUserId(User);
            var isStaff = User.IsInRole(Roles.Admin) || User.IsInRole(Roles.Veteriner);

            var query = _context.Pets
                .Include(p => p.Vaccinations)
                .AsQueryable();

            if (!isStaff)
                query = query.Where(p => p.OwnerId == userId);

            if (!string.IsNullOrWhiteSpace(species))
            {
                var sp = species.Trim().ToLower();
                query = query.Where(p => p.Species.ToLower().Contains(sp));
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(p => p.Name.ToLower().Contains(term) || p.Breed.ToLower().Contains(term));
            }

            var pets = await query.OrderBy(p => p.Name).ToListAsync();
            var today = DateTime.Today;

            var result = pets.Select(p =>
            {
                var nextVax = p.Vaccinations
                    .Where(v => v.NextDueDate.HasValue)
                    .OrderBy(v => v.NextDueDate!.Value)
                    .FirstOrDefault();

                return new
                {
                    p.Id,
                    p.Name,
                    p.Species,
                    p.Breed,
                    BirthDate = p.BirthDate.ToString("yyyy-MM-dd"),
                    Age = PetUiHelper.GetAgeText(p.BirthDate),
                    p.WeightKg,
                    p.Notes,
                    VaccinationCount = p.Vaccinations.Count,
                    NextVaccination = nextVax == null ? null : new
                    {
                        nextVax.VaccineName,
                        NextDueDate = nextVax.NextDueDate!.Value.ToString("yyyy-MM-dd"),
                        DaysRemaining = (nextVax.NextDueDate.Value.Date - today).Days
                    }
                };
            });

            return Ok(new
            {
                scope = isStaff ? "all" : "mine",
                count = pets.Count,
                data = result
            });
        }

        [HttpGet("{id:int}/vaccinations")]
        public async Task<IActionResult> GetVaccinations(int id)
        {
            var userId = _userManager.GetUserId(User);
            var isStaff = User.IsInRole(Roles.Admin) || User.IsInRole(Roles.Veteriner);

            var pet = await _context.Pets
                .Include(p => p.Vaccinations)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (pet == null)
                return NotFound(new { error = "Evcil hayvan bulunamadı." });

            if (!isStaff && pet.OwnerId != userId)
                return Forbid();

            var today = DateTime.Today;
            var vaccinations = pet.Vaccinations
                .OrderBy(v => v.NextDueDate ?? DateTime.MaxValue)
                .Select(v =>
                {
                    int? days = v.NextDueDate.HasValue ? (v.NextDueDate.Value.Date - today).Days : null;
                    string status = days == null ? "Tekrar Yok"
                        : days < 0 ? "Gecikmiş"
                        : days <= 30 ? "Yaklaşıyor"
                        : "Güncel";

                    return new
                    {
                        v.Id,
                        v.VaccineName,
                        DateAdministered = v.DateAdministered.ToString("yyyy-MM-dd"),
                        NextDueDate = v.NextDueDate?.ToString("yyyy-MM-dd"),
                        DaysRemaining = days,
                        Status = status,
                        v.Notes
                    };
                });

            return Ok(new
            {
                petId = pet.Id,
                petName = pet.Name,
                species = pet.Species,
                vaccinations
            });
        }
    }
}
