public sealed class Corte() : Etapa(16, "0,0", "0,1")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        await using var c=await db.Abrir();
        await using var t=await c.BeginTransactionAsync(risco ?
            System.Data.IsolationLevel.ReadCommitted : System.Data.IsolationLevel.RepeatableRead);
        await using var cmd=Banco.Comando(c,"select count(*) from diario where carga='C16'");
        var antes=await cmd.ExecuteScalarAsync();
        await Diario.Gravar(db,Relogio.Marco("corte","C16",800,"via"));
        var durante=await cmd.ExecuteScalarAsync();
        await t.CommitAsync();
        var depois=await db.Ler("select count(*) from diario where carga='C16'");
        Console.WriteLine($"após encerrar o relatório: {depois}");
        Mesa.Exigir(depois=="1","a segunda gravação não ficou visível");
        return $"{antes},{durante}";
    }
}
