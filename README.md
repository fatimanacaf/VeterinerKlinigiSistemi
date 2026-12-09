# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

* **Öğrenci Numarası:** B231210573
* **Adı Soyadı:** Fatima Najafzade
* **Ders Grubu:** 1B
* **GitHub Bağlantısı:** https://github.com/fatimanacaf/VeterinerKlinigiSistemi

## Proje Hakkında
Bu proje, 2026-2027 Güz Dönemi Web Programlama dersi kapsamında **ASP.NET Core MVC (.NET 10 LTS)** kullanılarak geliştirilen bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir.

Sistem; veteriner kliniklerinin sunduğu hizmetleri, veteriner hekimlerin uzmanlık alanları ile müsaitlik saatlerini, hayvan sahiplerinin ve evcil hayvanların muayene/aşı geçmişini ve çakışma kontrollü randevu süreçlerini yönetmeyi amaçlar. Uygulama ayrıca rol bazlı yetkilendirme (Admin, Veteriner, Üye), LINQ destekli REST API uçları ve yapay zekâ asistanlarının sistemle etkileşim kurabilmesini sağlayan bir **MCP (Model Context Protocol)** sunucusu içerecektir.

## Kullanılacak Teknolojiler
* ASP.NET Core MVC (.NET 10 LTS) & C#
* Entity Framework Core (Code First, Migration) & LINQ
* ASP.NET Core Identity
* SQL Server / PostgreSQL / SQLite
* ModelContextProtocol.AspNetCore (MCP C# SDK)
* Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

## Planlanan Temel Özellikler
* Klinik, hizmet, veteriner hekim, evcil hayvan ve aşı kaydı CRUD işlemleri
* Hekim müsaitliği ve hizmet süresine göre çakışma kontrollü randevu oluşturma ve onay mekanizması
* Rol bazlı yetkilendirme (Admin, Veteriner, Üye)
* DTO tabanlı REST API ve raporlama servisleri
* Servis katmanıyla entegre ve yetkilendirmeli MCP sunucusu araçları
