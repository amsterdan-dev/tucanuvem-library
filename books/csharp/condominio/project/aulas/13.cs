static partial class Condominio
{
    record Item(Ficha Ficha, byte[] Recibo, string Marca);
    record Copia(string Empresa, int Modelo, long Quantidade, Item[] Itens);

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

    static readonly Ficha Oitava = new("ipe", 8, "Polimento");

    static async Task IncluirOitava()
    {
        await using var db = await Abrir();
        await using var tx = await db.BeginTransactionAsync();
        await Definir(db, Oitava.Empresa);
        await Alterar(db, "INSERT INTO fichas(empresa,numero,servico,anexo) VALUES ($1,$2,$3,$4)",
                      Oitava.Empresa, Oitava.Numero, Oitava.Servico, Recibo(Oitava));
        await tx.CommitAsync();
    }

    static bool Confere(Copia? c, string destino) =>
        c is { Modelo: 2, Itens.Length: > 0 } && c.Empresa == destino && c.Quantidade == c.Itens.Length &&
        c.Itens.All(i => i is { Ficha.Servico: not null, Recibo: not null } &&
                           i.Ficha.Empresa == destino && i.Recibo.SequenceEqual(Recibo(i.Ficha)) &&
                           Impressao(i.Recibo) == i.Marca) &&
        c.Itens.Select(i => i.Ficha.Numero).Distinct().Count() == c.Itens.Length;

    static async Task<Copia> Coletar(string empresa, bool erro = false, Func<Task>? entreLeituras = null)
    {
        await using var db = await Abrir(erro ? "postgres" : "atendente");
        await using var tx = await db.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead);
        await Definir(db, empresa);
        long quantidade = await Contar(db);
        if (entreLeituras is not null) await entreLeituras();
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
        var copia = new Copia(empresa, 2, quantidade, itens.ToArray());
        Console.WriteLine($"selecionadas={itens.Count} destino={empresa}");
        if (erro && (quantidade != 3 || itens.Count != 3 ||
                     !itens.Select(i => i.Ficha).OrderBy(f => f.Empresa).ThenBy(f => f.Numero)
                           .SequenceEqual([Iniciais[0], Oitava, Iniciais[1]])))
            throw new Exception("controle da cópia misturada");
        Exigir(Confere(copia, empresa), "cópia misturada");
        return copia;
    }

    static async Task<Copia> Exportar(string empresa, bool erro = false, Func<Task>? entreLeituras = null)
    {
        var copia = await Coletar(empresa, erro, entreLeituras);
        var arquivo = Path.Combine(Pasta(empresa), "copia.json");
        await File.WriteAllBytesAsync(arquivo, JsonSerializer.SerializeToUtf8Bytes(copia));
        return JsonSerializer.Deserialize<Copia>(await File.ReadAllBytesAsync(arquivo))!;
    }

    public static async Task Aula13(bool erro, string[] args)
    {
        await Bancada();
        await IncluirOitava();
        async Task AlterarSetima()
        {
            await using var outra = await Abrir();
            await using var tx = await outra.BeginTransactionAsync();
            await Definir(outra, "ipe");
            var nova = new Ficha("ipe", 7, "Outro");
            if (await Alterar(outra, "UPDATE fichas SET servico=$1,anexo=$2 WHERE numero=7",
                              nova.Servico, Recibo(nova)) != 1)
                throw new Exception("escrita ausente");
            await tx.CommitAsync();
        }
        var c = await Exportar("ipe", erro, AlterarSetima);
        var item = c.Itens[0];
        Console.WriteLine($"serviço exportado={item.Ficha.Servico}");
        if (item.Ficha != Iniciais[0]) throw new Exception("instante da cópia");
        if (c.Quantidade != 2 || c.Itens[1].Ficha != Oitava ||
            Confere(c with { Itens = [item] }, "ipe")) throw new Exception("pacote parcial");
        if (Confere(c with { Modelo = 1 }, "ipe") || Confere(c with { Itens = [item, item] }, "ipe"))
            throw new Exception("modelo antigo ou ficha repetida");
        if (Confere(c with { Empresa = "mare" }, "ipe"))
            throw new Exception("cabeçalho de outra oficina");
        var reciboMare = Recibo(Iniciais[1]);
        var vizinha = new Item(Iniciais[1], reciboMare, Impressao(reciboMare));
        if (Confere(c with { Itens = [vizinha, c.Itens[1]] }, "ipe"))
            throw new Exception("ficha de outra oficina em pacote da Ipê");
        Console.WriteLine("vizinha recusada sem repetir número");
        var trocado = item with { Ficha = item.Ficha with { Servico = "Funilaria" } };
        if (Confere(c with { Itens = [trocado, c.Itens[1]] }, "ipe"))
            throw new Exception("recibo de outro serviço");
        if (Confere(c with { Itens = [item with { Marca = "outra" }, c.Itens[1]] }, "ipe"))
            throw new Exception("marca diferente");
        Exigir(Confere(c, "ipe") && !Confere(c, "mare") && item.Ficha == Iniciais[0] &&
               item.Recibo.SequenceEqual(Recibo(Iniciais[0])), "cópia misturada");
        item.Recibo[0] ^= 1;
        Exigir(!Confere(c, "ipe"), "cópia misturada");
    }
}
