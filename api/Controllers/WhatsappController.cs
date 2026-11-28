using DiabetesBot.Models.WhatsApp;
using DiabetesBot.Services;
using DiabetesBot.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DiabetesBot.Controllers;

[ApiController]
[Route("webhook/whatsapp")]
public class WhatsappController : ControllerBase
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<WhatsappController> _logger;

    public WhatsappController(
        IServiceScopeFactory scopeFactory,
        ILogger<WhatsappController> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    [HttpPost]
    public IActionResult ReceiveWebhook([FromBody] EvolutionWebhookPayload? payload)
    {
        if (payload?.Event != "messages.upsert" || payload.Data == null)
            return Ok();

        if (payload.Data.Key.FromMe || payload.Data.Key.RemoteJid.Contains("@g.us"))
            return Ok();

        var phoneNumber = payload.Data.Key.RemoteJid.Replace("@s.whatsapp.net", "");
        var text = payload.Data.Message?.Conversation
                   ?? payload.Data.Message?.ExtendedTextMessage?.Text;

        if (string.IsNullOrWhiteSpace(text))
            return Ok();

        _ = Task.Run(async () =>
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var orchestrator = scope.ServiceProvider.GetRequiredService<IBotOrchestratorService>();
                await orchestrator.ProcessMessageAsync(phoneNumber, text);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Falha ao processar mensagem recebida de {Phone}.", phoneNumber);
            }
        });

        return Ok();
    }

    [HttpPost("simular")]
    public async Task<IActionResult> SimulateMessage([FromBody] SimulationRequest? request)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Mensagem))
        {
            return BadRequest(new { erro = "Informe os campos 'telefone' e 'mensagem' no corpo da requisição." });
        }

        var phone = string.IsNullOrWhiteSpace(request.Telefone) ? "5547999999999" : request.Telefone.Trim();

        using var scope = _scopeFactory.CreateScope();
        var orchestrator = scope.ServiceProvider.GetRequiredService<IBotOrchestratorService>();
        var whatsAppService = scope.ServiceProvider.GetRequiredService<IWhatsAppService>() as WhatsAppService;

        await orchestrator.ProcessMessageAsync(phone, request.Mensagem);

        return Ok(new
        {
            telefone = phone,
            mensagemRecebida = request.Mensagem,
            respostasDoBot = whatsAppService?.SentMessages ?? []
        });
    }

    public sealed class SimulationRequest
    {
        public string Telefone { get; set; } = "5547999999999";
        public string Mensagem { get; set; } = string.Empty;
    }
}
