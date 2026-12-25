namespace MonitorImpressoras.Api.Dominio;

/// <summary>Retrato da impressora em um instante. Uma leitura nunca é alterada depois de gravada.</summary>
public class Leitura
{
    public long Id { get; init; }
    public Guid ImpressoraId { get; init; }

    /// <summary>Quando a impressora foi lida, e não quando a API recebeu. As duas podem divergir se a rede cair.</summary>
    public DateTimeOffset ColetadaEm { get; init; }

    public EstadoImpressora Estado { get; init; }
    public double TemperaturaBico { get; init; }
    public double TemperaturaMesa { get; init; }
    public double Progresso { get; init; }
    public string? Arquivo { get; init; }
}
