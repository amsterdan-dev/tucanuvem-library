# 25. A sexta-feira da escola

Quarta, 10 de março de 2027. A escola confirma às 11h59 no Centro. Coloque uma moeda na quarta. Conte os dois dias úteis **depois** da moeda. Agora alguém telefona enquanto Clara digita e o relógio vira 12h00. Onde fica a moeda?

| Confirmação hipotética | Entrada | Primeiro dia | Segundo dia |
| --- | --- | --- | --- |
| Quarta 11h59 | Quarta 10 | Quinta 11 | Sexta 12 |
| Quarta 12h00 | Quinta 11 | Sexta 12 | Segunda 15 |

O conjunto fictício ignora feriados. Verifique o calendário real antes de transferir a regra para uma loja. O cálculo recebe o instante de São Paulo, já convertido por `Relogio`. Aprovar uma cotação não confirma um pedido.

**Arquivo `src/Resma.Web/Politicas/Prazo.cs`**

```csharp
public record Previsao(string Fonte, string Resumo, DateOnly Entrada, DateOnly Entrega);
public static class Prazo
{
    static bool Util(DateOnly d) => d.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);
    static DateOnly Proximo(DateOnly d)
    {
        do { d = d.AddDays(1); } while (!Util(d));
        return d;
    }

    public static Previsao? Calcular(string empresa, string? bairro, DateTimeOffset local)
    {
        var dia = DateOnly.FromDateTime(local.DateTime);
        var f = Importador.Obter(empresa, bairro, dia);
        if (f == null || f.Id is not ("aurora1" or "aurora2")) return null;
        var entrada = Util(dia) && local.Hour < 12 ? dia : Proximo(dia);
        var fim = Proximo(entrada);
        if (f.Id == "aurora2") fim = Proximo(fim);
        return new(f.Id, f.Resumo, entrada, fim);
    }
}
```

**Em `src/Resma.Web/Pages/Mesa.cshtml.cs`, substitua**

```csharp
public class MesaModel(ResmaDb db, Sessao sessao) : PageModel
```

**Por**

```csharp
public class MesaModel(ResmaDb db, Sessao sessao, Relogio tempo) : PageModel
```

**Em `src/Resma.Web/Pages/Mesa.cshtml.cs`, substitua**

```csharp
    public Conta? Conta => Precos.Cotar(Empresa, P, 1);
```

**Por**

```csharp
    public DateTimeOffset Agora { get; } = tempo.Agora;
    public Conta? Conta => Precos.Cotar(Empresa, P, Precos.Versao(Agora));
    public Previsao? Estimativa => Prazo.Calcular(Empresa, P.Bairro, Agora);
```

**Em `src/Resma.Web/Pages/Mesa.cshtml`, substitua**

```cshtml
<pre role="status" id="proposta"></pre>
```

**Por**

```cshtml
<h2>Se a compra for confirmada agora</h2>
<p>Consulta de @Model.Agora.ToString("dd/MM/yyyy HH:mm zzz"). Atualize antes de responder.</p>
@if (Model.Estimativa is { } e)
{
    <p>Entrada @e.Entrada.ToString("dd/MM"). Previsão @e.Entrega.ToString("dd/MM").
    Corte às 12h. Fonte @e.Fonte.</p>
}
else { <p>Confirme o bairro e a modalidade. Sem previsão.</p> }
<pre role="status" id="proposta"></pre>
```

**Arquivo `tests/Resma.Tests/Calendario.cs`**

```csharp
public class Calendario
{
    [Fact]
    public void SabadoAntesDoCorte()
    {
        var sabado = new DateTimeOffset(2026,12,26,11,0,0,TimeSpan.FromHours(-3));
        var prazo = Prazo.Calcular("Aurora","Centro",sabado);
        Assert.NotNull(prazo);
        Assert.Equal("aurora1", prazo.Fonte);
        Assert.Equal(new DateOnly(2026,12,28), prazo.Entrada);
        Assert.Equal(new DateOnly(2026,12,29), prazo.Entrega);
    }

    [Theory]
    [InlineData(11,59,12)]
    [InlineData(12,0,15)]
    public void Corte(int hora, int minuto, int dia)
    {
        var t = new DateTimeOffset(2027,3,10,hora,minuto,0,TimeSpan.FromHours(-3));
        Assert.Equal(new DateOnly(2027,3,dia), Prazo.Calcular("Aurora","Centro",t)?.Entrega);
        Assert.Null(Prazo.Calcular("Aurora",null,t));
        Assert.Null(Prazo.Calcular("Maré","Centro",t));
    }
}
```

Volte a 26 de dezembro de 2026, sábado às 11h. `aurora1` ainda vale. A entrada passa para segunda, 28. O único dia útil de entrega começa a contar depois da entrada e leva a terça, 29. Retire temporariamente `Util(dia) &&` da condição que calcula a entrada. Os testes da quarta continuam verdes. O de sábado deve falhar. Restaure a condição.

Execute `./m testar`. Faça o corte usar `<= 12` e procure o teste que passa a oferecer sexta depois do limite. Restaure. Na mesa, volte à ficha da Aurora. Se terminou o capítulo 23 com Norte, a política do Centro ainda não se aplica. Informe Centro, salve e confira a previsão de 12/03/2027 no relógio inicial. Só agora apague o bairro e salve. Os itens e o saldo da loja continuam iguais. A estimativa desaparece. Recupere o bairro, salve e compare a regra escrita com a data calculada.

**Escreva a resposta de Clara.** A escola acrescentou “e se for expressa?”. A política não menciona essa modalidade.

**Uma resposta possível.** “Se vocês confirmarem o pedido antes do meio-dia de hoje, a previsão para o Centro é sexta, 12 de março. Vou consultar a equipe sobre a opção expressa.” Clara não enviou essa mensagem. O próximo problema aparece enquanto ela compara a proposta com a tabela da escola.

[Sumário](Sum%C3%A1rio.md) · [O preço mudou enquanto a tela estava aberta](26%20-%20O%20pre%C3%A7o%20mudou%20enquanto%20a%20tela%20estava%20aberta.md)
