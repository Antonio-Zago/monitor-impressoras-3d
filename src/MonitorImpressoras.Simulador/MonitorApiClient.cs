using System.Net;
using System.Net.Http.Json;

namespace MonitorImpressoras.Simulador;

/// <summary>
/// Conversa com a API por HTTP. Não referencia o projeto da API de propósito: são programas
/// independentes, ligados só pelo contrato JSON, como será com os microsserviços.
/// </summary>
public class MonitorApiClient(HttpClient http)
{
    private record ImpressoraCadastrada(Guid Id, string Nome);

    public async Task<Guid> ObterOuCadastrarAsync(string nome, string modelo, CancellationToken ct)
    {
        var existentes = await http.GetFromJsonAsync<List<ImpressoraCadastrada>>("impressoras", ct) ?? [];
        if (existentes.Find(i => i.Nome == nome) is { } existente)
            return existente.Id;

        using var resposta = await http.PostAsJsonAsync("impressoras", new { nome, modelo }, ct);
        resposta.EnsureSuccessStatusCode();
        return (await resposta.Content.ReadFromJsonAsync<ImpressoraCadastrada>(ct))!.Id;
    }

    /// <returns><c>false</c> se a API não conhece a impressora (o banco foi recriado, por exemplo).</returns>
    public async Task<bool> EnviarLeituraAsync(Guid id, ImpressoraSimulada impressora, CancellationToken ct)
    {
        using var resposta = await http.PostAsJsonAsync($"impressoras/{id}/leituras", new
        {
            coletadaEm = DateTimeOffset.UtcNow,
            impressora.Estado,
            impressora.TemperaturaBico,
            impressora.TemperaturaMesa,
            impressora.Progresso,
            impressora.Arquivo
        }, ct);

        if (resposta.StatusCode == HttpStatusCode.NotFound)
            return false;

        resposta.EnsureSuccessStatusCode();
        return true;
    }
}
