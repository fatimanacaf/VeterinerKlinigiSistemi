using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.ViewModels;

namespace VetKlinik.Controllers
{
    [Authorize(Roles = Roles.Uye)]
    public class PetsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;

        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

        public PetsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
            _env = env;
        }

        private string GetCurrentUserId() => _userManager.GetUserId(User) ?? string.Empty;

        public async Task<IActionResult> Index()
        {
            var userId = GetCurrentUserId();

            var pets = await _context.Pets
                .Where(p => p.OwnerId == userId)
                .Include(p => p.Vaccinations)
                .Include(p => p.Appointments)
                .OrderBy(p => p.Name)
                .ToListAsync();

            var today = DateTime.Today;
            var allVaccines = pets.SelectMany(p => p.Vaccinations).Where(v => v.NextDueDate.HasValue).ToList();

            ViewBag.OverdueCount = allVaccines.Count(v => v.NextDueDate!.Value.Date < today);
            ViewBag.DueSoonCount = allVaccines.Count(v => v.NextDueDate!.Value.Date >= today && v.NextDueDate!.Value.Date <= today.AddDays(30));

            return View(pets);
        }

        public async Task<IActionResult> Details(int id)
        {
            var userId = GetCurrentUserId();

            var pet = await _context.Pets
                .Include(p => p.Vaccinations)
                .Include(p => p.Appointments).ThenInclude(a => a.Clinic)
                .Include(p => p.Appointments).ThenInclude(a => a.Service)
                .Include(p => p.Appointments).ThenInclude(a => a.Veterinarian).ThenInclude(v => v!.User)
                .FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == userId);

            if (pet == null) return NotFound();

            var model = new PetDetailsViewModel
            {
                Pet = pet,
                Vaccinations = pet.Vaccinations
                    .OrderByDescending(v => v.DateAdministered)
                    .ToList(),
                Appointments = pet.Appointments
                    .OrderByDescending(a => a.StartDateTime)
                    .ToList()
            };

            return View(model);
        }

        public async Task<IActionResult> VaccineCalendar()
        {
            var userId = GetCurrentUserId();
            var today = DateTime.Today;

            var pets = await _context.Pets
                .Where(p => p.OwnerId == userId)
                .OrderBy(p => p.Name)
                .ToListAsync();

            var vaccines = await _context.Vaccinations
                .Include(v => v.Pet)
                .Where(v => v.Pet!.OwnerId == userId)
                .OrderBy(v => v.NextDueDate ?? DateTime.MaxValue)
                .ThenByDescending(v => v.DateAdministered)
                .ToListAsync();

            var model = new VaccineCalendarViewModel
            {
                Pets = pets,
                Overdue = vaccines.Where(v => v.NextDueDate.HasValue && v.NextDueDate.Value.Date < today).ToList(),
                DueSoon = vaccines.Where(v => v.NextDueDate.HasValue && v.NextDueDate.Value.Date >= today && v.NextDueDate.Value.Date <= today.AddDays(30)).ToList(),
                UpcomingOrCompleted = vaccines.Where(v => !v.NextDueDate.HasValue || v.NextDueDate.Value.Date > today.AddDays(30)).ToList()
            };

            return View(model);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new PetFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PetFormViewModel model)
        {
            if (model.BirthDate.Date > DateTime.Today)
                ModelState.AddModelError(nameof(model.BirthDate), "Doğum tarihi bugünden ileri bir tarih olamaz.");

            if (!TryParseWeight(model.WeightKgInput, out var weight))
                ModelState.AddModelError(nameof(model.WeightKgInput), "Kilo 0.1 ile 200 kg arasında geçerli bir sayı olmalıdır.");

            var photoError = ValidatePhoto(model.PhotoFile);
            if (photoError != null)
                ModelState.AddModelError(nameof(model.PhotoFile), photoError);

            if (!ModelState.IsValid)
                return View(model);

            string? photoUrl = await SavePhotoAsync(model.PhotoFile);

            var pet = new Pet
            {
                OwnerId = GetCurrentUserId(),
                Name = model.Name.Trim(),
                Species = model.Species.Trim(),
                Breed = model.Breed.Trim(),
                BirthDate = model.BirthDate.Date,
                WeightKg = weight,
                Notes = model.Notes?.Trim(),
                PhotoUrl = photoUrl
            };

            _context.Pets.Add(pet);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"'{pet.Name}' profili başarıyla oluşturuldu.";
            return RedirectToAction(nameof(Details), new { id = pet.Id });
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var userId = GetCurrentUserId();
            var pet = await _context.Pets.FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == userId);
            if (pet == null) return NotFound();

            var model = new PetFormViewModel
            {
                Id = pet.Id,
                Name = pet.Name,
                Species = pet.Species,
                Breed = pet.Breed,
                BirthDate = pet.BirthDate,
                WeightKgInput = pet.WeightKg.ToString("0.##", CultureInfo.InvariantCulture),
                Notes = pet.Notes,
                ExistingPhotoUrl = pet.PhotoUrl
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, PetFormViewModel model)
        {
            if (id != model.Id) return BadRequest();

            var userId = GetCurrentUserId();
            var pet = await _context.Pets.FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == userId);
            if (pet == null) return NotFound();

            if (model.BirthDate.Date > DateTime.Today)
                ModelState.AddModelError(nameof(model.BirthDate), "Doğum tarihi bugünden ileri bir tarih olamaz.");

            if (!TryParseWeight(model.WeightKgInput, out var weight))
                ModelState.AddModelError(nameof(model.WeightKgInput), "Kilo 0.1 ile 200 kg arasında geçerli bir sayı olmalıdır.");

            var photoError = ValidatePhoto(model.PhotoFile);
            if (photoError != null)
                ModelState.AddModelError(nameof(model.PhotoFile), photoError);

            if (!ModelState.IsValid)
            {
                model.ExistingPhotoUrl = pet.PhotoUrl;
                return View(model);
            }

            if (model.PhotoFile != null)
            {
                DeletePhotoFile(pet.PhotoUrl);
                pet.PhotoUrl = await SavePhotoAsync(model.PhotoFile);
            }

            pet.Name = model.Name.Trim();
            pet.Species = model.Species.Trim();
            pet.Breed = model.Breed.Trim();
            pet.BirthDate = model.BirthDate.Date;
            pet.WeightKg = weight;
            pet.Notes = model.Notes?.Trim();

            await _context.SaveChangesAsync();

            TempData["Success"] = $"'{pet.Name}' bilgileri güncellendi.";
            return RedirectToAction(nameof(Details), new { id = pet.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = GetCurrentUserId();
            var pet = await _context.Pets.FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == userId);
            if (pet == null) return NotFound();

            DeletePhotoFile(pet.PhotoUrl);
            _context.Pets.Remove(pet);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"'{pet.Name}' kaydı silindi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddVaccination(
            int petId,
            string vaccineName,
            DateTime dateAdministered,
            DateTime? nextDueDate,
            string? notes,
            string? returnTo = null)
        {
            var userId = GetCurrentUserId();
            var pet = await _context.Pets.FirstOrDefaultAsync(p => p.Id == petId && p.OwnerId == userId);
            if (pet == null) return NotFound();

            if (string.IsNullOrWhiteSpace(vaccineName))
            {
                TempData["Error"] = "Aşı adı boş bırakılamaz.";
                return RedirectAfterVaccine(petId, returnTo);
            }

            if (nextDueDate.HasValue && nextDueDate.Value.Date < dateAdministered.Date)
            {
                TempData["Error"] = "Bir sonraki doz tarihi, yapıldığı tarihten önce olamaz.";
                return RedirectAfterVaccine(petId, returnTo);
            }

            _context.Vaccinations.Add(new Vaccination
            {
                PetId = pet.Id,
                VaccineName = vaccineName.Trim(),
                DateAdministered = dateAdministered.Date,
                NextDueDate = nextDueDate?.Date,
                Notes = notes?.Trim()
            });

            await _context.SaveChangesAsync();
            TempData["Success"] = $"'{pet.Name}' için '{vaccineName.Trim()}' aşısı kaydedildi.";
            return RedirectAfterVaccine(petId, returnTo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteVaccination(int id, int petId, string? returnTo = null)
        {
            var userId = GetCurrentUserId();
            var vaccine = await _context.Vaccinations
                .Include(v => v.Pet)
                .FirstOrDefaultAsync(v => v.Id == id && v.PetId == petId && v.Pet!.OwnerId == userId);

            if (vaccine != null)
            {
                _context.Vaccinations.Remove(vaccine);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"'{vaccine.VaccineName}' aşı kaydı silindi.";
            }

            return RedirectAfterVaccine(petId, returnTo);
        }

        private IActionResult RedirectAfterVaccine(int petId, string? returnTo)
        {
            if (string.Equals(returnTo, "calendar", StringComparison.OrdinalIgnoreCase))
                return RedirectToAction(nameof(VaccineCalendar));

            return RedirectToAction(nameof(Details), new { id = petId });
        }

        private static bool TryParseWeight(string? raw, out double weight)
        {
            weight = 0;
            if (string.IsNullOrWhiteSpace(raw)) return false;
            var normalized = raw.Trim().Replace(',', '.');
            return double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out weight)
                   && weight >= 0.1 && weight <= 200;
        }

        private static string? ValidatePhoto(IFormFile? file)
        {
            if (file == null || file.Length == 0) return null;
            if (file.Length > 5 * 1024 * 1024) return "Fotoğraf boyutu en fazla 5 MB olabilir.";

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext))
                return "Sadece JPG, PNG veya WEBP formatında fotoğraf yükleyebilirsiniz.";

            return null;
        }

        private async Task<string?> SavePhotoAsync(IFormFile? file)
        {
            if (file == null || file.Length == 0) return null;

            var uploadsDir = Path.Combine(_env.WebRootPath, "uploads", "pets");
            Directory.CreateDirectory(uploadsDir);

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            var fileName = $"{Guid.NewGuid():N}{ext}";
            var fullPath = Path.Combine(uploadsDir, fileName);

            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            return $"/uploads/pets/{fileName}";
        }

        private void DeletePhotoFile(string? photoUrl)
        {
            if (string.IsNullOrWhiteSpace(photoUrl) || !photoUrl.StartsWith("/uploads/pets/"))
                return;

            var relative = photoUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            var fullPath = Path.Combine(_env.WebRootPath, relative);
            if (System.IO.File.Exists(fullPath))
                System.IO.File.Delete(fullPath);
        }
    }
}
