# 3. A divisão que deixou um resto

A equipe separa R$ 10 para três barracas que dividiram uma entrega. Digita R$ 3,33 em cada envelope. Sobrou um centavo na mão do caixa. A quem pertence esse centavo?

## Faça a divisão em unidades que existem

Escreva 1.000 no papel e retire três grupos de 333. O quociente inteiro é 333 e o resto é 1. Cada grupo pode receber o quociente. Ainda precisamos de um acordo sobre quais grupos recebem uma unidade extra.

Na feira, cada entrega traz uma lista de destinatários em ordem previamente combinada. Damos um centavo adicional aos primeiros até esgotar o resto. Se a lista mudar de ordem entre tentativas, o destinatário pode mudar. Guarde a ordem ou escolha uma chave estável e documente o desempate.

## Programe a conta em aulas/03.cs

Use `Math.DivRem` para obter quociente e resto na mesma operação. Os índices começam em zero. Portanto `i < resto` seleciona exatamente a quantidade necessária. Estabeleça um limite de destinatários antes de alocar a lista. O limite de mil é da bancada.

```csharp
static partial class Razao
{
    static long[] Dividir(long total, int partes, bool perder)
    {
        if (total < 0 || partes is < 1 or > 1000) throw new ArgumentOutOfRangeException();
        var baseInteira = Math.DivRem(total, partes, out long resto);
        return Enumerable.Range(0, partes)
            .Select(i => baseInteira + (!perder && i < resto ? 1 : 0)).ToArray();
    }

    public static Task Aula03(bool erro, string[] args)
    {
        var cotas = Dividir(1000, 3, erro);
        Console.WriteLine(string.Join(" + ", cotas));
        Exigir(cotas.SequenceEqual([334L,333L,333L]) && cotas.Sum() == 1000 &&
            Dividir(2, 3, false).SequenceEqual([1L,1L,0L]), "distribuir o resto uma vez");
        return Task.CompletedTask;
    }
}
```

```bash
docker compose run --rm -T dev bash montar 03 aula
docker compose run --rm -T dev bash montar 03 erro

./m aula 03
./m erro 03
docker compose run --rm -T dev bash validar 03
```

No ensaio ruim, `333 + 333 + 333` termina em 999. Na recuperação, o primeiro recebe 334. Agora desenhe a divisão de dois centavos em três. O quociente é zero. Sobram dois. O resultado `1, 1, 0` também satisfaz a regra. A cota zero pode ser apresentada no relatório, embora nosso diário de transferências positivas não precise gravar uma transferência de zero.

## Prove a regra para outros valores

Chame de `q` o quociente, de `n` o número de destinatários e de `r` o resto. A soma das cotas é `n × q + r`. Esse é precisamente o total inicial. Como cada destinatário recebe no máximo um centavo a mais que a base, a diferença entre a maior e a menor cota é no máximo um.

Experimente valores de zero a 100 e de um a dez destinatários. Verifique soma, tamanho e distância entre extremos. Se todos os testes passarem, ainda falta uma pergunta que o código não responde.

## Quem ganha sempre?

Um desempate fixo pode beneficiar a mesma barraca em todas as entregas. Talvez a associação prefira alternar a primeira posição e registrar a vez usada. Essa mudança exige guardar mais informação e respeitar a ordem nas repetições. A soma correta, por si só, não escolhe a política mais adequada.

---

[Um centavo não pode desaparecer](02%20-%20Um%20centavo%20n%C3%A3o%20pode%20desaparecer.md) · [Sumário](Sum%C3%A1rio.md) · [Dois lados da mesma história](04%20-%20Dois%20lados%20da%20mesma%20hist%C3%B3ria.md)
