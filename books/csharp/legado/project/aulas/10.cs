static partial class Legado
{
    static Resposta Decidir(string estado, bool defeito = false) =>
        estado == "pronta" || (defeito && estado == "entregue") ? Sim : Nao;

    static async Task<(Resposta Oficial, Resposta Sombra)> Par(int id, bool defeito)
    {
        await using var db = await Abrir();
        await using var cmd = Comando(db,"select selo,estado from ficha where id=$1",id);
        await using var r = await cmd.ExecuteReaderAsync();
        if (!await r.ReadAsync()) return (Ausente,Ausente);
        return (Interpretar(r.GetString(0)),Decidir(r.GetString(1),defeito));
    }

    static async Task<int[]> Desvios(bool defeito)
    {
        var ids = new List<int>();
        foreach (int id in Amostra)
        {
            var par = await Par(id,defeito);
            if (par.Oficial != par.Sombra) ids.Add(id);
        }
        return ids.ToArray();
    }

    public static async Task Aula10(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Migrar(db);
        var antiga = await Anterior(42);
        await Turno(42,"E");
        var atual = await Par(42,false);
        var desvio = await Desvios(erro);
        Console.WriteLine($"entre instantes={antiga != atual.Sombra} divergentes=[{string.Join(",",desvio)}]");
        if (antiga != Sim || atual != (Nao,Nao) || !(await Desvios(true)).SequenceEqual([42,43]) ||
            (erro && !desvio.SequenceEqual([42,43])))
            throw new Exception("controle da comparação");
        Exigir(desvio.Length == 0, "comparar respostas sobre a mesma versão");
    }
}
