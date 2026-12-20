# 29. A hora que começa às quinze

Uma medição aconteceu às 14h59 e outra às 15h em ponto. O total de duas horas deve coincidir com o número de notícias. Como impedir que uma medição na fronteira seja cobrada duas vezes?

Janelas fixas adjacentes usam início incluído e final excluído. Atribuir cada fato a um único início de período é uma forma simples de cumprir esse acordo. Uma janela móvel responderia a outra pergunta, por exemplo o que aconteceu nos últimos sessenta minutos em cada instante.

O PostgreSQL usa `date_trunc` com UTC explícito. A visão guarda a regra para calcular a soma e a contagem. Agrupamos os resultados em ordem e pedimos ao banco que os transforme em JSON. Quando uma consulta não encontra horas, o cliente recebe uma lista vazia.

Há um detalhe na fronteira com o ASP.NET Core. O auxiliar `Ler` entrega uma string. Se a rota devolver essa string diretamente, os bytes podem parecer JSON na tela e, ainda assim, o tipo anunciado será `text/plain`. Como o banco já produziu o documento, `Results.Text` o envia com `application/json`. Serializar a string outra vez envolveria o documento em aspas. O ensaio confere o cabeçalho e abre a resposta como uma lista de duas horas. Para as 14h esperamos duas leituras somando 90 décimos, para as 15h uma somando 45. Na variação, as quantidades se invertem.

### Arquivo `aulas/29Janela.cs`

```csharp
public sealed class Janela() : Etapa(29, "2,1", "1,2")
{
    public override string Sql => """
        create or replace view resumo as
          select carga,date_trunc('hour',instante,'UTC') hora,count(*) n,sum(decimos) soma
          from processado group by 1,2
        """;
    public override void Mapear(WebApplication app,Banco db)
    {
        app.MapGet("/horas/{carga}",async (string carga) => Results.Text(await db.Ler("""
            select coalesce(json_agg(r order by hora)::text,'[]') from resumo r where carga=$1
            """,carga),"application/json"));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        foreach(var (id,m) in new[]{("ja",840),("jb",risco?900:899),("jc",900)})
            await Diario.Gravar(db,Relogio.Marco(id,"T29",m,"via"));
        await Consumidor.Avancar(db,"T29");
        using var res=await mesa.Http.GetAsync("/horas/T29");
        res.EnsureSuccessStatusCode();
        Mesa.Exigir(res.Content.Headers.ContentType?.MediaType=="application/json","tipo do resumo");
        using var dados=await res.Content.ReadFromJsonAsync<JsonDocument>();
        var horas=dados!.RootElement;
        Mesa.Exigir(horas.GetArrayLength()==2,"duas horas");
        for(var i=0;i<2;i++)
        {
            var grupo=horas[i];
            var n= i==(risco ? 1 : 0) ? 2 : 1;
            Mesa.Exigir(grupo.GetProperty("hora").GetDateTimeOffset().UtcDateTime.Hour==14+i &&
                grupo.GetProperty("n").GetInt64()==n && grupo.GetProperty("soma").GetInt64()==45*n,
                "hora, contagem ou soma incorreta");
        }
        return await db.Ler("select string_agg(n::text,',' order by hora) from resumo where carga='T29'");
    }
}
```

## Antes de conferir

A primeira hora tem leituras nos minutos 840 e 899. A segunda começa em 900. Transferir o minuto 899 para 900 deixa duas leituras distintas no mesmo instante. Elas têm identidades próprias e ambas entram no grupo. O total continua três. Um teste que verificasse só a soma das contagens não pegaria a troca.

```bash
docker compose run --rm -T dev bash montar aula 29
docker compose run --rm -T dev bash montar erro 29
docker compose run --rm -T dev bash montar aula 29
```

```text
29 OK | 2,1 | alvo 2,1
29 DIVERGIU | 1,2 | alvo 2,1
29 OK | 2,1 | alvo 2,1
```

Com o atalho, rode `./m aula 29`, depois `./m erro 29` (saída 42) e novamente `./m aula 29`.

## Agora é com você

O relatório precisa fechar o dia de uma filial em outro fuso. Basta subtrair três horas de todos os instantes?

## Uma forma de conferir

Uma diferença fixa não representa todas as regras de um fuso geográfico. Preserve o instante e defina a zona de negócio ao calcular as fronteiras. Teste datas com mudança de horário na zona adotada. Para comparação entre regiões, o intervalo UTC comum pode continuar servindo a um segundo relatório.

[Instantes, datas e fusos no PostgreSQL](https://www.postgresql.org/docs/18/datatype-datetime.html) · [Tempo do evento e tolerância a atraso](https://learn.microsoft.com/pt-br/azure/stream-analytics/stream-analytics-time-handling)

[Respostas nas Minimal APIs do ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/responses?view=aspnetcore-10.0)

---

[Quando a temperatura cruza a linha](28%20-%20Quando%20a%20temperatura%20cruza%20a%20linha.md) · [Sumário](Sum%C3%A1rio.md) · [Até quando esperar](30%20-%20At%C3%A9%20quando%20esperar.md)
