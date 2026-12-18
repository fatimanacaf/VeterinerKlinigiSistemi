using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.DTOs;
using VetKlinik.Models.Enums;
using VetKlinik.Models.ViewModels;

namespace VetKlinik.Services
{
    public class AppointmentService
    {
        private readonly ApplicationDbContext _context;

        public AppointmentService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<(bool Found, string? Error, AvailableSlotsResponseDto? Data)> GetVetAvailableSlotsAsync(
            int veterinarianId,
            DateTime date,
            int? serviceId = null)
        {
            var vet = await _context.Veterinarians
                .Include(v => v.User)
                .Include(v => v.Clinic)
                .Include(v => v.Availabilities)
                .FirstOrDefaultAsync(v => v.Id == veterinarianId && v.IsActive);

            if (vet == null || vet.Clinic == null || !vet.Clinic.IsActive)
                return (false, "Veteriner hekim bulunamadı.", null);

            int durationMinutes = 30;
            string serviceName = "Standart Muayene (30 dk)";

            if (serviceId.HasValue)
            {
                var service = await _context.Services
                    .FirstOrDefaultAsync(s => s.Id == serviceId.Value && s.ClinicId == vet.ClinicId && s.IsActive);

                if (service == null)
                    return (true, "Seçilen hizmet bu klinikte bulunamadı.", null);

                durationMinutes = service.DurationMinutes;
                serviceName = service.Name;
            }

            var windows = vet.Availabilities
                .Where(a => a.DayOfWeek == date.DayOfWeek)
                .OrderBy(a => a.StartTime)
                .ToList();

            var dayStart = date.Date;
            var dayEnd = dayStart.AddDays(1);

            var appointments = (await _context.Appointments
                .Where(a => a.VeterinarianId == vet.Id && a.StartDateTime >= dayStart && a.StartDateTime < dayEnd)
                .ToListAsync())
                .Where(a => AppointmentUiHelper.IsActiveForConflict(a.Status))
                .ToList();

            var step = TimeSpan.FromMinutes(30);
            var duration = TimeSpan.FromMinutes(durationMinutes);
            var slots = new List<AvailableSlotDto>();

            foreach (var w in windows)
            {
                var start = w.StartTime < vet.Clinic.OpeningTime ? vet.Clinic.OpeningTime : w.StartTime;
                var end = w.EndTime > vet.Clinic.ClosingTime ? vet.Clinic.ClosingTime : w.EndTime;

                for (var t = start; t.Add(duration) <= end; t = t.Add(step))
                {
                    var slotStart = date.Date.Add(t);
                    var slotEnd = slotStart.Add(duration);

                    if (slotStart <= DateTime.Now) continue;

                    bool busy = appointments.Any(a => slotStart < a.EndDateTime && slotEnd > a.StartDateTime);
                    if (!busy)
                    {
                        slots.Add(new AvailableSlotDto
                        {
                            Start = t.ToString(@"hh\:mm"),
                            End = t.Add(duration).ToString(@"hh\:mm")
                        });
                    }
                }
            }

            return (true, null, new AvailableSlotsResponseDto
            {
                VeterinarianId = vet.Id,
                VeterinarianName = vet.User?.FullName ?? "Veteriner Hekim",
                ClinicId = vet.ClinicId,
                ClinicName = vet.Clinic.Name,
                Service = serviceName,
                DurationMinutes = durationMinutes,
                Date = date.ToString("yyyy-MM-dd"),
                AvailableCount = slots.Count,
                Slots = slots
            });
        }

        public async Task<(bool Found, string? Error, List<AvailableSlotsResponseDto> Data)> FindAvailableSlotsByServiceAsync(
            int serviceId,
            DateTime date)
        {
            var service = await _context.Services
                .Include(s => s.Clinic)
                .Include(s => s.VeterinarianServices)
                    .ThenInclude(vs => vs.Veterinarian)
                .FirstOrDefaultAsync(s => s.Id == serviceId && s.IsActive && s.Clinic != null && s.Clinic.IsActive);

            if (service == null)
                return (false, $"ID={serviceId} olan aktif hizmet bulunamadı.", new List<AvailableSlotsResponseDto>());

            var vetIds = service.VeterinarianServices
                .Where(vs => vs.Veterinarian != null && vs.Veterinarian.IsActive)
                .Select(vs => vs.VeterinarianId)
                .Distinct()
                .ToList();

            var results = new List<AvailableSlotsResponseDto>();
            foreach (var vid in vetIds)
            {
                var (_, _, dto) = await GetVetAvailableSlotsAsync(vid, date, service.Id);
                if (dto != null)
                    results.Add(dto);
            }

            return (true, null, results);
        }

        public async Task<AppointmentOperationResult> CreateAppointmentAsync(
            string ownerUserId,
            int petId,
            int serviceId,
            int veterinarianId,
            DateTime startDateTime,
            int? clinicId = null)
        {
            if (string.IsNullOrEmpty(ownerUserId))
            {
                return new AppointmentOperationResult
                {
                    StatusCode = 401,
                    Success = false,
                    Message = "Randevu oluşturmak için oturum açmanız gerekiyor."
                };
            }

            var pet = await _context.Pets.FirstOrDefaultAsync(p => p.Id == petId);
            if (pet == null)
            {
                return new AppointmentOperationResult
                {
                    StatusCode = 404,
                    Success = false,
                    Message = $"ID={petId} olan evcil hayvan bulunamadı."
                };
            }

            if (pet.OwnerId != ownerUserId)
            {
                return new AppointmentOperationResult
                {
                    StatusCode = 403,
                    Success = false,
                    Message = "Yalnızca kendi evcil hayvanınız için randevu oluşturabilirsiniz."
                };
            }

            var service = await _context.Services
                .Include(s => s.Clinic)
                .FirstOrDefaultAsync(s => s.Id == serviceId && s.IsActive);

            if (service == null || service.Clinic == null || !service.Clinic.IsActive)
            {
                return new AppointmentOperationResult
                {
                    StatusCode = 400,
                    Success = false,
                    Message = "Seçilen hizmet veya klinik aktif değil."
                };
            }

            if (clinicId.HasValue && service.ClinicId != clinicId.Value)
            {
                return new AppointmentOperationResult
                {
                    StatusCode = 400,
                    Success = false,
                    Message = "Seçilen hizmet belirtilen kliniğe ait değil."
                };
            }

            var vet = await _context.Veterinarians
                .Include(v => v.User)
                .Include(v => v.Availabilities)
                .Include(v => v.VeterinarianServices)
                .FirstOrDefaultAsync(v => v.Id == veterinarianId && v.ClinicId == service.ClinicId && v.IsActive);

            if (vet == null)
            {
                return new AppointmentOperationResult
                {
                    StatusCode = 404,
                    Success = false,
                    Message = "Seçilen veteriner hekim bu klinikte aktif değil."
                };
            }

            if (!vet.VeterinarianServices.Any(vs => vs.ServiceId == service.Id))
            {
                return new AppointmentOperationResult
                {
                    StatusCode = 400,
                    Success = false,
                    Message = $"{vet.User?.FullName ?? "Seçilen hekim"}, '{service.Name}' hizmetini vermemektedir."
                };
            }

            var start = startDateTime;
            var end = start.AddMinutes(service.DurationMinutes);

            if (start <= DateTime.Now)
            {
                return new AppointmentOperationResult
                {
                    StatusCode = 400,
                    Success = false,
                    Message = "Geçmiş tarih veya saat için randevu oluşturulamaz."
                };
            }

            if (end.Date != start.Date || start.TimeOfDay < service.Clinic.OpeningTime || end.TimeOfDay > service.Clinic.ClosingTime)
            {
                return new AppointmentOperationResult
                {
                    StatusCode = 409,
                    Success = false,
                    Message = $"Seçilen saat aralığı ({start:HH:mm}-{end:HH:mm}) klinik çalışma saatleri dışındadır ({service.Clinic.OpeningTime:hh\\:mm}-{service.Clinic.ClosingTime:hh\\:mm})."
                };
            }

            var dayWindows = vet.Availabilities
                .Where(a => a.DayOfWeek == start.DayOfWeek)
                .OrderBy(a => a.StartTime)
                .ToList();

            bool vetWorks = dayWindows.Any(a => start.TimeOfDay >= a.StartTime && end.TimeOfDay <= a.EndTime);
            if (!vetWorks)
            {
                var windowText = dayWindows.Any()
                    ? string.Join(", ", dayWindows.Select(w => $"{w.StartTime:hh\\:mm}-{w.EndTime:hh\\:mm}"))
                    : "çalışma saati tanımlı değil";

                return new AppointmentOperationResult
                {
                    StatusCode = 409,
                    Success = false,
                    Message = $"Hekim ({vet.User?.FullName}) seçilen gün/saatte müsait değil. Bu gündeki çalışma aralığı: {windowText}."
                };
            }

            var dayStart = start.Date;
            var dayEnd = dayStart.AddDays(1);

            var sameDay = await _context.Appointments
                .Where(a => a.StartDateTime >= dayStart && a.StartDateTime < dayEnd &&
                            (a.VeterinarianId == vet.Id || a.PetId == pet.Id))
                .ToListAsync();

            var vetConflict = sameDay.FirstOrDefault(a =>
                a.VeterinarianId == vet.Id &&
                AppointmentUiHelper.IsActiveForConflict(a.Status) &&
                start < a.EndDateTime &&
                end > a.StartDateTime);

            if (vetConflict != null)
            {
                return new AppointmentOperationResult
                {
                    StatusCode = 409,
                    Success = false,
                    Message = $"Çakışma: {vet.User?.FullName} adlı hekimin {vetConflict.StartDateTime:dd.MM.yyyy HH:mm}-{vetConflict.EndDateTime:HH:mm} aralığında başka bir randevusu bulunuyor."
                };
            }

            var petConflict = sameDay.FirstOrDefault(a =>
                a.PetId == pet.Id &&
                AppointmentUiHelper.IsActiveForConflict(a.Status) &&
                start < a.EndDateTime &&
                end > a.StartDateTime);

            if (petConflict != null)
            {
                return new AppointmentOperationResult
                {
                    StatusCode = 409,
                    Success = false,
                    Message = $"Çakışma: {pet.Name} için {petConflict.StartDateTime:dd.MM.yyyy HH:mm}-{petConflict.EndDateTime:HH:mm} aralığında zaten aktif bir randevu bulunuyor."
                };
            }

            var appointment = new Appointment
            {
                ClinicId = service.ClinicId,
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

            return new AppointmentOperationResult
            {
                StatusCode = 201,
                Success = true,
                Message = "Randevu talebi 'Bekliyor' durumunda başarıyla oluşturuldu.",
                Appointment = new AppointmentSummaryDto
                {
                    Id = appointment.Id,
                    StartDateTime = appointment.StartDateTime.ToString("yyyy-MM-dd HH:mm"),
                    EndDateTime = appointment.EndDateTime.ToString("yyyy-MM-dd HH:mm"),
                    DurationMinutes = appointment.DurationMinutes,
                    Price = appointment.Price,
                    Status = appointment.Status.ToString(),
                    StatusLabel = AppointmentUiHelper.GetStatusText(appointment.Status),
                    Clinic = service.Clinic.Name,
                    PetId = pet.Id,
                    PetName = pet.Name,
                    PetSpecies = pet.Species,
                    Service = service.Name,
                    Veterinarian = vet.User?.FullName
                }
            };
        }
    }
}
