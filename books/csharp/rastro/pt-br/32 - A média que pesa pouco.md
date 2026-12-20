# 32. A média que pesa pouco

Uma hora teve três medições de dois graus. A hora seguinte teve uma de oito graus. A média das duas horas é cinco. Qual é a média das quatro observações?

Há duas perguntas corretas escondidas na palavra média. Dar o mesmo peso às horas e dar o mesmo peso às medições só produz o mesmo resultado em certos conjuntos. Uma média ponderada pelo tempo exigiria ainda conhecer a duração representada por cada leitura.

A central guarda a temperatura em décimos de grau. A quantidade conta leituras. Escreva as quatro medições em pedaços de papel. Para calcular a média das observações, cada papel deve ter o mesmo peso.

| Intervalo | Leituras em décimos de grau | Soma em décimos de grau | Amostras |
| --- | --- | --- | --- |
| Primeira hora | 20, 20, 20 | 60 | 3 |
| Segunda hora | 80 | 80 | 1 |
| Duas horas juntas | 20, 20, 20, 80 | 140 | 4 |

Junte as duas somas e as duas contagens. Dividir 140 por 4 dá 35 décimos, ou 3,5 °C. É a conta de `sum(soma)/sum(n)`. Agora substitua cada hora por um único papel com a média daquela hora. Sobram 20 e 80. A expressão `avg(soma::numeric/n)` tira a média desses dois números e chega a 50 décimos, ou 5 °C. Que peso ganhou a única leitura da segunda hora?

### Arquivo `aulas/32Media.cs`

```csharp
public sealed class Media() : Etapa(32, "35", "50")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        foreach(var (id,m,d) in new[]{("ma",1,20),("mb",2,20),("mc",3,20),("md",61,80)})
            await Diario.Gravar(db,Relogio.Marco(id,"T32",m,"via",d));
        await Consumidor.Avancar(db,"T32");
        return await db.Ler(risco ?
            "select round(avg(soma::numeric/n))::int from resumo where carga='T32'" :
            "select round(sum(soma)/sum(n))::int from resumo where carga='T32'");
    }
}
```

## Na bancada

Na conta por observação, a leitura de 8 °C vale um quarto do resultado. Na conta por hora, vale metade. A aula marca 50 como divergência porque a pergunta era sobre as quatro medições. Se pedissem a média das médias horárias, 50 seria a resposta. Guardamos soma e contagem para que o mesmo resumo responda às duas perguntas sem arredondar cada hora antes de juntar os grupos.

```bash
docker compose run --rm -T dev bash montar aula 32
docker compose run --rm -T dev bash montar erro 32
docker compose run --rm -T dev bash montar aula 32
```

```text
32 OK | 35 | alvo 35
32 DIVERGIU | 50 | alvo 35
32 OK | 35 | alvo 35
```

Com o atalho, rode `./m aula 32`, depois `./m erro 32` (saída 42) e novamente `./m aula 32`.

## Agora é com você

Que resultado uma hora sem observação deveria acrescentar à conta por amostra?

## Uma forma de conferir

Zero no numerador e zero no denominador. Isso é diferente de inventar uma medição de zero grau. Sem nenhuma amostra válida, a média é indefinida. Mostre falta de dados e acompanhe a cobertura em outra medida. A visão atual nem gera linha para uma hora vazia.

[O custo de manter uma visão pronta para consulta](https://learn.microsoft.com/pt-br/azure/architecture/patterns/materialized-view)

---

[A segunda edição do boletim](31%20-%20A%20segunda%20edi%C3%A7%C3%A3o%20do%20boletim.md) · [Sumário](Sum%C3%A1rio.md) · [O silêncio entre dois sinais](33%20-%20O%20sil%C3%AAncio%20entre%20dois%20sinais.md)
