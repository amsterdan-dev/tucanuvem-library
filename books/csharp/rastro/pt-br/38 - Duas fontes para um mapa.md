# 38. Duas fontes para um mapa

A cancela confirma uma saída às 15h. Um minuto depois o aparelho publica uma notícia de posição. A notícia foi medida às 13h30 ou às 15h01? Essa distinção muda o mapa inteiro.

O mapa tem uma regra de composição explícita. Ele mostra a observação mais recente entre o portão e o aparelho. Se os instantes empatam, a saída registrada na cancela tem precedência. Um evento da cancela não é uma proibição eterna de voltar. A posição de uma nova passagem pode substituir uma saída anterior.

As notícias do portão entram como saiu com prioridade 1. Da visão de sensores trazemos apenas a posição vencedora com prioridade 0. `union all` conserva os candidatos e a ordenação escolhe primeiro tempo, depois prioridade. A fonte que perdeu continua disponível. A rota de posição vê apenas o aparelho. A rota do mapa vê as duas fontes.

A carga EMP é o controle do empate. As duas fontes registram o mesmo instante. A posição do sensor deve continuar `fila`, mas o mapa deve escolher `saiu`. Assim, inverter a prioridade quebra o teste mesmo quando as medições de T38 chegam em instantes diferentes.

### Arquivo `aulas/38Conferencia.cs`

```csharp
public sealed class Conferencia() : Etapa(38, "saiu,via", "saiu,fila")
{
    public static Task<string> Mapa(Banco db,string carga) => db.Ler("""
        select estado from (
          select 'saiu' estado,instante,1 prioridade from baixas where carga=$1
          union all
          select ponto,instante,0 from atual where carga=$1
        ) fatos order by instante desc,prioridade desc limit 1
        """,carga);
    public override void Mapear(WebApplication app,Banco db)
    {
        app.MapGet("/mapa/{carga}",async Task<IResult> (string carga) =>
        {
            var p=await Mapa(db,carga);
            return p=="-" ? Results.NotFound() : Results.Text(p);
        });
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        var t=Relogio.Marco("c38","T38",900,"via").Instante;
        await Cais.Importar(db,new Portao("T38:3","T38","saida.v1",t));
        await Diario.Gravar(db,Relogio.Marco("ir","T38",810,"fila"));
        var empate=Relogio.Marco("emp","EMP",900,"fila");
        await Diario.Gravar(db,empate);
        await Cais.Importar(db,new Portao("EMP:3","EMP","saida.v1",t));
        Mesa.Exigir(await Mapa(db,"EMP")=="saiu" && await Posicao.Atual(db,"EMP")=="fila",
            "a cancela perdeu o empate");
        var a=await mesa.Http.GetStringAsync("/mapa/T38");
        await Diario.Gravar(db,Relogio.Marco("voltar","T38",901,risco?"fila":"via"));
        var b=await mesa.Http.GetStringAsync("/mapa/T38");
        var gps=await mesa.Http.GetStringAsync("/posicao/T38");
        Console.WriteLine($"posição do sensor={gps}, mapa={b}");
        return $"{a},{b}";
    }
}
```

## Faça a prova

Primeiro o registro da fila é antigo demais e o mapa responde saiu. A segunda medição é posterior à passagem. Se o ponto declarado for via, o mapa avança para via. Se for fila, ela aparece de novo. Nesse caso, `erro 38` altera a notícia de entrada. O mapa segue a regra e mostra o novo ponto, que diverge do valor de controle. A preferência pelo portão só decide um empate. Uma medição posterior pode indicar retorno.

```bash
docker compose run --rm -T dev bash montar aula 38
docker compose run --rm -T dev bash montar erro 38
docker compose run --rm -T dev bash montar aula 38
```

```text
38 OK | saiu,via | alvo saiu,via
38 DIVERGIU | saiu,fila | alvo saiu,via
38 OK | saiu,via | alvo saiu,via
```

Com o atalho, rode `./m aula 38`, depois `./m erro 38` (saída 42) e novamente `./m aula 38`.

## Agora é com você

Troque 901 por 900 no segundo envio, em uma cópia do ensaio. Que diferença deve surgir entre as consultas?

## Uma forma de conferir

Rode `./m aula 38` e leia a linha que compara as duas rotas antes do encerramento do ensaio. A posição do aparelho será via, mas o mapa continuará saiu no empate. A comparação automática com o exemplo original deve falhar com código 1 nesta modificação manual. O código 42 é reservado à contraprova exata de `./m erro`. A posição não desapareceu do diário. O acordo escolheu uma fonte para uma situação ambígua. Volte a 901 e verifique a recuperação. Se as origens tiverem relógios muito diferentes, inclua um tratamento explícito de incerteza.

[Instantes, datas e fusos no PostgreSQL](https://www.postgresql.org/docs/18/datatype-datetime.html) · [O custo de manter uma visão pronta para consulta](https://learn.microsoft.com/pt-br/azure/architecture/patterns/materialized-view)

---

[Uma notícia que vem do portão](37%20-%20Uma%20not%C3%ADcia%20que%20vem%20do%20port%C3%A3o.md) · [Sumário](Sum%C3%A1rio.md) · [O custo de esquecer uma leitura](39%20-%20O%20custo%20de%20esquecer%20uma%20leitura.md)
