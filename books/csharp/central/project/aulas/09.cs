static partial class Central
{
    static async Task Preparar()
    {
        await using var db = await Abrir();
        await Alterar(db, """
            CREATE TABLE IF NOT EXISTS salas(id text PRIMARY KEY, ultima bigint NOT NULL);
            CREATE TABLE IF NOT EXISTS mensagens(
                sala text REFERENCES salas(id), posicao bigint, pedido text NOT NULL, texto text NOT NULL,
                PRIMARY KEY(sala,posicao), UNIQUE(sala,pedido));
            TRUNCATE mensagens,salas;
            INSERT INTO salas VALUES ('azul',0),('verde',0);
            """);
    }

    static async Task<long> Registrar(string sala, string pedido, string texto)
    {
        await using var db = await Abrir();
        await using var tx = await db.BeginTransactionAsync();
        await Valor(db, "SELECT ultima FROM salas WHERE id=$1 FOR UPDATE", sala);
        if (await Valor(db, "SELECT posicao FROM mensagens WHERE sala=$1 AND pedido=$2 AND texto=$3",
                        sala, pedido, texto) is long repetida) return repetida;
        long p = (long)(await Valor(db, "UPDATE salas SET ultima=ultima+1 WHERE id=$1 RETURNING ultima",
                                   sala))!;
        await Alterar(db, "INSERT INTO mensagens VALUES($1,$2,$3,$4)", sala, p, pedido, texto);
        await Valor(db, "SELECT pg_notify('central',$1)", sala);
        await tx.CommitAsync();
        return p;
    }

    static async Task<Mensagem[]> Ler(string sala, long apos)
    {
        await using var db = await Abrir();
        await using var cmd = Comando(db, """
            SELECT posicao,texto FROM mensagens WHERE sala=$1 AND posicao>$2 ORDER BY posicao
            """, sala, apos);
        await using var r = await cmd.ExecuteReaderAsync();
        List<Mensagem> lista = [];
        while (await r.ReadAsync()) lista.Add(new(sala, r.GetInt64(0), r.GetString(1)));
        return lista.ToArray();
    }

    public static async Task Aula09(bool erro, string[] args)
    {
        await Preparar();
        var gravadas = await Task.WhenAll(Registrar("azul", "a", "Oi"),
            Registrar("azul", erro ? "c" : "a", "Oi"), Registrar("azul", "b", "Olá"));
        var linhas = await Ler("azul", 0);
        // Primeiro confira a disputa entre as duas intenções.
        Console.WriteLine($"posições={string.Join(",", gravadas)} linhas={linhas.Length}");
        foreach (var m in linhas) Console.WriteLine($"{m.Posicao} {m.Texto}");
        Exigir(gravadas[0] == gravadas[1] && gravadas[0] != gravadas[2] &&
               linhas.Select(m => m.Posicao).SequenceEqual([1L,2L]), "reenvio com nova chave");
        if (linhas.Single(m => m.Posicao == gravadas[0]).Texto != "Oi" ||
            linhas.Single(m => m.Posicao == gravadas[2]).Texto != "Olá")
            throw new Exception("texto em outra posição");
        try { await Registrar("azul", "a", "Outro texto"); throw new Exception("pedido reaproveitado"); }
        catch (PostgresException e) when (e.SqlState == "23505" &&
                                           e.ConstraintName == "mensagens_sala_pedido_key") { }
        if (!(await Ler("azul", 0)).SequenceEqual(linhas) ||
            await Registrar("azul", "d", "Depois") != 3 ||
            await Registrar("verde", "a", "Outra sala") != 1)
            throw new Exception("posição ou sala alterada");
    }
}
