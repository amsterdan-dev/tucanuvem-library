# 2. Uma remessa maior que a memória

O fornecedor propôs mandar o arquivo em uma única entrega. Ana olhou o tamanho e respondeu que a máquina do balcão era menor que o arquivo. Antes de sugerir uma máquina maior, experimente outra pergunta. Quanto tempo a primeira linha precisa continuar conosco?

Na conta do capítulo anterior, depois de somar uma aceitação já podíamos esquecer o texto original. Mesmo assim seria fácil guardar todas as linhas por acidente. Basta querer saber quantas chegaram antes de começar a conferir.

## Siga uma referência

Ao executar `dotnet`, entra em cena o ambiente que carrega o programa e administra sua execução. No .NET ele se chama CLR. O compilador de C# normalmente entrega instruções intermediárias e informações de tipo. Durante a execução o compilador JIT pode traduzir métodos para instruções da máquina. Uma das responsabilidades do ambiente é acompanhar as áreas de memória usadas pelos objetos.

Ao produzir a primeira string, o programa recebe uma referência a ela. Imagine que o único caminho para a string passa pela variável do laço. Depois do último uso, o ambiente pode deixar de considerar aquela referência viva. Se ninguém mais a alcança, o espaço pode voltar a ser usado numa coleta de lixo, ou GC. A coleta tem seu próprio momento. Sair de um bloco não exige que o processo devolva imediatamente memória ao sistema.

Acrescente uma lista que será usada até o fim. Agora existe um caminho vivo que sai do método, chega à lista, atravessa seu vetor interno e encontra a primeira string. O coletor precisa preservá-la. Fazer mais coletas mantém esse caminho intacto.

![Na leitura progressiva sobra a linha atual. Na lista, o vetor mantém referências às três linhas.](imagens/alcance.png)

## Faça o mesmo volume passar por dois caminhos

Em `aulas/02.cs`, construa `Gerar` com `yield return`. Essa instrução entrega uma linha e guarda o ponto de continuação para a próxima solicitação. Reserve 511 caracteres por linha, completando o fim com espaços. A cada 997 posições, introduza um preço negativo. Antes de olhar o restante do arquivo, tente provocar retenção mudando uma única instrução.

```csharp
static partial class Esteira
{
    static IEnumerable<string> Gerar(int quantidade, int largura = 0)
    {
        for (int i = 1; i <= quantidade; i++)
        {
            int preco = i % 997 == 0 ? -1 : 100 + i % 900;
            yield return $"{i};{preco};{i % 11}".PadRight(largura);
        }
    }

    public static async Task Aula02(bool erro, string[] args)
    {
        if (args.Length == 1 && args[0] == "filho")
        {
            try
            {
                IEnumerable<string> linhas = Gerar(100_000, 511);
                if (erro) linhas = linhas.ToList();
                long bytes = 0;
                foreach (var linha in linhas) bytes += linha.Length + 1;
                Console.WriteLine($"bytes={bytes}");
            }
            catch (OutOfMemoryException)
            {
                Console.WriteLine("SEM_MEMORIA");
            }
            return;
        }

        var inicio = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true };
        inicio.ArgumentList.Add(typeof(Esteira).Assembly.Location);
        inicio.ArgumentList.Add(erro ? "erro" : "aula");
        inicio.ArgumentList.Add("filho");
        inicio.Environment["DOTNET_GCHeapHardLimit"] = "2000000";
        using var filho = Process.Start(inicio)!;
        var saida = await filho.StandardOutput.ReadToEndAsync();
        await filho.WaitForExitAsync();
        Console.Write(saida);
        if (filho.ExitCode != 0) throw new Exception("falha do processo");
        Exigir(!saida.Contains("SEM_MEMORIA"), "remessa retida");
        if (!saida.Contains("bytes=51200000")) throw new Exception("volume errado");
    }
}
```

O ensaio abre outra execução do próprio programa com o argumento `filho`. O filho recebe um teto específico para o espaço gerenciado, a *heap*. A variável [DOTNET_GCHeapHardLimit](https://learn.microsoft.com/en-us/dotnet/core/runtime-config/garbage-collector#heap-limit) recebe o valor em hexadecimal. `2000000` nessa base vale 33.554.432 bytes, ou 32 MiB. O teto de 512 MiB do contêiner continua valendo para o conjunto. Pilhas de execução, bibliotecas nativas e o processo pai também custam memória.

```bash
docker compose run --rm -T dev bash montar 02 aula
docker compose run --rm -T dev bash montar 02 erro

./m aula 02
./m erro 02
docker compose run --rm -T dev bash validar 02
```

No modo progressivo passam 51.200.000 bytes lógicos. Estamos contando caracteres desta amostra ASCII mais um byte de quebra de linha por registro. No caso defeituoso, `ToList` exige guardar 100 mil strings. Só seus 511 caracteres de dois bytes por posição já pediriam mais de 102 milhões de bytes. O pai reconhece o sinal `SEM_MEMORIA` no ensaio defeituoso e a conferência o registra como `remessa retida`. O isolamento é importante. Em outro ambiente o sistema operacional pode encerrar o processo inteiro sem dar ao programa a oportunidade de capturar a exceção. Um código de saída inesperado invalida o experimento.

## Por que a curva muda com o tempo

O [coletor geracional](https://learn.microsoft.com/en-us/dotnet/standard/garbage-collection/fundamentals) aproveita o fato de que muitos objetos morrem cedo. Objetos pequenos começam em geral na geração 0. Sobreviventes podem ser promovidos. Enquanto a lista cresce, ela obriga o coletor a atravessar rodadas com muitas strings vivas. O vetor de referências da lista também cresce. Um vetor suficientemente grande pode ir para a área de [objetos grandes](https://learn.microsoft.com/en-us/dotnet/standard/garbage-collection/large-object-heap), cujo limiar usual é 85.000 bytes por objeto. Cada string deste ensaio fica bem abaixo dele.

## Uma galeria de fotos

Uma galeria lê uma foto, produz uma miniatura, libera a foto e acrescenta a miniatura a uma lista. O consumo fica limitado a uma foto?

**Experimente responder desenhando as referências.** A foto pode deixar de ser alcançável. As miniaturas continuam vivas e seu número cresce com a entrada. Um limite de tamanho por foto resolve apenas uma parcela da conta. Na nossa leitura progressiva, dá para produzir muito lixo mesmo conservando pouca coisa viva. Vamos medir esse outro custo.

---

[Uma oferta que sumiu](01%20-%20Uma%20oferta%20que%20sumiu.md) · [Sumário](Sum%C3%A1rio.md) · [Três números sem três cópias](03%20-%20Tr%C3%AAs%20n%C3%BAmeros%20sem%20tr%C3%AAs%20c%C3%B3pias.md)
