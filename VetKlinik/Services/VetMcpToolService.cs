using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models.ViewModels;

namespace VetKlinik.Services
{
    public class McpToolExecutionResult
    {
        public string ToolName { get; set; } = string.Empty;
        public bool IsError { get; set; }
        public string Summary { get; set; } = string.Empty;
        public object? Data { get; set; }
    }

    public class VetMcpToolService
    {
        private readonly ApplicationDbContext _context;

        public VetMcpToolService(ApplicationDbContext context)
        {
            _context = context;
        }

        public object[] GetToolDefinitions() => new object[]
        {
            new
            {
                name = "list_clinics",
                description = "Sistemdeki aktif veteriner kliniklerini, çalışma saatlerini, hizmetlerini ve hekim sayılarını listeler.",
                inputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        search = new { type = "string", description = "Klinik adı, ilçe veya hizmet araması (opsiyonel)" }
                    }
                }
            },
            new
            {
                name = "find_available_vets",
                description = "Belirli bir tarih, uzmanlık veya klinik için çalışan veteriner hekimleri ve müsait randevu saatlerini döndürür.",
                inputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        date = new { type = "string", description = "Tarih (yyyy-MM-dd, varsayılan yarın)" },
                        specialty = new { type = "string", description = "Uzmanlık filtresi (ör: Cerrahi, Dermatoloji, Diş)" },
                        clinicId = new { type = "integer", description = "Klinik ID (opsiyonel)" }
                    }
                }
            },
            new
            {
                name = "get_pet_health_summary",
                description = "Seçilen evcil hayvanın profil bilgilerini, geciken/yaklaşan aşılarını ve son muayene notlarını getirir.",
                inputSchema = new
                {
                    type = "object",
                    required = new[] { "petId" },
                    properties = new
                    {
                        petId = new { type = "integer", description = "Evcil hayvan ID" }
                    }
                }
            },
            new
            {
                name = "assess_pet_symptoms",
                description = "Evcil hayvanın türüne ve belirtilerine göre aciliyet seviyesi (triyaj), bakım önerileri ve uygun klinik/hekim eşleştirmesi yapar.",
                inputSchema = new
                {
                    type = "object",
                    required = new[] { "symptoms" },
                    properties = new
                    {
                        species = new { type = "string", description = "Hayvan türü (Kedi, Köpek, Kuş vb.)" },
                        symptoms = new { type = "string", description = "Gözlemlenen belirtiler veya soru" }
                    }
                }
            }
        };

        public async Task<McpToolExecutionResult> ExecuteToolAsync(
            string toolName,
            JsonElement? arguments,
            string? userId,
            bool isStaff)
        {
            return toolName switch
            {
                "list_clinics" => await ListClinicsAsync(GetStringArg(arguments, "search")),
                "find_available_vets" => await FindAvailableVetsAsync(
                    GetStringArg(arguments, "date"),
                    GetStringArg(arguments, "specialty"),
                    GetIntArg(arguments, "clinicId")),
                "get_pet_health_summary" => await GetPetHealthSummaryAsync(
                    GetIntArg(arguments, "petId") ?? 0,
                    userId,
                    isStaff),
                "assess_pet_symptoms" => await AssessPetSymptomsAsync(
                    GetStringArg(arguments, "species"),
                    GetStringArg(arguments, "symptoms") ?? string.Empty),
                _ => new McpToolExecutionResult
                {
                    ToolName = toolName,
                    IsError = true,
                    Summary = $"Bilinmeyen MCP aracı: {toolName}",
                    Data = new { error = $"'{toolName}' adlı araç kayıtlı değil." }
                }
            };
        }

        public async Task<McpToolExecutionResult> ListClinicsAsync(string? search = null)
        {
            var query = _context.Clinics
                .Where(c => c.IsActive)
                .Include(c => c.Services.Where(s => s.IsActive))
                .Include(c => c.Veterinarians.Where(v => v.IsActive)).ThenInclude(v => v.User)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(c =>
                    c.Name.ToLower().Contains(term) ||
                    c.Address.ToLower().Contains(term) ||
                    c.Services.Any(s => s.Name.ToLower().Contains(term)));
            }

            var clinics = await query.OrderBy(c => c.Name).ToListAsync();

            var data = clinics.Select(c => new
            {
                c.Id,
                c.Name,
                c.Address,
                c.Phone,
                Hours = $"{c.OpeningTime:hh\\:mm}-{c.ClosingTime:hh\\:mm}",
                Services = c.Services.Select(s => new { s.Id, s.Name, s.DurationMinutes, s.Price }),
                Vets = c.Veterinarians.Select(v => new { v.Id, Name = v.User?.FullName, v.Specialty })
            }).ToList();

            return new McpToolExecutionResult
            {
                ToolName = "list_clinics",
                Summary = $"{clinics.Count} aktif klinik bulundu",
                Data = new { count = clinics.Count, clinics = data }
            };
        }

        public async Task<McpToolExecutionResult> FindAvailableVetsAsync(string? dateStr = null, string? specialty = null, int? clinicId = null)
        {
            DateTime targetDate = DateTime.Today.AddDays(1);
            if (targetDate.DayOfWeek == DayOfWeek.Sunday) targetDate = targetDate.AddDays(1);

            if (!string.IsNullOrWhiteSpace(dateStr) &&
                DateTime.TryParseExact(dateStr, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            {
                targetDate = parsed.Date;
            }

            var query = _context.Veterinarians
                .Where(v => v.IsActive && v.Clinic != null && v.Clinic.IsActive)
                .Include(v => v.User)
                .Include(v => v.Clinic)
                .Include(v => v.Availabilities)
                .Include(v => v.VeterinarianServices).ThenInclude(vs => vs.Service)
                .AsQueryable();

            if (clinicId.HasValue)
                query = query.Where(v => v.ClinicId == clinicId.Value);

            if (!string.IsNullOrWhiteSpace(specialty))
            {
                var sp = specialty.Trim().ToLower();
                query = query.Where(v =>
                    v.Specialty.ToLower().Contains(sp) ||
                    v.VeterinarianServices.Any(vs => vs.Service != null && vs.Service.Name.ToLower().Contains(sp)));
            }

            var vets = await query.OrderBy(v => v.User!.FullName).ToListAsync();
            var dayStart = targetDate.Date;
            var dayEnd = dayStart.AddDays(1);

            var dayAppointments = (await _context.Appointments
                .Where(a => a.StartDateTime >= dayStart && a.StartDateTime < dayEnd)
                .ToListAsync())
                .Where(a => AppointmentUiHelper.IsActiveForConflict(a.Status))
                .ToList();

            var results = new List<object>();

            foreach (var vet in vets)
            {
                var windows = vet.Availabilities
                    .Where(a => a.DayOfWeek == targetDate.DayOfWeek)
                    .OrderBy(a => a.StartTime)
                    .ToList();

                if (!windows.Any()) continue;

                var vetApps = dayAppointments.Where(a => a.VeterinarianId == vet.Id).ToList();
                var freeSlots = new List<string>();

                foreach (var w in windows)
                {
                    var start = w.StartTime < vet.Clinic!.OpeningTime ? vet.Clinic.OpeningTime : w.StartTime;
                    var end = w.EndTime > vet.Clinic.ClosingTime ? vet.Clinic.ClosingTime : w.EndTime;

                    for (var t = start; t.Add(TimeSpan.FromMinutes(30)) <= end; t = t.Add(TimeSpan.FromMinutes(30)))
                    {
                        var sDt = targetDate.Add(t);
                        var eDt = sDt.AddMinutes(30);
                        if (sDt <= DateTime.Now) continue;

                        bool busy = vetApps.Any(a => sDt < a.EndDateTime && eDt > a.StartDateTime);
                        if (!busy) freeSlots.Add(t.ToString(@"hh\:mm"));
                    }
                }

                results.Add(new
                {
                    veterinarianId = vet.Id,
                    fullName = vet.User?.FullName ?? "Veteriner Hekim",
                    specialty = vet.Specialty,
                    clinicId = vet.ClinicId,
                    clinicName = vet.Clinic?.Name,
                    date = targetDate.ToString("yyyy-MM-dd"),
                    availableSlotCount = freeSlots.Count,
                    sampleSlots = freeSlots.Take(6).ToList()
                });
            }

            return new McpToolExecutionResult
            {
                ToolName = "find_available_vets",
                Summary = $"{targetDate:dd.MM.yyyy} için {results.Count} müsait hekim",
                Data = new { date = targetDate.ToString("yyyy-MM-dd"), count = results.Count, veterinarians = results }
            };
        }

        public async Task<McpToolExecutionResult> GetPetHealthSummaryAsync(int petId, string? userId, bool isStaff)
        {
            if (petId <= 0)
            {
                return new McpToolExecutionResult
                {
                    ToolName = "get_pet_health_summary",
                    IsError = true,
                    Summary = "Geçerli bir petId gerekli",
                    Data = new { error = "Geçerli bir petId parametresi gönderilmelidir." }
                };
            }

            if (string.IsNullOrEmpty(userId))
            {
                return new McpToolExecutionResult
                {
                    ToolName = "get_pet_health_summary",
                    IsError = true,
                    Summary = "Oturum gerekli",
                    Data = new { error = "Evcil hayvan sağlık özeti için oturum açmanız gerekmektedir." }
                };
            }

            var pet = await _context.Pets
                .Include(p => p.Vaccinations)
                .Include(p => p.Appointments).ThenInclude(a => a.Service)
                .Include(p => p.Appointments).ThenInclude(a => a.Veterinarian).ThenInclude(v => v!.User)
                .FirstOrDefaultAsync(p => p.Id == petId);

            if (pet == null)
            {
                return new McpToolExecutionResult
                {
                    ToolName = "get_pet_health_summary",
                    IsError = true,
                    Summary = "Hasta bulunamadı",
                    Data = new { error = "Evcil hayvan kaydı bulunamadı." }
                };
            }

            if (!isStaff && pet.OwnerId != userId)
            {
                return new McpToolExecutionResult
                {
                    ToolName = "get_pet_health_summary",
                    IsError = true,
                    Summary = "Yetkisiz erişim",
                    Data = new { error = "Bu evcil hayvanın verilerine erişim yetkiniz bulunmuyor." }
                };
            }

            var today = DateTime.Today;
            var overdue = pet.Vaccinations
                .Where(v => v.NextDueDate.HasValue && v.NextDueDate.Value.Date < today)
                .Select(v => new { v.VaccineName, NextDueDate = v.NextDueDate!.Value.ToString("yyyy-MM-dd"), DaysLate = (today - v.NextDueDate.Value.Date).Days })
                .ToList();

            var dueSoon = pet.Vaccinations
                .Where(v => v.NextDueDate.HasValue && v.NextDueDate.Value.Date >= today && v.NextDueDate.Value.Date <= today.AddDays(30))
                .Select(v => new { v.VaccineName, NextDueDate = v.NextDueDate!.Value.ToString("yyyy-MM-dd"), DaysLeft = (v.NextDueDate.Value.Date - today).Days })
                .ToList();

            var lastExam = pet.Appointments
                .Where(a => !string.IsNullOrWhiteSpace(a.ExaminationNote))
                .OrderByDescending(a => a.StartDateTime)
                .FirstOrDefault();

            return new McpToolExecutionResult
            {
                ToolName = "get_pet_health_summary",
                Summary = $"{pet.Name} ({pet.Species}) • {overdue.Count} geciken, {dueSoon.Count} yaklaşan aşı",
                Data = new
                {
                    pet.Id,
                    pet.Name,
                    pet.Species,
                    pet.Breed,
                    Age = PetUiHelper.GetAgeText(pet.BirthDate),
                    pet.WeightKg,
                    pet.Notes,
                    TotalVaccinations = pet.Vaccinations.Count,
                    OverdueVaccines = overdue,
                    DueSoonVaccines = dueSoon,
                    LastExamination = lastExam == null ? null : new
                    {
                        Date = lastExam.StartDateTime.ToString("yyyy-MM-dd"),
                        Service = lastExam.Service?.Name,
                        Vet = lastExam.Veterinarian?.User?.FullName,
                        Note = lastExam.ExaminationNote
                    }
                }
            };
        }

        public async Task<McpToolExecutionResult> AssessPetSymptomsAsync(string? species, string symptoms)
        {
            var text = (symptoms ?? string.Empty).Trim().ToLowerInvariant();
            var sp = string.IsNullOrWhiteSpace(species) ? "Evcil Hayvan" : species.Trim();

            string urgency = "Rutin";
            string urgencyColor = "success";
            string serviceKeyword = "Genel Muayene";
            var careTips = new List<string>();

            bool isEmergency = ContainsAny(text, "nefes", "solunum", "kanama", "nöbet", "bayıl", "zehir", "çikolata", "düşme", "kırık", "şişlik", "bilinç");
            bool isSkin = ContainsAny(text, "kaşıntı", "tüy", "deri", "yara", "kızarıklık", "egzama", "pire", "kene", "tıraş");
            bool isDental = ContainsAny(text, "diş", "ağız", "tartar", "kokusu", "salya", "çiğne");
            bool isVaccine = ContainsAny(text, "aşı", "kuduz", "karma", "parazit", "takvim");
            bool isSurgery = ContainsAny(text, "kısırlaş", "ameliyat", "operasyon", "cerrahi", "topall", "ayak");
            bool isDigestive = ContainsAny(text, "kusma", "ishal", "iştahsız", "halsiz", "ateş", "yemiyor", "su içmiyor");

            if (isEmergency)
            {
                urgency = "Acil";
                urgencyColor = "danger";
                serviceKeyword = "Genel Muayene";
                careTips.Add("Acil belirti şüphesi var; vakit kaybetmeden en yakın açık veteriner kliniğine başvurun.");
                careTips.Add("Yol boyunca dostunuzu sakin, sıcak ve güvenli bir taşıma çantasında tutun.");
                careTips.Add("Veteriner hekim önerisi olmadan kesinlikle insan ilacı veya ağrı kesici vermeyin.");
            }
            else if (isDigestive)
            {
                urgency = "Orta (24 Saat İçinde Kontrol)";
                urgencyColor = "warning";
                serviceKeyword = "Genel Muayene";
                careTips.Add("Taze ve temiz içme suyuna sürekli erişimini sağlayın, sıvı kaybını takip edin.");
                careTips.Add("Kusma/ishal 24 saati geçerse veya halsizlik artarsa mutlaka fiziki muayene planlayın.");
                careTips.Add("Son 24 saatte tükettiği mama veya yabancı cisim ihtimalini hekime not edin.");
            }
            else if (isSkin)
            {
                urgency = "Orta";
                urgencyColor = "warning";
                serviceKeyword = "Dermatoloji";
                careTips.Add("Kaşıntılı bölgeyi yalamasını veya tırmalamasını önleyin; şampuan/krem denemeyin.");
                careTips.Add("Dış parazit uygulamasının tarihini ve son dönemdeki mama değişimlerini kontrol edin.");
            }
            else if (isDental)
            {
                urgency = "Rutin / Planlı";
                urgencyColor = "info";
                serviceKeyword = "Diş";
                careTips.Add("Sert oyuncak/kemik yerine yumuşak öğünlerle ağrı durumunu gözlemleyin.");
                careTips.Add("Ağız kokusu ve diş taşı kontrolü için düzenli diş bakımı randevusu planlayın.");
            }
            else if (isSurgery)
            {
                urgency = "Planlı Değerlendirme";
                urgencyColor = "info";
                serviceKeyword = "Cerrahi";
                careTips.Add("Operasyon veya kısırlaştırma öncesi kan tahlili ve açlık süresi için hekiminizle görüşün.");
                careTips.Add("Hareket kısıtlılığı veya topallama varsa atlama/koşma aktivitelerini sınırlandırın.");
            }
            else if (isVaccine)
            {
                urgency = "Koruyucu Bakım";
                urgencyColor = "success";
                serviceKeyword = "Aşı";
                careTips.Add("Aşı öncesinde dostunuzun ateş, iştah ve genel enerji durumunun normal olmasına dikkat edin.");
                careTips.Add("İç-dış parazit uygulamasının güncel olması aşının etkinliğini artırır.");
            }
            else
            {
                careTips.Add("Günlük su tüketimi, mama miktarı ve tuvalet düzenini 48 saat gözlemleyin.");
                careTips.Add("6–12 ayda bir genel kontrol ve aşı/parazit takibi koruyucu sağlık için idealdir.");
                careTips.Add("Yaş ve kiloya uygun porsiyon kontrolü ile ideal vücut kondisyonunu koruyun.");
            }

            var matchingService = await _context.Services
                .Include(s => s.Clinic)
                .Include(s => s.VeterinarianServices).ThenInclude(vs => vs.Veterinarian).ThenInclude(v => v!.User)
                .Where(s => s.IsActive && s.Clinic != null && s.Clinic.IsActive)
                .ToListAsync();

            var bestService = matchingService.FirstOrDefault(s =>
                s.Name.Contains(serviceKeyword, StringComparison.OrdinalIgnoreCase) ||
                (s.Description != null && s.Description.Contains(serviceKeyword, StringComparison.OrdinalIgnoreCase)))
                ?? matchingService.FirstOrDefault();

            var bestVet = bestService?.VeterinarianServices
                .Select(vs => vs.Veterinarian)
                .FirstOrDefault(v => v != null && v.IsActive);

            return new McpToolExecutionResult
            {
                ToolName = "assess_pet_symptoms",
                Summary = $"{sp} triyaj: {urgency} → {bestService?.Name ?? serviceKeyword}",
                Data = new
                {
                    species = sp,
                    urgency,
                    urgencyColor,
                    careTips,
                    recommendation = bestService == null ? null : new
                    {
                        clinicId = bestService.ClinicId,
                        clinicName = bestService.Clinic?.Name,
                        serviceId = bestService.Id,
                        serviceName = bestService.Name,
                        durationMinutes = bestService.DurationMinutes,
                        price = bestService.Price,
                        veterinarianName = bestVet?.User?.FullName,
                        veterinarianSpecialty = bestVet?.Specialty
                    }
                }
            };
        }

        private static bool ContainsAny(string text, params string[] keywords)
            => keywords.Any(k => text.Contains(k, StringComparison.OrdinalIgnoreCase));

        private static string? GetStringArg(JsonElement? args, string key)
        {
            if (!args.HasValue || args.Value.ValueKind != JsonValueKind.Object) return null;
            if (!args.Value.TryGetProperty(key, out var prop)) return null;
            return prop.ValueKind == JsonValueKind.String ? prop.GetString() : prop.ToString();
        }

        private static int? GetIntArg(JsonElement? args, string key)
        {
            if (!args.HasValue || args.Value.ValueKind != JsonValueKind.Object) return null;
            if (!args.Value.TryGetProperty(key, out var prop)) return null;
            if (prop.ValueKind == JsonValueKind.Number && prop.TryGetInt32(out var num)) return num;
            if (prop.ValueKind == JsonValueKind.String && int.TryParse(prop.GetString(), out var parsed)) return parsed;
            return null;
        }
    }
}
