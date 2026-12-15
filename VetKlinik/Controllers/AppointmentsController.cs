using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.Enums;
using VetKlinik.Models.ViewModels;

namespace VetKlinik.Controllers
{
    [Authorize(Roles = Roles.Uye)]
    public class AppointmentsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AppointmentsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private string GetCurrentUserId() => _userManager.GetUserId(User) ?? string.Empty;

        public async Task<IActionResult> Index(string filter = "all")
        {
            var userId = GetCurrentUserId();

            var all = await _context.Appointments
                .Include(a => a.Clinic)
                .Include(a => a.Pet)
                .Include(a => a.Service)
                .Include(a => a.Veterinarian).ThenInclude(v => v!.User)
                .Where(a => a.Pet!.OwnerId == userId)
                .OrderByDescending(a => a.StartDateTime)
                .ToListAsync();

            ViewBag.ActiveFilter = filter;
            ViewBag.TotalCount = all.Count;
            ViewBag.PendingCount = all.Count(a => a.Status == AppointmentStatus.Bekliyor);
            ViewBag.ApprovedCount = all.Count(a => a.Status == AppointmentStatus.Onaylandi);
            ViewBag.CompletedCount = all.Count(a => a.Status == AppointmentStatus.Tamamlandi);

            IEnumerable<Appointment> filtered = filter switch
            {
                "pending" => all.Where(a => a.Status == AppointmentStatus.Bekliyor),
                "approved" => all.Where(a => a.Status == AppointmentStatus.Onaylandi),
                "completed" => all.Where(a => a.Status == AppointmentStatus.Tamamlandi),
                "upcoming" => all.Where(a => a.StartDateTime >= DateTime.Now && AppointmentUiHelper.IsActiveForConflict(a.Status)),
                _ => all
            };

            return View(filtered.ToList());
        }

        [HttpGet]
        public async Task<IActionResult> Create(int? clinicId = null, int? petId = null)
        {
            var userId = GetCurrentUserId();
            var pets = await _context.Pets.Where(p => p.OwnerId == userId).OrderBy(p => p.Name).ToListAsync();
            var clinics = await _context.Clinics.Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync();

            var nextDay = DateTime.Today.AddDays(1);
            if (nextDay.DayOfWeek == DayOfWeek.Sunday) nextDay = nextDay.AddDays(1);

            var model = new AppointmentCreateViewModel
            {
                Pets = pets,
                Clinics = clinics,
                PetId = petId ?? pets.FirstOrDefault()?.Id ?? 0,
                ClinicId = clinicId ?? clinics.FirstOrDefault()?.Id ?? 0,
                AppointmentDate = nextDay
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AppointmentCreateViewModel model)
        {
            var userId = GetCurrentUserId();
            var pet = await _context.Pets.FirstOrDefaultAsync(p => p.Id == model.PetId && p.OwnerId == userId);
            if (pet == null)
                ModelState.AddModelError(nameof(model.PetId), "Geçerli bir evcil hayvan seçmelisiniz.");

            var clinic = await _context.Clinics.FirstOrDefaultAsync(c => c.Id == model.ClinicId && c.IsActive);
            if (clinic == null)
                ModelState.AddModelError(nameof(model.ClinicId), "Seçilen klinik aktif değil.");

            var service = await _context.Services
                .FirstOrDefaultAsync(s => s.Id == model.ServiceId && s.ClinicId == model.ClinicId && s.IsActive);
            if (service == null)
                ModelState.AddModelError(nameof(model.ServiceId), "Seçilen hizmet bu klinikte aktif değil.");

            var vet = await _context.Veterinarians
                .Include(v => v.User)
                .Include(v => v.Availabilities)
                .Include(v => v.VeterinarianServices)
                .FirstOrDefaultAsync(v => v.Id == model.VeterinarianId && v.ClinicId == model.ClinicId && v.IsActive);

            if (vet == null || !vet.VeterinarianServices.Any(vs => vs.ServiceId == model.ServiceId))
                ModelState.AddModelError(nameof(model.VeterinarianId), "Seçilen veteriner hekim bu hizmeti vermemektedir.");

            if (!TimeSpan.TryParseExact(model.SelectedTime, @"hh\:mm", CultureInfo.InvariantCulture, out var startTime))
                ModelState.AddModelError(nameof(model.SelectedTime), "Lütfen geçerli bir saat dilimi seçiniz.");

            if (ModelState.IsValid && clinic != null && service != null && vet != null && pet != null)
            {
                var startDateTime = model.AppointmentDate.Date.Add(startTime);
                var endDateTime = startDateTime.AddMinutes(service.DurationMinutes);

                if (startDateTime <= DateTime.Now)
                    ModelState.AddModelError(nameof(model.SelectedTime), "Geçmiş bir tarih veya saat için randevu alınamaz.");

                var endTime = endDateTime.TimeOfDay;
                bool withinClinicHours = startTime >= clinic.OpeningTime && endTime <= clinic.ClosingTime && endDateTime.Date == startDateTime.Date;
                if (!withinClinicHours)
                    ModelState.AddModelError(nameof(model.SelectedTime), "Seçilen saat kliniğin çalışma saatleri dışındadır.");

                bool withinVetAvailability = vet.Availabilities.Any(a =>
                    a.DayOfWeek == startDateTime.DayOfWeek &&
                    startTime >= a.StartTime &&
                    endTime <= a.EndTime);

                if (!withinVetAvailability)
                    ModelState.AddModelError(nameof(model.SelectedTime), "Veteriner hekim seçilen gün ve saatte müsait değildir.");

                var dayStart = startDateTime.Date;
                var dayEnd = dayStart.AddDays(1);

                var sameDayAppointments = await _context.Appointments
                    .Where(a => a.StartDateTime >= dayStart && a.StartDateTime < dayEnd &&
                                (a.VeterinarianId == vet.Id || a.PetId == pet.Id))
                    .ToListAsync();

                bool vetConflict = sameDayAppointments.Any(a =>
                    a.VeterinarianId == vet.Id &&
                    AppointmentUiHelper.IsActiveForConflict(a.Status) &&
                    startDateTime < a.EndDateTime &&
                    endDateTime > a.StartDateTime);

                if (vetConflict)
                    ModelState.AddModelError(nameof(model.SelectedTime), "Seçilen saatte veteriner hekimin başka bir randevusu bulunuyor.");

                bool petConflict = sameDayAppointments.Any(a =>
                    a.PetId == pet.Id &&
                    AppointmentUiHelper.IsActiveForConflict(a.Status) &&
                    startDateTime < a.EndDateTime &&
                    endDateTime > a.StartDateTime);

                if (petConflict)
                    ModelState.AddModelError(nameof(model.SelectedTime), $"'{pet.Name}' için aynı saat aralığında başka bir randevu zaten mevcut.");

                if (ModelState.IsValid)
                {
                    var appointment = new Appointment
                    {
                        ClinicId = clinic.Id,
                        PetId = pet.Id,
                        ServiceId = service.Id,
                        VeterinarianId = vet.Id,
                        StartDateTime = startDateTime,
                        EndDateTime = endDateTime,
                        DurationMinutes = service.DurationMinutes,
                        Price = service.Price,
                        Status = AppointmentStatus.Bekliyor,
                        CreatedAt = DateTime.Now
                    };

                    _context.Appointments.Add(appointment);
                    await _context.SaveChangesAsync();

                    TempData["Success"] = $"{pet.Name} için {startDateTime:dd.MM.yyyy HH:mm} tarihli randevu talebiniz oluşturuldu ve hekim onayına gönderildi.";
                    return RedirectToAction(nameof(Index));
                }
            }

            model.Pets = await _context.Pets.Where(p => p.OwnerId == userId).OrderBy(p => p.Name).ToListAsync();
            model.Clinics = await _context.Clinics.Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync();
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var userId = GetCurrentUserId();
            var appointment = await _context.Appointments
                .Include(a => a.Pet)
                .FirstOrDefaultAsync(a => a.Id == id && a.Pet!.OwnerId == userId);

            if (appointment == null) return NotFound();

            if (appointment.Status == AppointmentStatus.Tamamlandi)
            {
                TempData["Error"] = "Tamamlanmış bir randevu iptal edilemez.";
                return RedirectToAction(nameof(Index));
            }

            if (Enum.TryParse<AppointmentStatus>("IptalEdildi", true, out var cancelStatus) ||
                Enum.TryParse<AppointmentStatus>("Iptal", true, out cancelStatus))
            {
                appointment.Status = cancelStatus;
            }
            else
            {
                _context.Appointments.Remove(appointment);
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Randevu başarıyla iptal edildi.";
            return RedirectToAction(nameof(Index));
        }

        // ================= CANLI AJAX ENDPOINT'LERI =================

        [HttpGet]
        public async Task<IActionResult> GetServicesByClinic(int clinicId)
        {
            var services = await _context.Services
                .Where(s => s.ClinicId == clinicId && s.IsActive)
                .OrderBy(s => s.Name)
                .Select(s => new
                {
                    id = s.Id,
                    name = s.Name,
                    durationMinutes = s.DurationMinutes,
                    price = s.Price,
                    description = s.Description
                })
                .ToListAsync();

            return Json(services);
        }

        [HttpGet]
        public async Task<IActionResult> GetVetsByService(int clinicId, int serviceId)
        {
            var vets = await _context.Veterinarians
                .Include(v => v.User)
                .Where(v => v.ClinicId == clinicId && v.IsActive && v.VeterinarianServices.Any(vs => vs.ServiceId == serviceId))
                .OrderBy(v => v.User!.FullName)
                .Select(v => new
                {
                    id = v.Id,
                    fullName = v.User != null ? v.User.FullName : "Veteriner Hekim",
                    specialty = v.Specialty
                })
                .ToListAsync();

            return Json(vets);
        }

        [HttpGet]
        public async Task<IActionResult> GetAvailableSlots(int clinicId, int serviceId, int veterinarianId, int petId, string date)
        {
            if (!DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var selectedDate))
                return Json(new { slots = Array.Empty<object>(), message = "Geçersiz tarih formatı." });

            if (selectedDate.Date < DateTime.Today)
                return Json(new { slots = Array.Empty<object>(), message = "Geçmiş tarihler için randevu alınamaz." });

            var clinic = await _context.Clinics.FirstOrDefaultAsync(c => c.Id == clinicId && c.IsActive);
            var service = await _context.Services.FirstOrDefaultAsync(s => s.Id == serviceId && s.ClinicId == clinicId && s.IsActive);
            var vet = await _context.Veterinarians
                .Include(v => v.Availabilities)
                .FirstOrDefaultAsync(v => v.Id == veterinarianId && v.ClinicId == clinicId && v.IsActive);

            if (clinic == null || service == null || vet == null)
                return Json(new { slots = Array.Empty<object>(), message = "Lütfen geçerli klinik, hizmet ve hekim seçiniz." });

            var dayAvailabilities = vet.Availabilities
                .Where(a => a.DayOfWeek == selectedDate.DayOfWeek)
                .OrderBy(a => a.StartTime)
                .ToList();

            if (!dayAvailabilities.Any())
                return Json(new { slots = Array.Empty<object>(), message = "Seçilen hekim bu gün izinli / çalışmamaktadır. Başka bir gün seçebilirsiniz." });

            var dayStart = selectedDate.Date;
            var dayEnd = dayStart.AddDays(1);

            var existingAppointments = await _context.Appointments
                .Where(a => a.StartDateTime >= dayStart && a.StartDateTime < dayEnd &&
                            (a.VeterinarianId == veterinarianId || (petId > 0 && a.PetId == petId)))
                .ToListAsync();

            var activeAppointments = existingAppointments
                .Where(a => AppointmentUiHelper.IsActiveForConflict(a.Status))
                .ToList();

            var slots = new List<object>();
            var step = TimeSpan.FromMinutes(30);
            var duration = TimeSpan.FromMinutes(service.DurationMinutes);
            var minAllowedTime = DateTime.Now.AddMinutes(15);

            foreach (var window in dayAvailabilities)
            {
                var start = window.StartTime < clinic.OpeningTime ? clinic.OpeningTime : window.StartTime;
                var end = window.EndTime > clinic.ClosingTime ? clinic.ClosingTime : window.EndTime;

                for (var t = start; t.Add(duration) <= end; t = t.Add(step))
                {
                    var slotStart = selectedDate.Date.Add(t);
                    var slotEnd = slotStart.Add(duration);

                    if (slotStart <= minAllowedTime)
                        continue;

                    bool vetBusy = activeAppointments.Any(a =>
                        a.VeterinarianId == veterinarianId &&
                        slotStart < a.EndDateTime &&
                        slotEnd > a.StartDateTime);

                    bool petBusy = petId > 0 && activeAppointments.Any(a =>
                        a.PetId == petId &&
                        slotStart < a.EndDateTime &&
                        slotEnd > a.StartDateTime);

                    slots.Add(new
                    {
                        time = t.ToString(@"hh\:mm"),
                        endTime = t.Add(duration).ToString(@"hh\:mm"),
                        available = !vetBusy && !petBusy,
                        reason = vetBusy ? "Hekim Dolu" : petBusy ? "Hayvan Çakışması" : "Müsait"
                    });
                }
            }

            if (!slots.Any())
                return Json(new { slots = Array.Empty<object>(), message = "Bu tarih için uygun saat dilimi kalmadı. Lütfen başka bir gün seçin." });

            return Json(new { slots, message = string.Empty });
        }
    }
}
