# VetKlinik — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

**Sakarya Üniversitesi • Bilgisayar Mühendisliği • Web Programlama Projesi (2026)**  
Geliştirici: **Fatima Najafzade** (`b231210573`)

VetKlinik; çoklu veteriner kliniğini, hizmet tarifelerini, uzman hekim müsaitlik saatlerini, evcil hayvan sağlık ve aşı geçmişini, çakışma kontrollü randevu akışını, LINQ filtrelemeli **REST API** katmanını ve canlı **MCP (Model Context Protocol) JSON-RPC 2.0** destekli yapay zekâ sağlık asistanını tek çatı altında birleştiren modern bir **ASP.NET Core MVC (.NET 10)** uygulamasıdır.

---

## Teknoloji Yığını

- **Backend:** ASP.NET Core MVC (.NET 10), Entity Framework Core
- **Veritabanı:** SQLite (`vetklinik.db` — başlangıçta `DbSeeder` ile otomatik oluşturulur ve örnek veriler yüklenir)
- **Kimlik Doğrulama & Yetkilendirme:** ASP.NET Core Identity (Rol bazlı: `Admin`, `Veteriner`, `Uye`)
- **Frontend:** Razor Views, Bootstrap 5, Bootstrap Icons, Plus Jakarta Sans, özel CSS (zümrüt–turkuaz ve kehribar teması)
- **Analitik & Görselleştirme:** Chart.js 4.4.7
- **Entegrasyon:** RESTful API (LINQ filtreleme), MCP JSON-RPC 2.0 sunucusu (`/mcp`), hibrit AI sağlık asistanı (isteğe bağlı Google Gemini API desteği)

---

## Öne Çıkan Özellikler

### Ziyaretçi & Ortak Özellikler
- Modern ana sayfa, canlı platform istatistikleri ve aktif veteriner klinik kartları
- Klinik detay sayfası (`/Clinics/Details/{id}`): hizmet tarifesi, süre/ücret bilgisi, hekim özgeçmişleri ve haftalık çalışma saatleri
- Etkileşimli **Canlı API Keşif Merkezi** (`/ApiDocs`) ve **AI & MCP Merkezi** (`/AiAssistant`)
- Özel **403 / 404 / 500** hata sayfaları (tarayıcıda şık HTML görünümü, `/api` ve `/mcp` uçlarında standart JSON yanıtı)
- Giriş yapmış tüm roller için **Profil & Şifre Değiştirme** ekranı (`/Profile`) ve role özel özet kartları

### Üye Paneli (`Uye`)
- **Evcil Hayvan Profilleri (`/Pets`):** Ekleme, düzenleme, silme, fotoğraf yükleme (JPG/PNG/WEBP, en fazla 5 MB), otomatik yaş hesabı ve sağlık notları
- **Genel Aşı Takvimi (`/Pets/VaccineCalendar`):** Gecikmiş, 30 gün içinde yaklaşan ve güncel aşıların renkli rozetlerle takibi
- **Çakışma Kontrollü Randevu Alma (`/Appointments/Create`):** Klinik → Hizmet → Hekim → Tarih seçimine göre AJAX ile canlı müsait saat slotları üretimi, hem istemci hem sunucu tarafında hekim ve evcil hayvan çakışma kontrolü
- **Randevularım (`/Appointments`):** Durum filtreleme, randevu iptali ve hekim muayene notlarını görüntüleme

### Veteriner Hekim Paneli (`Veteriner`)
- **Veteriner Paneli (`/VetPanel`):** Onay bekleyen, bugünkü, onaylanan ve tamamlanan randevuların takibi
- **Onay / Red & Çakışma Kontrolü:** Çakışan onayları engelleyen sunucu kontrolü
- **Hasta Muayene Ekranı (`/VetPanel/Examine/{id}`):** Evcil hayvanın geçmiş aşıları ve önceki muayenelerini görerek muayene notu kaydetme, muayeneyi tamamlama ve muayene sırasında yapılan aşıyı doğrudan profile ekleme

### Admin Paneli (`Admin`)
- **Genel Bakış & Grafikler (`/Admin`):** Chart.js ile klinik bazlı randevu dağılımı (çubuk grafik), randevu durum özeti (halka grafik), en çok tercih edilen hizmetler ve ciro özetleri
- **Tüm Randevular (`/AdminAppointments`):** Klinik, durum ve metin aramasıyla filtreleme, hızlı durum güncelleme ve Türkçe Excel uyumlu **CSV dışa aktarım** (`/AdminAppointments/ExportCsv`)
- **Klinik, Hizmet ve Veteriner Yönetimi:** `AdminClinics`, `AdminServices` ve `AdminVets` modülleriyle tam CRUD ve haftalık müsaitlik yönetimi

---

## Kurulum ve Çalıştırma

### Gereksinimler
- **.NET 10 SDK**

### Adımlar

```powershell
cd VetKlinik
dotnet restore
dotnet build
dotnet run
```

Terminalde `Now listening on: http://localhost:5166` çıktısı göründüğünde tarayıcıdan şu adresi açın:

```text
http://localhost:5166
```

> **Not:** Uygulama ilk açılışta `vetklinik.db` SQLite veritabanını ve örnek klinik, hizmet, hekim, evcil hayvan, aşı ve randevu verilerini otomatik olarak oluşturur.

### İsteğe Bağlı Gemini AI Bağlantısı

AI Asistan (`/AiAssistant`) herhangi bir API anahtarı olmadan yerleşik klinik değerlendirme motoru ve canlı MCP araçlarıyla doğrudan çalışır. Yanıtları Google Gemini modeliyle üretmek için uygulamayı başlatmadan önce ortam değişkeni veya user-secrets tanımlayabilirsiniz:

```powershell
$env:GEMINI_API_KEY = "API_ANAHTARINIZ"
dotnet run
```

veya:

```powershell
cd VetKlinik
dotnet user-secrets set "Gemini:ApiKey" "API_ANAHTARINIZ"
```

---

## Hazır Test Hesapları

| Rol | Ad Soyad | E-posta | Şifre |
| --- | --- | --- | --- |
| **Admin** | Fatima Najafzade (Admin) | `b231210573@sakarya.edu.tr` | `sau` |
| **Veteriner** | Dr. Ayşe Yılmaz | `ayse.yilmaz@vetklinik.com` | `Vet123!` |
| **Veteriner** | Dr. Zeynep Demir | `zeynep.demir@vetklinik.com` | `Vet123!` |
| **Üye** | Elif Arslan | `uye@vetklinik.com` | `Uye123!` |

---

## REST API Uç Noktaları

Tarayıcıdan etkileşimli test için: **`/ApiDocs`**  
Yetkili `/api/...` ve `/mcp` uç noktalarına oturum açılmadan erişildiğinde HTML yönlendirmesi yerine `401 Unauthorized` / `403 Forbidden` JSON yanıtı döner.

| Metot | Uç Nokta | Yetki | Açıklama / Örnek Filtreler |
| --- | --- | --- | --- |
| `GET` | `/api/stats` | Açık | Platform özet istatistikleri |
| `GET` | `/api/clinics` | Açık | Aktif klinikler (`?search=Serdivan`) |
| `GET` | `/api/clinics/{id}` | Açık | Klinik detayı, hizmetler ve hekimler |
| `GET` | `/api/veterinarians` | Açık | LINQ filtreli hekim arama (`?clinicId=1&serviceId=1&specialty=Cerrahi&date=2026-12-18`) |
| `GET` | `/api/veterinarians/{id}/available-slots` | Açık | Hekimin müsait saat slotları (`?date=2026-12-18&serviceId=1`) |
| `GET` | `/api/pets` | Oturum Gerekli | Üye kendi hayvanlarını, Admin/Veteriner tüm hastaları görür (`?species=Kedi&search=`) |
| `GET` | `/api/pets/{id}/vaccinations` | Oturum Gerekli | Hayvana ait aşı geçmişi ve gecikme/yaklaşma durumu |
| `GET` | `/api/appointments` | Oturum Gerekli | Rol bazlı randevu listesi (`?status=Onaylandi&clinicId=1&from=2026-12-01&to=2026-12-31`) |
| `POST` | `/api/appointments` | `Uye` | Çakışma kontrollü yeni randevu talebi oluşturma |

### `POST /api/appointments` Örnek Gövde

```json
{
  "petId": 1,
  "clinicId": 1,
  "serviceId": 1,
  "veterinarianId": 1,
  "startDateTime": "2026-12-21T10:00:00"
}
```

---

## MCP (Model Context Protocol) JSON-RPC 2.0 Sunucusu

- **Manifest:** `GET /mcp`
- **JSON-RPC 2.0 Endpoint:** `POST /mcp`
- **Desteklenen Metotlar:** `initialize`, `ping`, `tools/list`, `tools/call`
- **Kayıtlı MCP Araçları:**
  - `list_clinics` — Aktif klinik, çalışma saati, hizmet ve hekim listesi
  - `find_available_vets` — Tarih/uzmanlık/klinik bazlı müsait hekim ve saat slotları
  - `get_pet_health_summary` — Evcil hayvanın yaş/kilo, geciken/yaklaşan aşı ve son muayene özeti (sahiplik/rol kontrollü)
  - `assess_pet_symptoms` — Belirtilere göre ön triyaj, bakım önerileri ve uygun klinik/hizmet/hekim eşleştirmesi

### Örnek MCP İsteği (PowerShell)

```powershell
Invoke-RestMethod -Uri "http://localhost:5166/mcp" `
  -Method Post `
  -ContentType "application/json" `
  -Body '{"jsonrpc":"2.0","id":1,"method":"tools/list","params":{}}'
```

---

## Proje Klasör Yapısı

```text
VeterinerKlinigiSistemi/
├── .gitignore
├── README.md
└── VetKlinik/
    ├── Controllers/
    │   ├── Api/                        # REST API & MCP JSON-RPC 2.0 denetleyicileri
    │   ├── AccountController.cs
    │   ├── AdminController.cs
    │   ├── AdminAppointmentsController.cs
    │   ├── AdminClinicsController.cs
    │   ├── AdminServicesController.cs
    │   ├── AdminVetsController.cs
    │   ├── AiAssistantController.cs
    │   ├── ApiDocsController.cs
    │   ├── AppointmentsController.cs
    │   ├── ClinicsController.cs
    │   ├── ErrorController.cs
    │   ├── HomeController.cs
    │   ├── PetsController.cs
    │   ├── ProfileController.cs
    │   └── VetPanelController.cs
    ├── Data/                           # ApplicationDbContext, DbSeeder, Roles
    ├── Models/                         # Entity modelleri, Enum'lar ve ViewModel'ler
    ├── Services/                       # VetMcpToolService, VetAiAssistantService
    ├── Views/                          # Razor görünümleri ve ortak _Layout / _AdminNav
    ├── wwwroot/                        # CSS, JS ve yüklenen hayvan fotoğrafları
    └── Program.cs
```

---

## 10 Günlük Geliştirme Özeti (9–18 Aralık 2026)

1. **Gün 1–3 (9–11 Aralık):** Proje kurulumu, EF Core SQLite modelleri, Identity yapısı ve ilk örnek veri (`DbSeeder`)
2. **Gün 4 (12 Aralık):** Kimlik doğrulama akışları ve temel görünümler
3. **Gün 5 (13 Aralık):** Modern UI/UX yenilemesi (zümrüt–turkuaz tema) ve Admin CRUD modülleri (Klinikler, Hizmetler, Veteriner/Müsaitlik)
4. **Gün 6 (14 Aralık):** Üye paneli, evcil hayvan profilleri, fotoğraf yükleme ve aşı takvimi
5. **Gün 7 (15 Aralık):** Çakışma kontrollü randevu sistemi ve Veteriner Hekim muayene paneli
6. **Gün 8 (16 Aralık):** LINQ filtrelemeli REST API katmanı, `/ApiDocs`, AI Sağlık Asistanı, MCP JSON-RPC 2.0 sunucusu, tek satır navbar iyileştirmesi ve Admin Chart.js analitik + randevu yönetimi
7. **Gün 9 (17 Aralık):** Profil/şifre güncelleme, klinik detay sayfası, CSV dışa aktarım ve özel 403/404/500 hata sayfaları
8. **Gün 10 (18 Aralık):** `.gitignore` temizliği, kapsamlı `README.md`, son doğrulama ve `v1.0.0` final teslimi
