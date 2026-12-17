# 3. A reserva que voltou do passado

Lia cancelou a reserva A do lugar 3. Bruno chegou e reservou o mesmo lugar com B. Um guichê que perdeu a resposta pede outra vez para cancelar A. Se o código apenas retirar o 3 do dicionário, quem ficará sem cadeira?

Desta vez a operação de cancelamento tem seu próprio identificador C. O campo opcional `Cancelar` aponta para a reserva a desfazer. A história fica assim.

| Versão | Operação | Fato | Lugar | Reserva desfeita |
| --- | --- | --- | --- | --- |
| 1 | A | Reservada | 3 | — |
| 2 | C | Liberada | 3 | A |
| 3 | B | Reservada | 3 | — |

Depois da segunda linha, as quatro cadeiras voltaram a ficar livres. A versão, porém, vale 2. A versão 0 nunca mais voltará. Essa é a razão para abandonar a contagem de ocupantes como relógio.

## Separar uma intenção de um fato

Em [Event Sourcing](https://learn.microsoft.com/en-us/azure/architecture/patterns/event-sourcing), a sequência de mudanças aceitas permite recompor o estado. Cada sessão terá seu próprio fluxo. Guardar o histórico passa a fazer parte da operação normal de decidir a próxima venda. Um log auxiliar que pudéssemos desligar amanhã não cumpriria essa função.

**Em `src/Api/Bilheteria.cs`, substitua**

```csharp
public record Pedido(Guid Operacao, int Lugar, int Esperada)
{
    public bool Valido => Operacao != Guid.Empty && Lugar is >= 1 and <= 4 && Esperada >= 0;
}
public record Recibo(Guid Operacao, int Versao);
```

**Por**

```csharp
public record Pedido(Guid Operacao, int Lugar, int Esperada, Guid? Cancelar = null)
{
    public bool Valido => Operacao != Guid.Empty && Lugar is >= 1 and <= 4 && Esperada >= 0
        && Cancelar != Guid.Empty && Cancelar != Operacao;
}
public record Recibo(Guid Operacao, int Versao);
```

**Em `src/Api/Bilheteria.cs`, substitua**

```csharp
public sealed class Bilheteria
{
    private readonly Dictionary<Guid, Dictionary<int, Guid>> salas = [];

    public Mapa Ver(Guid id)
```

**Por**

```csharp
public sealed class Bilheteria
{
    private readonly Dictionary<Guid, List<Fato>> salas = [];

    public Mapa Ver(Guid id)
```

**Em `src/Api/Bilheteria.cs`, substitua**

```csharp
        {
            if (!salas.TryGetValue(id, out var sala)) salas[id] = sala = [];
            var recibo = Escrita.Decidir(sala, pedido);
            if (recibo is not null) sala.Add(pedido.Lugar, pedido.Operacao);
            return recibo;
        }
    }
```

**Por**

```csharp
        {
            if (!salas.TryGetValue(id, out var sala)) salas[id] = sala = [];
            var fato = Escrita.Repor(sala).Decidir(pedido);
            if (fato is null) return null;
            sala.Add(fato);
            return fato.Recibo;
        }
    }
```

O pedido pergunta se pode. O fato relata o que aconteceu. `Decidir` pode recusar uma nova intenção. `Aplicar` precisa conseguir consumir cada evento já gravado. Se falta uma posição ou o cancelamento aponta para outra reserva, queremos interromper a reconstrução e investigar o dado.

**Em `src/Api/Escrita.cs`, substitua**

```csharp
public static class Escrita
{
    public static Recibo? Decidir(IReadOnlyDictionary<int, Guid> sala, Pedido p)
    {
        if (p.Esperada != sala.Count || sala.ContainsKey(p.Lugar)) return null;
        if (sala.Values.Contains(p.Operacao)) return null;
        return new(p.Operacao, sala.Count + 1);
    }
}
```

**Por**

```csharp
public record Fato(int Versao, Guid Operacao, int Lugar, Guid? Cancelada)
{
    public Recibo Recibo => new(Operacao, Versao);
}

public sealed class Escrita
{
    private readonly Dictionary<int, Guid> ativas = [];
    private readonly HashSet<Guid> operacoes = [];
    public int Versao { get; private set; }
    private Escrita() { }

    public static Escrita Repor(IEnumerable<Fato> fatos)
    {
        var estado = new Escrita();
        foreach (var f in fatos) estado.Aplicar(f);
        return estado;
    }

    private void Aplicar(Fato f)
    {
        if (f.Versao != Versao + 1 || !operacoes.Add(f.Operacao)
            || f.Lugar is < 1 or > 4 || f.Operacao == Guid.Empty)
            throw new InvalidDataException("Sequência inválida");

        if (f.Cancelada is Guid alvo)
        {
            if (!ativas.TryGetValue(f.Lugar, out var dona) || dona != alvo)
                throw new InvalidDataException("Cancelamento órfão");
            ativas.Remove(f.Lugar);
        }
        else if (!ativas.TryAdd(f.Lugar, f.Operacao))
            throw new InvalidDataException("Reserva em duplicidade");
        Versao = f.Versao;
    }

    public Fato? Decidir(Pedido p)
    {
        if (!p.Valido || p.Esperada != Versao || operacoes.Contains(p.Operacao)) return null;
        var ocupada = ativas.TryGetValue(p.Lugar, out var dona);
        if (p.Cancelar is Guid alvo ? !ocupada || dona != alvo : ocupada) return null;
        return new(Versao + 1, p.Operacao, p.Lugar, p.Cancelar);
    }
}
```

Percorra a tabela com lápis. Mantenha de um lado os identificadores já usados e do outro as reservas ativas. No fim há três identificadores e uma única ocupação. O teste de propriedade impede que um novo comando com alvo A cancele B, mesmo trazendo a versão 3 correta.

[Reexecutar o histórico](https://martinfowler.com/eaaDev/EventSourcing.html) também pode envolver fatos anteriores às regras comerciais de hoje. Não chame `Decidir` no laço. Uma promoção vencida, por exemplo, continuaria fazendo parte das vendas de ontem. Durante a reconstrução, mantenha efeitos externos como mensagens e cobranças fora de `Aplicar`.

## O mesmo histórico visto da porta

**Em `src/Api/Consulta.cs`, substitua**

```csharp
public static class Consulta
{
    public static Mapa Montar(IReadOnlyDictionary<int, Guid> sala)
        => new(sala.Count, Enumerable.Range(1, 4).Except(sala.Keys).ToArray());
}
```

**Por**

```csharp
public static class Consulta
{
    public static Mapa Montar(IEnumerable<Fato> fatos)
    {
        var livres = new SortedSet<int>(Enumerable.Range(1, 4));
        int versao = 0;
        foreach (var f in fatos)
        {
            bool mudou = f.Cancelada is null ? livres.Remove(f.Lugar) : livres.Add(f.Lugar);
            if (!mudou || f.Versao != ++versao || f.Lugar is < 1 or > 4)
                throw new InvalidDataException("Mapa incoerente");
        }
        return new(versao, livres.ToArray());
    }
}
```

O mapa usa um conjunto ordenado. Reservar retira um número, liberar devolve. Ele verifica ordem e transições de disponibilidade, mas desconhece a dona da reserva. Uma decisão de venda baseada só nesse mapa perderia justamente a informação que protege Bruno.

**Arquivo `tests/Checks/HistoriaTests.cs`**

```csharp
using Xunit;

public class HistoriaTests
{
    private readonly Fato inicio = new(1, Guid.NewGuid(), 3, null);

    [Fact]
    public void TrocaDeDona()
    {
        var fim = Escrita.Repor([inicio]).Decidir(new(Guid.NewGuid(), 3, 1, inicio.Operacao));
        Assert.NotNull(fim);
        Fato[] fatos = [inicio, fim, new(3, Guid.NewGuid(), 3, null)];
        Assert.Null(Escrita.Repor(fatos).Decidir(new(Guid.NewGuid(), 3, 3, inicio.Operacao)));
        Assert.DoesNotContain(3, Consulta.Montar(fatos).Livres);
        Assert.Contains(3, Consulta.Montar(fatos.Take(2)).Livres);
    }

    [Fact]
    public void ProporNaoAplica()
    {
        var s = Escrita.Repor([inicio]);
        var p = new Pedido(Guid.NewGuid(), 2, 1);
        Assert.Equal(new Fato(2, p.Operacao, 2, null), s.Decidir(p));
        Assert.Equal(1, s.Versao);
    }

    [Fact]
    public void Lacuna()
        => Assert.Throws<InvalidDataException>(() => Escrita.Repor([inicio with { Versao = 2 }]));

    [Fact]
    public void Orfao()
        => Assert.Throws<InvalidDataException>(() =>
            Escrita.Repor([inicio with { Cancelada = Guid.NewGuid() }]));

    [Fact]
    public void Duplicada()
        => Assert.Throws<InvalidDataException>(() =>
            Escrita.Repor([inicio, new(2, Guid.NewGuid(), 3, null)]));
}
```

```bash
# Máquina
./m only HistoriaTests
./m test
```

São cinco casos novos e doze ao todo. Repare no teste que propõe uma venda e espera a versão continuar em 1. Entre decidir e gravar ainda pode acontecer uma falha.

**Experimente.** Em `Decidir`, troque `!ocupada || dona != alvo` por `!ocupada`. O teste `TrocaDeDona` acusa a proposta indevida. Restaure o trecho. A lista de fatos ainda vive na memória. Antes de levá-la ao banco, vamos combinar como o programa de amanhã lerá o que o de hoje escreveu.

**A seguir** · [4. O arquivo com a palavra assento](04%20-%20O%20arquivo%20com%20a%20palavra%20assento.md)
