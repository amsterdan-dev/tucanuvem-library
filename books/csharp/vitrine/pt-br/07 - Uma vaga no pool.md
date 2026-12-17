# 7. Uma vaga no pool

O gráfico da busca piorou outra vez. O banco continua entregando cinco linhas em poucos milissegundos, mas `banco.abrir` demora. Alguém pede mais réplicas. Se cada uma abrir seu próprio pool de oito conexões, o que acontecerá ao limite do banco?

## Reproduza a espera sem adivinhar um intervalo

Vamos reduzir um pool exclusivo do teste a uma conexão. Abra essa conexão e mantenha-a reservada. Inicie a busca sem aguardar a conclusão. Enquanto a vaga estiver ocupada, a tarefa deve ficar incompleta. Saia do escopo da primeira conexão e só então aguarde a resposta.

O segundo teste cancela a busca ainda na fila. Depois libera o recurso e comprova que outra leitura funciona. Assim separamos três situações que no painel poderiam aparecer como “consulta lenta”. A aquisição da conexão, a execução do comando e a desistência de quem aguardava.

## Faça uma conta de alocações que tenha sentido

Uma proposta de mudança cria cópias dos itens serializando e desserializando JSON. O terceiro teste compara essa operação com devolver uma referência existente. Aquecemos os dois caminhos antes de contar. A medição é síncrona e restrita à thread atual. Uma continuação depois de `await` poderia estar em outra thread e invalidar a subtração.

**Arquivo `tests/Checks/RecursosTests.cs`**

```csharp
using System.Text.Json;
using Xunit;

public class RecursosTests
{
    [Fact]
    public async Task DevolveAVaga()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Catalogo.Abrir("provas", 1);
        var catalogo = new Catalogo(fonte);
        Task<Item[]> espera;
        await using (var ocupada = await fonte.OpenConnectionAsync(ct))
        {
            espera = catalogo.Ler(1, ct);
            Assert.False(espera.IsCompleted);
        }
        Assert.Equal(5, (await espera).Length);
    }

    [Fact]
    public async Task DesisteNaFila()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Catalogo.Abrir("provas", 1);
        var catalogo = new Catalogo(fonte);
        await using (var ocupada = await fonte.OpenConnectionAsync(ct))
        {
            using var fim = CancellationTokenSource.CreateLinkedTokenSource(ct);
            var espera = catalogo.Ler(1, fim.Token);
            Assert.False(espera.IsCompleted);
            fim.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => espera);
        }
        Assert.Equal(5, (await catalogo.Ler(1, ct)).Length);
    }

    private static (Item[] Itens, long Bytes) Medir(Item[] dados, bool copiar)
    {
        long inicio = GC.GetAllocatedBytesForCurrentThread();
        var itens = copiar ? JsonSerializer.Deserialize<Item[]>(
            JsonSerializer.SerializeToUtf8Bytes(dados))! : dados;
        return (itens, GC.GetAllocatedBytesForCurrentThread() - inicio);
    }

    [Fact]
    public void CopiaPorJson()
    {
        var dados = Enumerable.Range(1, 5000).Select(i => new Item(i, i)).ToArray();
        Medir(dados, true);
        Medir(dados, false);
        var copia = Medir(dados, true);
        var direto = Medir(dados, false);
        Assert.Equal(copia.Itens, direto.Itens);
        Assert.True(copia.Bytes > direto.Bytes);
        TestContext.Current.TestOutputHelper!.WriteLine($"JSON={copia.Bytes} direto={direto.Bytes}");
    }
}
```

```bash
# Máquina
./m test --filter-class RecursosTests --output Detailed --minimum-expected-tests 3
./m test
```

Espere 26 testes. Localize `JSON=` na saída detalhada. Com cinco mil itens, uma execução local registrou 929.984 bytes alocados no caminho JSON e zero no retorno direto. O teste exige apenas que a cópia aloque mais. Os números variam. Esse contador mede alocação no trecho, sem dizer quanto continuou vivo após a coleta. Compartilhar a mesma referência também exige que ninguém modifique o vetor recebido.

## Escolha a próxima medição

| Pista | Próxima verificação |
| --- | --- |
| `banco.abrir` cresce, `banco.ler` continua curto | Conexões em uso e tempo segurando cada uma |
| `banco.ler` cresce | Plano, volume transferido, bloqueios e trabalho no servidor |
| Vários endpoints atrasam juntos | CPU, filas do runtime, pausas de coleta e chamadas bloqueantes |

Uma espera assíncrona por conexão pode ocorrer com threads livres. Para distinguir o esgotamento de threads, veja o [diagnóstico do ThreadPool no .NET](https://learn.microsoft.com/en-us/dotnet/core/diagnostics/debug-threadpool-starvation). O laboratório isolou a espera no pool do banco. Uma pilha bloqueada em outra parte da aplicação precisa de evidência própria.

**Desafio.** Troque `ct` por `CancellationToken.None` em `OpenConnectionAsync`. Execute `./m only RecursosTests` e restaure a linha. Por que o caso de desistência agora demora?

**Resposta comentada.** O cancelamento não chega à fila de conexões. A chamada fica sujeita ao timeout do pool. `DesisteNaFila` exige uma exceção de cancelamento. Antes de aumentar o pool, procure escopos que poderiam devolver a conexão mais cedo. Com seis réplicas e oito vagas por pool, planeje até 48 conexões só para esse serviço, além de migrações e outras aplicações.

**A seguir** · [8. Rápida e com o preço de ontem](08%20-%20R%C3%A1pida%20e%20com%20o%20pre%C3%A7o%20de%20ontem.md)
