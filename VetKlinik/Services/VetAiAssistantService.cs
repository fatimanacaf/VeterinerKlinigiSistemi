using System.Text;
using System.Text.Json;

namespace VetKlinik.Services
{
    public class AiAssistantRequest
    {
        public int? PetId { get; set; }
        public string? Species { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    public class AiToolTrace
    {
        public string ToolName { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
    }

    public class AiAssistantResponse
    {
        public string Answer { get; set; } = string.Empty;
        public string UrgencyLevel { get; set; } = "Rutin";
        public string UrgencyColor { get; set; } = "success";
        public string Provider { get; set; } = "MCP + Akıllı Veteriner Motoru";
        public List<string> CareTips { get; set; } = new();
        public List<AiToolTrace> UsedTools { get; set; } = new();
        public int? RecommendedClinicId { get; set; }
        public string? RecommendedClinicName { get; set; }
        public string? RecommendedServiceName { get; set; }
        public string? RecommendedVetName { get; set; }
        public decimal? RecommendedPrice { get; set; }
    }

    public class VetAiAssistantService
    {
        private readonly VetMcpToolService _mcpTools;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _config;

        public VetAiAssistantService(
            VetMcpToolService mcpTools,
            IHttpClientFactory httpClientFactory,
            IConfiguration config)
        {
            _mcpTools = mcpTools;
            _httpClientFactory = httpClientFactory;
            _config = config;
        }

        public async Task<AiAssistantResponse> AskAsync(AiAssistantRequest request, string? userId, bool isStaff)
        {
            var response = new AiAssistantResponse();
            var toolPayloads = new Dictionary<string, object?>();
            var message = (request.Message ?? string.Empty).Trim();

            string effectiveSpecies = string.IsNullOrWhiteSpace(request.Species) ? "Evcil Hayvan" : request.Species.Trim();
            string? petName = null;

            // 1) Secili evcil hayvan varsa MCP get_pet_health_summary aracini calistir
            if (request.PetId.HasValue && request.PetId.Value > 0 && !string.IsNullOrEmpty(userId))
            {
                var petSummary = await _mcpTools.GetPetHealthSummaryAsync(request.PetId.Value, userId, isStaff);
                if (!petSummary.IsError && petSummary.Data != null)
                {
                    response.UsedTools.Add(new AiToolTrace { ToolName = petSummary.ToolName, Summary = petSummary.Summary });
                    toolPayloads["petHealth"] = petSummary.Data;

                    var json = JsonSerializer.SerializeToElement(petSummary.Data);
                    if (json.TryGetProperty("Species", out var spProp)) effectiveSpecies = spProp.GetString() ?? effectiveSpecies;
                    if (json.TryGetProperty("Name", out var nameProp)) petName = nameProp.GetString();
                }
            }

            // 2) MCP assess_pet_symptoms aracini calistir
            var triage = await _mcpTools.AssessPetSymptomsAsync(effectiveSpecies, message);
            response.UsedTools.Add(new AiToolTrace { ToolName = triage.ToolName, Summary = triage.Summary });
            toolPayloads["triage"] = triage.Data;

            if (triage.Data != null)
            {
                var tJson = JsonSerializer.SerializeToElement(triage.Data);
                response.UrgencyLevel = tJson.GetProperty("urgency").GetString() ?? "Rutin";
                response.UrgencyColor = tJson.GetProperty("urgencyColor").GetString() ?? "success";

                if (tJson.TryGetProperty("careTips", out var tipsEl) && tipsEl.ValueKind == JsonValueKind.Array)
                {
                    foreach (var tip in tipsEl.EnumerateArray())
                    {
                        var val = tip.GetString();
                        if (!string.IsNullOrWhiteSpace(val)) response.CareTips.Add(val);
                    }
                }

                if (tJson.TryGetProperty("recommendation", out var recEl) && recEl.ValueKind == JsonValueKind.Object)
                {
                    response.RecommendedClinicId = recEl.GetProperty("clinicId").GetInt32();
                    response.RecommendedClinicName = recEl.GetProperty("clinicName").GetString();
                    response.RecommendedServiceName = recEl.GetProperty("serviceName").GetString();
                    if (recEl.TryGetProperty("veterinarianName", out var vProp) && vProp.ValueKind == JsonValueKind.String)
                        response.RecommendedVetName = vProp.GetString();
                    if (recEl.TryGetProperty("price", out var pProp) && pProp.TryGetDecimal(out var price))
                        response.RecommendedPrice = price;
                }
            }

            // 3) Randevu / hekim / musaitlik soruluyorsa MCP find_available_vets aracini da cagir
            var lower = message.ToLowerInvariant();
            if (lower.Contains("hekim") || lower.Contains("randevu") || lower.Contains("müsait") ||
                lower.Contains("saat") || lower.Contains("klinik") || response.UrgencyColor != "success")
            {
                var vetsResult = await _mcpTools.FindAvailableVetsAsync(null, null, response.RecommendedClinicId);
                response.UsedTools.Add(new AiToolTrace { ToolName = vetsResult.ToolName, Summary = vetsResult.Summary });
                toolPayloads["availableVets"] = vetsResult.Data;
            }

            // 4) Gemini API anahtari varsa MCP verileriyle zenginlestirilmis gercek LLM yaniti al
            var geminiKey = _config["Gemini:ApiKey"] ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY");
            if (!string.IsNullOrWhiteSpace(geminiKey))
            {
                var llmAnswer = await TryAskGeminiAsync(geminiKey, message, toolPayloads);
                if (!string.IsNullOrWhiteSpace(llmAnswer))
                {
                    response.Answer = llmAnswer;
                    response.Provider = "MCP + Google Gemini AI";
                    return response;
                }
            }

            // 5) Anahtar yoksa veya baglanti basarisizsa canli MCP verilerinden akilli Turkce klinik yanit olustur
            response.Answer = BuildLocalClinicalAnswer(petName, effectiveSpecies, message, response, toolPayloads);
            return response;
        }

        private async Task<string?> TryAskGeminiAsync(string apiKey, string userMessage, Dictionary<string, object?> mcpContext)
        {
            try
            {
                var client = _httpClientFactory.CreateClient();
                client.Timeout = TimeSpan.FromSeconds(15);

                var contextJson = JsonSerializer.Serialize(mcpContext, new JsonSerializerOptions { WriteIndented = false });
                var prompt =
                    "Sen VetKlinik platformunun yardımcı veteriner sağlık ve bakım asistanısın. " +
                    "Aşağıdaki canlı MCP araç çıktılarındaki klinik, hekim, aşı ve triyaj bilgilerini kullanarak Türkçe, sıcak, kısa ve anlaşılır (3-5 cümle) bir değerlendirme yaz. " +
                    "Kesin tıbbi teşhis koyma, veteriner muayenesinin yerini almadığını nazikçe belirt.\n\n" +
                    $"MCP Bağlamı: {contextJson}\n\nKullanıcı Sorusu: {userMessage}";

                var payload = new
                {
                    contents = new[]
                    {
                        new { parts = new[] { new { text = prompt } } }
                    }
                };

                var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.0-flash:generateContent?key={apiKey}";
                using var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
                using var httpRes = await client.PostAsync(url, content);
                if (!httpRes.IsSuccessStatusCode) return null;

                var body = await httpRes.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(body);
                return doc.RootElement
                    .GetProperty("candidates")[0]
                    .GetProperty("content")
                    .GetProperty("parts")[0]
                    .GetProperty("text")
                    .GetString();
            }
            catch
            {
                return null;
            }
        }

        private static string BuildLocalClinicalAnswer(
            string? petName,
            string species,
            string message,
            AiAssistantResponse res,
            Dictionary<string, object?> payloads)
        {
            var sb = new StringBuilder();
            var subject = string.IsNullOrWhiteSpace(petName) ? species : $"{petName} ({species})";

            sb.Append($"{subject} için ilettiğiniz değerlendirmeyi canlı klinik verileriyle inceledim. ");
            sb.Append($"Ön değerlendirme önceliği **{res.UrgencyLevel}** olarak görünüyor. ");

            if (payloads.TryGetValue("petHealth", out var petObj) && petObj != null)
            {
                var pJson = JsonSerializer.SerializeToElement(petObj);
                int overdue = pJson.GetProperty("OverdueVaccines").GetArrayLength();
                int dueSoon = pJson.GetProperty("DueSoonVaccines").GetArrayLength();

                if (overdue > 0)
                    sb.Append($"Aşı kayıtlarında **{overdue} adet gecikmiş aşı** tespit edildi — en kısa sürede yenileme randevusu planlamanız önerilir. ");
                else if (dueSoon > 0)
                    sb.Append($"Önümüzdeki 30 gün içinde **{dueSoon} yaklaşan aşı dozu** bulunuyor. ");
                else
                    sb.Append("Kayıtlı aşı takvimi şu an için güncel görünüyor. ");
            }

            if (!string.IsNullOrWhiteSpace(res.RecommendedClinicName) && !string.IsNullOrWhiteSpace(res.RecommendedServiceName))
            {
                sb.Append($"Bu durum için **{res.RecommendedClinicName}** bünyesindeki **{res.RecommendedServiceName}** hizmeti");
                if (!string.IsNullOrWhiteSpace(res.RecommendedVetName))
                    sb.Append($" ve uzman hekim **{res.RecommendedVetName}**");
                sb.Append(" sizin için en uygun eşleşme olarak öne çıkıyor. ");
            }

            sb.Append("Bu öneriler ön bilgilendirme amaçlıdır ve kesin teşhis için veteriner hekim muayenesi esastır.");
            return sb.ToString();
        }
    }
}
