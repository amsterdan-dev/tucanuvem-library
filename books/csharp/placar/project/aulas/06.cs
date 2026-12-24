static partial class Placar
{
    public static async Task Aula06(bool erro, string[] args)
    {
        await Preparar();
        using var rede = await Conexao();
        var db = rede.GetDatabase();
        const string k = "{areia}:perfil:lago";
        await db.KeyDeleteAsync(k);
        int leituras = 0;
        async Task<int> Pontos()
        {
            var valor = await db.StringGetAsync(k);
            if (!valor.IsNull) return (int)valor;
            leituras++;
            int pontos = (await Diario()).Last(x => x.Equipe == "lago").Total;
            await db.StringSetAsync(k, pontos, TimeSpan.FromMinutes(1));
            return pontos;
        }
        int a = await Pontos(), b = await Pontos();
        await LanceNovo("ajuste", "lago", 1);
        if (!erro) await db.KeyDeleteAsync(k);
        int novo = await Pontos();
        Console.WriteLine($"fonte={leituras} valores={a},{b},{novo}");
        Exigir(leituras == 2 && a == 12 && b == 12 && novo == 13, "leitura vencida");
        await LanceNovo("zerar", "lago", -13);
        await db.KeyDeleteAsync(k);
        int antes = leituras;
        int zero = await Pontos(), repetido = await Pontos();
        Console.WriteLine($"zero={zero},{repetido} leituras adicionais={leituras - antes}");
        if (zero != 0 || repetido != 0 || leituras != antes + 1)
            throw new Exception("zero tratado como ausência");
    }
}
