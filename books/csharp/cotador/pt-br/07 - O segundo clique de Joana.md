# 7. O segundo clique de Joana

A cliente aceitou a cotação. O visor congelou. Joana clicou de novo e ficou na dúvida se tinha contratado duas entregas. Até agora `Offer` representa uma resposta de preço. Para distinguir uma decisão repetida de uma segunda encomenda pelo mesmo valor, precisamos dar identidade à cotação.

Na mesa do atendimento desenhe três círculos e tente ligar cada um aos demais. Nando, que cuida das remessas, elimina duas setas. Depois de uma decisão, o balcão pode repeti-la, mas não pode invertê-la. Um cancelamento formal exigiria outro procedimento.

![A cotação pendente pode ser aceita ou recusada. Repetir o mesmo pedido mantém o estado. A decisão oposta causa conflito.](imagens/decisao.png)

| Situação atual | Aceitar | Recusar |
| --- | --- | --- |
| Pendente | Passa a aceita | Passa a recusada |
| Aceita | Mantém, sem trabalho novo | Conflito |
| Recusada | Conflito | Mantém, sem trabalho novo |

## State · Quem conhece a transição

`Quote` guarda a identidade, o preço já calculado e a situação. A situação escolhe um objeto que responde às duas ações. `Move` informa se houve mudança. Essa pequena resposta será importante quando o sistema passar a registrar um envio.

**Arquivo `src/Freight/Quote.cs`**

```csharp
namespace Freight;

public enum Status { Pending, Accepted, Declined }

public sealed class Quote
{
    public Guid Id { get; private set; }
    public string Carrier { get; private set; }
    public int Cents { get; private set; }
    public Status Status { get; private set; }

    public Quote(Offer offer)
    {
        Id = Guid.NewGuid();
        Carrier = offer.Carrier;
        Cents = offer.Cents;
        Status = Status.Pending;
    }

    public bool Accept() => Move(Current.Accept());
    public bool Decline() => Move(Current.Decline());

    private bool Move(Status target)
    {
        if (Status == target) return false;
        Status = target;
        return true;
    }

    private Phase Current => Status switch
    {
        Status.Pending => new Pending(),
        Status.Accepted => new Accepted(),
        Status.Declined => new Declined(),
        _ => throw new InvalidOperationException()
    };

    private abstract class Phase
    {
        public virtual Status Accept() => throw new InvalidOperationException("Já recusada.");
        public virtual Status Decline() => throw new InvalidOperationException("Já aceita.");
    }

    private sealed class Pending : Phase
    {
        public override Status Accept() => Status.Accepted;
        public override Status Decline() => Status.Declined;
    }

    private sealed class Accepted : Phase
    {
        public override Status Accept() => Status.Accepted;
    }

    private sealed class Declined : Phase
    {
        public override Status Decline() => Status.Declined;
    }
}
```

Percorra a linha “aceita”. A classe `Accepted` aceita de novo devolvendo o mesmo estado. Ela herda a recusa que produz conflito. A chamada a `Move` devolve `false` se o estado já era o desejado. Na tentativa de inverter a decisão, a exceção acontece antes de `Move`. O objeto precisa conservar o que já foi decidido.

Ao persistir, guardaremos apenas o valor de `Status`. O comportamento associado é recuperado a cada ação. Um desenho com objetos de estado persistidos separadamente exigiria outra explicação para a reconstrução.

**Arquivo `tests/Checks/StateTests.cs`**

```csharp
using Freight;
using Xunit;

public class StateTests
{
    [Theory]
    [InlineData(true, Status.Accepted)]
    [InlineData(false, Status.Declined)]
    public void MantemPrimeiraDecisao(bool accept, Status expected)
    {
        var quote = new Quote(new Offer("norte", 1321));
        Assert.Equal(Status.Pending, quote.Status);
        Func<bool> decide = accept ? quote.Accept : quote.Decline;
        Func<bool> reverse = accept ? quote.Decline : quote.Accept;
        Assert.True(decide());
        Assert.False(decide());
        Assert.Throws<InvalidOperationException>(() => reverse());
        Assert.Equal(expected, quote.Status);
        Assert.Equal(1321, quote.Cents);
    }
}
```

```bash
# Máquina
./m only StateTests
./m test
```

As duas linhas de teste percorrem as seis células da tabela. Confira os 38 casos. O preço permanece o do primeiro orçamento mesmo que a promoção mude amanhã. A repetição aqui acontece no mesmo objeto. Dois programas que carreguem cópias independentes ainda podem discordar.

## Quanto custa essa escolha

Uma expressão sobre o par `(estado, ação)` também caberia em poucas linhas. A tabela inteira ficaria visível. Com objetos separados, ações que precisem de dados próprios de cada fase podem crescer isoladamente. Em compensação, para descobrir tudo o que uma fase proíbe temos de ler também a classe base. Se a tabela permanecer pequena, considere conservá-la como expressão. Neste laboratório vamos experimentar os objetos até a persistência para conhecer o custo completo.

Compare com Strategy. O contrato comercial é escolhido na montagem. Aqui o histórico da própria cotação determina qual resposta é válida para a próxima ação.

## Exercício · O falso sucesso

Em `Move`, faça a primeira condição devolver `true`. Rode a classe. O estado final de cada cotação mudou?

**Resposta comentada.** Não. A repetição passou a anunciar uma mudança que não ocorreu. Um consumidor que use esse sinal para registrar o envio fará trabalho duplicado. A segunda asserção sobre `decide()` protege justamente esse efeito. Restaure `false`.

## Uma resposta é suficiente?

O primeiro clique aceitou a proposta. O segundo devolveu a mesma decisão. Se o atendente pedir uma coleta a cada resposta de aceite, quantos veículos poderão aparecer?

**Resposta comentada.** Duas solicitações de coleta poderiam partir. A situação final informa o que a cotação é agora. O retorno booleano de `Accept` informa se o pedido atual provocou uma mudança. Guarde as duas informações. No capítulo 10 vamos decidir quando registrar o envio.

**A seguir** · [Uma cotação em outro balcão](08%20-%20Uma%20cota%C3%A7%C3%A3o%20em%20outro%20balc%C3%A3o.md)
