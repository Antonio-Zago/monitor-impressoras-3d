using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MonitorImpressoras.Simulador;

namespace MonitorImpressoras.Testes;

public class ApiTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private readonly HttpClient _http = api.CreateClient();

    [Fact]
    public async Task Health_responde_com_banco_no_ar()
    {
        Assert.Equal(HttpStatusCode.OK, (await _http.GetAsync("/health")).StatusCode);
    }

    [Fact]
    public async Task Cadastra_e_consulta_impressora()
    {
        var resposta = await _http.PostAsJsonAsync("/impressoras", new { nome = "Cadastro", modelo = "AD5X" });

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        var impressora = await _http.GetFromJsonAsync<JsonElement>(resposta.Headers.Location);
        Assert.Equal("Cadastro", impressora.GetProperty("nome").GetString());
    }

    [Fact]
    public async Task Nome_repetido_retorna_conflito()
    {
        await CadastrarAsync("Repetida");

        var resposta = await _http.PostAsJsonAsync("/impressoras", new { nome = "Repetida", modelo = "AD5X" });

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
    }

    [Fact]
    public async Task Nome_vazio_e_invalido()
    {
        var resposta = await _http.PostAsJsonAsync("/impressoras", new { nome = " ", modelo = "AD5X" });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Ultima_leitura_e_a_coletada_por_ultimo_mesmo_se_chegar_antes()
    {
        var id = await CadastrarAsync("Fora de ordem");
        var agora = DateTimeOffset.UtcNow;
        await EnviarAsync(id, agora, progresso: 50);
        await EnviarAsync(id, agora.AddMinutes(-1), progresso: 40);

        var ultima = await _http.GetFromJsonAsync<JsonElement>($"/impressoras/{id}/leituras/ultima");

        Assert.Equal(50, ultima.GetProperty("progresso").GetDouble());
        Assert.Equal("Imprimindo", ultima.GetProperty("estado").GetString());
    }

    [Fact]
    public async Task Aceita_data_com_fuso_de_brasilia()
    {
        var id = await CadastrarAsync("Fuso");

        var resposta = await EnviarAsync(id, DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-3)));

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
    }

    [Fact]
    public async Task Rejeita_leitura_do_futuro_ou_com_progresso_impossivel()
    {
        var id = await CadastrarAsync("Invalida");

        var futuro = await EnviarAsync(id, DateTimeOffset.UtcNow.AddHours(1));
        var progresso = await EnviarAsync(id, DateTimeOffset.UtcNow, progresso: 101);

        Assert.Equal(HttpStatusCode.BadRequest, futuro.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, progresso.StatusCode);
    }

    [Theory]
    [InlineData("Voando")]
    [InlineData(2)]
    public async Task Estado_desconhecido_ou_numerico_e_invalido(object estado)
    {
        var resposta = await _http.PostAsJsonAsync($"/impressoras/{Guid.NewGuid()}/leituras", new
        {
            coletadaEm = DateTimeOffset.UtcNow, estado, temperaturaBico = 220, temperaturaMesa = 60, progresso = 10
        });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Listagem_respeita_o_limite_e_valida_a_faixa()
    {
        var id = await CadastrarAsync("Limite");
        for (var i = 0; i < 3; i++)
            await EnviarAsync(id, DateTimeOffset.UtcNow);

        var leituras = await _http.GetFromJsonAsync<JsonElement>($"/impressoras/{id}/leituras?limite=2");
        var invalido = await _http.GetAsync($"/impressoras/{id}/leituras?limite=0");

        Assert.Equal(2, leituras.GetArrayLength());
        Assert.Equal(HttpStatusCode.BadRequest, invalido.StatusCode);
    }

    [Fact]
    public async Task Impressora_desconhecida_retorna_404()
    {
        var resposta = await EnviarAsync(Guid.NewGuid(), DateTimeOffset.UtcNow);

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    /// <summary>Usa o cliente real do simulador: se o contrato JSON de um dos lados mudar, este teste quebra.</summary>
    [Fact]
    public async Task Simulador_e_api_falam_o_mesmo_contrato()
    {
        var cliente = new MonitorApiClient(_http);
        var simulada = new ImpressoraSimulada("Contrato", new Random(1));

        var id = await cliente.ObterOuCadastrarAsync(simulada.Nome, "Simulador FDM", default);
        var mesmoId = await cliente.ObterOuCadastrarAsync(simulada.Nome, "Simulador FDM", default);

        Assert.Equal(id, mesmoId);
        Assert.True(await cliente.EnviarLeituraAsync(id, simulada, default));
        Assert.False(await cliente.EnviarLeituraAsync(Guid.NewGuid(), simulada, default));
        var ultima = await _http.GetFromJsonAsync<JsonElement>($"/impressoras/{id}/leituras/ultima");
        Assert.Equal("Parada", ultima.GetProperty("estado").GetString());
    }

    private async Task<Guid> CadastrarAsync(string nome)
    {
        var resposta = await _http.PostAsJsonAsync("/impressoras", new { nome, modelo = "AD5X" });
        resposta.EnsureSuccessStatusCode();
        return (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private Task<HttpResponseMessage> EnviarAsync(Guid id, DateTimeOffset coletadaEm, double progresso = 10) =>
        _http.PostAsJsonAsync($"/impressoras/{id}/leituras", new
        {
            coletadaEm,
            estado = "Imprimindo",
            temperaturaBico = 220,
            temperaturaMesa = 60,
            progresso,
            arquivo = "peca.gcode"
        });
}
