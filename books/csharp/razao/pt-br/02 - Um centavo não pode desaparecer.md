# 2. Um centavo não pode desaparecer

Um dos caixas envia o valor “1.005”. Rita não tem como receber meio centavo de troco. A equipe deveria arredondar, recusar ou guardar uma fração para depois?

## Escolha uma regra de entrada

Na feira, o valor do vale já chega fechado em reais. Aceitamos texto positivo com algarismos de 0 a 9, ponto como separador técnico e até duas casas depois do ponto. Exigimos um dígito antes e, se houver ponto, pelo menos um depois. Recusamos a terceira casa, inclusive se for zero. Na interface brasileira poderíamos receber vírgula e fazer uma conversão explícita antes desta fronteira.

É uma escolha da feira. Um cálculo interno de preço por peso pode precisar de mais casas até o instante de fechar a venda. Misturar o cálculo e a aceitação de um preço já fechado esconderia a decisão de arredondamento.

## Transforme sem truncar

Escreva `aulas/02.cs`. Use [decimal](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/floating-point-numeric-types) na interpretação do texto e `long` para a quantidade de centavos que seguirá ao diário. O literal `100m` preserva a operação decimal. Multiplique só depois de validar a escala. Confira o intervalo da conversão e rejeite valores fora dele.

```csharp
using System.Globalization;

static partial class Razao
{
    static long? Centavos(string s)
    {
        if (!decimal.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture,
            out var valor) || valor <= 0 || s.Length > 21) return null;
        var partes = s.Split('.');
        if (partes.Any(p => p.Length == 0 || !p.All(char.IsAsciiDigit)) ||
            (partes.Length == 2 && partes[1].Length > 2)) return null;
        try { return checked((long)(valor * 100m)); }
        catch (OverflowException) { return null; }
    }

    public static Task Aula02(bool erro, string[] args)
    {
        long? extra = erro ? (long)(1.005m * 100m) : Centavos("1.005");
        Console.WriteLine($"10.00={Centavos("10.00")} aceitou milésimo={extra.HasValue}");
        Exigir(Centavos("10.00") == 1000 && Centavos("7.5") == 750 && Centavos("0.01") == 1 &&
            Centavos("92233720368547758.07") == long.MaxValue && Centavos("92233720368547758.08") == null &&
            Centavos("1.000") == null && Centavos("01.20") == 120 &&
            Centavos("1,20") == null && Centavos("-1") == null && extra == null,
            "respeitar a unidade e o intervalo");
        return Task.CompletedTask;
    }
}
```

```bash
docker compose run --rm -T dev bash montar 02 aula
docker compose run --rm -T dev bash montar 02 erro

./m aula 02
./m erro 02
docker compose run --rm -T dev bash validar 02
```

## Acompanhe o limite

`7.5` vira 750. `0.01` vira 1. A string com o valor máximo aceito na prova termina em 07. A seguinte termina em 08 e ultrapassa o maior inteiro de 64 bits em um centavo. O teste exige que seja recusada. Na falha, a conversão direta de 100,5 para inteiro perde a fração e faz uma entrada inválida parecer um preço válido.

O teto de 21 caracteres restringe o formato nesta bancada. O maior valor da prova ocupa 20 caracteres. Um zero à esquerda ainda cabe. Dois zeros à esquerda já ultrapassam o limite, embora o número seja o mesmo. Já `1.000` é recusado pela terceira casa decimal, mesmo sem mudar o valor numérico. O [método de leitura](https://learn.microsoft.com/en-us/dotnet/api/system.decimal.tryparse?view=net-10.0) pode admitir formas que o domínio rejeita. Por isso verificamos os caracteres além de pedir a conversão. O método `Aula02` usa exemplos fixos. Para testar outros valores, acrescente temporariamente `Exigir(Centavos("1.") == null && Centavos("01.20") == 120 && Centavos("1,20") == null, "ler as três entradas");` antes da linha `long? extra` e rode `./m aula 02`. Só a forma intermediária passa pela conversão. Troque 120 por 12 nessa prova e confira o motivo da falha. Remova a linha adicional e repita o comando. Não reutilize o valor nulo de recusa como se fosse uma venda de valor zero.

## E se a regra exigisse arredondamento?

Calcule `decimal.Round(1.005m, 2, MidpointRounding.ToEven)` e depois use `AwayFromZero`. No primeiro caso chegamos a 1,00. No segundo, a 1,01. Confira os [modos de arredondamento](https://learn.microsoft.com/en-us/dotnet/api/system.decimal.round?view=net-10.0). Antes de escolher, registre em qual etapa e sobre qual total a regra será aplicada.

Mesmo com preços de duas casas, uma divisão pode deixar um resto. No próximo turno teremos três pessoas para dividir um único valor.

---

[A venda de um único vale](01%20-%20A%20venda%20de%20um%20%C3%BAnico%20vale.md) · [Sumário](Sum%C3%A1rio.md) · [A divisão que deixou um resto](03%20-%20A%20divis%C3%A3o%20que%20deixou%20um%20resto.md)
