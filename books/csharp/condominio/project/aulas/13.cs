static partial class Condominio
{
    record Item(Ficha Ficha, byte[] Recibo, string Marca);
    record Copia(string Empresa, int Modelo, Item[] Itens);

    static async Task Bancada()
    {
        await Preparar();
        await using var db = await Abrir("postgres");
        await Alterar(db, "ALTER TABLE fichas ADD COLUMN IF NOT EXISTS anexo bytea");
        foreach (var f in Iniciais)
        {
            string caminho = await Guardar(f);
            await Alterar(db, "UPDATE fichas SET anexo=$1 WHERE empresa=$2 AND numero=$3",
                          await File.ReadAllBytesAsync(caminho), f.Empresa, f.Numero);
        }
    }

    static bool Confere(Copia c, string destino) =>
        c.Modelo == 1 && c.Empresa == destino && c.Itens.Length > 0 &&
        c.Itens.All(i => i.Ficha.Empresa == destino && Impressao(i.Recibo) == i.Marca) &&
        c.Itens.Select(i => i.Ficha.Numero).Distinct().Count() == c.Itens.Length;

    static async Task<Copia> Exportar(string empresa, bool erro = false)
    {
        await using var db = await Abrir(erro ? "postgres" : "atendente");
        await using var tx = await db.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead);
        await Definir(db, empresa);
        var itens = new List<Item>();
        await using var cmd = Comando(db, "SELECT empresa,numero,servico,anexo FROM fichas ORDER BY numero");
        await using (var r = await cmd.ExecuteReaderAsync())
            while (await r.ReadAsync())
            {
                var f = new Ficha(r.GetString(0), r.GetInt32(1), r.GetString(2));
                var bytes = r.GetFieldValue<byte[]>(3);
                itens.Add(new(f, bytes, Impressao(bytes)));
            }
        await tx.CommitAsync();
        var copia = new Copia(empresa, 1, itens.ToArray());
        Console.WriteLine($"selecionadas={itens.Count} destino={empresa}");
        Exigir(Confere(copia, empresa), "cópia misturada");
        var arquivo = Path.Combine(Pasta(empresa), "copia.json");
        await File.WriteAllBytesAsync(arquivo, JsonSerializer.SerializeToUtf8Bytes(copia));
        return JsonSerializer.Deserialize<Copia>(await File.ReadAllBytesAsync(arquivo))!;
    }

    public static async Task Aula13(bool erro, string[] args)
    {
        await Bancada();
        var c = await Exportar("ipe", erro);
        var item = c.Itens.Single();
        Exigir(Confere(c, "ipe") && !Confere(c, "mare") && item.Ficha == Iniciais[0] &&
               item.Recibo.SequenceEqual(Recibo(Iniciais[0])), "cópia misturada");
        item.Recibo[0] ^= 1;
        Exigir(!Confere(c, "ipe"), "cópia misturada");
    }
}
