using System.ComponentModel.DataAnnotations;
using MonitorImpressoras.Api.Dominio;

namespace MonitorImpressoras.Api.Endpoints;

// Os contratos são separados das entidades para que mudar o banco não mude a API, e vice-versa.

public record NovaImpressora
{
    [Required, StringLength(100)]
    public string? Nome { get; init; }

    [Required, StringLength(100)]
    public string? Modelo { get; init; }
}

public record NovaLeitura
{
    [Required]
    public DateTimeOffset? ColetadaEm { get; init; }

    [Required]
    public EstadoImpressora? Estado { get; init; }

    [Required, Range(-50, 500)]
    public double? TemperaturaBico { get; init; }

    [Required, Range(-50, 200)]
    public double? TemperaturaMesa { get; init; }

    [Required, Range(0, 100)]
    public double? Progresso { get; init; }

    [StringLength(260)]
    public string? Arquivo { get; init; }
}

public record ImpressoraResposta(Guid Id, string Nome, string Modelo, DateTimeOffset CriadaEm);

public record LeituraResposta(
    long Id,
    DateTimeOffset ColetadaEm,
    EstadoImpressora Estado,
    double TemperaturaBico,
    double TemperaturaMesa,
    double Progresso,
    string? Arquivo);
