static partial class Condominio
{
    static async Task Planos()
    {
        await using var db = await Abrir("postgres");
        await Alterar(db, """
            CREATE TABLE IF NOT EXISTS assinaturas(
                empresa text PRIMARY KEY, plano text, ativa bool, limite int, usadas int);
            TRUNCATE assinaturas;
            INSERT INTO assinaturas VALUES ('ipe','Básico',true,3,2),('mare','Equipe',false,8,0);
            ALTER TABLE assinaturas ENABLE ROW LEVEL SECURITY;
            DROP POLICY IF EXISTS titular ON assinaturas;
            CREATE POLICY titular ON assinaturas TO atendente
                USING (empresa = current_setting('app.empresa',true));
            GRANT SELECT,UPDATE(usadas) ON assinaturas TO atendente
            """);
    }

    static async Task<bool> Reservar(string empresa, Barrier ponto, bool erro)
    {
        await using var db = await Abrir();
        await using var tx = await db.BeginTransactionAsync();
        await Definir(db, empresa);
        bool cabe = (bool)(await Valor(db, "SELECT ativa AND usadas < limite FROM assinaturas"))!;
        if (!ponto.SignalAndWait(TimeSpan.FromSeconds(10))) throw new TimeoutException();
        int linhas = cabe ? await Alterar(db, erro
            ? "UPDATE assinaturas SET usadas=usadas+1"
            : "UPDATE assinaturas SET usadas=usadas+1 WHERE ativa AND usadas < limite") : 0;
        await tx.CommitAsync();
        return linhas == 1;
    }

    public static async Task Aula11(bool erro, string[] args)
    {
        await Preparar();
        await Planos();
        using var ponto = new Barrier(3);
        var resultados = await Task.WhenAll(new[] { "ipe", "ipe", "mare" }
            .Select(e => Task.Run(() => Reservar(e, ponto, erro))));
        await using var admin = await Abrir("postgres");
        var uso = (int)(await Valor(admin, "SELECT usadas FROM assinaturas WHERE empresa='ipe'"))!;
        Console.WriteLine($"aceitas={resultados.Count(x => x)} usadas={uso} suspensa={resultados[2]}");
        Exigir(resultados.Count(x => x) == 1 && !resultados[2] && uso == 3, "cota excedida");
    }
}
