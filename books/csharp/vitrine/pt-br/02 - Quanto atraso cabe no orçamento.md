# 2. Quanto atraso cabe no orçamento

A gerente aceita uma média de 150 ms. A equipe de Bia propõe que pelo menos 99% das buscas válidas devolvam a página correta em menos de 250 ms. Qual das duas propostas perceberia o problema da segunda loja?

## Combine a regra antes de olhar o gráfico

Um **SLI** é um indicador do serviço observado. O nosso será a fração de buscas boas entre as elegíveis. Um **SLO** é o objetivo para esse indicador. No exercício de operação adotaremos 99% em uma janela móvel de 28 dias. É uma hipótese de trabalho. Para negociar um objetivo real, investigue quando as pessoas abandonam a página e quanto custa melhorar a experiência.

- Conte uma tentativa do cliente para uma das duas lojas, inclusive quando a aplicação responde 429 ou 503. Uma espera que termina sem resposta recebe status zero no nosso modelo.
- Exija 200, os itens certos, na ordem certa e menos de 250 ms observados pelo cliente. Uma resposta com 250 ms exatos fica fora.
- Exclua códigos de loja inválidos, sondas de saúde e tráfego administrativo. Preserve uma visão por loja além do total. Sem eventos, informe ausência de dados.

A [definição de objetivos no livro de SRE do Google](https://sre.google/sre-book/service-level-objectives/) e o [exercício de orçamento de erros](https://sre.google/workbook/implementing-slos/) ajudam a discutir qual decisão tomar quando a meta deixa de ser atendida.

## Resolva cem buscas à mão

Noventa consultas da loja 1 levaram 20 ms cada. Dez da loja 2 levaram 1.200 ms cada. Todas trouxeram os preços corretos. Some 1.800 a 12.000 e divida por cem. A média de 138 ms atende à primeira proposta. Para calcular o percentil 95 pelo posto mais próximo, ordene os tempos e leia a posição 95. Ela cai no grupo de 1.200 ms.

O orçamento permite uma busca ruim em cem. Consumimos dez. O saldo é menos nove. Deixaremos ao chamador a tarefa de selecionar a janela e verificar o conteúdo. `Resumo` recebe as observações já classificadas.

**Arquivo `src/Api/Janela.cs`**

```csharp
public record Observacao(int Loja, int Status, bool Correta, int Ms)
{
    public bool Boa => Status == 200 && Correta && Ms < 250;
}

public record Resumo(int Total, int Ruins, int Saldo, double Media, int P95)
{
    public static Resumo Calcular(IEnumerable<Observacao> eventos)
    {
        var alvo = eventos.Where(x => x.Loja is 1 or 2).OrderBy(x => x.Ms).ToArray();
        int n = alvo.Length;
        if (n == 0) throw new InvalidOperationException("Sem amostras.");
        int ruins = alvo.Count(x => !x.Boa);
        int posicao = (int)Math.Ceiling(n * 0.95);
        return new(n, ruins, n / 100 - ruins, alvo.Average(x => x.Ms), alvo[posicao - 1].Ms);
    }
}
```

Na fila das cem buscas, a posição 95 e a última têm o mesmo tempo. Um programa que sempre escolhesse o pior tempo também acertaria. Faça outra fila, agora com 21 tempos distintos, de 1 a 21 ms, entregues em ordem inversa. Depois de ordenar, 95% de 21 dá 19,95. Nosso critério escolhe a posição 20, que vale 20 ms. O máximo vale 21 ms.

Agora compare 99 buscas e 100 buscas, cada conjunto com uma falha. O orçamento conta falhas inteiras. No primeiro, um por cento ainda não paga uma falha e o saldo é −1. No segundo, a mesma falha consome exatamente o orçamento e sobra zero.

**Arquivo `tests/Checks/JanelaTests.cs`**

```csharp
using Xunit;

public class JanelaTests
{
    [Theory]
    [InlineData(200, true, 249, true)]
    [InlineData(200, true, 250, false)]
    [InlineData(200, false, 10, false)]
    [InlineData(503, true, 5, false)]
    [InlineData(0, false, 3000, false)]
    public void JulgaResposta(int status, bool correta, int ms, bool esperado) =>
        Assert.Equal(esperado, new Observacao(1, status, correta, ms).Boa);

    [Fact]
    public void MediaEscondeUmaLoja()
    {
        var fila = Enumerable.Repeat(new Observacao(1, 200, true, 20), 90)
            .Concat(Enumerable.Repeat(new Observacao(2, 200, true, 1200), 10))
            .Append(new Observacao(7, 400, false, 1));
        var geral = Resumo.Calcular(fila);
        Assert.Equal(new Resumo(100, 10, -9, 138, 1200), geral);
        Assert.Equal(0, Resumo.Calcular(fila.Where(x => x.Loja == 1)).Ruins);

        var distintos = Enumerable.Range(1, 21).Select(ms => new Observacao(1, 200, true, ms));
        Assert.Equal(20, Resumo.Calcular(distintos.Reverse()).P95);
        var falha = new Observacao(2, 503, false, 300);
        var boas = Enumerable.Repeat(new Observacao(1, 200, true, 20), 99);
        Assert.Equal(-1, Resumo.Calcular(boas.Take(98).Append(falha)).Saldo);
        Assert.Equal(0, Resumo.Calcular(boas.Append(falha)).Saldo);
    }

    [Fact]
    public void SemTrafegoNaoHaNota() =>
        Assert.Throws<InvalidOperationException>(() => Resumo.Calcular([]));
}
```

```bash
# Máquina
./m only JanelaTests
./m test
```

Espere sete casos novos e 11 no conjunto. Altere temporariamente `< 250` para `<= 250` para localizar o caso da fronteira. Restaure o operador. Se o p95 divergir em outra ferramenta, confira a população, a unidade e o método de interpolação antes de atribuir a diferença ao serviço.

**Desafio.** Em uma prova curta de 50 buscas, quantas podem falhar para continuarmos em 99%? Se as 50 passarem, podemos declarar cumprido o objetivo mensal?

**Resposta comentada.** Uma falha já deixa a fração em 98%. O orçamento inteiro da prova é zero. O ensaio serve para comparar duas versões sob condições conhecidas. Ele não representa os horários, produtos e clientes de 28 dias. E o p95 pode ficar ótimo mesmo com uma única página errada. Guarde os dois critérios.

**A seguir** · [3. Siga uma busca pelo servidor](03%20-%20Siga%20uma%20busca%20pelo%20servidor.md)
