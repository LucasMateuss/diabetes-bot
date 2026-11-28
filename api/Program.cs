using System.Text;
using System.Text.Json;
using DiabetesBot.Data;
using DiabetesBot.Data.Seeds;
using DiabetesBot.Extensions;
using DotNetEnv;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

Env.TraversePath().Load();

builder.Services
    .AddDatabase()
    .AddExternalIntegrations()
    .AddApplicationServices()
    .AddOpenApi()
    .AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.SuppressModelStateInvalidFilter = true;
    });

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    try
    {
        await dbContext.Database.MigrateAsync();
        await TacoSeeder.SeedAsync(dbContext, logger);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Falha ao conectar ou migrar o banco PostgreSQL. Verifique se o container Docker (docker compose up -d) está em execução.");
    }
}

_ = Task.Run(async () =>
{
    try
    {
        var evolutionUrl = Environment.GetEnvironmentVariable("EVOLUTION_API_URL") ?? "http://localhost:8080";
        var apiKey = Environment.GetEnvironmentVariable("EVOLUTION_API_KEY") ?? "minha_chave_secreta_tcc";
        var instanceName = Environment.GetEnvironmentVariable("EVOLUTION_INSTANCE_NAME") ?? "diabetes-bot";
        var instanceToken = Environment.GetEnvironmentVariable("EVOLUTION_INSTANCE_TOKEN") ?? "3AA35608-0949-4995-A32A-CCAEE0618DF8";

        using var http = new HttpClient { BaseAddress = new Uri(evolutionUrl), Timeout = TimeSpan.FromSeconds(5) };
        http.DefaultRequestHeaders.Add("apikey", apiKey);

        var checkResponse = await http.GetAsync("/instance/fetchInstances");
        if (!checkResponse.IsSuccessStatusCode)
            return;

        var body = await checkResponse.Content.ReadAsStringAsync();
        if (!body.Contains($"\"{instanceName}\"", StringComparison.OrdinalIgnoreCase))
        {
            var createPayload = new
            {
                instanceName,
                token = instanceToken,
                integration = "WHATSAPP-BAILEYS",
                qrcode = true,
                webhook = new
                {
                    url = "http://host.docker.internal:5000/webhook/whatsapp",
                    byEvents = false,
                    base64 = false,
                    events = new[] { "MESSAGES_UPSERT" }
                }
            };

            var content = new StringContent(JsonSerializer.Serialize(createPayload), Encoding.UTF8, "application/json");
            await http.PostAsync("/instance/create", content);
        }
    }
    catch
    {
        // Ignora caso o container da Evolution API ainda não esteja ativo
    }
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/", async (AppDbContext db) =>
{
    var dbConnected = await db.Database.CanConnectAsync();
    var tacoCount = dbConnected ? await db.Alimentos.CountAsync() : 0;

    return Results.Ok(new
    {
        sistema = "DiabetesBot API",
        status = "Online",
        bancoDeDadosConectado = dbConnected,
        alimentosTacoCarregados = tacoCount,
        endpoints = new
        {
            webhookWhatsApp = "POST /webhook/whatsapp",
            openApiSpec = "GET /openapi/v1.json"
        }
    });
});

app.MapControllers();

app.Run();
