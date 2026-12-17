# 6. A mensagem de ontem

O relógio do balcão marca 16h40. A cobertura da correia chega enquanto Rui imprime o orçamento do tensor. Ele encosta os dois papéis um no outro. Mesmo cliente, mesmo preço, mesmo número. Só o algarismo depois da palavra “versão” diverge.

## Preencha a lacuna da parede

Volte aos cartões do capítulo 2. Separe as decisões em duas linhas. Esconda a última coluna e tente prevê-la antes de prosseguir.

| O que chegou | Edição atual | Aceite | Cobertura | Resultado |
| --- | ---: | --- | --- | --- |
| AUT da correia | 1 | Não | Sim | Aguardar |
| Revisão para tensor | 2 | Não | Não | Pedir as duas decisões |
| Aceite do tensor | 2 | Sim | Não | Aguardar |
| Cópia de AUT da correia | 2 | Sim | Não | Recusar |
| AUT do tensor | 2 | Sim | Sim | Liberar uma vez |

Refaça começando com o aceite da correia. O mesmo princípio vale para as duas origens. Uma revisão real abre outra rodada. Depois de liberada, a ordem sai da negociação. Até uma tentativa de revisão idêntica será recusada nessa fase.

## Faça as duas raízes avançarem juntas

**Em `src/Execucao/Ordem.cs`, substitua**

```csharp
public sealed record ReparoLiberado(Guid OrdemId, int Versao);
public sealed class ReferenciaIncompativel : InvalidOperationException;

public sealed class Ordem
```

**Por**

```csharp
public sealed record ReparoLiberado(Guid OrdemId, int Versao);
public sealed class ReferenciaIncompativel : InvalidOperationException;

public sealed class ReparoJaLiberado : InvalidOperationException;

public sealed class Ordem
```

**Em `src/Execucao/Ordem.cs`, substitua**

```csharp
        if (id == Guid.Empty) throw new ArgumentException("Ordem sem número.", nameof(id));
        Id = id;
    }

```

**Por**

```csharp
        if (id == Guid.Empty) throw new ArgumentException("Ordem sem número.", nameof(id));
        Id = id;
    }

    public void Acompanhar(int proximaVersao)
    {
        if (Liberada) throw new ReparoJaLiberado();
        if (proximaVersao != checked(Versao + 1)) throw new ReferenciaIncompativel();
        Versao = proximaVersao;
        TemAceite = false;
        TemCobertura = false;
    }

```

A ordem só acompanha a edição imediatamente seguinte. Um salto indicaria que perdemos uma decisão. As duas marcas voltam ao início. Orçamentos já sabe retirar o próprio aceite.

**Arquivo `src/Aplicacao/Atendimento.cs`**

```csharp
using Execucao;
using Orcamentos;

namespace Aplicacao;

public sealed class Atendimento
{
    private readonly Proposta proposta;
    private readonly Ordem ordem;

    public Guid Id => proposta.Id;
    public int Versao => proposta.Versao;
    public Escopo Escopo => proposta.Escopo;
    public bool Aceita => proposta.Aceita;
    public bool Coberta => ordem.TemCobertura;
    public bool Liberada => ordem.Liberada;

    public Atendimento(Guid id, Escopo escopo)
    {
        proposta = new Proposta(id, escopo);
        ordem = new Ordem(id);
    }

    public ReparoLiberado? Aceitar(int versao)
    {
        var fato = proposta.Aceitar(versao);
        return fato is null ? null : ordem.Registrar(Fronteira.Traduzir(fato));
    }

    public ReparoLiberado? Receber(Parecer parecer)
    {
        var fato = Fronteira.Traduzir(parecer, Id, Versao);
        return fato is null ? null : ordem.Registrar(fato);
    }

    public void Revisar(int versao, Escopo novo)
    {
        if (Liberada) throw new ReparoJaLiberado();
        if (proposta.Revisar(versao, novo) is { } revisao)
            ordem.Acompanhar(revisao.Versao);
    }
}
```

`Atendimento` coordena um caso em memória. A aplicação recebe uma intenção, conduz a conversa entre os modelos e devolve o fato de liberação quando houver. As referências privadas evitam que um chamador revise a proposta por fora e deixe a ordem para trás.

Leia `Revisar` de trás para a frente. A ordem avança quando existe `PropostaRevisada`. Igualdade de escopo não produz esse fato. A primeira verificação evita alterar a proposta antes de descobrir que a ordem já foi liberada. A ordem repete a proteção para quem chama `Acompanhar` diretamente.

Há um custo. A coordenação depende de uma versão inicial comum e do avanço síncrono das duas raízes. Se o processo cair entre chamadas, a memória não garante durabilidade. Ainda precisamos escolher o que será gravado em conjunto.

**Arquivo `tests/Checks/RevisaoTests.cs`**

```csharp
using Aplicacao;
using Execucao;
using Orcamentos;
using Xunit;

public class RevisaoTests
{
    private readonly Guid id = Guid.NewGuid();
    private Atendimento Abrir() => new(id, new Escopo("Correia", 18000));
    private Parecer Cobertura(int versao) => new(id.ToString(), versao, "AUT");

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void NaoMisturaVersoes(bool clientePrimeiro)
    {
        var caso = Abrir();
        if (clientePrimeiro) caso.Aceitar(1);
        else caso.Receber(Cobertura(1));

        caso.Revisar(1, new Escopo("Tensor", 18000));
        Assert.Equal(2, caso.Versao);
        Assert.False(caso.Aceita);
        Assert.False(caso.Coberta);
        Assert.Throws<VersaoDivergente>(() => caso.Aceitar(1));
        Assert.Throws<ReferenciaIncompativel>(() => caso.Receber(Cobertura(1)));
        Assert.Null(caso.Receber(Cobertura(2)));
        Assert.False(caso.Liberada);
        Assert.Equal(new ReparoLiberado(id, 2), caso.Aceitar(2));
        Assert.Null(caso.Aceitar(2));
        Assert.Null(caso.Receber(Cobertura(2)));
    }

    [Fact]
    public void NaoReabreTrabalhoJaLiberado()
    {
        var caso = Abrir();
        caso.Aceitar(1);
        caso.Receber(Cobertura(1));
        Assert.Throws<ReparoJaLiberado>(() => caso.Revisar(1, new Escopo("Bomba", 26000)));
        Assert.Equal(1, caso.Versao);
        Assert.True(caso.Liberada);
    }

    [Fact]
    public void SemMudancaConservaCobertura()
    {
        var caso = Abrir();
        caso.Receber(Cobertura(1));
        caso.Revisar(1, new Escopo(" Correia ", 18000));
        Assert.Equal(new ReparoLiberado(id, 1), caso.Aceitar(1));
    }

    [Fact]
    public void NaoPulaEdicoes()
    {
        var ordem = new Ordem(id);
        Assert.Throws<ReferenciaIncompativel>(() => ordem.Acompanhar(3));
        Assert.Equal(1, ordem.Versao);
    }
}
```

## Veja cada história pelo nome

```bash
# Máquina
docker compose exec dev dotnet test --project tests/Checks --filter-class RevisaoTests --output Detailed --minimum-expected-tests 5
```

`Detailed` torna visíveis os exemplos individuais. O mínimo de cinco protege as duas variantes e os três casos restantes. Como voltaremos a essa pergunta durante a persistência, guarde a combinação em `m`.

**Em `m`, substitua**

```bash
        [ "$#" -eq 1 ] || { echo 'Informe uma classe de teste' >&2; exit 2; }
        dev dotnet test --project tests/Checks --filter-class "$1" --minimum-expected-tests 1 ;;
    help|-h|--help)
        cat <<'HELP'
```

**Por**

```bash
        [ "$#" -eq 1 ] || { echo 'Informe uma classe de teste' >&2; exit 2; }
        dev dotnet test --project tests/Checks --filter-class "$1" --minimum-expected-tests 1 ;;
    revisoes) fixed "$@"; dev dotnet test --project tests/Checks --filter-class RevisaoTests --output Detailed --minimum-expected-tests 5 ;;
    help|-h|--help)
        cat <<'HELP'
```

**Em `m`, substitua**

```bash
  test [opções]       Executar a suíte em dev
  only Classe         Executar uma classe e exigir pelo menos um teste
HELP
        ;;
```

**Por**

```bash
  test [opções]       Executar a suíte em dev
  only Classe         Executar uma classe e exigir pelo menos um teste
  revisoes            Mostrar os cinco casos de revisão em detalhe
HELP
        ;;
```

```bash
# Máquina
./m help
./m revisoes
./m test
```

Confira 34 testes ao todo. Se quiser mudar só o filtro ou o nível de detalhe, use `./m dotnet test --project tests/Checks --output Detailed`. O atalho com nome representa uma seleção fixa.

## Exercício · Um erro de uma linha

Dentro de `Acompanhar`, faça `TemCobertura` receber `true`. Rode `./m revisoes`. Por que testar as duas ordens de chegada se ambas falham agora?

**Resposta comentada.** Forçar a marca inventa uma cobertura nos dois casos. Se alguém apenas apagasse a linha que limpa a cobertura, só a execução iniciada pela garantia revelaria o esquecimento. Restaure `false`, rode novamente e mantenha os dois exemplos.

**A seguir** · [7. O turno da manhã](07%20-%20O%20turno%20da%20manh%C3%A3.md)
