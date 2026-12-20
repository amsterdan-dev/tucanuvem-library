static partial class Esteira
{
    static Channel<T> Fila<T>(int capacidade, bool descartar = false) =>
        Channel.CreateBounded<T>(new BoundedChannelOptions(capacidade)
        {
            SingleReader = true, SingleWriter = true,
            FullMode = descartar ? BoundedChannelFullMode.DropWrite : BoundedChannelFullMode.Wait
        });

    static async Task ConferirDescarte(BoundedChannelFullMode modo, int perdido, int[] ordem)
    {
        var perdas = new List<int>();
        var canal = Channel.CreateBounded<int>(new BoundedChannelOptions(2)
        {
            FullMode = modo, SingleReader = true, SingleWriter = true
        }, perdas.Add);
        for (int i = 1; i <= 3; i++)
            Exigir(canal.Writer.TryWrite(i), "escrita recusada");
        canal.Writer.Complete();
        var lidas = new List<int>();
        await foreach (var n in canal.Reader.ReadAllAsync()) lidas.Add(n);
        Console.WriteLine($"{modo} perda={string.Join(',', perdas)} fila={string.Join(',', lidas)}");
        Exigir(perdas.SequenceEqual([perdido]) && lidas.SequenceEqual(ordem), "política de descarte");
    }

    public static async Task Aula12(bool erro, string[] args)
    {
        await ConferirDescarte(BoundedChannelFullMode.DropWrite, 3, [1, 2]);
        await ConferirDescarte(BoundedChannelFullMode.DropOldest, 1, [2, 3]);
        await ConferirDescarte(BoundedChannelFullMode.DropNewest, 2, [1, 3]);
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
