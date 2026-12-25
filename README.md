# Monitor de Impressoras 3D

API que recebe e guarda a telemetria de impressoras 3D: estado, temperaturas e progresso. Um simulador gera os dados, então dá para testar tudo sem ter uma impressora.

**Situação:** fase 1 (API, banco e simulador). A execução em containers está em construção.

```mermaid
flowchart LR
    S[Simulador<br/>.NET Worker] -- HTTP/JSON --> A[API<br/>ASP.NET Core 10]
    A -- EF Core --> B[(PostgreSQL 17)]
```

## Como rodar

Precisa do SDK do .NET 10 e de um PostgreSQL. Na primeira janela do PowerShell:

```powershell
$env:ConnectionStrings__Monitor = "Host=localhost;Database=monitor;Username=SEU_USUARIO;Password=SUA_SENHA"
dotnet run --project src/MonitorImpressoras.Api
```

A API cria o banco e as tabelas ao subir, se o usuário tiver permissão. Em outra janela:

```powershell
dotnet run --project src/MonitorImpressoras.Simulador
```

A API fica em http://localhost:8080 e o simulador envia leituras de 3 impressoras. Os endpoints estão prontos para uso em `requisicoes.http`, e a especificação OpenAPI em `/openapi/v1.json`.

## Testes

```
dotnet test
```

Os testes da API usam um PostgreSQL de verdade. Por padrão, sobem um container descartável (Testcontainers). Para usar um servidor existente, sem Docker:

```powershell
$env:TESTES_POSTGRES = "Host=localhost;Username=SEU_USUARIO;Password=SUA_SENHA"
dotnet test
```

Eles criam um banco `monitor_testes_...` e o apagam no final. Para rodar só os que não usam banco: `dotnet test --filter ImpressoraSimuladaTests`.

## Endpoints

| Método | Rota | O que faz |
|---|---|---|
| POST | `/impressoras` | Cadastra. Nome repetido retorna 409 |
| GET | `/impressoras` | Lista |
| GET | `/impressoras/{id}` | Consulta uma |
| POST | `/impressoras/{id}/leituras` | Registra uma leitura |
| GET | `/impressoras/{id}/leituras?limite=50` | Leituras mais recentes (até 500) |
| GET | `/impressoras/{id}/leituras/ultima` | Situação atual |
| GET | `/health` | Saúde da API e do banco |

A API ainda não tem autenticação, então não a exponha fora da sua máquina.

## Decisões técnicas

- **Nome único garantido pelo banco.** Consultar antes de gravar deixaria passar dois cadastros simultâneos. O índice único não deixa, e a API traduz o erro em 409.
- **"Última leitura" usa a hora da coleta.** Se a rede atrasar uma leitura antiga, ela não passa na frente da mais nova.
- **O simulador não referencia o projeto da API.** São programas independentes, ligados pelo contrato JSON. Um teste usa o cliente real do simulador contra a API para acusar quebra de contrato.
- **Simulação sem relógio nem rede.** A classe `ImpressoraSimulada` recebe o tempo decorrido, então 5 horas de impressão são testadas em milissegundos.
- **PostgreSQL.** Gratuito, leve em container e com a extensão pgvector, que servirá para a busca semântica da fase de IA.

## Limites conhecidos, que a fase 2 resolve

- Se a API cair, as leituras do período se perdem. Com RabbitMQ, elas esperam na fila.
- Uma leitura reenviada é gravada duas vezes. Falta idempotência.
- As leituras crescem sem limite. Falta uma política de retenção.

## Próximas fases

2. Microsserviços com RabbitMQ e coletor para a Flashforge AD5X
3. Assistente com IA (RAG e tool calling)
4. AWS com CI/CD
5. Painel em Angular
6. Login com Entra ID
