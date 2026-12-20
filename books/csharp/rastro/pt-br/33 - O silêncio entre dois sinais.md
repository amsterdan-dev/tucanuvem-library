# 33. O silêncio entre dois sinais

A frota quer descobrir quanto tempo o caminhão passou sem registrar posição. As observações foram feitas às 14h, 14h30 e 16h. A de 14h30 foi a última a chegar.

Para medir intervalos precisamos comparar cada linha com outra preservando a identidade de ambas. Uma função de janela SQL faz esse cálculo sobre uma ordem declarada. Essa janela organiza linhas relacionadas. Ela difere dos períodos fixos da aula 29, que agrupavam muitas observações em uma única linha de saída.

`lag` fornece o instante da linha anterior. A primeira não tem vizinha, então sua diferença é nula. `extract(epoch from delta)` expressa o intervalo em segundos. Dividimos por 60 para comparar minutos e escolhemos o maior intervalo. A ordem vem de duas opções constantes do código. Em uma consulta geral, separe também as cargas com `partition by carga`.

### Arquivo `aulas/33Sensor.cs`

```csharp
public sealed class Sensor() : Etapa(33, "90", "120")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        foreach(var (id,m) in new[]{("la",840),("lc",960),("lb",870)})
            await Diario.Gravar(db,Relogio.Marco(id,"T33",m,"via"));
        var ordem=risco?"numero":"instante";
        return await db.Ler($"""
            select max(extract(epoch from delta)/60)::int
            from (
                select instante-lag(instante) over(order by {ordem}) delta
                from diario where carga='T33'
            ) l
            """);
    }
}
```

## Antes de conferir

Em ordem de medição os intervalos são 30 e 90. Em ordem de chegada temos 120 e menos 90. Tomar o máximo dá 120 e esconde o salto negativo. Se quiser estudar atrasos de entrega, compare recepção e medição por linha. A distância entre duas medições responde a outra pergunta.

```bash
docker compose run --rm -T dev bash montar aula 33
docker compose run --rm -T dev bash montar erro 33
docker compose run --rm -T dev bash montar aula 33
```

```text
33 OK | 90 | alvo 90
33 DIVERGIU | 120 | alvo 90
33 OK | 90 | alvo 90
```

Com o atalho, rode `./m aula 33`, depois `./m erro 33` (saída 42) e novamente `./m aula 33`.

## Agora é com você

Uma única medição hoje basta para calcular o maior silêncio de hoje?

## Uma forma de conferir

Ela não fornece um par interno. Defina se o começo e o fim do período contam como limites de observação. Poderá ser necessário consultar o último sinal do dia anterior. Explicite também o tratamento de relógios incorretos e de períodos em que o veículo estava oficialmente desligado.

[Como funções de janela enxergam outras linhas](https://www.postgresql.org/docs/18/tutorial-window.html)

---

[A média que pesa pouco](32%20-%20A%20m%C3%A9dia%20que%20pesa%20pouco.md) · [Sumário](Sum%C3%A1rio.md) · [O índice que pula quarteirões](34%20-%20O%20%C3%ADndice%20que%20pula%20quarteir%C3%B5es.md)
