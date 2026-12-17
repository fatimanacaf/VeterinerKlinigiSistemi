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
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public ProfileController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager)
        {
            _context = context;
            _userManager = userManager;
            _signInManager = signInManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var model = await BuildViewModelAsync(user);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile([Bind(Prefix = "Profile")] ProfileUpdateInput input)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                var invalidModel = await BuildViewModelAsync(user);
                invalidModel.Profile = input;
                return View(nameof(Index), invalidModel);
            }

            user.FullName = input.FullName.Trim();
            user.PhoneNumber = string.IsNullOrWhiteSpace(input.PhoneNumber) ? null : input.PhoneNumber.Trim();

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                foreach (var err in result.Errors)
                    ModelState.AddModelError(string.Empty, err.Description);

                var errModel = await BuildViewModelAsync(user);
                errModel.Profile = input;
                return View(nameof(Index), errModel);
            }

            await _signInManager.RefreshSignInAsync(user);
            TempData["Success"] = "Profil bilgileriniz güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword([Bind(Prefix = "Password")] PasswordChangeInput input)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                var invalidModel = await BuildViewModelAsync(user);
                return View(nameof(Index), invalidModel);
            }

            var result = await _userManager.ChangePasswordAsync(user, input.CurrentPassword, input.NewPassword);
            if (!result.Succeeded)
            {
                foreach (var err in result.Errors)
                    ModelState.AddModelError(string.Empty, err.Description);

                var errModel = await BuildViewModelAsync(user);
                return View(nameof(Index), errModel);
            }

            await _signInManager.RefreshSignInAsync(user);
            TempData["Success"] = "Şifreniz başarıyla değiştirildi.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<ProfilePageViewModel> BuildViewModelAsync(ApplicationUser user)
        {
            var model = new ProfilePageViewModel
            {
                Email = user.Email ?? user.UserName ?? string.Empty,
                Profile = new ProfileUpdateInput
                {
                    FullName = user.FullName,
                    PhoneNumber = user.PhoneNumber
                }
            };

            var today = DateTime.Today;

            if (User.IsInRole(Roles.Admin))
            {
                model.RoleLabel = "Admin";
                model.RoleBadgeClass = "vet-role-badge-admin";
                model.SecondaryInfo = "Platform Genel Yöneticisi";
                model.Stats.Add(new ProfileStatCard
                {
                    Label = "Aktif Klinik",
                    Value = (await _context.Clinics.CountAsync(c => c.IsActive)).ToString(),
                    Icon = "bi-buildings",
                    BgColor = "#f0fdfa",
                    TextColor = "#0f766e"
                });
                model.Stats.Add(new ProfileStatCard
                {
                    Label = "Veteriner Hekim",
                    Value = (await _context.Veterinarians.CountAsync(v => v.IsActive)).ToString(),
                    Icon = "bi-person-badge",
                    BgColor = "#e0f2fe",
                    TextColor = "#0284c7"
                });
                model.Stats.Add(new ProfileStatCard
                {
                    Label = "Onay Bekleyen",
                    Value = (await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Bekliyor)).ToString(),
                    Icon = "bi-hourglass-split",
                    BgColor = "#fef3c7",
                    TextColor = "#d97706"
                });
            }
            else if (User.IsInRole(Roles.Veteriner))
            {
                model.RoleLabel = "Veteriner";
                model.RoleBadgeClass = "vet-role-badge-vet";

                var vet = await _context.Veterinarians
                    .Include(v => v.Clinic)
                    .FirstOrDefaultAsync(v => v.UserId == user.Id);

                model.SecondaryInfo = vet != null ? $"{vet.Clinic?.Name} • {vet.Specialty}" : "Veteriner Hekim";

                if (vet != null)
                {
                    var vetApps = await _context.Appointments
                        .Where(a => a.VeterinarianId == vet.Id)
                        .ToListAsync();

                    model.Stats.Add(new ProfileStatCard
                    {
                        Label = "Bugünkü Randevu",
                        Value = vetApps.Count(a => a.StartDateTime.Date == today && AppointmentUiHelper.IsActiveForConflict(a.Status)).ToString(),
                        Icon = "bi-calendar-event",
                        BgColor = "#f0fdfa",
                        TextColor = "#0f766e"
                    });
                    model.Stats.Add(new ProfileStatCard
                    {
                        Label = "Onay Bekleyen",
                        Value = vetApps.Count(a => a.Status == AppointmentStatus.Bekliyor).ToString(),
                        Icon = "bi-hourglass-split",
                        BgColor = "#fef3c7",
                        TextColor = "#d97706"
                    });
                    model.Stats.Add(new ProfileStatCard
                    {
                        Label = "Tamamlanan",
                        Value = vetApps.Count(a => a.Status == AppointmentStatus.Tamamlandi).ToString(),
                        Icon = "bi-clipboard2-check",
                        BgColor = "#ede9fe",
                        TextColor = "#7c3aed"
                    });
                }
            }
            else
            {
                model.RoleLabel = "Üye";
                model.RoleBadgeClass = "vet-role-badge-member";
                model.SecondaryInfo = "Evcil Hayvan Sahibi";

                var petIds = await _context.Pets
                    .Where(p => p.OwnerId == user.Id)
                    .Select(p => p.Id)
                    .ToListAsync();

                var upcomingApps = await _context.Appointments
                    .Where(a => petIds.Contains(a.PetId) && a.StartDateTime >= DateTime.Now)
                    .ToListAsync();

                var upcomingVaxCount = await _context.Vaccinations
                    .CountAsync(v => petIds.Contains(v.PetId) &&
                                     v.NextDueDate.HasValue &&
                                     v.NextDueDate.Value.Date <= today.AddDays(30));

                model.Stats.Add(new ProfileStatCard
                {
                    Label = "Evcil Hayvanım",
                    Value = petIds.Count.ToString(),
                    Icon = "bi-heart-fill",
                    BgColor = "#fef3c7",
                    TextColor = "#d97706"
                });
                model.Stats.Add(new ProfileStatCard
                {
                    Label = "Yaklaşan Randevu",
                    Value = upcomingApps.Count(a => AppointmentUiHelper.IsActiveForConflict(a.Status)).ToString(),
                    Icon = "bi-calendar2-check",
                    BgColor = "#f0fdfa",
                    TextColor = "#0f766e"
                });
                model.Stats.Add(new ProfileStatCard
                {
                    Label = "Yaklaşan / Geciken Aşı",
                    Value = upcomingVaxCount.ToString(),
                    Icon = "bi-shield-plus",
                    BgColor = "#fee2e2",
                    TextColor = "#dc2626"
                });
            }

            return model;
        }
    }
}
