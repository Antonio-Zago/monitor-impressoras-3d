using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using MonitorImpressoras.Api.Dados;
using MonitorImpressoras.Api.Dominio;
using Npgsql;

namespace MonitorImpressoras.Api.Endpoints;

public static class ImpressorasEndpoints
{
    private static readonly TimeSpan ToleranciaRelogio = TimeSpan.FromMinutes(5);

    private static readonly Expression<Func<Impressora, ImpressoraResposta>> ParaImpressora =
        i => new ImpressoraResposta(i.Id, i.Nome, i.Modelo, i.CriadaEm);

    private static readonly Expression<Func<Leitura, LeituraResposta>> ParaLeitura =
        l => new LeituraResposta(l.Id, l.ColetadaEm, l.Estado, l.TemperaturaBico, l.TemperaturaMesa, l.Progresso, l.Arquivo);

    public static void MapImpressoras(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/impressoras").WithTags("Impressoras");

        grupo.MapPost("/", Cadastrar);
        grupo.MapGet("/", Listar);
        grupo.MapGet("/{id:guid}", Obter);
        grupo.MapPost("/{id:guid}/leituras", RegistrarLeitura);
        grupo.MapGet("/{id:guid}/leituras", ListarLeituras);
        grupo.MapGet("/{id:guid}/leituras/ultima", ObterUltimaLeitura);
    }

    private static async Task<Results<Created<ImpressoraResposta>, ProblemHttpResult>> Cadastrar(
        NovaImpressora dados, MonitorDbContext db, TimeProvider relogio, CancellationToken ct)
    {
        var impressora = new Impressora
        {
            Nome = dados.Nome!.Trim(),
            Modelo = dados.Modelo!.Trim(),
            CriadaEm = relogio.GetUtcNow()
        };
        db.Impressoras.Add(impressora);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        // Quem garante o nome único é o índice do banco. Consultar antes de gravar
        // deixaria passar dois cadastros simultâneos com o mesmo nome.
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return TypedResults.Problem(
                $"Já existe uma impressora chamada '{impressora.Nome}'.", statusCode: StatusCodes.Status409Conflict);
        }

        var resposta = new ImpressoraResposta(impressora.Id, impressora.Nome, impressora.Modelo, impressora.CriadaEm);
        return TypedResults.Created($"/impressoras/{impressora.Id}", resposta);
    }

    private static Task<List<ImpressoraResposta>> Listar(MonitorDbContext db, CancellationToken ct) =>
        db.Impressoras.OrderBy(i => i.Nome).Select(ParaImpressora).ToListAsync(ct);

    private static async Task<Results<Ok<ImpressoraResposta>, NotFound>> Obter(
        Guid id, MonitorDbContext db, CancellationToken ct)
    {
        var impressora = await db.Impressoras.Where(i => i.Id == id).Select(ParaImpressora).FirstOrDefaultAsync(ct);
        return impressora is null ? TypedResults.NotFound() : TypedResults.Ok(impressora);
    }

    private static async Task<Results<Created, NotFound, ValidationProblem>> RegistrarLeitura(
        Guid id, NovaLeitura dados, MonitorDbContext db, TimeProvider relogio, CancellationToken ct)
    {
        // O PostgreSQL só aceita DateTimeOffset em UTC (offset zero).
        var coletadaEm = dados.ColetadaEm!.Value.ToUniversalTime();

        // Uma leitura "do futuro" ficaria presa como a última até aquela data chegar.
        if (coletadaEm > relogio.GetUtcNow() + ToleranciaRelogio)
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                [nameof(NovaLeitura.ColetadaEm)] = ["A data da leitura está no futuro."]
            });

        if (!await db.Impressoras.AnyAsync(i => i.Id == id, ct))
            return TypedResults.NotFound();

        db.Leituras.Add(new Leitura
        {
            ImpressoraId = id,
            ColetadaEm = coletadaEm,
            Estado = dados.Estado!.Value,
            TemperaturaBico = dados.TemperaturaBico!.Value,
            TemperaturaMesa = dados.TemperaturaMesa!.Value,
            Progresso = dados.Progresso!.Value,
            Arquivo = dados.Arquivo
        });
        await db.SaveChangesAsync(ct);

        return TypedResults.Created();
    }

    private static async Task<Results<Ok<List<LeituraResposta>>, NotFound>> ListarLeituras(
        Guid id, MonitorDbContext db, CancellationToken ct, [Range(1, 500)] int limite = 50)
    {
        if (!await db.Impressoras.AnyAsync(i => i.Id == id, ct))
            return TypedResults.NotFound();

        return TypedResults.Ok(await MaisRecentes(db, id).Take(limite).Select(ParaLeitura).ToListAsync(ct));
    }

    private static async Task<Results<Ok<LeituraResposta>, NotFound>> ObterUltimaLeitura(
        Guid id, MonitorDbContext db, CancellationToken ct)
    {
        var leitura = await MaisRecentes(db, id).Select(ParaLeitura).FirstOrDefaultAsync(ct);
        return leitura is null ? TypedResults.NotFound() : TypedResults.Ok(leitura);
    }

    private static IQueryable<Leitura> MaisRecentes(MonitorDbContext db, Guid impressoraId) =>
        db.Leituras
            .Where(l => l.ImpressoraId == impressoraId)
            .OrderByDescending(l => l.ColetadaEm)
            .ThenByDescending(l => l.Id);
}
