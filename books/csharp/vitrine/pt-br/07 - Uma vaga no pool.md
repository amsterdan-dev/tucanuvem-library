# 7. Uma vaga no pool

O cliente espera. O banco leva poucos milissegundos para separar cinco produtos. Onde ficou o resto do tempo? Bia encontra uma pista. A demora aparece em `banco.abrir`, antes da consulta.

O programa guarda conexões para usá-las de novo. Chamamos esse conjunto de **pool**. Quando todas estão emprestadas e atingimos o limite, a próxima busca pode passar a maior parte do tempo esperando uma vaga. Multiplicar as cópias do programa também multiplica os conjuntos. Guarde essa conta para o fim do capítulo.

## Reproduza a espera sem adivinhar um intervalo

Vamos reduzir um pool exclusivo do teste a uma conexão. Abra essa conexão e mantenha-a reservada. Inicie a busca sem aguardar a conclusão. Enquanto a vaga estiver ocupada, a tarefa deve ficar incompleta. Saia do escopo da primeira conexão e só então aguarde a resposta.

Agora imagine duas lojas esperando. A primeira desiste. A segunda continua lá. Se você soltasse a conexão antes de confirmar a desistência, a primeira poderia terminar normalmente. Vamos manter nossa única vaga ocupada até observar o cancelamento.

![Enquanto a conexão está ocupada, a primeira loja cancela e a segunda espera. Ao liberar a vaga, a segunda recebe seus produtos. Uma nova busca da primeira também funciona.](imagens/vaga.png)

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
        Assert.Equal(await new Amostra().Ler(1, ct), await espera);
    }

    [Fact]
    public async Task DesisteNaFila()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Catalogo.Abrir("provas", 1);
        var catalogo = new Catalogo(fonte);
        Task<Item[]> vizinha;
        await using (var ocupada = await fonte.OpenConnectionAsync(ct))
        {
            using var fim = CancellationTokenSource.CreateLinkedTokenSource(ct);
            var espera = catalogo.Ler(1, fim.Token);
            Assert.False(espera.IsCompleted);
            vizinha = catalogo.Ler(2, ct);
            Assert.False(vizinha.IsCompleted);
            fim.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => espera);
            Assert.False(vizinha.IsCompleted);
        }
        Assert.Equal(await new Amostra().Ler(2, ct), await vizinha);
        Assert.Equal(await new Amostra().Ler(1, ct), await catalogo.Ler(1, ct));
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

Espere 28 testes. Localize `JSON=` na saída detalhada. Com cinco mil itens, uma execução local registrou 929.984 bytes alocados no caminho JSON e zero no retorno direto. O teste exige apenas que a cópia aloque mais. Os números variam. Esse contador mede alocação no trecho, sem dizer quanto continuou vivo após a coleta. Compartilhar a mesma referência também exige que ninguém modifique o vetor recebido.

## Escolha a próxima medição

| Pista | Próxima verificação |
| --- | --- |
| `banco.abrir` cresce, `banco.ler` continua curto | Conexões em uso e tempo segurando cada uma |
| `banco.ler` cresce | Plano, volume transferido, bloqueios e trabalho no servidor |
| Vários endpoints atrasam juntos | CPU, filas do runtime, pausas de coleta e chamadas bloqueantes |

Uma espera assíncrona por conexão pode ocorrer com threads livres. Para distinguir o esgotamento de threads, veja o [diagnóstico do ThreadPool no .NET](https://learn.microsoft.com/en-us/dotnet/core/diagnostics/debug-threadpool-starvation). O laboratório isolou a espera no pool do banco. Uma pilha bloqueada em outra parte da aplicação precisa de evidência própria.

**Desafio.** Em `src/Api/Catalogo.cs`, dentro de `Ler`, troque apenas `fonte.OpenConnectionAsync(ct)` por `fonte.OpenConnectionAsync(CancellationToken.None)`. Preserve as duas chamadas de `RecursosTests.cs`. Elas reservam a vaga que a busca terá de esperar. Execute `./m only RecursosTests` e restaure a linha. Por que o caso de desistência agora demora?

**Resposta comentada.** O cancelamento não chega à fila de conexões. A chamada fica sujeita ao timeout do pool. `DesisteNaFila` exige uma exceção de cancelamento. Antes de aumentar o pool, procure escopos que poderiam devolver a conexão mais cedo. Com seis réplicas e oito vagas por pool, planeje até 48 conexões só para esse serviço, além de migrações e outras aplicações.

## A resposta errada também tem cinco linhas

Substitua só a chamada que atribui `vizinha` por `catalogo.Ler(1, ct)`. Qual observação continua válida? Qual falha? Restaure a chamada para a loja 2.

**Resposta comentada.** A busca ainda espera e termina quando a vaga volta. As duas lojas têm cinco produtos. A primeira linha deveria custar 2001 centavos e agora custa 1001. A comparação com `Amostra` identifica o engano. O teste confirma que o cancelamento não impediu outra busca. Para afirmar que uma fila atende por ordem de chegada seria necessária outra experiência.

**A seguir** · [8. Rápida e com o preço de ontem](08%20-%20R%C3%A1pida%20e%20com%20o%20pre%C3%A7o%20de%20ontem.md)
