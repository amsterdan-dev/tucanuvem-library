static partial class Condominio
{
    static async Task Travar(NpgsqlConnection db, string empresa)
    {
        await Definir(db, empresa);
        await Valor(db, "SELECT pg_advisory_xact_lock($1)", empresa switch
            { "ipe" => 71L, "mare" => 72L, _ => throw new ArgumentException("empresa") });
    }

    static async Task Gravar(string empresa, string servico)
    {
        await using var db = await Abrir();
        await using var tx = await db.BeginTransactionAsync();
        await Escrever(db, empresa, servico);
        await tx.CommitAsync();
    }

    static async Task Escrever(NpgsqlConnection db, string empresa, string servico)
    {
        await Travar(db, empresa);
        var f = new Ficha(empresa, 7, servico);
        int n = await Alterar(db, "UPDATE fichas SET servico=$1,anexo=$2 WHERE numero=7", servico, Recibo(f));
        if (n != 1) throw new InvalidOperationException("ficha ausente");
    }

    static async Task<Item?> Consultar(string empresa)
    {
        await using var db = await Abrir();
        await using var tx = await db.BeginTransactionAsync();
        await Definir(db, empresa);
        await using var cmd = Comando(db, "SELECT empresa,servico,anexo FROM fichas WHERE numero=7");
        await using var r = await cmd.ExecuteReaderAsync();
        if (!await r.ReadAsync()) return null;
        var bytes = r.GetFieldValue<byte[]>(2);
        return new(new(r.GetString(0), 7, r.GetString(1)), bytes, Impressao(bytes));
    }

    static async Task Restaurar(string destino, Copia c, Func<Task> intervalo,
                                bool interromper = false, bool erro = false)
    {
        if (c?.Itens is null) throw new ArgumentException("cópia inválida");
        var itens = new Item[c.Itens.Length];
        for (int n = 0; n < itens.Length; n++)
        {
            var item = c.Itens[n];
            if (item?.Recibo is null) throw new ArgumentException("cópia inválida");
            itens[n] = item with { Recibo = [.. item.Recibo] };
        }
        var privada = c with { Itens = itens };
        if (!Confere(privada, destino)) throw new ArgumentException("cópia inválida");
        await using var db = await Abrir();
        await using var tx = await db.BeginTransactionAsync();
        await Travar(db, destino);
        await Alterar(db, "DELETE FROM fichas WHERE empresa=$1", destino);
        await intervalo();
        if (interromper)
        {
            if (erro) await tx.CommitAsync();
            else await tx.RollbackAsync();
            return;
        }
        foreach (var i in privada.Itens)
            await Alterar(db, "INSERT INTO fichas(empresa,numero,servico,anexo) VALUES ($1,$2,$3,$4)",
                          destino, i.Ficha.Numero, i.Ficha.Servico, i.Recibo);
        await tx.CommitAsync();
    }

    public static async Task Aula14(bool erro, string[] args)
    {
        await Bancada();
        await IncluirOitava();
        var copia = await Exportar("ipe");
        var arquivo = Path.Combine(Pasta("ipe"), "copia.json");
        var original = await File.ReadAllBytesAsync(arquivo);
        async Task<Copia> Reler()
        {
            var bytes = await File.ReadAllBytesAsync(arquivo);
            var salva = JsonSerializer.Deserialize<Copia>(bytes);
            if (!bytes.SequenceEqual(original) || !Confere(salva, "ipe") ||
                salva!.Quantidade != 2 || salva.Itens[0].Ficha != Iniciais[0] || salva.Itens[1].Ficha != Oitava)
                throw new Exception("cópia de recuperação alterada");
            return salva;
        }
        await Gravar("ipe", "Engano");
        try
        {
            await Restaurar("mare", copia, () => Task.CompletedTask);
            throw new Exception("destino aceito");
        }
        catch (ArgumentException e) when (e.Message == "cópia inválida") { }
        try
        {
            var parcial = copia with { Itens = copia.Itens[..1] };
            await Restaurar("ipe", parcial, () => throw new Exception("chegou a apagar"));
            throw new Exception("pacote parcial aceito");
        }
        catch (ArgumentException e) when (e.Message == "cópia inválida") { }
        var preservada = await Coletar("ipe");
        if (preservada.Quantidade != 2 || preservada.Itens[0].Ficha.Servico != "Engano" ||
            preservada.Itens[1].Ficha != Oitava) throw new Exception("perda antes da troca");
        await Restaurar("ipe", copia, () => Task.CompletedTask, true, erro);
        var antes = await Consultar("ipe");
        Console.WriteLine($"após interrupção={antes?.Ficha.Servico ?? "ausente"}");
        copia = await Reler();
        Console.WriteLine($"no arquivo={copia.Itens[0].Ficha.Servico} e {copia.Itens[1].Ficha.Servico}");
        var vizinha = await Consultar("mare");
        if (vizinha?.Ficha != Iniciais[1] || !vizinha.Recibo.SequenceEqual(Recibo(Iniciais[1])))
            throw new Exception("interrupção alterou a vizinha");
        await using (var leitura = await Abrir())
        await using (var instante = await leitura.BeginTransactionAsync())
        {
            await Definir(leitura, "ipe");
            var total = await Contar(leitura);
            Console.WriteLine($"fichas da Ipê após a interrupção={total}");
            if (total != (erro ? 0 : 2) || (erro && antes is not null))
                throw new Exception("controle da troca incompleta");
            await instante.CommitAsync();
        }
        Exigir(antes?.Ficha.Servico == "Engano", "troca incompleta");
        var intervalo = await Coletar("ipe");
        if (intervalo.Quantidade != 2 || intervalo.Itens[0].Ficha != preservada.Itens[0].Ficha ||
            intervalo.Itens[1].Ficha != Oitava)
            throw new Exception("perda durante a interrupção");
        await Restaurar("ipe", copia, () =>
        {
            copia.Itens[0].Recibo[0] ^= 1;
            var outra = Oitava with { Servico = "Outro" };
            var bytes = Recibo(outra);
            copia.Itens[1] = new(outra, bytes, Impressao(bytes));
            return Task.CompletedTask;
        });
        var depois = await Consultar("ipe");
        Exigir(!Confere(copia, "ipe") && copia.Itens[1].Ficha.Servico == "Outro" &&
               depois is not null && depois.Recibo.SequenceEqual(Recibo(Iniciais[0])),
               "recibo alterado durante a troca");
        Console.WriteLine("recibo preservado após mudança na origem");
        await Reler();
        var completa = await Coletar("ipe");
        if (completa.Quantidade != 2 || completa.Itens[1].Ficha != Oitava)
            throw new Exception("perda depois da troca");
        Exigir(depois?.Ficha == Iniciais[0] && depois.Recibo.SequenceEqual(Recibo(Iniciais[0]))
               && (await Consultar("mare"))?.Ficha == Iniciais[1], "troca incompleta");
    }
}
