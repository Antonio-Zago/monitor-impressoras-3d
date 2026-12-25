namespace MonitorImpressoras.Api.Dominio;

public class Impressora
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required string Nome { get; init; }
    public required string Modelo { get; init; }
    public DateTimeOffset CriadaEm { get; init; }
}
