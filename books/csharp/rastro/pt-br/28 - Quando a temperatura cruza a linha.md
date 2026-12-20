# 28. Quando a temperatura cruza a linha

A caixa chegou fria. O analista quer saber se em algum momento o sensor ultrapassou oito graus. Responder com o valor atual seria suficiente?

A pergunta se refere ao conjunto de observações processadas, e não apenas à última. Usamos um limite fictício para exercitar a regra de comparação. A visão guarda a definição de quais linhas qualificam. Não enviamos avisos a pessoas nem adotamos aqui uma norma de segurança alimentar.

O filtro exige mais de 80 décimos. A consulta usa `exists` porque basta uma ocorrência para acender o alerta. O teste consulta também a quantidade de linhas que justificam a resposta. Processar o lote novamente não deve multiplicar as ocorrências. A saída normal descreve somente a ausência de excesso no material já processado.

### Arquivo `aulas/28Alerta.cs`

```csharp
public sealed class Alerta() : Etapa(28, "alarme,1", "normal,0")
{
    public override string Sql => """
        create or replace view alertas as
            select id,carga,instante,decimos from processado where decimos>80
        """;
    public override void Mapear(WebApplication app,Banco db)
    {
        app.MapGet("/alertas/{carga}",async (string carga) =>
            await db.Ler("select case when exists(select from alertas where carga=$1) then 'alarme' else 'normal' end",carga));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        await Diario.Gravar(db,Relogio.Marco("q28","T28",835,"via",risco ? 80:81));
        await Consumidor.Avancar(db,"T28");
        await Consumidor.Avancar(db,"T28");
        var status=await mesa.Http.GetStringAsync("/alertas/T28");
        return $"{status},{await db.Ler("select count(*) from alertas where carga='T28'")}";
    }
}
```

## Na bancada

O valor 81 produz alarme com uma justificativa. O limite exato 80 produz normal. Uma interface que mostre normal sem indicar trabalho pendente pode confundir ausência de evidência com uma análise concluída. Veremos esse intervalo no plantão final.

```bash
docker compose run --rm -T dev bash montar aula 28
docker compose run --rm -T dev bash montar erro 28
docker compose run --rm -T dev bash montar aula 28
```

```text
28 OK | alarme,1 | alvo alarme,1
28 DIVERGIU | normal,0 | alvo alarme,1
28 OK | alarme,1 | alvo alarme,1
```

Com o atalho, rode `./m aula 28`, depois `./m erro 28` (saída 42) e novamente `./m aula 28`.

## Agora é com você

Se a política exigir dez minutos contínuos acima do limite, esta visão basta?

## Uma forma de conferir

Não. Seria preciso ordenar eventos por tempo, decidir o intervalo máximo sem leitura e calcular períodos de permanência. Duas medições isoladas acima do limite não garantem o que aconteceu entre elas. Decida também se o alerta pode ser revisto depois de uma observação atrasada.

[O custo de manter uma visão pronta para consulta](https://learn.microsoft.com/pt-br/azure/architecture/patterns/materialized-view) · [Tempo do evento e tolerância a atraso](https://learn.microsoft.com/pt-br/azure/stream-analytics/stream-analytics-time-handling)

---

[Um lote sai por inteiro](27%20-%20Um%20lote%20sai%20por%20inteiro.md) · [Sumário](Sum%C3%A1rio.md) · [A hora que começa às quinze](29%20-%20A%20hora%20que%20come%C3%A7a%20%C3%A0s%20quinze.md)
