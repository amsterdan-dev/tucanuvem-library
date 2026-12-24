static partial class Viagem
{
    static readonly string[] Donos = ["hotel", "onibus", "caixa", "central"];

    static async Task Preparar()
    {
        await using var db = await Abrir("postgres");
        foreach (string nome in Donos)
        {
            if (await Valor(db, "SELECT 1 FROM pg_roles WHERE rolname=$1", nome) is null)
                await Alterar(db, $"CREATE ROLE {nome} LOGIN");
            await Alterar(db, $"""
                CREATE SCHEMA IF NOT EXISTS {nome} AUTHORIZATION {nome};
                CREATE TABLE IF NOT EXISTS {nome}.mov(id text PRIMARY KEY, estado text NOT NULL);
                GRANT SELECT,INSERT,UPDATE ON {nome}.mov TO {nome};
                TRUNCATE {nome}.mov;
                """);
        }
    }

    static async Task<string> Estado(string dono, string id)
    {
        await using var db = await Abrir(dono);
        return await Valor(db, "SELECT estado FROM mov WHERE id=$1", id) as string ?? "ausente";
    }

    static async Task<bool> Iniciar(string dono, string id, string estado)
    {
        await using var db = await Abrir(dono);
        return await Alterar(db, "INSERT INTO mov VALUES($1,$2) ON CONFLICT DO NOTHING", id, estado) == 1;
    }

    public static async Task Aula02(bool erro, string[] args)
    {
        await Preparar();
        await Iniciar("hotel", "V7", "reservado");
        await using var db = await Abrir(erro ? "postgres" : "caixa");
        bool negada = false;
        try { await Alterar(db, "UPDATE hotel.mov SET estado='livre' WHERE id='V7'"); }
        catch (PostgresException ex) when (ex.SqlState == "42501") { negada = true; }
        Console.WriteLine($"acesso cruzado negado={negada}");
        if (erro && (negada || await Estado("hotel","V7") != "livre" ||
                     await Estado("caixa","V7") != "ausente"))
            throw new Exception("controle da fronteira");
        Exigir(negada && await Estado("hotel", "V7") == "reservado"
               && await Estado("caixa", "V7") == "ausente", "fronteira aberta");
    }
}
