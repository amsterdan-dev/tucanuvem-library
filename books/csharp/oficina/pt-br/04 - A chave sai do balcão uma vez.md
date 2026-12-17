# 4. A chave sai do balcão uma vez

Bia deixou a chave num gancho. Rui recebe a autorização por e-mail e, três minutos depois, recebe uma cópia. Ele tira duas chaves do gancho?

Faça o papel do atendente. Use uma moeda para representar o aceite e outra para representar a cobertura. A cada recado, marque a coluna correspondente e levante a mão **no instante** em que puder entregar a chave. Não retire as moedas. Peça a alguém que leia as duas linhas devagar.

```text
cliente   cliente   garantia   garantia
garantia  garantia  cliente    cliente
```

Em ambas, a mão sobe na terceira palavra. A quarta encontra a ordem liberada. Saber que a ordem está liberada agora não basta para dizer que a liberação acabou de acontecer.

## Quem responde pela ordem

Em Orçamentos a pergunta era se o cliente aceitou a proposta. Em Execução a equipe quer saber se pode iniciar o reparo. A ordem guarda as duas confirmações da edição em vigor. Ela não precisa do preço nem dos motivos da seguradora.

**Arquivo `src/Execucao/Ordem.cs`**

```csharp
namespace Execucao;

public enum Origem { Cliente, Garantia }
public sealed record Confirmacao(Guid OrdemId, int Versao, Origem Origem);
public sealed record ReparoLiberado(Guid OrdemId, int Versao);
public sealed class ReferenciaIncompativel : InvalidOperationException;

public sealed class Ordem
{
    public Guid Id { get; }
    public int Versao { get; private set; } = 1;
    public bool TemAceite { get; private set; }
    public bool TemCobertura { get; private set; }
    public bool Liberada => PoliticaDeLiberacao.Permite(TemAceite, TemCobertura);

    public Ordem(Guid id)
    {
        if (id == Guid.Empty) throw new ArgumentException("Ordem sem número.", nameof(id));
        Id = id;
    }

    public ReparoLiberado? Registrar(Confirmacao fato)
    {
        if (fato.OrdemId != Id || fato.Versao != Versao)
            throw new ReferenciaIncompativel();

        var antes = Liberada;
        switch (fato.Origem)
        {
            case Origem.Cliente: TemAceite = true; break;
            case Origem.Garantia: TemCobertura = true; break;
            default: throw new ArgumentOutOfRangeException(nameof(fato));
        }
        return !antes && Liberada ? new ReparoLiberado(Id, Versao) : null;
    }
}
```

`Confirmacao` identifica a ordem, a versão e a origem. Antes de mexer nas marcas, `Registrar` confere as duas referências. Um número convertido para `enum` pode estar fora dos membros declarados. A cláusula `default` evita que uma origem desconhecida valha como garantia.

`PoliticaDeLiberacao` exerce o papel de serviço de domínio. A operação é uma regra sem identidade própria, expressa no vocabulário da execução. A ordem a usa antes e depois da decisão. A regra é pequena o suficiente para caber também em uma propriedade. Mantivemos o nome porque Bia reconhece a tabela do capítulo 1 e vamos consultá-la em outro ponto.

A raiz `Ordem` protege a transição. O resultado `ReparoLiberado` só aparece na passagem de falso para verdadeiro. Um [evento de domínio](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/domain-events-design-implementation) pode ser consumido por outro componente do mesmo processo. Uma mensagem enviada a outra empresa exigiria ainda contrato, confirmação de gravação e tratamento da entrega.

## Inverta as ligações

**Arquivo `tests/Checks/OrdemTests.cs`**

```csharp
using Execucao;
using Xunit;

public class OrdemTests
{
    private readonly Guid id = Guid.NewGuid();

    [Theory]
    [InlineData(Origem.Cliente, Origem.Garantia)]
    [InlineData(Origem.Garantia, Origem.Cliente)]
    public void LiberaUmaVezEmQualquerOrdem(Origem primeira, Origem segunda)
    {
        var ordem = new Ordem(id);
        var a = new Confirmacao(id, 1, primeira);
        var b = new Confirmacao(id, 1, segunda);
        Assert.Null(ordem.Registrar(a));
        Assert.Null(ordem.Registrar(a));
        Assert.False(ordem.Liberada);
        Assert.Equal(new ReparoLiberado(id, 1), ordem.Registrar(b));
        Assert.Null(ordem.Registrar(b));
        Assert.Null(ordem.Registrar(a));
        Assert.True(ordem.Liberada);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void RecusaOutraVersao(int versao)
    {
        var ordem = new Ordem(id);
        Assert.Throws<ReferenciaIncompativel>(() =>
            ordem.Registrar(new Confirmacao(id, versao, Origem.Garantia)));
        Assert.False(ordem.TemCobertura);
    }

    [Fact]
    public void RecusaOutraOrdemMesmoNaMesmaVersao()
    {
        var ordem = new Ordem(id);
        Assert.Throws<ReferenciaIncompativel>(() =>
            ordem.Registrar(new Confirmacao(Guid.NewGuid(), 1, Origem.Cliente)));
        Assert.False(ordem.TemAceite);
    }

    [Fact]
    public void OrigemInexistenteNaoValeComoGarantia()
    {
        var ordem = new Ordem(id);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ordem.Registrar(new Confirmacao(id, 1, (Origem)99)));
    }
}
```

```bash
# Máquina
./m only OrdemTests
./m test
```

Confira seis casos novos e 22 no total. Em cada sentido, a teoria também repete a primeira origem depois da segunda. Esse último passo apanha uma implementação que deduplica somente o recado mais recente. A garantia de uma emissão vale para esta instância em memória. Duas cópias concorrentes são o problema do capítulo 10.

## Exercício · Um estado que se repete

Troque `!antes && Liberada` por `antes || Liberada`. Em qual recado o teste falha? Depois imagine uma ordem de outro carro, também na versão 1.

**Resposta comentada.** A quarta chamada devolve um segundo evento. Consultar `Liberada` no fim ainda devolveria o valor correto, por isso contamos também os retornos. No outro carro a versão coincide, mas a identidade diverge. Restaure a expressão. A próxima conversa é sobre como obter referências confiáveis de quem fala outra língua.

**A seguir** · [5. O dicionário da garantia](05%20-%20O%20dicion%C3%A1rio%20da%20garantia.md)
