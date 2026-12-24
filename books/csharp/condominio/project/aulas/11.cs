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

    static async Task<bool> Reservar(string empresa, Barrier? ponto, bool erro,
                                    Func<Task>? suspender = null)
    {
        await using var db = await Abrir();
        await using var tx = await db.BeginTransactionAsync();
        await Definir(db, empresa);
        bool cabe = (bool)(await Valor(db, "SELECT ativa AND usadas < limite FROM assinaturas"))!;
        if (ponto != null && !ponto.SignalAndWait(TimeSpan.FromSeconds(10))) throw new TimeoutException();
        if (suspender != null)
        {
            if (!cabe) throw new Exception("não começou com vaga ativa");
            await suspender();
        }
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
        var cobradas = await Valor(admin, "SELECT usadas FROM assinaturas WHERE empresa='mare' AND NOT ativa");
        if (cobradas is not 0 || resultados[2]) throw new Exception("cobrança na suspensão");
        if (erro && (!resultados[0] || !resultados[1] || uso != 4))
            throw new Exception("controle da disputa");
        Console.WriteLine($"aceitas={resultados.Count(x => x)} usadas={uso} reserva da Maré aceita={resultados[2]} usadas na Maré={cobradas}");
        Exigir(resultados.Count(x => x) == 1 && !resultados[2] && uso == 3, "cota excedida");

        await Alterar(admin, "UPDATE assinaturas SET ativa=true WHERE empresa='mare'");
        bool aceita = await Reservar("mare", null, false, async () =>
        {
            int n = await Alterar(admin, "UPDATE assinaturas SET ativa=false WHERE empresa='mare' AND ativa");
            if (n != 1) throw new Exception("suspensão não aplicada");
        });
        var saldo = await Valor(admin, "SELECT usadas FROM assinaturas WHERE empresa='mare' AND NOT ativa");
        Console.WriteLine($"suspensa entre leitura e escrita: aceita={aceita} usadas={saldo}");
        Exigir(!aceita && saldo is 0, "assinatura mudou antes da reserva");
    }
}
