# 30. Até quando esperar

A central quer publicar os números das 14h sem esperar por aparelhos que ficaram sem sinal. Encerrar cedo reduz a espera e aumenta a chance de revisar. Como tornar essa escolha visível?

Uma marca de progresso temporal, conhecida como watermark, diz até onde o processador considera os dados suficientemente adiantados para fechar resultados. É uma política baseada em evidência disponível. Ela não prova que nenhum evento anterior chegará. Neste modelo subtraímos uma tolerância do maior instante observado.

Depois do minuto 840 a fronteira vale 825. Depois de 900 ela alcança 885. A leitura do minuto 810 chega abaixo dessa marca e vai para revisão. O uso de `Math.Max` impede uma regressão quando o dado atrasado chega. Medimos a classificação em memória. O diário não apaga o fato e o banco ainda não executa essa política sozinho.

### Arquivo `aulas/30Fronteira.cs`

```csharp
public sealed class Fronteira() : Etapa(30, "2,1", "3,0")
{
    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        var fronteira=int.MinValue;
        int fluxo=0,revisar=0;
        foreach(var t in new[]{840,900,810})
        {
            if(t<fronteira) revisar++; else fluxo++;
            fronteira=Math.Max(fronteira,t-(risco?100:15));
        }
        return Task.FromResult($"{fluxo},{revisar}");
    }
}
```

## Faça a prova

Com tolerância de cem minutos, a marca após 900 vale 800. A notícia de 810 cabe no fluxo normal. O preço é esperar mais para concluir a janela. Anote também o que não aconteceu. Se a fonte parar de enviar dados, esta marca para de avançar, mesmo com tempo real passando.

```bash
docker compose run --rm -T dev bash montar aula 30
docker compose run --rm -T dev bash montar erro 30
docker compose run --rm -T dev bash montar aula 30
```

```text
30 OK | 2,1 | alvo 2,1
30 DIVERGIU | 3,0 | alvo 2,1
30 OK | 2,1 | alvo 2,1
```

Com o atalho, rode `./m aula 30`, depois `./m erro 30` (saída 42) e novamente `./m aula 30`.

## Agora é com você

Dois aparelhos alimentam a mesma janela. Usar o maior instante entre os dois pode prejudicar quem?

## Uma forma de conferir

A fonte rápida pode encerrar janelas antes de a lenta terminar. Uma estratégia conservadora usa o mínimo entre marcas por origem ativa, com política explícita de inatividade e volta. Uma origem silenciosa também pode segurar todo o progresso. Escolha com base no custo de atraso e de revisão.

[Tempo do evento e tolerância a atraso](https://learn.microsoft.com/pt-br/azure/stream-analytics/stream-analytics-time-handling)

---

[A hora que começa às quinze](29%20-%20A%20hora%20que%20come%C3%A7a%20%C3%A0s%20quinze.md) · [Sumário](Sum%C3%A1rio.md) · [A segunda edição do boletim](31%20-%20A%20segunda%20edi%C3%A7%C3%A3o%20do%20boletim.md)
