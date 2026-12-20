# 28. Quem segura o crachá

A recepção consulta o quadro. A portaria movimenta o veículo. Alguém da recepção descobre o endereço usado pela portaria. Como evitar que saber o endereço seja suficiente para agir?

Primeiro identificamos uma credencial apresentada. Depois consultamos o papel autorizado a tomar a decisão. Uma credencial desconhecida recebe 401. Quem se apresenta com um papel inadequado recebe 403. O ensaio usa identificadores descartáveis gerados em memória e cadastrados para uma sessão fictícia.

O filtro envolve o manipulador e chama `next` só depois da autorização. A ausência de credencial e o papel de consulta deixam a versão da reserva intacta. Ao enviar o crachá da portaria, a primeira entrada válida ainda pode ocorrer. Colocar o papel no corpo do pedido permitiria que o cliente concedesse permissão a si mesmo.

### Arquivo `aulas/28Papeis.cs`

```csharp
public sealed class Papeis() : Etapa(28, "401,403,204", "401,204,409")
{
    public override string Sql => """
        create table if not exists cracha(chave text primary key, papel text not null)
        """;
    public override void Mapear(WebApplication app,Banco db)
    {
        app.MapPost("/operacao",async (Movimento m) =>
            Results.StatusCode(await Portaria.Mover(db,m)))
            .AddEndpointFilter(async (ctx, next) =>
            {
                var chave = ctx.HttpContext.Request.Headers["X-Turno"].ToString();
                var papel = await db.Ler("select papel from cracha where chave=$1",chave);
                if (papel == "-") return Results.Unauthorized();
                if (papel != "portao") return Results.StatusCode(403);
                return await next(ctx);
            });
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        var chave = Guid.NewGuid().ToString("N");
        var ver = Guid.NewGuid().ToString("N");
        await db.Mudar("insert into cracha values($1,'portao'),($2,'consulta')",chave,ver);
        await Reenvio.Reservar(db,new Pedido(21,"U21","Lua"));
        async Task<int> Bater(string? token)
        {
            using var req = new HttpRequestMessage(HttpMethod.Post,"/operacao")
                { Content=JsonContent.Create(new Movimento("U21",1,"patio")) };
            if (token != null) req.Headers.Add("X-Turno",token);
            using var res = await mesa.Http.SendAsync(req);
            return (int)res.StatusCode;
        }
        return $"{await Bater(null)},{await Bater(risco ? chave : ver)},{await Bater(chave)}";
    }
}
```

## Na bancada

Troque o segundo crachá pelo de portaria. A segunda tentativa passa e a terceira disputa uma mudança que já ocorreu. A prova expõe a diferença entre recusa de acesso e conflito de negócio. Este é um modelo local. A tabela guarda credenciais didáticas em claro e não cobre validade, revogação, transporte seguro ou identidade de pessoas.

```bash
docker compose run --rm -T dev bash montar aula 28
docker compose run --rm -T dev bash montar erro 28
docker compose run --rm -T dev bash montar aula 28
```

```text
28 OK | 401,403,204 | alvo 401,403,204
28 DIVERGIU | 401,204,409 | alvo 401,403,204
28 OK | 401,403,204 | alvo 401,403,204
```

Com o atalho, rode `./m aula 28`, depois `./m erro 28` (saída 42) e novamente `./m aula 28`.

## Agora é com você

Outra rota antiga ainda chama `Mover`. O filtro novo a protege automaticamente? Desenhe todos os caminhos até o comando.

## Uma forma de conferir

O filtro pertence à rota de operação. As entradas antigas passam ao redor dele. Precisamos retirar esses caminhos, testar o acesso pelo endereço antigo e rever a autorização de cada operação restante antes de qualquer exposição externa. O laboratório continua restrito à máquina de estudo.

[Filtros de endpoints no ASP.NET Core](https://learn.microsoft.com/pt-br/aspnet/core/fundamentals/minimal-apis/min-api-filters?view=aspnetcore-10.0)

---

[Cancelar sem apagar a história](27%20-%20Cancelar%20sem%20apagar%20a%20hist%C3%B3ria.md) · [Sumário](Sum%C3%A1rio.md) · [Fechar as entradas antigas](29%20-%20Fechar%20as%20entradas%20antigas.md)
