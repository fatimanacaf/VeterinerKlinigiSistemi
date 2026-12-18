namespace VetKlinik.Models.DTOs
{
    public class AvailableSlotDto
    {
        public string Start { get; set; } = string.Empty;
        public string End { get; set; } = string.Empty;
    }

    public class AvailableSlotsResponseDto
    {
        public int VeterinarianId { get; set; }
        public string VeterinarianName { get; set; } = string.Empty;
        public int ClinicId { get; set; }
        public string ClinicName { get; set; } = string.Empty;
        public string Service { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }
        public string Date { get; set; } = string.Empty;
        public int AvailableCount { get; set; }
        public List<AvailableSlotDto> Slots { get; set; } = new();
    }

    public class AppointmentSummaryDto
    {
        public int Id { get; set; }
        public string StartDateTime { get; set; } = string.Empty;
        public string EndDateTime { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }
        public decimal Price { get; set; }
        public string Status { get; set; } = string.Empty;
        public string StatusLabel { get; set; } = string.Empty;
        public string? Clinic { get; set; }
        public int? PetId { get; set; }
        public string? PetName { get; set; }
        public string? PetSpecies { get; set; }
        public string? Service { get; set; }
        public string? Veterinarian { get; set; }
        public string? ExaminationNote { get; set; }
    }

    public class AppointmentOperationResult
    {
        public int StatusCode { get; set; }
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public AppointmentSummaryDto? Appointment { get; set; }
    }

    public class ServiceReportItemDto
    {
        public int ServiceId { get; set; }
        public string ServiceName { get; set; } = string.Empty;
        public int ClinicId { get; set; }
        public string ClinicName { get; set; } = string.Empty;
        public int AppointmentCount { get; set; }
        public int ActiveCount { get; set; }
        public int CompletedCount { get; set; }
        public decimal ProjectedRevenue { get; set; }
        public decimal CompletedRevenue { get; set; }
    }
}
