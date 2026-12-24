static partial class Legado
{
    static async Task Expandir(NpgsqlConnection db)
    {
        await Alterar(db,"""
            alter table ficha add column estado text;
            alter table ficha add constraint conhecido
              check (estado in ('lavando','pronta','entregue')) not valid;
            """);
    }

    static async Task<string> Codigo(Func<Task> operacao)
    {
        try { await operacao(); return "aceito"; }
        catch (PostgresException e) { return e.SqlState; }
    }

    static async Task<long> Pendentes(NpgsqlConnection db) =>
        (long)(await Valor(db,"select count(*) from ficha where estado is null"))!;

    public static async Task Aula06(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Preparar(db);
        await Expandir(db);
        if (erro) await Alterar(db,"alter table ficha drop constraint conhecido");
        var codigo = await Codigo(() => Alterar(db,"update ficha set estado='ok' where id=42"));
        long faltam = await Pendentes(db);
        Console.WriteLine($"resultado={codigo} lacunas={faltam}");
        if (erro && (codigo != "aceito" || faltam != 4 || await Anterior(42) != Sim))
            throw new Exception("controle do estado inválido");
        Exigir(codigo == "23514" && faltam == 5 && await Anterior(42) == Sim, "admitir lacunas sem admitir um estado inventado");
    }
}
