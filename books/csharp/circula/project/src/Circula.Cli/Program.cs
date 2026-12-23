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
