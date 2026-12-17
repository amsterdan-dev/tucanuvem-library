# 6. A única posição que sobrou

Dois guichês leem uma sessão vazia. Cada um cria em memória um fato de versão 1. Ambos os objetos estão corretos diante dos dados observados. Em qual linha do programa uma proposta vira uma reserva que podemos prometer ao cliente?

No laboratório, cada comando aceito gera exatamente um evento. Vamos usar a inserção como ponto de decisão entre escritores. A leitura anterior ajuda a formular uma proposta, mas só uma inserção bem-sucedida autoriza devolver o recibo novo.

## Colisão esperada

**Em `src/Api/Banco.cs`, substitua**

```csharp
    }

    public async Task Adicionar(Guid id, Fato f, CancellationToken ct)
    {
        var linha = Linha.Gravar(f);
```

**Por**

```csharp
    }

    public async Task<bool> Adicionar(Guid id, Fato f, CancellationToken ct)
    {
        var linha = Linha.Gravar(f);
```

**Em `src/Api/Banco.cs`, substitua**

```csharp
            INSERT INTO eventos(sessao, versao, operacao, tipo, formato, dados)
            VALUES ($1, $2, $3, $4, $5, $6::jsonb)
            """);
        cmd.Parameters.AddWithValue(id);
```

**Por**

```csharp
            INSERT INTO eventos(sessao, versao, operacao, tipo, formato, dados)
            VALUES ($1, $2, $3, $4, $5, $6::jsonb)
            ON CONFLICT DO NOTHING
            """);
        cmd.Parameters.AddWithValue(id);
```

**Em `src/Api/Banco.cs`, substitua**

```csharp
        cmd.Parameters.AddWithValue(linha.Formato);
        cmd.Parameters.AddWithValue(linha.Dados);
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
```

**Por**

```csharp
        cmd.Parameters.AddWithValue(linha.Formato);
        cmd.Parameters.AddWithValue(linha.Dados);
        return await cmd.ExecuteNonQueryAsync(ct) == 1;
    }
}
```

Sem alvo explícito, [ON CONFLICT DO NOTHING](https://www.postgresql.org/docs/18/sql-insert.html) cobre as duas restrições de unicidade que nos interessam. Um registro inserido significa sucesso. Zero significa que precisamos lidar com a colisão. Erros de conexão e violações de outras regras continuam sendo erros. Capturar qualquer exceção e responder 409 levaria o cliente a discutir a escolha de cadeira durante uma indisponibilidade do banco.

**Em `src/Api/Bilheteria.cs`, substitua**

```csharp
        var fato = Escrita.Repor(fatos).Decidir(pedido);
        if (fato is null) return null;
        await banco.Adicionar(id, fato, ct);
        return fato.Recibo;
    }
```

**Por**

```csharp
        var fato = Escrita.Repor(fatos).Decidir(pedido);
        if (fato is null) return null;
        if (!await banco.Adicionar(id, fato, ct)) return null;
        return fato.Recibo;
    }
```

A alteração aproveita o contrato de `Executar`. O caso que já recusava uma versão velha agora também recusa a proposta que perdeu a corrida. Se um pedido precisasse reservar duas cadeiras em eventos diferentes, teríamos de persistir o grupo inteiro atomicamente. Duas chamadas independentes abririam espaço para uma venda pela metade.

## Um teste que dispensa sorte

**Arquivo `tests/Checks/DisputaTests.cs`**

```csharp
using Xunit;

public class DisputaTests
{
    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    public async Task MesmaPosicao(int segundo)
    {
        var ct = TestContext.Current.CancellationToken;
        await using var a = Banco.Abrir("provas");
        await using var b = Banco.Abrir("provas");
        var x = new Banco(a);
        var y = new Banco(b);
        var id = Guid.NewGuid();
        var um = Escrita.Repor(await x.Listar(id, ct)).Decidir(new(Guid.NewGuid(), 3, 0));
        var dois = Escrita.Repor(await y.Listar(id, ct)).Decidir(new(Guid.NewGuid(), segundo, 0));
        Assert.NotNull(um);
        Assert.NotNull(dois);
        var gravados = await Task.WhenAll(x.Adicionar(id, um, ct), y.Adicionar(id, dois, ct));
        Assert.NotEqual(gravados[0], gravados[1]);
        var unico = Assert.Single(await y.Listar(id, ct));
        Assert.Equal(gravados[0] ? um : dois, unico);
    }

    [Fact]
    public async Task OperacaoEmDuasPosicoes()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var banco = new Banco(fonte);
        var id = Guid.NewGuid();
        var f = new Fato(1, Guid.NewGuid(), 3, null);
        Assert.True(await banco.Adicionar(id, f, ct));
        Assert.False(await banco.Adicionar(id, f with { Versao = 2, Lugar = 4 }, ct));
    }

    [Fact]
    public async Task DozeGuiches()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var loja = new Bilheteria(new Banco(fonte));
        var id = Guid.NewGuid();
        var tentativas = Enumerable.Range(1, 12)
            .Select(_ => loja.Executar(id, new(Guid.NewGuid(), 3, 0), ct));
        var respostas = await Task.WhenAll(tentativas);
        Assert.Single(respostas, r => r?.Versao == 1);
        Assert.Equal(11, respostas.Count(r => r is null));
    }
}
```

```bash
# Máquina
./m only DisputaTests
./m test
```

Os 26 casos incluem quatro provas novas. A mais importante termina **as duas leituras antes de iniciar qualquer inserção**. Até um escalonador que execute as gravações em série vai testar o conflito entre propostas antigas. As duas variações disputam o 3 ou pedem cadeiras diferentes. A posição é a mesma em ambos os casos.

No teste com doze guichês, alguns podem encontrar a cadeira ocupada já na leitura. `Task.WhenAll` permite esperar todas as respostas, sem garantir que todas alcançaram o banco juntas. É por isso que preservamos os dois desenhos de teste.

**Experimente.** Faça `Adicionar` aceitar uma contagem maior ou igual a zero. `OperacaoEmDuasPosicoes` passa a relatar sucesso ao repetir o identificador. Volte a exigir exatamente uma linha. O banco impediu a duplicata mesmo durante a experiência. A mentira estava no recibo.

E se o banco confirmou a venda, mas o cliente nunca recebeu esse recibo? O guichê precisa distinguir um rival de uma nova tentativa da própria venda.

**A seguir** · [7. O recibo que não chegou](07%20-%20O%20recibo%20que%20n%C3%A3o%20chegou.md)
