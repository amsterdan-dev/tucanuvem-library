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
    Console.WriteLine($"Importados: {books.Count}");
    foreach (var book in books)
    {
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
    Console.Error.WriteLine("O arquivo contém bytes inválidos para UTF-8.");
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
    var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true, throwOnInvalidBytes: true);
    await foreach (var line in File.ReadLinesAsync(path, utf8, ct))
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
