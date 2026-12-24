# 3. A divisão que deixou um resto

A equipe separa R$ 10 para três barracas que dividiram uma entrega. Digita R$ 3,33 em cada envelope. Sobrou um centavo na mão do caixa. A quem pertence esse centavo?

## Faça a divisão em unidades que existem

Escreva 1.000 no papel e retire três grupos de 333. O quociente inteiro é 333 e o resto é 1. Cada grupo pode receber o quociente. Ainda precisamos de um acordo sobre quais grupos recebem uma unidade extra.

Na feira, cada entrega traz uma lista de destinatários em ordem previamente combinada. Damos um centavo adicional aos primeiros até esgotar o resto. Se a lista mudar de ordem entre tentativas, o destinatário pode mudar. Guarde a ordem ou escolha uma chave estável e documente o desempate.

## Programe a conta em aulas/03.cs

Use [`long.DivRem`](https://learn.microsoft.com/en-us/dotnet/api/system.int64.divrem?view=net-10.0) para obter quociente e resto na mesma operação. Os índices começam em zero. Portanto `i < resto` seleciona exatamente a quantidade necessária. Estabeleça um limite de destinatários antes de alocar a lista. O limite de mil é da bancada.

```csharp
static partial class Razao
{
    static long[] Dividir(long total, int partes, bool perder)
    {
        if (total < 0 || partes is < 1 or > 1000) throw new ArgumentOutOfRangeException();
        var (baseInteira, resto) = long.DivRem(total, partes);
        return Enumerable.Range(0, partes)
            .Select(i => baseInteira + (!perder && i < resto ? 1 : 0)).ToArray();
    }

    public static Task Aula03(bool erro, string[] args)
    {
        var cotas = Dividir(1000, 3, erro);
        Console.WriteLine(string.Join(" + ", cotas));
        Exigir(cotas.SequenceEqual([334L,333L,333L]) && cotas.Sum() == 1000 &&
            Dividir(2, 3, false).SequenceEqual([1L,1L,0L]), "distribuir o resto uma vez");
        foreach (var (valor, pessoas) in new[] { (-1L, 1), (1L, 0), (1L, 1001) })
        {
            try { Dividir(valor, pessoas, false); }
            catch (ArgumentOutOfRangeException) { continue; }
            Exigir(false, "recusar total negativo ou quantidade fora do limite");
        }
        int casos = 0;
        foreach (int n in new[] { 1, 2, 3, 7, 10, 99, 1000 })
        foreach (long t in new[] { 0L, 1L, n - 1L, n, n + 1L, 10_001L, long.MaxValue }.Distinct())
        {
            var partes = Dividir(t, n, false);
            Int128 soma = 0;
            foreach (long valor in partes) soma += valor;
            Exigir(partes.Length == n && soma == t && partes.Min() >= 0 &&
                partes.Max() - partes.Min() <= 1 && partes.SequenceEqual(partes.OrderDescending()),
                $"conservar a soma, a ordem e a distância máxima de um centavo (total={t}, pessoas={n})");
            casos++;
        }
        Console.WriteLine($"distribuições verificadas={casos}");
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

Em uma cópia de `aulas/03.cs`, substitua temporariamente os dois laços acima de `var partes = Dividir(t, n, false);` por `for (int n = 1; n <= 10; n++)` e `for (long t = 0; t <= 100; t++)`. Execute `./m aula 03` e procure 1.010 distribuições. Verifique soma, tamanho e distância entre extremos. Restaure os laços originais e confirme as 46 distribuições antes do próximo desafio. Precisamos do total de 10.001, que ficou de fora da variação.

### A soma ainda fecha quando a regra está errada

Confira também o lado de fora da faixa. Para cada entrada recusada, `continue` avança só quando chega a exceção prevista. Se o cálculo aceitar 1.001 pessoas, por exemplo, a linha seguinte reprova o programa. O contador mede apenas as divisões válidas.

Distribuir 1.000 centavos como 500, 250 e 250 conserva o valor e favorece a primeira pessoa além do combinado. Entregar 333, 333 e 334 conserva o valor e distribui bem, mas desloca a prioridade. A política que decidimos exige quatro evidências independentes. Conte as cotas, some em uma unidade inteira, confira a distância entre a menor e a maior e examine a ordem.

`long.DivRem` devolve uma tupla. A desconstrução nomeia quociente e resto no ponto onde são usados. A vantagem didática é poder seguir os dois números até o índice. A versão com `Math.DivRem` e parâmetro `out` também resolve a conta. Para conferir a soma no teste usamos `Int128`. Se a implementação errada lançar um centavo a mais ao dividir `long.MaxValue`, queremos observar o total errado sem estourar o próprio acumulador da prova.

**Tente enganar o teste.** Na cópia da aula troque apenas o destino do resto para `i >= partes - resto` quando `total == 10001` e conserve todos os demais casos. Rode `./m aula 03`. A soma continua igual e os exemplos 1.000 e 2 ainda passam. A sequência agora cresce no fim. Procure `total=10001, pessoas=2` na primeira falha da matriz. A cota de 5.001 foi para a segunda pessoa. Retire a alteração e repita a prova. A matriz escolhe totais em ambos os lados da primeira divisão exata, zero, sobras e o teto do tipo. Ela não esgota todos os valores de 64 bits nem escolhe qual cliente merece prioridade.

## Quem ganha sempre?

Um desempate fixo pode beneficiar a mesma barraca em todas as entregas. Talvez a associação prefira alternar a primeira posição e registrar a vez usada. Essa mudança exige guardar mais informação e respeitar a ordem nas repetições. A soma correta, por si só, não escolhe a política mais adequada.

---

[Um centavo não pode desaparecer](02%20-%20Um%20centavo%20n%C3%A3o%20pode%20desaparecer.md) · [Sumário](Sum%C3%A1rio.md) · [Dois lados da mesma história](04%20-%20Dois%20lados%20da%20mesma%20hist%C3%B3ria.md)
