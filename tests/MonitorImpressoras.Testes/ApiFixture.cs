using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MonitorImpressoras.Api.Dados;
using Npgsql;
using Testcontainers.PostgreSql;

namespace MonitorImpressoras.Testes;

/// <summary>
/// Sobe a API em memória contra um PostgreSQL de verdade. Um banco em memória não testaria
/// o índice único, as migrations nem as regras de data do PostgreSQL.
/// <para>
/// Com a variável TESTES_POSTGRES definida, usa esse servidor e não precisa de Docker: cria um banco
/// com nome aleatório e o apaga no final. Sem ela, sobe um container descartável.
/// </para>
/// </summary>
public class ApiFixture : WebApplicationFactory<MonitorDbContext>, IAsyncLifetime
{
    private PostgreSqlContainer? _container;
    private string _conexao = "";

    public async Task InitializeAsync()
    {
        if (Environment.GetEnvironmentVariable("TESTES_POSTGRES") is { Length: > 0 } servidor)
        {
            _conexao = new NpgsqlConnectionStringBuilder(servidor)
            {
                Database = $"monitor_testes_{Guid.NewGuid():N}"
            }.ConnectionString;
            return;
        }

        _container = new PostgreSqlBuilder("postgres:17-alpine").Build();
        await _container.StartAsync();
        _conexao = _container.GetConnectionString();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ConnectionStrings:Monitor", _conexao);

    async Task IAsyncLifetime.DisposeAsync()
    {
        if (_container is null)
        {
            await using var escopo = Services.CreateAsyncScope();
            await escopo.ServiceProvider.GetRequiredService<MonitorDbContext>().Database.EnsureDeletedAsync();
        }

        await base.DisposeAsync();

        if (_container is not null)
            await _container.DisposeAsync();
    }
}
