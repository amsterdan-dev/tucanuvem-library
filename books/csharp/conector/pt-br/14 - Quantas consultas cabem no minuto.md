# 14. Quantas consultas cabem no minuto

Depois de uma falha, a padaria começa a consultar o relatório sem parar. O armazém faz a primeira consulta da manhã e recebe a mensagem “você já usou a sua cota”. Quem exatamente é “você” nessa resposta?

## Defina a unidade de consumo

O operador quer permitir duas consultas por minuto **para cada parceiro**. Há outras decisões possíveis. Podemos limitar o número simultâneo de relatórios em processamento, o volume de dados exportados ou o total de consultas do serviço inteiro. Essas políticas protegem recursos diferentes.

Escolha a primeira para a prova. Uma janela fixa começa com um orçamento e permite gastar até o limite antes da renovação. É fácil explicar e observar. Uma consequência é a possibilidade de uma rajada no fim de uma janela seguida de outra no começo da próxima. Uma janela deslizante distribui a observação pelo intervalo anterior. Um balde de fichas permite configurar reposição e capacidade de rajada. O [middleware de limitação do ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/performance/rate-limit?view=aspnetcore-10.0) oferece essas alternativas e o limite por concorrência.

## Particione depois de reconhecer

Em `aulas/14.cs` crie a política com o nome `lojas`. `RateLimitPartition` escolhe qual orçamento atende ao pedido. No ensaio usamos um cabeçalho com apenas duas identidades fictícias, transformadas no servidor em nomes conhecidos. Essa é uma simulação para um processo acessível somente pelo próprio contêiner. Em um serviço de verdade derive o identificador estável de uma credencial verificada e da autorização do parceiro. Um nome fornecido livremente pelo visitante permitiria escolher outra cota.

```csharp
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

static partial class Conector
{
    public static async Task Aula14(bool erro, string[] args)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.Services.AddRateLimiter(op =>
        {
            op.AddPolicy("lojas", ctx =>
            {
                string parceiro = ctx.User.Identity!.Name!;
                return RateLimitPartition.GetFixedWindowLimiter(erro ? "todos" : parceiro,
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 2, Window = TimeSpan.FromMinutes(1), QueueLimit = 0
                    });
            });
            op.OnRejected = (recusa, _) =>
            {
                var resposta = recusa.HttpContext.Response;
                resposta.StatusCode = 429;
                if (recusa.Lease.TryGetMetadata(MetadataName.RetryAfter, out var espera))
                    resposta.Headers.RetryAfter = Math.Ceiling(espera.TotalSeconds)
                        .ToString(CultureInfo.InvariantCulture);
                return ValueTask.CompletedTask;
            };
        });
        await using var app = builder.Build();
        app.Urls.Clear();
        app.Urls.Add("http://127.0.0.1:0");
        app.UseRouting();
        app.Use(async (ctx, seguir) =>
        {
            // Identidades fictícias exclusivas da prova local.
            string? nome = ctx.Request.Headers["LojaDeTeste"].ToString() switch
                { "1" => "padaria", "2" => "armazem", _ => null };
            if (nome is null) { ctx.Response.StatusCode = 401; return; }
            ctx.User = new(new System.Security.Claims.ClaimsIdentity(
                [new(System.Security.Claims.ClaimTypes.Name, nome)], "ensaio"));
            await seguir();
        });
        app.UseRateLimiter();
        app.MapGet("/consulta", () => Results.Ok()).RequireRateLimiting("lojas");
        using var http = await Cliente(app);
        async Task<int> Visitar(string nome)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, "/consulta");
            req.Headers.Add("LojaDeTeste", nome);
            using var r = await http.SendAsync(req);
            if ((int)r.StatusCode == 429 && r.Headers.RetryAfter is null) throw new Exception("prazo");
            return (int)r.StatusCode;
        }
        int[] codigos = [await Visitar("1"), await Visitar("1"), await Visitar("1"), await Visitar("2")];
        Console.WriteLine(string.Join(",", codigos));
        Exigir(codigos.SequenceEqual([200, 200, 429, 200]), "cota compartilhada");
    }
}
```

Observe a ordem. Primeiro resolvemos a rota. Depois preparamos o usuário de teste. Só então o limitador consulta a identidade e aplica a política associada à operação. Com fila de tamanho zero, uma tentativa sem permissão recebe resposta imediata. No caminho de recusa usamos 429 e, quando há estimativa, arredondamos a espera para cima. O [RFC 6585](https://www.rfc-editor.org/rfc/rfc6585.html#section-4) descreve esse estado e a possibilidade de incluir `Retry-After`.

```bash
docker compose run --rm -T dev bash montar 14 aula
docker compose run --rm -T dev bash montar 14 erro

./m aula 14
./m erro 14
docker compose run --rm -T dev bash validar 14
```

Três chamadas da padaria, seguidas por uma do armazém, produzem `200,200,429,200`. No defeito, a chave comum `todos` faz o armazém pagar pela rajada alheia. As três primeiras respostas coincidem. O teste só distingue os desenhos ao incluir quem deveria estar protegido.

## A promessa muda com outra réplica

A política deste exercício guarda o estado no processo. Duas instâncias com orçamentos próprios de duas chamadas podem admitir até quatro no mesmo período se o tráfego se dividir entre elas. Um reinício também repõe o estado local. Uma cota comercial compartilhada exige coordenação comum ou uma divisão deliberada do orçamento, além de regras para uma falha do coordenador.

**Decisão de operação.** Uma loja envia duas consultas de um ano inteiro. Outra envia dez consultas de um minuto. A contagem de requisições basta para evitar esgotamento do banco?

**Resposta.** Um pedido pode custar mais do que todos os demais. Combine limite de período, tamanho de resposta, concorrência e orçamento de tempo da consulta. Dê ao cliente orientação suficiente para ajustar o ritmo. Vamos publicar um pequeno manual no qual ele pode experimentar a consulta sem consumir nada de uma loja de verdade.

---

[A resposta que se perdeu](13%20-%20A%20resposta%20que%20se%20perdeu.md) · [Sumário](Sum%C3%A1rio.md) · [Um manual que faz a chamada](15%20-%20Um%20manual%20que%20faz%20a%20chamada.md)
