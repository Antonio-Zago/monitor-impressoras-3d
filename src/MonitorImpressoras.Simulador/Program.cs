using Microsoft.Extensions.Options;
using MonitorImpressoras.Simulador;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddOptions<SimuladorOptions>()
    .BindConfiguration("Simulador")
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddHttpClient<MonitorApiClient>((sp, http) =>
{
    http.BaseAddress = sp.GetRequiredService<IOptions<SimuladorOptions>>().Value.ApiUrl;
    http.Timeout = TimeSpan.FromSeconds(5);
});

builder.Services.AddHostedService<SimuladorWorker>();

builder.Build().Run();
