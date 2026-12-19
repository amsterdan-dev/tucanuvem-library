static partial class Esteira
{
    const int Tamanho = 4096;

    static async Task Importar(NpgsqlConnection db, int feira, string origem, TextReader arquivo,
        CancellationToken token, Action<int>? confirmar = null, bool perderFim = false, int atraso = 0)
    {
        int marco = await Ultima(db, feira, origem, token);
        async Task Produzir(ChannelWriter<Oferta[]> destino, CancellationToken parar)
        {
            var lote = new List<Oferta>(Tamanho);
            int numero = 0;
            await foreach (var item in Fluxo(arquivo, parar))
            {
                if (item.Numero != ++numero) throw new InvalidDataException("posição");
                if (numero <= marco) continue;
                lote.Add(item);
                if (lote.Count == Tamanho)
                {
                    await destino.WriteAsync(lote.ToArray(), parar);
                    lote.Clear();
                }
            }
            if (numero < marco) throw new InvalidDataException("arquivo incompleto");
            if (lote.Count > 0 && !perderFim) await destino.WriteAsync(lote.ToArray(), parar);
        }
        async Task Consumir(Oferta[] lote, CancellationToken parar)
        {
            if (atraso > 0) await Task.Delay(atraso, parar);
            await Gravar(db, feira, origem, lote, parar);
            confirmar?.Invoke(lote[^1].Numero);
        }
        await Transportar<Oferta[]>(Produzir, Consumir, token);
    }

    public static async Task Aula16(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Preparar(db);
        using var arquivo = new StringReader(string.Join('\n', Gerar(Tamanho + 3)));
        await Importar(db, 16, "turno", arquivo, default, n => Console.WriteLine($"marco={n}"), erro);
        long total = await Contar(db, 16);
        Exigir(total == Tamanho + 3 && await Ultima(db, 16, "turno") == total, "lote final perdido");
        using var quebrado = new StringReader("1;790;6\n3;250;0");
        try { await Importar(db, 160, "falta", quebrado, default); throw new Exception("salto"); }
        catch (InvalidDataException e) when (e.Message == "posição") {}
        if (await Contar(db, 160) != 0) throw new Exception("lote inválido");
    }
}
