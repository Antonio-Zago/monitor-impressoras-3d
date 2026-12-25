using MonitorImpressoras.Simulador;

namespace MonitorImpressoras.Testes;

public class ImpressoraSimuladaTests
{
    private static readonly TimeSpan UmSegundo = TimeSpan.FromSeconds(1);

    [Fact]
    public void Comeca_parada_e_fria()
    {
        var impressora = new ImpressoraSimulada("Teste", new Random(1));

        Assert.Equal(Estados.Parada, impressora.Estado);
        Assert.Equal(25, impressora.TemperaturaBico);
        Assert.Equal(0, impressora.Progresso);
    }

    [Fact]
    public void So_imprime_depois_de_aquecer()
    {
        var impressora = new ImpressoraSimulada("Teste", new Random(1));
        var passouPorAquecendo = false;

        for (var s = 0; s < 120 && impressora.Estado != Estados.Imprimindo; s++)
        {
            impressora.Avancar(UmSegundo);
            passouPorAquecendo |= impressora.Estado == Estados.Aquecendo;
        }

        Assert.True(passouPorAquecendo);
        Assert.Equal(Estados.Imprimindo, impressora.Estado);
        Assert.InRange(impressora.TemperaturaBico, 218, 220);
        Assert.InRange(impressora.TemperaturaMesa, 58, 60);
        Assert.NotNull(impressora.Arquivo);
    }

    [Fact]
    public void Em_uma_simulacao_longa_passa_por_todos_os_estados_sem_sair_dos_limites()
    {
        var impressora = new ImpressoraSimulada("Teste", new Random(1));
        var vistos = new HashSet<string>();
        var terminouAlguma = false;

        for (var s = 0; s < 20_000; s++)
        {
            impressora.Avancar(UmSegundo);
            vistos.Add(impressora.Estado);
            terminouAlguma |= impressora is { Estado: Estados.Parada, Progresso: 100 };

            Assert.InRange(impressora.Progresso, 0, 100);
            Assert.InRange(impressora.TemperaturaBico, 25, 220);
            Assert.InRange(impressora.TemperaturaMesa, 25, 60);
        }

        Assert.True(terminouAlguma);
        Assert.Equal(5, vistos.Count);
    }
}
