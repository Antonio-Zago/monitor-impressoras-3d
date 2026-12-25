using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace MonitorImpressoras.Simulador;

public class SimuladorOptions
{
    [Required]
    public Uri? ApiUrl { get; init; }

    [Range(1, 100)]
    public int Quantidade { get; init; } = 3;

    [Range(1, 60)]
    public int IntervaloSegundos { get; init; } = 2;
}

public class SimuladorWorker(
    MonitorApiClient api, IOptions<SimuladorOptions> options, ILogger<SimuladorWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var intervalo = TimeSpan.FromSeconds(options.Value.IntervaloSegundos);
        var impressoras = Enumerable.Range(1, options.Value.Quantidade)
            .Select(n => new ImpressoraSimulada($"Simulada {n:00}", new Random()))
            .ToList();
        var ids = new Dictionary<string, Guid>();

        logger.LogInformation("Simulando {Quantidade} impressoras a cada {Intervalo}s", impressoras.Count, intervalo.TotalSeconds);

        using var timer = new PeriodicTimer(intervalo);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            foreach (var impressora in impressoras)
            {
                var estadoAnterior = impressora.Estado;
                impressora.Avancar(intervalo);
                if (impressora.Estado != estadoAnterior)
                    logger.LogInformation("{Nome}: {De} -> {Para}", impressora.Nome, estadoAnterior, impressora.Estado);
            }

            await EnviarAsync(impressoras, ids, stoppingToken);
        }
    }

    private async Task EnviarAsync(List<ImpressoraSimulada> impressoras, Dictionary<string, Guid> ids, CancellationToken ct)
    {
        try
        {
            foreach (var impressora in impressoras)
            {
                if (!ids.TryGetValue(impressora.Nome, out var id))
                    ids[impressora.Nome] = id = await api.ObterOuCadastrarAsync(impressora.Nome, "Simulador FDM", ct);

                if (!await api.EnviarLeituraAsync(id, impressora, ct))
                    ids.Remove(impressora.Nome); // recadastra no próximo ciclo
            }
        }
        // API fora do ar não derruba o simulador: as leituras deste ciclo se perdem e ele tenta de novo
        // no próximo. Essa perda é um dos problemas que o RabbitMQ resolve na fase 2.
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            logger.LogWarning("Não consegui enviar leituras: {Erro}", ex.Message);
        }
    }
}
