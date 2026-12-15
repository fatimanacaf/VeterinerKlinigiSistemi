using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers
{
    public class AiAssistantController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly VetAiAssistantService _aiService;

        public AiAssistantController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            VetAiAssistantService aiService)
        {
            _context = context;
            _userManager = userManager;
            _aiService = aiService;
        }

        public async Task<IActionResult> Index()
        {
            var pets = new List<Pet>();
            if (User.Identity?.IsAuthenticated == true)
            {
                var userId = _userManager.GetUserId(User);
                var isStaff = User.IsInRole(Roles.Admin) || User.IsInRole(Roles.Veteriner);

                pets = isStaff
                    ? await _context.Pets.OrderBy(p => p.Name).Take(20).ToListAsync()
                    : await _context.Pets.Where(p => p.OwnerId == userId).OrderBy(p => p.Name).ToListAsync();
            }

            ViewBag.Pets = pets;
            var nextDay = DateTime.Today.AddDays(1);
            if (nextDay.DayOfWeek == DayOfWeek.Sunday) nextDay = nextDay.AddDays(1);
            ViewBag.DefaultDate = nextDay.ToString("yyyy-MM-dd");

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Ask([FromBody] AiAssistantRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Message))
                return BadRequest(new { error = "Lütfen bir soru veya belirti yazınız." });

            var userId = User.Identity?.IsAuthenticated == true ? _userManager.GetUserId(User) : null;
            var isStaff = User.IsInRole(Roles.Admin) || User.IsInRole(Roles.Veteriner);

            var result = await _aiService.AskAsync(request, userId, isStaff);
            return Ok(result);
        }
    }
}
