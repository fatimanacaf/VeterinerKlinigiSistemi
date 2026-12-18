# VetKlinik — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası / Adı Soyadı:** `b231210573` — Fatima Najafzade
- **Ders / Grup:** Sakarya Üniversitesi • Web Programlama (2026-2027 Güz) — 1. Öğretim B Grubu
- **GitHub Deposu:** https://github.com/fatimanacaf/VeterinerKlinigiSistemi

---

## 1. Proje Tanıtımı

**VetKlinik**, ASP.NET Core MVC (.NET 10) ve SQLite (Entity Framework Core Code First) kullanılarak geliştirilmiş çoklu klinik destekli bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir.

Uygulama; kliniklerin çalışma saatlerini ve hizmetlerini, veteriner hekimlerin uzmanlık alanlarını ve müsaitlik saatlerini, evcil hayvanların profil/fotoğraf/aşı geçmişini ve çakışma kontrollü randevu onay sürecini yönetir. Bunun yanında **LINQ filtrelemeli ve DTO döndüren REST API** uç noktalarını ve aynı iş kurallarını (`AppointmentService`) kullanan yetkilendirme korumalı bir **MCP (Model Context Protocol) JSON-RPC 2.0** sunucusunu içerir.

### Kullanılan Teknolojiler
- **Backend:** ASP.NET Core MVC (.NET 10 LTS), C#, Entity Framework Core (Code First, Migration), LINQ
- **Veritabanı:** SQLite (`vetklinik.db` — başlangıçta `DbSeeder` ile örnek veriler yüklenir)
- **Kimlik Doğrulama & Yetkilendirme:** ASP.NET Core Identity (`Admin`, `Veteriner`, `Uye`)
- **Frontend:** Razor Views, Bootstrap 5, Bootstrap Icons, HTML5, CSS3, JavaScript, jQuery, Chart.js 4.4.7
- **Entegrasyon:** RESTful API (DTO + HTTP durum kodları), MCP JSON-RPC 2.0 (`POST /mcp`, veri yazan `randevu_olustur` aracı dahil), isteğe bağlı Google Gemini API destekli AI sağlık asistanı

---

## 2. Roller ve Temel Özellikler

| Rol | Yetkiler |
| --- | --- |
| **Admin** | Klinik, hizmet, veteriner ve müsaitlik saatleri CRUD; tüm randevuları filtreleme/onaylama/reddetme; Chart.js analitik grafikleri; Türkçe Excel uyumlu CSV dışa aktarım; hizmet bazlı ciro API raporu |
| **Veteriner** | Kendi randevularını görüntüleme, onaylama/reddetme (çakışma engelli), muayene notu girme ve muayene sırasında aşı kaydı ekleme; hizmet raporu API erişimi |
| **Üye (Hayvan Sahibi)** | Birden fazla evcil hayvan ekleme/düzenleme/silme (fotoğraf yükleme destekli), aşı takvimi görüntüleme, hizmet süresi ve hekim müsaitliğine göre çakışma kontrollü randevu oluşturma/iptal, MCP üzerinden kendi hayvanının aşılarını sorma ve randevu oluşturma |

*(Authorization: Üye rolündeki kullanıcılar adres çubuğunda ID değiştirerek başka bir üyenin evcil hayvanına veya randevusuna erişemez.)*

### Hazır Test Hesapları

| Rol | Ad Soyad | E-posta | Şifre |
| --- | --- | --- | --- |
| **Admin** | Fatima Najafzade (Admin) | `b231210573@sakarya.edu.tr` | `sau` |
| **Veteriner** | Dr. Ayşe Yılmaz | `ayse.yilmaz@vetklinik.com` | `Vet123!` |
| **Veteriner** | Dr. Mehmet Kaya | `mehmet.kaya@vetklinik.com` | `Vet123!` |
| **Veteriner** | Dr. Zeynep Demir | `zeynep.demir@vetklinik.com` | `Vet123!` |
| **Veteriner** | Dr. Can Öztürk | `can.ozturk@vetklinik.com` | `Vet123!` |
| **Üye** | Elif Arslan | `uye@vetklinik.com` | `Uye123!` |

---

## 3. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    ApplicationUser ||--o{ Pet : owns
    ApplicationUser ||--o| Veterinarian : profile
    Clinic ||--o{ Service : offers
    Clinic ||--o{ Veterinarian : employs
    Clinic ||--o{ Appointment : hosts
    Veterinarian ||--o{ VeterinarianService : provides
    Service ||--o{ VeterinarianService : assigned_to
    Veterinarian ||--o{ VetAvailability : works
    Veterinarian ||--o{ Appointment : handles
    Pet ||--o{ Vaccination : has
    Pet ||--o{ Appointment : booked_for
    Service ||--o{ Appointment : requested_service

    ApplicationUser {
        string Id PK
        string FullName
        string Email
        string PhoneNumber
    }
    Clinic {
        int Id PK
        string Name
        string Address
        string Phone
        string Email
        time OpeningTime
        time ClosingTime
        bool IsActive
    }
    Service {
        int Id PK
        int ClinicId FK
        string Name
        int DurationMinutes
        decimal Price
        bool IsActive
    }
    Veterinarian {
        int Id PK
        string UserId FK
        int ClinicId FK
        string Specialty
        string Bio
        bool IsActive
    }
    VetAvailability {
        int Id PK
        int VeterinarianId FK
        int DayOfWeek
        time StartTime
        time EndTime
    }
    Pet {
        int Id PK
        string OwnerId FK
        string Name
        string Species
        string Breed
        date BirthDate
        decimal WeightKg
    }
    Vaccination {
        int Id PK
        int PetId FK
        string VaccineName
        date DateAdministered
        date NextDueDate
    }
    Appointment {
        int Id PK
        int ClinicId FK
        int PetId FK
        int ServiceId FK
        int VeterinarianId FK
        datetime StartDateTime
        datetime EndDateTime
        int DurationMinutes
        decimal Price
        int Status
        string ExaminationNote
    }
```

---

## 4. Kurulum ve Çalıştırma

```powershell
cd VetKlinik
dotnet restore
dotnet build
dotnet run
```

Tarayıcıdan `http://localhost:5166` adresini açın. (İsteğe bağlı Gemini API anahtarı için `$env:GEMINI_API_KEY` veya `dotnet user-secrets set "Gemini:ApiKey" "..."` tanımlanabilir; anahtar olmadan da yerel değerlendirme motoru ve tüm MCP araçları çalışır.)

---

## 5. REST API Uç Noktaları ve Örnek İstek/Cevap

Yetkisiz `/api/...` ve `/mcp` erişimleri HTML giriş sayfasına yönlendirmek yerine `401 Unauthorized` / `403 Forbidden` JSON döndürür. İş kuralları ortak `Services/AppointmentService.cs` katmanında tutulur ve API yanıtlarında entity yerine DTO kullanılır.

| Metot | Uç Nokta | Yetki | Açıklama |
| --- | --- | --- | --- |
| `GET` | `/api/stats` | Açık | Platform özet istatistikleri |
| `GET` | `/api/clinics` | Açık | Aktif klinikler (`?search=`) |
| `GET` | `/api/clinics/{id}` | Açık | Klinik detayı |
| `GET` | `/api/veterinarians` | Açık | LINQ filtreli hekim arama (`?clinicId=&serviceId=&specialty=&date=`) |
| `GET` | `/api/veterinarians/{id}/available-slots` | Açık | Müsait saat slotları (`AvailableSlotsResponseDto`) |
| `GET` | `/api/reports/services` | `Admin`, `Veteriner` | Hizmet türüne göre randevu sayısı ve ciro raporu (`ServiceReportItemDto`) |
| `GET` | `/api/pets` | Oturum Gerekli | Rol bazlı evcil hayvan listesi |
| `GET` | `/api/pets/{id}/vaccinations` | Oturum Gerekli | Aşı geçmişi ve geciken/yaklaşan aşılar |
| `GET` | `/api/appointments` | Oturum Gerekli | Rol bazlı randevular (`AppointmentSummaryDto`) |
| `POST` | `/api/appointments` | `Uye` | Çakışma kontrollü randevu oluşturma (`201` / `400` / `403` / `404` / `409`) |

### Örnek İstek (`GET /api/reports/services`)
```http
GET /api/reports/services?clinicId=1 HTTP/1.1
Host: localhost:5166
Accept: application/json
```

### Örnek Cevap (`200 OK`)
```json
{
  "count": 1,
  "totalAppointments": 2,
  "totalProjectedRevenue": 1300,
  "totalCompletedRevenue": 650,
  "data": [
    {
      "serviceId": 1,
      "serviceName": "Genel Muayene",
      "clinicId": 1,
      "clinicName": "Pati Dostu Merkez Kliniği",
      "appointmentCount": 2,
      "activeCount": 2,
      "completedCount": 1,
      "projectedRevenue": 1300,
      "completedRevenue": 650
    }
  ]
}
```

### Örnek İstek (`POST /api/appointments`)
```json
{
  "petId": 1,
  "serviceId": 1,
  "veterinarianId": 1,
  "startDateTime": "2026-12-21T10:30:00"
}
```

---

## 6. MCP (Model Context Protocol) JSON-RPC 2.0 Sunucusu

- **Uç Nokta:** `GET /mcp` (manifest) ve `POST /mcp` (JSON-RPC 2.0)
- **Yetkilendirme:** `[Authorize]` ile korunur; oturumsuz istekler `401 Unauthorized` JSON döner.
- **Ortak Servis:** `uygun_saatler`, `randevu_olustur` ve `find_available_vets` araçları REST API ile aynı `AppointmentService` iş kurallarını kullanır.
- **Desteklenen Metotlar:** `initialize`, `ping`, `tools/list`, `tools/call`

| Araç | Tür | Parametreler | Açıklama |
| --- | --- | --- | --- |
| `uygun_saatler` | Okuma | `hizmetId`, `tarih` | Hizmet ve tarihe göre boş hekim/saat slotları |
| `asi_takvimi` | Okuma | `hayvanAdi` | Kullanıcının evcil hayvanının geçmiş, geciken ve yaklaşan aşıları |
| `randevu_olustur` | **Veri Yazma** | `petId`, `hizmetId`, `veterinerId`, `baslangicZamani` | `Bekliyor` durumunda randevu oluşturur; çakışma varsa nedenini açıklar |
| `list_clinics` | Okuma | `search?` | Aktif klinikler, çalışma saatleri ve hizmetler |
| `find_available_vets` | Okuma | `date?`, `specialty?`, `clinicId?` | Tarih ve uzmanlık bazlı uygun hekimler |
| `get_pet_health_summary` | Okuma | `petId` | Hayvan profili, aşılar ve son muayene notu |
| `assess_pet_symptoms` | Okuma | `species?`, `symptoms` | Belirti triyajı ve uygun klinik/hekim önerisi |

### Örnek MCP `tools/call` İsteği (`randevu_olustur`)
```json
{
  "jsonrpc": "2.0",
  "id": 2,
  "method": "tools/call",
  "params": {
    "name": "randevu_olustur",
    "arguments": {
      "petId": 1,
      "hizmetId": 1,
      "veterinerId": 1,
      "baslangicZamani": "2026-12-21T10:30:00"
    }
  }
}
```

### MCP İstemci Test Örneği (PowerShell — Oturumlu)
```powershell
# 1) Tarayıcıdaki /AiAssistant sayfasından oturum açıkken doğrudan test edilebilir
# 2) Dış istemci için oturum çereziyle:
$loginPage = Invoke-WebRequest "http://localhost:5166/Account/Login" -SessionVariable s
$token = [regex]::Match($loginPage.Content, 'name="__RequestVerificationToken" type="hidden" value="([^"]+)"').Groups[1].Value
Invoke-WebRequest "http://localhost:5166/Account/Login" -Method Post -WebSession $s -Body @{
  Email = "uye@vetklinik.com"; Password = "Uye123!"; __RequestVerificationToken = $token
} | Out-Null

Invoke-RestMethod "http://localhost:5166/mcp" -Method Post -WebSession $s -ContentType "application/json" `
  -Body '{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"asi_takvimi","arguments":{"hayvanAdi":"Pamuk"}}}'
```

---

## 7. Ekran Görüntüleri

Ekran görüntüleri `docs/screenshots/` klasöründe saklanır:

- Ana Sayfa: ![Ana Sayfa](docs/screenshots/01-anasayfa.png)
- Randevu Alma (Çakışma Kontrollü): ![Randevu Alma](docs/screenshots/02-randevu.png)
- Veteriner Muayene Paneli: ![Veteriner Paneli](docs/screenshots/03-veteriner-paneli.png)
- Admin Paneli & Chart.js Grafikleri: ![Admin Grafikler](docs/screenshots/04-admin-grafikler.png)
- REST API Merkezi (`/ApiDocs`): ![REST API](docs/screenshots/05-api-docs.png)
- MCP İstemci / Araç Çağrısı: ![MCP İstemci](docs/screenshots/06-mcp-istemci.png)

---

## 8. Klasör Yapısı

```text
VeterinerKlinigiSistemi/
├── .gitignore
├── README.md
├── VeterinerKlinigiSistemi.slnx
├── docs/screenshots/
└── VetKlinik/
    ├── Controllers/
    │   ├── Api/                        # Clinics, Veterinarians, Pets, Appointments, Reports, Stats, Mcp
    │   └── ...                         # MVC denetleyicileri
    ├── Data/                           # ApplicationDbContext, DbSeeder, Roles
    ├── Migrations/
    ├── Models/
    │   ├── DTOs/                       # ApiDtos.cs
    │   ├── Enums/
    │   └── ViewModels/
    ├── Services/                       # AppointmentService, VetMcpToolService, VetAiAssistantService
    ├── Views/
    ├── wwwroot/
    └── Program.cs
```



