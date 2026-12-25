using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using MonitorImpressoras.Api.Dados;
using MonitorImpressoras.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<MonitorDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Monitor")));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddValidation();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks().AddDbContextCheck<MonitorDbContext>();

// Estados trafegam como texto ("Imprimindo"), não como número.
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false)));

var app = builder.Build();

// JSON inválido é erro de quem chamou (400). Sem isto, em desenvolvimento ele viraria 500.
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = ex => ex is BadHttpRequestException invalida
        ? invalida.StatusCode
        : StatusCodes.Status500InternalServerError
});
app.UseStatusCodePages();

app.MapOpenApi();
app.MapHealthChecks("/health");
app.MapImpressoras();

// Aplicar migrations ao subir é prático com uma única instância. Com várias réplicas
// (fase 4, no ECS), isso passa a ser uma etapa separada do deploy.
await using (var escopo = app.Services.CreateAsyncScope())
    await escopo.ServiceProvider.GetRequiredService<MonitorDbContext>().Database.MigrateAsync();

app.Run();
