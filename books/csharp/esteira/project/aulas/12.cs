static partial class Esteira
{
    static Channel<T> Fila<T>(int capacidade, bool descartar = false) =>
        Channel.CreateBounded<T>(new BoundedChannelOptions(capacidade)
        {
            SingleReader = true, SingleWriter = true,
            FullMode = descartar ? BoundedChannelFullMode.DropWrite : BoundedChannelFullMode.Wait
        });

    public static async Task Aula12(bool erro, string[] args)
    {
        var fila = Fila<int>(1, erro);
        await fila.Writer.WriteAsync(1);
        var envio = fila.Writer.WriteAsync(2);
        bool esperou = !envio.IsCompleted;
        int primeira = await fila.Reader.ReadAsync();
        await envio;
        fila.Writer.Complete();
        var vistas = new List<int> { primeira };
        await foreach (int n in fila.Reader.ReadAllAsync()) vistas.Add(n);
        Console.WriteLine($"esperou={esperou} recebidas={string.Join(',', vistas)}");
        Exigir(esperou && vistas.SequenceEqual([1, 2]), "envio descartado");
    }
}
