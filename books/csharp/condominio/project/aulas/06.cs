static partial class Condominio
{
    public static async Task Aula06(bool erro, string[] args)
    {
        await Preparar();
        await using var db = await Abrir();
        int processo = db.ProcessID;
        await using (var primeira = await db.BeginTransactionAsync())
        {
            await Definir(db, "ipe", !erro);
            if (await Contar(db) != 1) throw new Exception("primeira oficina");
            await primeira.CommitAsync();
        }
        await using var segunda = await db.BeginTransactionAsync();
        long herdadas = await Contar(db);
        await Definir(db, "mare");
        string? servico = await Valor(db, "SELECT servico FROM fichas WHERE numero=7") as string;
        Console.WriteLine($"mesma sessão={db.ProcessID == processo} herdadas={herdadas} agora={servico}");
        if (erro && (herdadas != 1 || db.ProcessID != processo || servico != "Revisão"))
            throw new Exception("controle da sessão");
        Exigir(herdadas == 0 && db.ProcessID == processo && servico == "Revisão", "sessão contaminada");
        await segunda.CommitAsync();
    }
}
