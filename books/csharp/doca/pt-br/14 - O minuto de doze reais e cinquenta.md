# 14. O minuto de doze reais e cinquenta

Os primeiros trinta minutos são gratuitos. Cada meia hora seguinte custa R$ 12,50 desde o instante em que começa. Lia ficou 31 minutos. O caixa manual cobra um bloco e uma planilha cobra zero.

Há uma decisão comercial escondida no arredondamento. Escrever o cálculo em uma política de preço permite discutir quatro números com o financeiro sem montar um caminhão inteiro. A interface faz sentido aqui porque queremos comparar comportamentos sob as mesmas entradas. Para uma única regra estável uma função seria suficiente.

Guardamos centavos inteiros. Depois da franquia, 1 até 30 minutos formam o primeiro bloco. Somar 29 antes da divisão inteira transforma essa faixa em 30 até 59, cujo quociente é 1. Zero vira 29 e ainda custa zero. O limite de um dia reduz o domínio e impede multiplicações enormes.

### Arquivo `aulas/14Politica.cs`

```csharp
public interface ICobranca
{
    int Centavos(int minutos);
}

public sealed class BlocoIniciado : ICobranca
{
    public int Centavos(int minutos)
    {
        if (minutos is < 0 or > 1440) throw new ArgumentOutOfRangeException(nameof(minutos));
        return (Math.Max(0,minutos-30)+29)/30*1250;
    }
}

public sealed class Piso : ICobranca
{
    public int Centavos(int minutos) => Math.Max(0,minutos-30)/30*1250;
}

public sealed class Politica() : Etapa(14, "0,1250,2500", "0,0,1250")
{
    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        ICobranca regra = risco ? new Piso() : new BlocoIniciado();
        return Task.FromResult(string.Join(",", new[]{30,31,61}.Select(regra.Centavos)));
    }
}
```

## Faça a prova

Compare 30, 31 e 61. A alternativa `Piso` cobra apenas blocos completos. Parece certa para 30 e 60. Se o teste ficar nesses dois pontos, a regra errada chega ao caixa. Compare os valores imediatamente antes e depois da mudança.

```bash
docker compose run --rm -T dev bash montar aula 14
docker compose run --rm -T dev bash montar erro 14
docker compose run --rm -T dev bash montar aula 14
```

```text
14 OK | 0,1250,2500 | alvo 0,1250,2500
14 DIVERGIU | 0,0,1250 | alvo 0,1250,2500
14 OK | 0,1250,2500 | alvo 0,1250,2500
```

Com o atalho, rode `./m aula 14`, depois `./m erro 14` (saída 42) e novamente `./m aula 14`.

## Agora é com você

Para uma franquia de 20 minutos e blocos de 15, quais valores preservaria como exemplos de aceitação?

## Uma forma de conferir

Confira 19, 20, 21, 35 e 36 minutos. Os dois primeiros são gratuitos, os dois seguintes pagam um bloco e o último paga dois. Para um excesso positivo use a soma de 14 e a divisão por 15. Mantenha separados o tamanho da franquia e o do bloco.

[Como a Microsoft separa núcleo e infraestrutura](https://learn.microsoft.com/pt-br/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures)

---

[Quantos caminhões estão lá dentro](13%20-%20Quantos%20caminh%C3%B5es%20est%C3%A3o%20l%C3%A1%20dentro.md) · [Sumário](Sum%C3%A1rio.md) · [A conta que só nasce depois da saída](15%20-%20A%20conta%20que%20s%C3%B3%20nasce%20depois%20da%20sa%C3%ADda.md)
