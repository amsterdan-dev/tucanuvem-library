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
        await Travar(db, empresa);
        var f = new Ficha(empresa, 7, servico);
        int n = await Alterar(db, "UPDATE fichas SET servico=$1,anexo=$2 WHERE numero=7", servico, Recibo(f));
        if (n != 1) throw new InvalidOperationException("ficha ausente");
        await tx.CommitAsync();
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
        if (!Confere(c, destino)) throw new ArgumentException("cópia inválida");
        await using var db = await Abrir();
        await using var tx = await db.BeginTransactionAsync();
        await Travar(db, destino);
        await Alterar(db, "DELETE FROM fichas");
        await intervalo();
        if (interromper)
        {
            if (erro) await tx.CommitAsync();
            else await tx.RollbackAsync();
            return;
        }
        foreach (var i in c.Itens)
            await Alterar(db, "INSERT INTO fichas(empresa,numero,servico,anexo) VALUES ($1,$2,$3,$4)",
                          destino, i.Ficha.Numero, i.Ficha.Servico, i.Recibo);
        await tx.CommitAsync();
    }

    public static async Task Aula14(bool erro, string[] args)
    {
        await Bancada();
        var copia = await Exportar("ipe");
        await Gravar("ipe", "Engano");
        try
        {
            await Restaurar("mare", copia, () => Task.CompletedTask);
            throw new Exception("destino aceito");
        }
        catch (ArgumentException e) when (e.Message == "cópia inválida") { }
        await Restaurar("ipe", copia, () => Task.CompletedTask, true, erro);
        var antes = await Consultar("ipe");
        Console.WriteLine($"após interrupção={antes?.Ficha.Servico ?? "ausente"}");
        Exigir(antes?.Ficha.Servico == "Engano", "troca incompleta");
        await Restaurar("ipe", copia, () => Task.CompletedTask);
        var depois = await Consultar("ipe");
        Exigir(depois?.Ficha == Iniciais[0] && depois.Recibo.SequenceEqual(Recibo(Iniciais[0]))
               && (await Consultar("mare"))?.Ficha == Iniciais[1], "troca incompleta");
    }
}
