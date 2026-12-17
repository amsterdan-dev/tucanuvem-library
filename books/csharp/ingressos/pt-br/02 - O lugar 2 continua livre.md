# 2. O lugar 2 continua livre

O primeiro guichê vende o 3. O segundo já estava com o mapa aberto e pede o **2**. Há uma cadeira vaga e uma cliente disposta a pagar. Por que a API devolve 409?

Desenhe uma linha por guichê. Os dois leram a versão 0. O primeiro alterou a sessão para 1. O segundo ainda pede que a sessão esteja em 0. A fronteira de concorrência que escolhemos é a sessão inteira. Numa sala pequena podemos pagar o custo de consultar de novo. Num estádio, milhares de pessoas estariam invalidando as escolhas umas das outras. Dividir por setor reduziria disputas e criaria outra pergunta sobre como vender um grupo de lugares em setores diferentes.

## Qual dado cada lado precisa conhecer

O cartaz na porta só precisa da versão e dos lugares disponíveis. Quem autoriza a venda precisa saber se já usou aquele identificador. Guardaremos um dicionário que associa lugar à operação de reserva. Separe as responsabilidades de comando e consulta, técnica conhecida como [CQRS](https://learn.microsoft.com/en-us/azure/architecture/patterns/cqrs).

**Arquivo `src/Api/Escrita.cs`**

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

A função propõe um recibo ou recusa a operação. Ela consulta a versão uma vez e não altera o dicionário. Por enquanto `Count` funciona como versão porque toda mudança acrescenta exatamente um lugar. Imagine o primeiro cancelamento. O que aconteceria com esse número?

**Arquivo `src/Api/Consulta.cs`**

```csharp
public static class Consulta
{
    public static Mapa Montar(IReadOnlyDictionary<int, Guid> sala)
        => new(sala.Count, Enumerable.Range(1, 4).Except(sala.Keys).ToArray());
}
```

`ToArray` tira uma fotografia do resultado. Entregar uma sequência que ainda precisasse percorrer o dicionário deixaria trabalho pendente para depois do `lock`. A API também evita expor identificadores de outras reservas no mapa.

**Em `src/Api/Bilheteria.cs`, substitua**

```csharp
public sealed class Bilheteria
{
    private readonly Dictionary<Guid, List<int>> vendas = [];

    public Mapa Ver(Guid id)
    {
        lock (vendas)
        {
            var lugares = vendas.GetValueOrDefault(id) ?? [];
            return new(lugares.Count, Enumerable.Range(1, 4).Except(lugares).ToArray());
        }
    }

    public Recibo? Executar(Guid id, Pedido pedido)
    {
        lock (vendas)
        {
            if (!vendas.TryGetValue(id, out var lugares)) vendas[id] = lugares = [];
            if (lugares.Count != pedido.Esperada || lugares.Contains(pedido.Lugar)) return null;
            lugares.Add(pedido.Lugar);
            return new(pedido.Operacao, lugares.Count);
        }
    }
```

**Por**

```csharp
public sealed class Bilheteria
{
    private readonly Dictionary<Guid, Dictionary<int, Guid>> salas = [];

    public Mapa Ver(Guid id)
    {
        lock (salas) return Consulta.Montar(salas.GetValueOrDefault(id) ?? []);
    }

    public Recibo? Executar(Guid id, Pedido pedido)
    {
        lock (salas)
        {
            if (!salas.TryGetValue(id, out var sala)) salas[id] = sala = [];
            var recibo = Escrita.Decidir(sala, pedido);
            if (recibo is not null) sala.Add(pedido.Lugar, pedido.Operacao);
            return recibo;
        }
    }
```

Observe que as duas funções trabalham com o mesmo armazenamento. Separar as responsabilidades não exige fila, mensageria nem dois bancos. A [advertência de Martin Fowler](https://martinfowler.com/bliki/CQRS.html) é útil aqui. Se editar e consultar usam essencialmente os mesmos dados e regras, a separação pode custar mais do que ajuda.

## Pague pelo desenho com um teste

**Arquivo `tests/Checks/ModelosTests.cs`**

```csharp
using Xunit;

public class ModelosTests
{
    [Fact]
    public void MapaIndependente()
    {
        var loja = new Bilheteria();
        var id = Guid.NewGuid();
        var antes = loja.Ver(id);
        Assert.NotNull(loja.Executar(id, new(Guid.NewGuid(), 3, 0)));
        Assert.Contains(3, antes.Livres);
        Assert.DoesNotContain(3, loja.Ver(id).Livres);
        Assert.Contains(3, loja.Ver(Guid.NewGuid()).Livres);
    }

    [Fact]
    public void OutraPoltrona()
    {
        var loja = new Bilheteria();
        var id = Guid.NewGuid();
        loja.Executar(id, new(Guid.NewGuid(), 3, 0));
        Assert.Null(loja.Executar(id, new(Guid.NewGuid(), 2, 0)));
        Assert.Equal(1, loja.Ver(id).Versao);
    }

    [Fact]
    public void OperacaoUnica()
    {
        var loja = new Bilheteria();
        var id = Guid.NewGuid();
        var op = Guid.NewGuid();
        loja.Executar(id, new(op, 3, 0));
        Assert.Null(loja.Executar(id, new(op, 2, 1)));
    }
}
```

```bash
# Máquina
./m only ModelosTests
./m test
```

Espere três casos novos e sete no total. O mapa guardado antes da venda continua mostrando quatro lugares. Outra sessão também conserva os quatro. Reaproveitar a mesma operação para vender o 2 falha mesmo na versão certa.

**Experimente.** Mude `p.Esperada != sala.Count` para `p.Esperada > sala.Count`. Rode só essa classe. `OutraPoltrona` revela uma escolha de negócio que a compilação aceita sem reclamar. O segundo guichê agora consegue confirmar o 2 com a versão antiga. Restaure a igualdade exigida e rode a suíte. Para adotar a nova política de verdade, seria preciso discutir com Lia que mudanças podem ser ignoradas, escrever exemplos desse acordo e ajustar o contrato do cliente.

**A seguir** · [3. A reserva que voltou do passado](03%20-%20A%20reserva%20que%20voltou%20do%20passado.md)
