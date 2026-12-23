# 6. Arquivos, exceções e async

## Mapa do capítulo

- Ler um arquivo em etapas e observar o descarte do leitor.
- Separar falhas de entrada, de I/O e de cancelamento.
- Acompanhar `Task`, `await` e a propagação de `CancellationToken`.

## A caixa de livros recebidos

A bibliotecária recebe arquivos com um título por linha. O formato habitual é UTF-8. Uma exportação antiga pode vir em UTF-16 ou UTF-32 com uma marca inicial que identifica a codificação. Em disco o arquivo tem bytes. O leitor aplica uma codificação para entregar texto. A cada linha, vamos aparar espaços e ignorar as vazias. Comece vendo a versão síncrona, na qual a chamada que lê a próxima linha ocupa a thread até conseguir completar.

```bash
# dev
printf 'O mapa da lua\n\nContos da biblioteca\n' > entrada.txt
```

**Arquivo `laboratorio/06-leitura.cs`**

```csharp
using System.Text;

try
{
    using var reader = new StreamReader("entrada.txt", Encoding.UTF8);
    while (reader.ReadLine() is { } line)
    {
        string title = line.Trim();
        if (title.Length > 0)
        {
            Console.WriteLine(title);
        }
    }

    return 0;
}
catch (IOException error)
{
    Console.Error.WriteLine($"Falha ao ler: {error.Message}");
    return 1;
}
catch (UnauthorizedAccessException error)
{
    Console.Error.WriteLine($"Sem acesso ao arquivo: {error.Message}");
    return 1;
}
```

```bash
# dev
dotnet run --file laboratorio/06-leitura.cs
```

`ReadLine()` devolve `null` ao chegar ao fim. Uma linha em branco no meio é uma string vazia. O padrão `is { } line` verifica se o retorno tem valor e, se tiver, o guarda em `line`. Procure `entrada.txt` no editor. O arquivo criado pelo Bash aparece na pasta do computador porque `/work` está montada no container. O caminho relativo `entrada.txt` é resolvido a partir da pasta em que o processo roda. Por isso executamos o exemplo a partir da raiz.

`using var reader` pede que o leitor seja descartado no fim do bloco, inclusive se a leitura lançar. O compilador usa uma construção equivalente a proteger a região de uso com `try/finally` para executar `Dispose` na saída. Descartar o objeto libera os recursos associados ao arquivo. Esse instante depende do escopo de uso, enquanto recuperar a memória gerenciada é uma tarefa do garbage collector. O livro também usa `using System.Text;`, que tem outro papel, o de importar nomes do namespace. [Instrução using](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/statements/using)

## O que fica pendente em async?

Uma `Task<T>` representa o trabalho e seu resultado futuro. Ela também pode terminar em falha ou cancelamento. Uma função `async` roda até encontrar um `await` cuja operação ainda esteja pendente. O compilador gera o estado necessário para retomar a função na continuação. Enquanto isso, a thread pode voltar a atender outras tarefas. Se a operação já estiver pronta, o `await` pode prosseguir imediatamente. Um arquivo local pequeno pode ser lido tão rápido que é difícil observar essa diferença. No laboratório abaixo, a espera dura até receber o sinal de cancelamento.

**Arquivo `laboratorio/06-cancelamento.cs`**

```csharp
using var stop = new CancellationTokenSource();
Task<string> pending = ReadTitleAsync(stop.Token);

Console.WriteLine($"Terminou antes do cancelamento? {pending.IsCompleted}");
stop.Cancel();

try
{
    Console.WriteLine(await pending);
}
catch (OperationCanceledException) when (stop.IsCancellationRequested)
{
    Console.WriteLine("A espera recebeu o sinal e foi cancelada.");
}

static async Task<string> ReadTitleAsync(CancellationToken ct)
{
    await Task.Delay(Timeout.InfiniteTimeSpan, ct);
    return "O mapa da lua";
}
```

```bash
# dev
dotnet run --file laboratorio/06-cancelamento.cs
```

A primeira linha mostra `False`. O token foi passado à operação que efetivamente espera. Ao chamar `Cancel()`, a fonte sinaliza uma solicitação, e a espera foi implementada para ouvir esse sinal. Quando usamos `await pending`, observamos a exceção de cancelamento. O filtro `when` permite identificar o cancelamento provocado pela nossa fonte. Operações que não consultam o token podem continuar rodando. [Cenários assíncronos em C#](https://learn.microsoft.com/en-us/dotnet/csharp/asynchronous-programming/async-scenarios) · [Cancelamento em .NET](https://learn.microsoft.com/en-us/dotnet/standard/threading/cancellation-in-managed-threads)

## Importação no Circula

A CLI recebe o caminho pelo argumento, converte cada linha aproveitável num `Book` e só imprime o lote quando a leitura termina. Escolhemos essa ordem para que uma falha no meio não produza uma listagem que pareça ser o arquivo inteiro.

Antes de importar, resolva uma dúvida. O arquivo começa com `FF FE 50 00`. Quais bytes fazem parte do título? Os dois primeiros identificam UTF-16 com o byte menos significativo primeiro. Os dois seguintes formam o `P`. Essa assinatura inicial é a marca de ordem dos bytes, ou BOM. Como uma marca de UTF-32 pode começar com os mesmos dois bytes, olhamos primeiro as de quatro. Sem uma dessas marcas, a biblioteca usa UTF-8, com ou sem a própria assinatura.

`SelectEncodingAsync` examina até quatro bytes e volta ao início do mesmo arquivo. [`ReadAtLeastAsync`](https://learn.microsoft.com/en-us/dotnet/api/system.io.stream.readatleastasync?view=net-10.0) com `throwOnEndOfStream: false` permite um arquivo curto ou vazio. `AsSpan(0, count)` delimita os bytes realmente lidos. Ignorar `count` poderia fazer os zeros que sobraram no vetor parecerem parte da marca. `GetPreamble()` fornece a assinatura que procuramos em cada tentativa.

**Arquivo `src/Circula.Cli/Program.cs`**

```csharp
using System.Text;
using Circula.Domain.Catalog;

if (args.Length != 1 || string.IsNullOrWhiteSpace(args[0]))
{
    Console.Error.WriteLine("Uso: Circula.Cli CAMINHO_DO_ARQUIVO");
    return 2;
}

using var stop = new CancellationTokenSource();
ConsoleCancelEventHandler onInterrupt = (_, e) =>
{
    e.Cancel = true;
    stop.Cancel();
};
Console.CancelKeyPress += onInterrupt;

try
{
    var books = await ImportAsync(args[0], stop.Token);
    stop.Token.ThrowIfCancellationRequested();
    Console.WriteLine($"Importados: {books.Count}");
    foreach (var book in books)
    {
        stop.Token.ThrowIfCancellationRequested();
        Console.WriteLine(book.Title);
    }

    return 0;
}
catch (OperationCanceledException) when (stop.IsCancellationRequested)
{
    Console.Error.WriteLine("Importação cancelada.");
    return 130;
}
catch (DecoderFallbackException)
{
    Console.Error.WriteLine("Sequência de bytes inválida para a codificação do arquivo.");
    return 2;
}
catch (InvalidDataException error)
{
    Console.Error.WriteLine(error.Message);
    return 2;
}
catch (IOException error)
{
    Console.Error.WriteLine($"Falha de I/O: {error.Message}");
    return 1;
}
catch (UnauthorizedAccessException error)
{
    Console.Error.WriteLine($"Sem acesso ao arquivo: {error.Message}");
    return 1;
}
finally
{
    Console.CancelKeyPress -= onInterrupt;
}

static async Task<IReadOnlyList<Book>> ImportAsync(string path, CancellationToken ct)
{
    var books = new List<Book>();
    int lineNumber = 0;
    using var input = File.OpenRead(path);
    if (!input.CanSeek)
        throw new InvalidDataException("Use um arquivo que permita voltar ao início.");

    var encoding = await SelectEncodingAsync(input, ct);
    using var reader = new StreamReader(input, encoding, detectEncodingFromByteOrderMarks: false);
    while (await reader.ReadLineAsync(ct) is string line)
    {
        lineNumber++;
        var title = line.Trim();
        if (title.Length > 200 || title.Contains('\0'))
        {
            throw new InvalidDataException(
                $"Linha {lineNumber} inválida. Use até 200 unidades UTF-16 e remova caracteres nulos.");
        }

        if (title.Length > 0)
        {
            books.Add(new Book(Guid.NewGuid(), title));
        }
    }

    return books;
}

static async Task<Encoding> SelectEncodingAsync(FileStream input, CancellationToken ct)
{
    var prefix = new byte[4];
    int count = await input.ReadAtLeastAsync(prefix, prefix.Length,
        throwOnEndOfStream: false, cancellationToken: ct);
    input.Position = 0;

    // A marca FF FE também inicia a sequência FF FE 00 00.
    Encoding[] marked = [
        new UTF32Encoding(bigEndian: false, byteOrderMark: true, throwOnInvalidCharacters: true),
        new UTF32Encoding(bigEndian: true, byteOrderMark: true, throwOnInvalidCharacters: true),
        new UnicodeEncoding(bigEndian: false, byteOrderMark: true, throwOnInvalidBytes: true),
        new UnicodeEncoding(bigEndian: true, byteOrderMark: true, throwOnInvalidBytes: true)
    ];
    foreach (var encoding in marked)
    {
        if (prefix.AsSpan(0, count).StartsWith(encoding.GetPreamble()))
            return encoding;
    }

    return new UTF8Encoding(encoderShouldEmitUTF8Identifier: true, throwOnInvalidBytes: true);
}
```

```bash
# dev
printf 'O mapa da lua\n\nContos da biblioteca\n' > entrada.txt
dotnet run --project src/Circula.Cli -- entrada.txt
dotnet run --project src/Circula.Cli -- ausente.txt
```

O primeiro comando da aplicação imprime `Importados: 2`. O segundo termina com código `1` e uma mensagem que descreve a falha. Sem argumento, a CLI termina com código `2` antes de tentar abrir um arquivo. Se você pressionar Ctrl+C enquanto uma importação estiver pendente, o evento pede cancelamento, e a CLI retorna `130` quando a operação percebe o sinal. Com um arquivo pequeno, o processo pode já ter terminado quando o sinal chegar.

**E se os dados chegarem por um tubo?** No Bash de `dev`, compare o arquivo com a entrada que chega de outro comando. Execute na raiz da solução, depois do primeiro `dotnet run`.

```bash
# dev
printf 'Bola\n' | dotnet src/Circula.Cli/bin/Debug/net10.0/Circula.Cli.dll /dev/stdin
echo $?
```

O tubo entrega os bytes uma vez. A CLI precisa voltar ao início depois de inspecionar a assinatura, por isso consulta `CanSeek` antes de consumir os bytes. Espere a mensagem `Use um arquivo que permita voltar ao início.` e o código `2`. Para importar, salve o texto em um arquivo regular e informe o caminho.

**E se o sinal chegar durante a impressão?** A leitura já terminou. Antes da contagem e entre títulos, `ThrowIfCancellationRequested()` observa o mesmo sinal e transfere o controle para o `catch` que devolve `130`. O terminal conserva as linhas já impressas. Uma escrita em andamento pode terminar antes de o programa observar o pedido.

A cada volta, [`ReadLineAsync(ct)`](https://learn.microsoft.com/en-us/dotnet/api/system.io.streamreader.readlineasync?view=net-10.0) aguarda uma linha e recebe o sinal de cancelamento. Quando há uma string, até mesmo uma linha vazia, `is string line` guarda o texto em `line`. No fim chega `null` e o laço termina. `await foreach` seria uma alternativa com `File.ReadLinesAsync` se pudéssemos deixar a escolha final da codificação com a biblioteca. A CLI acumula os livros porque vai imprimir a contagem antes dos títulos. `IReadOnlyList<Book>` expõe leitura por índice e contagem ao chamador. A lista por trás da interface ainda pode ser alterada por quem tiver acesso ao objeto mutável.

O `catch` de I/O cobre, por exemplo, um arquivo que deixou de existir. O de acesso trata falta de permissão. Os dois registram diagnósticos em `Console.Error`. Se entrar no `catch` ou retornar com sucesso, o `finally` remove o handler do console. Cancelar não reverte gravações que já terminaram. Ao chegarmos na API, vamos propagar o token ao banco e discutir separadamente a garantia de uma transação.

`Task.Run` agenda trabalho na *thread pool*, útil quando há um motivo para deslocar trabalho de CPU. Aqui a API de arquivo já oferece I/O assíncrono. Esperar com `.Result` manteria uma thread presa durante a espera e mudaria a forma como algumas exceções chegam ao chamador. Vamos manter a sequência assíncrona com `await`.

### Quando os bytes mudam o título

No exemplo síncrono, o leitor podia substituir bytes inválidos pelo caractere `�`. Uma bibliotecária que recebesse `P�o` teria de adivinhar o título. Configuramos cada decodificador para lançar `DecoderFallbackException` diante de uma sequência inválida. Um `�` já presente em texto bem codificado é outro caso. Ele tem uma sequência válida de bytes.

No terminal do container, `\343` escreve um único byte em octal. Ele não forma uma sequência UTF-8 válida com o `o` que vem depois. O que acontece com o primeiro título?

```bash
# dev
printf 'Primeiro\nP\343o\n' > lote.txt
dotnet run --project src/Circula.Cli -- lote.txt
echo $?
printf 'Primeiro\nPão\n' > lote.txt
dotnet run --project src/Circula.Cli -- lote.txt
```

Na primeira execução, espere o diagnóstico de sequência inválida, saída 2 e nenhum título. Na segunda, confira os dois títulos, inclusive o `ã` de `Pão`. Só imprimimos depois de ler o lote inteiro.

A [detecção automática do leitor](https://learn.microsoft.com/en-us/dotnet/api/system.io.streamreader.-ctor?view=net-10.0) pode trocar o decodificador estrito por outro que substitui bytes inválidos. Por isso escolhemos a codificação e desligamos a troca automática. O leitor ainda consome a assinatura da codificação escolhida. Preveja os títulos e o efeito de deixar o terceiro arquivo com um byte a menos.

```bash
# dev
printf '\357\273\277Pão\n' > marcado.txt
dotnet run --project src/Circula.Cli -- marcado.txt
printf '\377\376A\000B\000\012\000' > marcado.txt
dotnet run --project src/Circula.Cli -- marcado.txt
printf '\377\376P\000\343\000o' > curto.txt
dotnet run --project src/Circula.Cli -- curto.txt
echo $?
printf '\000' >> curto.txt
dotnet run --project src/Circula.Cli -- curto.txt
```

O primeiro arquivo imprime `Pão` e o segundo, `AB`. O terceiro usa UTF-16 com o byte menos significativo primeiro. Ao final sobra `6F` sozinho. Falta o byte `00` para completar o `o`. Espere código 2 sem o título parcial. O operador `>>` acrescenta o byte que falta ao fim do arquivo de ensaio. Agora confira `Pão` e saída zero. Em um lote real, peça uma nova exportação. Um arquivo truncado não revela qual byte se perdeu.

### Um caminho com espaços

Crie no editor uma cópia de `entrada.txt` chamada `caixa de livros.txt`. Quantos argumentos a aplicação deve receber? Compare as duas chamadas.

```bash
# Máquina
docker compose exec dev dotnet run --project src/Circula.Cli -- "caixa de livros.txt"
./m cli "caixa de livros.txt"
```

As duas devem importar os mesmos dois títulos. As aspas no terminal agrupam as três palavras. Dentro do script, `"$@"` mantém esse caminho como um só argumento a cada passagem de função. Tire as aspas apenas na chamada e observe a validação de `args.Length`. Você consegue explicar por que o erro acontece antes de o programa procurar o arquivo?

## Exercício

O arquivo tem um título válido, uma linha vazia e um título longo. A primeira linha aparecerá na saída? A falha será na linha 2 ou 3? O formato `%0201d` imprime o número 1 preenchido com zeros à esquerda até ocupar 201 posições.

```bash
# dev
printf 'Primeiro título\n\n%0201d\n' 1 > lote-invalido.txt
dotnet run --project src/Circula.Cli -- lote-invalido.txt
echo $?
```

Espere `Linha 3 inválida`, código `2` e nenhum título impresso. A contagem avança antes de ignorar linhas vazias. Repita com `%0200d`. Agora o lote tem dois exemplares. O limite usa `string.Length`, como no capítulo 2B. Um emoji como 📚 consome duas unidades. Um caractere nulo também invalida o título, como veremos no cadastro HTTP.

Como você mudaria o programa para manter as linhas válidas e relatar todas as rejeitadas? Compare o que a bibliotecária precisaria saber antes de reenviar o arquivo. Aqui a CLI apenas lista o lote na memória. Ela ainda não grava no catálogo da API.

**Confira seu raciocínio.** Conserve o número original de cada linha mesmo ao pular uma linha em branco. Para aceitar parte do arquivo, registre separadamente números aceitos e recusados e explique como reenviar só os recusados. Se amanhã o programa passar a gravar, reenviar tudo pode cadastrar duas cópias reais ou duplicar a mesma. O título sozinho não distingue os casos.

No [próximo capítulo](07%20-%20Testes%20de%20dominio.md) vamos transformar as regras do empréstimo em testes que rodam sempre que o código mudar.
