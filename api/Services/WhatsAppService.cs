using System.Text;
using System.Text.Json;
using DiabetesBot.Services.Interfaces;

namespace DiabetesBot.Services;

public class WhatsAppService : IWhatsAppService
{
    private readonly HttpClient _httpClient;
    private readonly string _instanceName;
    private readonly ILogger<WhatsAppService> _logger;
    private readonly List<string> _sentMessages = new();

    public IReadOnlyList<string> SentMessages => _sentMessages;

    public WhatsAppService(HttpClient httpClient, ILogger<WhatsAppService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _instanceName = Environment.GetEnvironmentVariable("EVOLUTION_INSTANCE_NAME") ?? "diabetes-bot";
    }

    public async Task SendTextMessageAsync(string toPhoneNumber, string message)
    {
        _sentMessages.Add(message);

        var cleanNumber = toPhoneNumber.Replace("@s.whatsapp.net", "");
        var url = $"/message/sendText/{_instanceName}";

        var payload = new
        {
            number = cleanNumber,
            text = message
        };

        var json = JsonSerializer.Serialize(payload);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        try
        {
            var response = await _httpClient.PostAsync(url, content);

            if (!response.IsSuccessStatusCode)
            {
                var responseBody = await response.Content.ReadAsStringAsync();
                _logger.LogWarning(
                    "Não foi possível entregar a mensagem na Evolution API (verifique se o WhatsApp está conectado). Status: {StatusCode}, Body: {Body}",
                    response.StatusCode,
                    responseBody);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Evolution API indisponível no momento para envio ao número {Phone}.", cleanNumber);
        }
    }
}
