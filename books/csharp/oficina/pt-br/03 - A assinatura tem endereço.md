# 3. A assinatura tem endereço

O celular toca. O cliente abriu o PDF antigo e diz “pode fazer”. No balcão, Rui já está com o tensor na tela. Se o botão de aceite mandar apenas o número do atendimento, quem vai notar que os dois estão falando de peças diferentes?

## Faça dois desenhos

No primeiro, trace uma linha que começa na proposta de correia e continua até a proposta de tensor. O número no topo permanece. No segundo, ponha duas propostas de correia de R$ 180 lado a lado, para carros diferentes. Os escopos são iguais. Pode-se anexar a assinatura de uma à outra?

A continuidade do primeiro desenho e a separação do segundo pedem uma **entidade**. Uma proposta tem identidade através do tempo. O escopo que ela carrega pode ser substituído. O aceite precisa identificar uma posição nessa linha do tempo com o par `Id` e `Versao`.

Escreva o compromisso de Rui em uma frase que possa ser falsa. “Se uma proposta está aceita, o cliente aceitou o escopo da versão atual.” Esta é uma **invariante**. Cada operação pública que termina com sucesso deve preservá-la.

## Uma porta de entrada para a mudança

**Arquivo `src/Orcamentos/Proposta.cs`**

```csharp
namespace Orcamentos;

public sealed record ClienteAceitou(Guid PropostaId, int Versao);
public sealed record PropostaRevisada(Guid PropostaId, int Versao);
public sealed class VersaoDivergente : InvalidOperationException;

public sealed class Proposta
{
    public Guid Id { get; }
    public int Versao { get; private set; } = 1;
    public Escopo Escopo { get; private set; }
    public bool Aceita { get; private set; }

    public Proposta(Guid id, Escopo escopo)
    {
        if (id == Guid.Empty) throw new ArgumentException("Falta a identidade.", nameof(id));
        ArgumentNullException.ThrowIfNull(escopo);
        Id = id;
        Escopo = escopo;
    }

    public ClienteAceitou? Aceitar(int versaoLida)
    {
        Conferir(versaoLida);
        if (Aceita) return null;
        Aceita = true;
        return new ClienteAceitou(Id, Versao);
    }

    public PropostaRevisada? Revisar(int versaoLida, Escopo novo)
    {
        Conferir(versaoLida);
        ArgumentNullException.ThrowIfNull(novo);
        if (novo == Escopo) return null;
        Versao = checked(Versao + 1);
        Escopo = novo;
        Aceita = false;
        return new PropostaRevisada(Id, Versao);
    }

    private void Conferir(int versaoLida)
    {
        if (versaoLida != Versao) throw new VersaoDivergente();
    }
}
```

A proposta é a raiz de um [agregado](https://martinfowler.com/bliki/DDD_Aggregate.html). Ela controla como o escopo e o aceite podem mudar juntos. Um `set` público em `Escopo` deixaria qualquer código contornar essa decisão. Um objeto de valor imutável impede também uma alteração por dentro da propriedade.

Leia `Revisar` com o dedo sobre cada saída. Primeiro comparamos a versão **lida** pelo atendente. Só então podemos dizer se a mudança é redundante. A diferença real avança uma edição, substitui o valor e retira o aceite. `checked` evita que um estouro do contador produza outra versão silenciosamente.

`Aceitar` é um pedido que pode ser recusado. `ClienteAceitou` conta algo que aconteceu. Esse evento de domínio guarda os dois números necessários para reconhecê-lo mesmo depois de outra revisão. O retorno anulável permite distinguir um fato novo de uma repetição bem-sucedida. Por enquanto tudo acontece na memória de um processo.

**Arquivo `tests/Checks/PropostaTests.cs`**

```csharp
using Orcamentos;
using Xunit;

public class PropostaTests
{
    private readonly Guid id = Guid.NewGuid();
    private readonly Escopo inicial = new("Correia", 18000);

    [Fact]
    public void AceiteRepetidoNaoProduzOutroFato()
    {
        var p = new Proposta(id, inicial);
        Assert.Equal(new ClienteAceitou(id, 1), p.Aceitar(1));
        Assert.Null(p.Aceitar(1));
        Assert.True(p.Aceita);
    }

    [Theory]
    [InlineData("Tensor", 18000)]
    [InlineData("Correia", 18500)]
    public void AlteracaoRealInvalidaAceite(string texto, int valor)
    {
        var p = new Proposta(id, inicial);
        p.Aceitar(1);
        Assert.Equal(new PropostaRevisada(id, 2), p.Revisar(1, new Escopo(texto, valor)));
        Assert.False(p.Aceita);
        Assert.Throws<VersaoDivergente>(() => p.Aceitar(1));
        Assert.Throws<VersaoDivergente>(() => p.Revisar(1, inicial));
        Assert.Equal(new ClienteAceitou(id, 2), p.Aceitar(2));
    }

    [Fact]
    public void EspacosNaoExigemNovaAssinatura()
    {
        var p = new Proposta(id, inicial);
        p.Aceitar(1);
        Assert.Null(p.Revisar(1, new Escopo(" Correia ", 18000)));
        Assert.True(p.Aceita);
        Assert.Equal(1, p.Versao);
    }

    [Fact]
    public void SemIdentidadeNaoHaProposta() =>
        Assert.Throws<ArgumentException>(() => new Proposta(Guid.Empty, inicial));
}
```

```bash
# Máquina
./m only PropostaTests
./m test
```

Procure cinco casos novos e dezesseis no total. A teoria muda uma dimensão por vez. Se o preço e a descrição sempre mudassem juntos nos testes, um programa que só comparasse preços poderia parecer correto.

## Exercício · De volta à correia

Rui altera a proposta de correia para tensor e depois volta à correia pelo mesmo preço. Uma assinatura da primeira edição serve? Force temporariamente um aceite em cada revisão real, trocando `Aceita = false` por `Aceita = true`. Rode a classe e localize a primeira contradição. Se o cliente nunca tivesse assinado, forçar o aceite teria o mesmo efeito que apenas apagar a atribuição?

**Resposta comentada.** O escopo da terceira edição é igual ao da primeira. A negociação passou por outra decisão, e Rui precisa registrar o aceite do cliente para a terceira. As duas linhas de `AlteracaoRealInvalidaAceite` denunciam o aceite indevido já na primeira revisão. Apagar a atribuição preservaria a decisão anterior. Forçar `true` vai além e aprova até uma proposta que o cliente nunca aceitou. Restaure o código e confirme os dezesseis casos.

**A seguir** · [4. A chave sai do balcão uma vez](04%20-%20A%20chave%20sai%20do%20balc%C3%A3o%20uma%20vez.md)
