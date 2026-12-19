using System.Threading.Channels;

static partial class Central
{
    public static async Task Aula06(bool erro, string[] args)
    {
        var fila = Channel.CreateBounded<Mensagem>(new BoundedChannelOptions(2)
        {
            FullMode = erro ? BoundedChannelFullMode.DropOldest : BoundedChannelFullMode.Wait
        });
        bool buscar = false;
        foreach (var m in Historico.Where(x => x.Sala == "azul"))
            if (!fila.Writer.TryWrite(m)) buscar = true;
        fila.Writer.Complete();
        var vistas = new List<long>();
        await foreach (var item in fila.Reader.ReadAllAsync()) vistas.Add(item.Posicao);
        if (buscar)
        {
            var apos = vistas.LastOrDefault();
            vistas.AddRange(Historico.Where(m => m.Sala == "azul" && m.Posicao > apos).Select(m => m.Posicao));
        }
        Console.WriteLine($"busca={buscar} posições={string.Join(",", vistas)}");
        Exigir(buscar && vistas.SequenceEqual([1L,2L,3L]), "perda silenciosa");
    }
}
