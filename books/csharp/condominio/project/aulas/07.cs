static partial class Condominio
{
    static readonly Dictionary<string, string> Bases = new()
        { ["ipe"] = "oficina_ipe", ["mare"] = "oficina_mare" };

    static async Task CriarBanco(string empresa)
    {
        if (!Bases.TryGetValue(empresa, out var nome)) throw new ArgumentException("empresa");
        await using var admin = await Abrir("postgres");
        if (await Valor(admin, "SELECT 1 FROM pg_database WHERE datname=$1", nome) is null)
            await Alterar(admin, $"CREATE DATABASE {nome}");
        await using var separado = await Abrir("postgres", nome);
        await Alterar(separado, """
            CREATE TABLE IF NOT EXISTS ordens (numero int PRIMARY KEY, servico text NOT NULL);
            GRANT SELECT ON ordens TO atendente
            """);
        await Alterar(separado, """
            INSERT INTO ordens VALUES(7,$1)
            ON CONFLICT(numero) DO UPDATE SET servico=excluded.servico
            """, Iniciais.Single(x => x.Empresa == empresa).Servico);
    }

    public static async Task Aula07(bool erro, string[] args)
    {
        await Preparar();
        foreach (var empresa in Bases.Keys) await CriarBanco(empresa);
        foreach (var f in Iniciais)
        {
            string destino = Bases[erro ? "ipe" : f.Empresa];
            await using var db = await Abrir("atendente", destino);
            var servico = (string)(await Valor(db, "SELECT servico FROM ordens WHERE numero=7"))!;
            Console.WriteLine($"{f.Empresa} banco={db.Database} serviço={servico}");
            if (erro && (servico != Iniciais[0].Servico || db.Database != Bases["ipe"]))
                throw new Exception("controle do destino");
            Exigir(servico == f.Servico && db.Database == Bases[f.Empresa], "catálogo trocado");
        }
    }
}
