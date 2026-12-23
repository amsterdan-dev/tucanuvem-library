# 11. O espaço no fim da linha

A oficina que instalou a cancela deixou uma impressora em uso. A guarita quer receber a linha pronta no mesmo JSON que traz os centavos. A documentação da impressora sumiu. Um atendente avisa que já perdeu uma tarde porque alguém “limpou os espaços”.

A equipe recebeu o trecho abaixo. É uma peça de legado fictícia, pequena o suficiente para experimentar o método de trabalho. Resista por um momento ao impulso de melhorar os nomes.

**Arquivo `src/Tarifa/LegacyPrinter.cs`**

```csharp
namespace Tarifa;

public static class LegacyPrinter
{
    public static string Line(int n)
    {
        if (n == 0) return "L|ISENTO ";
        return FormattableString.Invariant($"P|{n / 100:000},{n % 100:00}");
    }
}
```

## Caracterização · Descubra o que já acontece

Anote o que acha que sai com zero, um centavo e R$ 8,50. Escreva cada resposta entre dois colchetes. Em `tests/Checks/PrinterTests.cs` digite esta **sondagem provisória**. Ela nos dá uma maneira de observar o legado antes de propor uma alteração.

```csharp
using Tarifa;
using Xunit;

public class PrinterTests
{
    [Fact]
    public void ObservaZero() => Assert.Equal("?", LegacyPrinter.Line(0));
}
```

```bash
# Máquina
./m only PrinterTests
```

O erro mostrará o valor recebido. Copie a observação para o teste definitivo abaixo. Se o painel cortar os brancos, observe o comprimento da string no teste ou acrescente os colchetes ao resultado comparado. Troque a versão provisória pela tabela completa.

**Arquivo `tests/Checks/PrinterTests.cs`**

```csharp
using Tarifa;
using Xunit;

public class PrinterTests
{
    [Theory]
    [InlineData(0, "L|ISENTO ")]
    [InlineData(1, "P|000,01")]
    [InlineData(850, "P|008,50")]
    [InlineData(1200, "P|012,00")]
    [InlineData(49600, "P|496,00")]
    public void PreservaLinha(int cents, string observed) =>
        Assert.Equal(observed, LegacyPrinter.Line(cents));
}
```

**Etapa `11c` · caracterização**

```bash
# Máquina
./m only PrinterTests
./m test
```

Conte os caracteres. `L|ISENTO` tem oito. A linha dispensada tem nove com o espaço final. A linha de pagamento tem oito. Uma suposição natural como “é tudo de largura fixa” já falhou. A vírgula é parte literal da mensagem. Compare o `00` de doze reais redondos ao `01` de um centavo. Assim testamos também o zero inicial da fração.

Um teste de caracterização registra o comportamento que encontramos. A técnica de [Michael Feathers em Working Effectively with Legacy Code](https://www.informit.com/store/working-effectively-with-legacy-code-9780131177055) ajuda a limitar o risco ao mudar software que chegou sem uma rede de testes. Anotar algo estranho não obriga a eternizá-lo. Aqui Nando confirmou que a compatibilidade inclui o branco final. Se amanhã um defeito for confirmado, dê à correção seu próprio exemplo e registre qual compromisso mudou.

## Vermelho · A linha é do valor líquido

Agora temos 44 exemplos. O próximo pedido muda uma observação do cliente. Reaproveite os três casos que enviam o campo da cortesia. Escreva o resultado esperado em cada situação. Vamos começar com uma decisão dentro do próprio teste e revisitá-la depois.

**Em `tests/Checks/ApiTests.cs`, substitua**

```csharp
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal(expected, body.GetProperty("cents").GetInt32());
    }

```

**Por**

```csharp
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal(expected, body.GetProperty("cents").GetInt32());
        Assert.True(body.TryGetProperty("line", out var line), "Falta a linha do recibo");
        var expectedLine = expected switch
        {
            0 => "L|ISENTO ",
            650 => "P|006,50",
            _ => "P|008,50"
        };
        Assert.Equal(expectedLine, line.GetString());
    }

```

**Etapa `11r` · vermelho**

```bash
# Máquina
./m only ApiTests
```

Leia a comparação que falhou. Os centavos continuam corretos. A mensagem “Falta a linha do recibo” situa o problema na resposta HTTP. Nenhum caso de caracterização quebrou. O legado sabe emitir as linhas de que precisamos.

## Verde · Acrescente a linha depois do desconto

**Em `src/Booth/Program.cs`, substitua**

```csharp
        var amount = desk.Now(entry);
        if (ticket.Voucher) amount = amount.WithVoucher();
        return Results.Ok(new { amount.Cents });
    }
    catch (ArgumentOutOfRangeException)
```

**Por**

```csharp
        var amount = desk.Now(entry);
        if (ticket.Voucher) amount = amount.WithVoucher();
        return Results.Ok(new { amount.Cents, line = LegacyPrinter.Line(amount.Cents) });
    }
    catch (ArgumentOutOfRangeException)
```

**Etapa `11g` · verde**

```bash
# Máquina
./m test
```

Calcular a linha antes da cortesia mostraria 850 no papel e 650 no visor. O mesmo exemplo protege a ordem de duas operações sem observar quantas vezes cada método foi chamado.

## Refatoração · Um recibo, uma origem

Aplique juntas as duas substituições de `ApiTests.cs` antes de rodar `./m test`. A primeira introduz o parâmetro `expectedLine` e a segunda retira a variável de mesmo nome. Faça o mesmo com as duas de `Program.cs`, para que a chamada a `Receipt.From` e sua definição cheguem juntas. Teste outra vez depois de alterar `LegacyPrinter.cs`.

**Em `tests/Checks/ApiTests.cs`, substitua**

```csharp

    [Theory]
    [InlineData(41, true, 650)]
    [InlineData(10, true, 0)]
    [InlineData(41, false, 850)]
    public async Task AceitaCortesia(int minutes, bool voucher, int expected)
    {
        using var app = Open();
```

**Por**

```csharp

    [Theory]
    [InlineData(41, true, 650, "P|006,50")]
    [InlineData(10, true, 0, "L|ISENTO ")]
    [InlineData(41, false, 850, "P|008,50")]
    public async Task AceitaCortesia(int minutes, bool voucher, int expected, string expectedLine)
    {
        using var app = Open();
```

**Em `tests/Checks/ApiTests.cs`, substitua**

```csharp
        Assert.Equal(expected, body.GetProperty("cents").GetInt32());
        Assert.True(body.TryGetProperty("line", out var line), "Falta a linha do recibo");
        var expectedLine = expected switch
        {
            0 => "L|ISENTO ",
            650 => "P|006,50",
            _ => "P|008,50"
        };
        Assert.Equal(expectedLine, line.GetString());
    }
```

**Por**

```csharp
        Assert.Equal(expected, body.GetProperty("cents").GetInt32());
        Assert.True(body.TryGetProperty("line", out var line), "Falta a linha do recibo");
        Assert.Equal(expectedLine, line.GetString());
    }
```

**Em `src/Booth/Program.cs`, substitua**

```csharp
        var amount = desk.Now(entry);
        if (ticket.Voucher) amount = amount.WithVoucher();
        return Results.Ok(new { amount.Cents, line = LegacyPrinter.Line(amount.Cents) });
    }
    catch (ArgumentOutOfRangeException)
```

**Por**

```csharp
        var amount = desk.Now(entry);
        if (ticket.Voucher) amount = amount.WithVoucher();
        return Results.Ok(Receipt.From(amount));
    }
    catch (ArgumentOutOfRangeException)
```

**Em `src/Booth/Program.cs`, substitua**

```csharp

public record Ticket(DateTimeOffset? Entry, bool Voucher = false);
public partial class Program;
```

**Por**

```csharp

public record Ticket(DateTimeOffset? Entry, bool Voucher = false);
public record Receipt(int Cents, string Line)
{
    public static Receipt From(Amount amount) =>
        new(amount.Cents, LegacyPrinter.Line(amount.Cents));
}

public partial class Program;
```

**Em `src/Tarifa/LegacyPrinter.cs`, substitua**

```csharp
public static class LegacyPrinter
{
    public static string Line(int n)
    {
        if (n == 0) return "L|ISENTO ";
        return FormattableString.Invariant($"P|{n / 100:000},{n % 100:00}");
    }
}
```

**Por**

```csharp
public static class LegacyPrinter
{
    public static string Line(int cents)
    {
        if (cents == 0) return "L|ISENTO ";
        var reais = cents / 100;
        var remainder = cents % 100;
        return FormattableString.Invariant($"P|{reais:000},{remainder:00}");
    }
}
```

**Etapa `11f` · refatoração**

```bash
# Máquina
./m test
```

A tabela agora deixa visíveis os dois resultados esperados, sem uma segunda implementação parcial do formatador. O método `Receipt.From` produz os dois campos a partir de um só total. No trecho antigo, nomes locais identificam reais e resto. A renomeação do parâmetro é segura para os chamadores posicionais deste projeto. Em uma biblioteca distribuída, procure também quem usa argumentos nomeados antes de mudar um nome público.

## Exercício · A faxina perigosa

Retire apenas o branco final da linha gratuita na implementação antiga. Rode `./m only PrinterTests` e `./m only ApiTests`. Qual teste ajuda a localizar o defeito e qual explica por que ele importa?

**Resposta comentada.** O primeiro aponta o formato do zero. O segundo expõe a mudança que chegaria ao cliente com uma cortesia gratuita. Nenhum deles certifica a impressão em hardware real. Restaure o espaço e confirme os 44 testes antes do desafio.

## O espaço que o olho não encontra

Se a impressora exigir uma posição em branco no fim da linha de isenção, comparar as duas linhas depois de chamar `Trim` protegerá o contrato?

**Resposta comentada.** A normalização apaga exatamente a diferença que precisa ser observada. Compare a cadeia inteira. Quando o diagnóstico visual for ambíguo, confira o comprimento e o último caractere. Só remova o espaço depois de negociar e testar uma mudança de formato com o consumidor.

## Desafio para resolver antes de virar a página

A cafeteria mudou o acordo. A partir de R$ 16,00 de valor bruto no recibo, o vale passa a dar R$ 4,00 de desconto. Abaixo disso, continua valendo R$ 2,00. As demais condições permanecem.

Se quiser tentar por conta própria, pare nesta página. Guarde o estado `11f` fora da árvore de trabalho. Escreva um exemplo que falhe, anote o resultado e faça a menor mudança para passar. Procure um segundo exemplo capaz de mostrar se a regra ficou estreita demais. Guarde sua solução em separado. A próxima página começa retomando o enunciado e já mostra uma solução.

**A seguir** · [A última mudança do turno](12%20-%20A%20%C3%BAltima%20mudan%C3%A7a%20do%20turno.md)
