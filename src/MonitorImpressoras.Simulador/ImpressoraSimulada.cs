namespace MonitorImpressoras.Simulador;

/// <summary>
/// Máquina de estados de uma impressora FDM:
/// Parada → Aquecendo → Imprimindo (com pausas) → Parada, com chance de Erro no caminho.
/// Não conhece rede nem relógio: o tempo entra por <see cref="Avancar"/>, o que a torna fácil de testar.
/// </summary>
public class ImpressoraSimulada(string nome, Random sorteio)
{
    private const double Ambiente = 25;
    private const double AlvoBico = 220;
    private const double AlvoMesa = 60;

    private static readonly string[] Arquivos = ["suporte-headset.gcode", "engrenagem.gcode", "vaso-espiral.gcode"];

    private double _segundosNoEstado;
    private double _duracaoDoEstado = sorteio.Next(3, 15);

    public string Nome { get; } = nome;
    public string Estado { get; private set; } = Estados.Parada;
    public double TemperaturaBico { get; private set; } = Ambiente;
    public double TemperaturaMesa { get; private set; } = Ambiente;
    public double Progresso { get; private set; }
    public string? Arquivo { get; private set; }

    public void Avancar(TimeSpan intervalo)
    {
        var segundos = intervalo.TotalSeconds;
        _segundosNoEstado += segundos;
        AjustarTemperaturas(segundos);

        switch (Estado)
        {
            case Estados.Parada when _segundosNoEstado >= _duracaoDoEstado:
                Arquivo = Arquivos[sorteio.Next(Arquivos.Length)];
                Progresso = 0;
                MudarPara(Estados.Aquecendo);
                break;

            case Estados.Aquecendo when TemperaturaBico >= AlvoBico - 2 && TemperaturaMesa >= AlvoMesa - 2:
                MudarPara(Estados.Imprimindo);
                break;

            case Estados.Imprimindo:
                // Acelerado de propósito: cada impressão leva cerca de 2 minutos.
                Progresso = Math.Min(100, Progresso + segundos * 0.8);
                if (Progresso >= 100)
                    MudarPara(Estados.Parada, duracao: 15);
                else if (Sorteou(0.002, segundos))
                    MudarPara(Estados.Erro, duracao: 20);
                else if (Sorteou(0.005, segundos))
                    MudarPara(Estados.Pausada, duracao: 10);
                break;

            case Estados.Pausada when _segundosNoEstado >= _duracaoDoEstado:
                MudarPara(Estados.Imprimindo);
                break;

            case Estados.Erro when _segundosNoEstado >= _duracaoDoEstado:
                MudarPara(Estados.Parada, duracao: 10);
                break;
        }
    }

    private void AjustarTemperaturas(double segundos)
    {
        var aquecida = Estado is Estados.Aquecendo or Estados.Imprimindo or Estados.Pausada;
        TemperaturaBico = Aproximar(TemperaturaBico, aquecida ? AlvoBico : Ambiente, segundos * 10);
        TemperaturaMesa = Aproximar(TemperaturaMesa, aquecida ? AlvoMesa : Ambiente, segundos * 2);
    }

    private static double Aproximar(double atual, double alvo, double passo) =>
        atual < alvo ? Math.Min(alvo, atual + passo) : Math.Max(alvo, atual - passo);

    /// <summary>Converte "chance por segundo" para o intervalo decorrido.</summary>
    private bool Sorteou(double chancePorSegundo, double segundos) =>
        sorteio.NextDouble() < 1 - Math.Pow(1 - chancePorSegundo, segundos);

    private void MudarPara(string estado, double duracao = 0)
    {
        Estado = estado;
        _segundosNoEstado = 0;
        _duracaoDoEstado = duracao;
    }
}

public static class Estados
{
    public const string Parada = "Parada";
    public const string Aquecendo = "Aquecendo";
    public const string Imprimindo = "Imprimindo";
    public const string Pausada = "Pausada";
    public const string Erro = "Erro";
}
