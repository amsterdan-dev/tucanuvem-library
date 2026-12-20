# 4. A posição que resiste ao atraso

A central precisa consultar a posição sem percorrer toda a lista no telefone. Temos três mensagens de uma carga. Qual deve virar a linha que a tela recebe?

Uma visão é uma pergunta guardada. Aqui ela economiza repetir a definição de posição atual nas rotas. O PostgreSQL executa a pergunta quando consultado. Até agora não gravamos uma segunda cópia que possa envelhecer. Se o volume tornar a leitura cara, poderemos construir uma cópia calculada e assumir a obrigação de atualizá-la.

`distinct on(carga)` preserva a primeira linha de cada carga na ordem pedida. Por isso a chave de agrupamento vem primeiro. Depois vem o instante decrescente. Sob empate usamos a ordem dos identificadores com uma regra de comparação explícita. O índice que criaremos precisa levar essa ordem em conta. Uma carga sem observação recebe 404.

### Arquivo `aulas/04Posicao.cs`

```csharp
public sealed class Posicao() : Etapa(4, "estrada,3", "fila,3")
{
    public override string Sql => """
        create or replace view atual as
        select distinct on(carga) carga,id,ponto,instante,decimos from diario
        order by carga,instante desc,id collate "C" desc
        """;
    public static Task<string> Atual(Banco db,string carga) =>
        db.Ler("select ponto from atual where carga=$1",carga);
    public override void Mapear(WebApplication app,Banco db)
    {
        app.MapGet("/posicao/{carga}",async Task<IResult> (string carga) =>
        {
            var p=await Atual(db,carga);
            return p=="-" ? Results.NotFound() : Results.Text(p);
        });
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        await Diario.Gravar(db,Relogio.Marco("p4a","R4",840,"patio"));
        await Diario.Gravar(db,Relogio.Marco("p4b","R4",900,"estrada"));
        await Diario.Gravar(db,Relogio.Marco("p4c","R4",risco?960:810,"fila"));
        var atual=await mesa.Http.GetStringAsync("/posicao/R4");
        return $"{atual},{await db.Ler("select count(*) from diario where carga='R4'")}";
    }
}
```

## Na bancada

O diário mantém as três notícias. O minuto 810 não substitui o 900. Na contraprova, o último registro diz 960, como se a notícia tivesse sido medida às 16h. A resposta fila passa a ser coerente com os dados agora declarados. O teste mostra quanto a interpretação do instante muda a consulta.

```bash
docker compose run --rm -T dev bash montar aula 04
docker compose run --rm -T dev bash montar erro 04
docker compose run --rm -T dev bash montar aula 04
```

```text
04 OK | estrada,3 | alvo estrada,3
04 DIVERGIU | fila,3 | alvo estrada,3
04 OK | estrada,3 | alvo estrada,3
```

Com o atalho, rode `./m aula 04`, depois `./m erro 04` (saída 42) e novamente `./m aula 04`.

## Agora é com você

Se a tela também precisar exibir a hora, você faria uma segunda consulta pelo maior instante?

## Uma forma de conferir

Prefira devolver posição e hora da mesma linha em um único resultado. Entre dois pedidos uma observação nova pode entrar e produzir uma posição antiga acompanhada de uma hora nova. Teste o conjunto de campos como uma afirmação única.

[O que outra transação consegue ver](https://www.postgresql.org/docs/18/transaction-iso.html) · [O custo de manter uma visão pronta para consulta](https://learn.microsoft.com/pt-br/azure/architecture/patterns/materialized-view)

---

[O mesmo instante com outro relógio](03%20-%20O%20mesmo%20instante%20com%20outro%20rel%C3%B3gio.md) · [Sumário](Sum%C3%A1rio.md) · [Dois relatos no mesmo segundo](05%20-%20Dois%20relatos%20no%20mesmo%20segundo.md)
