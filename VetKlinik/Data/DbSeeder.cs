using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;
using VetKlinik.Models.Enums;

namespace VetKlinik.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            await context.Database.MigrateAsync();

            // 1. Roller
            string[] roleNames = { Roles.Admin, Roles.Veteriner, Roles.Uye };
            foreach (var role in roleNames)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            // 2. Admin (Odev geregi: ogrencinumarasi@sakarya.edu.tr / sau)
            await EnsureUserAsync(userManager, "b231210573@sakarya.edu.tr", "sau", "Fatima Najafzade (Admin)", Roles.Admin);

            // 3. Ornek Veteriner Kullanicilari
            var vetUser1 = await EnsureUserAsync(userManager, "ayse.yilmaz@vetklinik.com", "Vet123!", "Dr. Ayşe Yılmaz", Roles.Veteriner);
            var vetUser2 = await EnsureUserAsync(userManager, "mehmet.kaya@vetklinik.com", "Vet123!", "Dr. Mehmet Kaya", Roles.Veteriner);
            var vetUser3 = await EnsureUserAsync(userManager, "zeynep.demir@vetklinik.com", "Vet123!", "Dr. Zeynep Demir", Roles.Veteriner);
            var vetUser4 = await EnsureUserAsync(userManager, "can.ozturk@vetklinik.com", "Vet123!", "Dr. Can Öztürk", Roles.Veteriner);

            // 4. Ornek Uye (Hayvan Sahibi)
            var memberUser = await EnsureUserAsync(userManager, "uye@vetklinik.com", "Uye123!", "Elif Arslan", Roles.Uye);

            // 5. Coklu Klinik, Hizmetler, Hekimler ve Musaitlikler
            if (!await context.Clinics.AnyAsync())
            {
                var clinic1 = new Clinic
                {
                    Name = "Pati Dostu Merkez Kliniği",
                    Address = "Arabacıalanı Mah. Çark Cad. No:42, Serdivan / Sakarya",
                    Phone = "0264 555 01 01",
                    Email = "merkez@patidostu.com",
                    OpeningTime = new TimeSpan(9, 0, 0),
                    ClosingTime = new TimeSpan(19, 0, 0),
                    Description = "Küçük hayvan muayene, aşılama, diş bakımı ve koruyucu hekimlik merkezi.",
                    IsActive = true
                };

                var clinic2 = new Clinic
                {
                    Name = "Yeşilvadi Veteriner Kliniği",
                    Address = "Cumhuriyet Mah. Ankara Cad. No:18, Adapazarı / Sakarya",
                    Phone = "0264 555 02 02",
                    Email = "iletisim@yesilvadivet.com",
                    OpeningTime = new TimeSpan(8, 30, 0),
                    ClosingTime = new TimeSpan(18, 30, 0),
                    Description = "Genel muayene, dermatoloji, tıraş ve pet bakım hizmetleri.",
                    IsActive = true
                };

                var clinic3 = new Clinic
                {
                    Name = "Sakarya Cerrahi & Egzotik Hayvan Merkezi",
                    Address = "Erenler Mah. Sakarbaba Cad. No:75, Erenler / Sakarya",
                    Phone = "0264 555 03 03",
                    Email = "cerrahi@sakaryavet.com",
                    OpeningTime = new TimeSpan(9, 0, 0),
                    ClosingTime = new TimeSpan(20, 0, 0),
                    Description = "Yumuşak doku cerrahisi, kısırlaştırma ve egzotik hayvan sağlığı.",
                    IsActive = true
                };

                context.Clinics.AddRange(clinic1, clinic2, clinic3);
                await context.SaveChangesAsync();

                // Kliniklere ozel hizmetler
                var c1Muayene = new Service { ClinicId = clinic1.Id, Name = "Genel Muayene", Description = "Detaylı fiziksel muayene ve sağlık kontrolü", DurationMinutes = 30, Price = 650 };
                var c1Asi = new Service { ClinicId = clinic1.Id, Name = "Aşı Uygulaması", Description = "Kuduz, karma ve lösemi aşı uygulamaları", DurationMinutes = 20, Price = 500 };
                var c1Dis = new Service { ClinicId = clinic1.Id, Name = "Diş Temizliği", Description = "Ultrasonik diş taşı temizliği ve ağız bakımı", DurationMinutes = 45, Price = 1400 };

                var c2Muayene = new Service { ClinicId = clinic2.Id, Name = "Dermatoloji Muayenesi", Description = "Cilt, tüy ve alerji odaklı uzman muayene", DurationMinutes = 30, Price = 750 };
                var c2Bakim = new Service { ClinicId = clinic2.Id, Name = "Tıraş ve Bakım", Description = "Medikal banyo, tırnak kesimi ve tüy bakımı", DurationMinutes = 60, Price = 900 };
                var c2Asi = new Service { ClinicId = clinic2.Id, Name = "Koruyucu Aşı & Parazit", Description = "İç/dış parazit ve rutin aşılama", DurationMinutes = 25, Price = 550 };

                var c3Kisirlastirma = new Service { ClinicId = clinic3.Id, Name = "Kısırlaştırma Operasyonu", Description = "Anestezi ve operasyon sonrası takip dahil", DurationMinutes = 90, Price = 3800 };
                var c3Egzotik = new Service { ClinicId = clinic3.Id, Name = "Egzotik Hayvan Muayenesi", Description = "Kuş, tavşan ve sürüngenler için özel muayene", DurationMinutes = 40, Price = 950 };
                var c3Cerrahi = new Service { ClinicId = clinic3.Id, Name = "Cerrahi Konsültasyon", Description = "Ortopedi ve yumuşak doku cerrahisi değerlendirmesi", DurationMinutes = 45, Price = 1100 };

                context.Services.AddRange(c1Muayene, c1Asi, c1Dis, c2Muayene, c2Bakim, c2Asi, c3Kisirlastirma, c3Egzotik, c3Cerrahi);
                await context.SaveChangesAsync();

                // Veteriner Hekimler
                var vet1 = new Veterinarian
                {
                    ClinicId = clinic1.Id,
                    UserId = vetUser1.Id,
                    Specialty = "Küçük Hayvan & İç Hastalıkları",
                    Bio = "8 yıllık klinik deneyimiyle kedi ve köpek iç hastalıkları üzerine uzmanlaşmıştır."
                };
                var vet2 = new Veterinarian
                {
                    ClinicId = clinic1.Id,
                    UserId = vetUser2.Id,
                    Specialty = "Ağız ve Diş Sağlığı",
                    Bio = "Evcil hayvan diş sağlığı ve koruyucu hekimlik alanında hizmet vermektedir."
                };
                var vet3 = new Veterinarian
                {
                    ClinicId = clinic2.Id,
                    UserId = vetUser3.Id,
                    Specialty = "Dermatoloji & Bakım",
                    Bio = "Alerjik deri hastalıkları ve medikal bakım konusunda deneyimli veteriner hekim."
                };
                var vet4 = new Veterinarian
                {
                    ClinicId = clinic3.Id,
                    UserId = vetUser4.Id,
                    Specialty = "Cerrahi & Egzotik Hayvanlar",
                    Bio = "Yumuşak doku cerrahisi ve egzotik türler konusunda uzman hekim."
                };

                context.Veterinarians.AddRange(vet1, vet2, vet3, vet4);
                await context.SaveChangesAsync();

                // Hekim - Hizmet eslestirmeleri
                context.VeterinarianServices.AddRange(
                    new VeterinarianService { VeterinarianId = vet1.Id, ServiceId = c1Muayene.Id },
                    new VeterinarianService { VeterinarianId = vet1.Id, ServiceId = c1Asi.Id },
                    new VeterinarianService { VeterinarianId = vet2.Id, ServiceId = c1Muayene.Id },
                    new VeterinarianService { VeterinarianId = vet2.Id, ServiceId = c1Dis.Id },
                    new VeterinarianService { VeterinarianId = vet3.Id, ServiceId = c2Muayene.Id },
                    new VeterinarianService { VeterinarianId = vet3.Id, ServiceId = c2Bakim.Id },
                    new VeterinarianService { VeterinarianId = vet3.Id, ServiceId = c2Asi.Id },
                    new VeterinarianService { VeterinarianId = vet4.Id, ServiceId = c3Kisirlastirma.Id },
                    new VeterinarianService { VeterinarianId = vet4.Id, ServiceId = c3Egzotik.Id },
                    new VeterinarianService { VeterinarianId = vet4.Id, ServiceId = c3Cerrahi.Id }
                );

                // Hafta ici + Cumartesi musaitlik saatleri
                DayOfWeek[] workDays =
                {
                    DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
                    DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday
                };

                foreach (var day in workDays)
                {
                    context.VetAvailabilities.Add(new VetAvailability { VeterinarianId = vet1.Id, DayOfWeek = day, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(17, 0, 0) });
                    context.VetAvailabilities.Add(new VetAvailability { VeterinarianId = vet2.Id, DayOfWeek = day, StartTime = new TimeSpan(10, 0, 0), EndTime = new TimeSpan(18, 30, 0) });
                    context.VetAvailabilities.Add(new VetAvailability { VeterinarianId = vet3.Id, DayOfWeek = day, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(18, 0, 0) });
                    context.VetAvailabilities.Add(new VetAvailability { VeterinarianId = vet4.Id, DayOfWeek = day, StartTime = new TimeSpan(9, 30, 0), EndTime = new TimeSpan(19, 0, 0) });
                }

                // Ornek Evcil Hayvanlar (MCP ornegindeki "Pamuk" dahil)
                var pamuk = new Pet
                {
                    OwnerId = memberUser.Id,
                    Name = "Pamuk",
                    Species = "Kedi",
                    Breed = "British Shorthair",
                    BirthDate = new DateTime(2023, 4, 15),
                    WeightKg = 4.2,
                    Notes = "Sakin mizaçlı, veteriner kontrollerine alışık."
                };

                var karabas = new Pet
                {
                    OwnerId = memberUser.Id,
                    Name = "Karabaş",
                    Species = "Köpek",
                    Breed = "Golden Retriever",
                    BirthDate = new DateTime(2022, 8, 20),
                    WeightKg = 28.5,
                    Notes = "Tavuk proteinine hafif hassasiyeti var."
                };

                context.Pets.AddRange(pamuk, karabas);
                await context.SaveChangesAsync();

                // Ornek Asi Kayitlari (gecmis ve yaklasan dozlar)
                context.Vaccinations.AddRange(
                    new Vaccination
                    {
                        PetId = pamuk.Id,
                        VaccineName = "Karma Aşı (FVRCP)",
                        DateAdministered = DateTime.Today.AddMonths(-11),
                        NextDueDate = DateTime.Today.AddDays(25),
                        Notes = "İlk yıllık tekrar dozu yaklaşıyor."
                    },
                    new Vaccination
                    {
                        PetId = pamuk.Id,
                        VaccineName = "Kuduz Aşısı",
                        DateAdministered = DateTime.Today.AddMonths(-6),
                        NextDueDate = DateTime.Today.AddMonths(6),
                        Notes = "Sorunsuz uygulandı."
                    },
                    new Vaccination
                    {
                        PetId = karabas.Id,
                        VaccineName = "Karma Aşı (DHPPi)",
                        DateAdministered = DateTime.Today.AddMonths(-10),
                        NextDueDate = DateTime.Today.AddDays(45),
                        Notes = "Yıllık pekiştirme dozu."
                    }
                );

                // Ornek Randevu
                var nextWorkDay = DateTime.Today.AddDays(2);
                if (nextWorkDay.DayOfWeek == DayOfWeek.Sunday) nextWorkDay = nextWorkDay.AddDays(1);

                context.Appointments.Add(new Appointment
                {
                    ClinicId = clinic1.Id,
                    PetId = pamuk.Id,
                    ServiceId = c1Muayene.Id,
                    VeterinarianId = vet1.Id,
                    StartDateTime = nextWorkDay.AddHours(10),
                    EndDateTime = nextWorkDay.AddHours(10).AddMinutes(c1Muayene.DurationMinutes),
                    DurationMinutes = c1Muayene.DurationMinutes,
                    Price = c1Muayene.Price,
                    Status = AppointmentStatus.Onaylandi
                });

                await context.SaveChangesAsync();
            }
        }

        private static async Task<ApplicationUser> EnsureUserAsync(
            UserManager<ApplicationUser> userManager,
            string email,
            string password,
            string fullName,
            string role)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FullName = fullName,
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(user, password);
                if (!result.Succeeded)
                {
                    var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                    throw new Exception($"Kullanıcı oluşturulamadı ({email}): {errors}");
                }
            }

            if (!await userManager.IsInRoleAsync(user, role))
            {
                await userManager.AddToRoleAsync(user, role);
            }

            return user;
        }
    }
}
