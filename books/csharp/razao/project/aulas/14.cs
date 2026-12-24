static partial class Razao
{
    static async Task<string[]> Comparar(NpgsqlConnection db, bool soTotal,
        params (string chave, long valor)[] itens)
    {
        await Alterar(db, "create temp table if not exists externo(chave text primary key, valor bigint not null); truncate externo");
        foreach (var (id, v) in itens)
            await Alterar(db, "insert into externo values ($1,$2)", id, v);
        if (soTotal && (bool)(await Valor(db, """
            select (select sum(valor) from externo)=(select sum(valor) from movimento where debito=2 and credito=3)
            """))!)
        {
            Console.WriteLine("Totais iguais. Comparação por chave omitida.");
            return [];
        }
        await using var cmd = Comando(db, """
            with vendas as (select chave,valor from movimento where debito=2 and credito=3)
            select chave, e.valor, v.valor from externo e full join vendas v using(chave)
            where e.valor is distinct from v.valor order by chave
            """);
        await using var leitor = await cmd.ExecuteReaderAsync();
        var diferencas = new List<string>();
        while (await leitor.ReadAsync())
        {
            diferencas.Add(leitor.GetString(0));
            string Campo(int i) => leitor.IsDBNull(i) ? "ausente" : leitor.GetInt64(i).ToString();
            Console.WriteLine($"{leitor.GetString(0)} externo={Campo(1)} interno={Campo(2)}");
        }
        return diferencas.ToArray();
    }

    public static async Task Aula14(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Diario(db);
        await Pagar("a",400);
        await Pagar("b",200);
        Console.WriteLine("trocas");
        var trocas = await Comparar(db, erro, ("a",200), ("b",400));
        Console.WriteLine("faltas");
        var faltas = await Comparar(db, false, ("b",200), ("c",400));
        Console.WriteLine("limpo");
        var limpo = await Comparar(db, false, ("a",400), ("b",200));
        Console.WriteLine($"diferenças={trocas.Length},{faltas.Length},{limpo.Length}");
        Exigir(trocas.SequenceEqual(["a","b"]) && faltas.SequenceEqual(["a","c"]) && limpo.Length == 0,
            "encontrar duas diferenças com total igual");
    }
}
