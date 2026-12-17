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
