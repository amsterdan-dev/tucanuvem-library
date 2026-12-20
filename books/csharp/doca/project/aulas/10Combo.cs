public sealed class Combo() : Etapa(10, "409,livre", "409,ocupada")
{
    public static async Task<int> Marcar(Banco db, Pedido p, bool parcial = false)
    {
        if (p.Hora is < 0 or > 23 || string.IsNullOrWhiteSpace(p.Carga)
            || string.IsNullOrWhiteSpace(p.Empresa)) return 400;
        await using var c = await db.Abrir();
        await using var tx = await c.BeginTransactionAsync();
        await using var vaga = Banco.Comando(c, """
            insert into agenda(hora,carga,empresa) values($1,$2,$3) on conflict do nothing
            """,p.Hora,p.Carga,p.Empresa);
        if (await vaga.ExecuteNonQueryAsync() == 0) return 409;
        if (parcial) await tx.CommitAsync();
        await using var uso = Banco.Comando(c, """
            insert into equipamento values(int4range($1,$2,'[)'),$3) on conflict do nothing
            """,p.Hora*60,p.Hora*60+30,p.Carga);
        if (await uso.ExecuteNonQueryAsync() == 0) return 409;
        if (!parcial) await tx.CommitAsync();
        return 201;
    }
    public override void Mapear(WebApplication app, Banco db)
    {
        app.MapPost("/combo",async (Pedido p) => Results.StatusCode(await Marcar(db,p)));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        await Guindaste.Ocupar(db,660,700,"fora");
        var pedido = new Pedido(11,"M11","Sol");
        var status = await Marcar(db,pedido,risco);
        var painel = await mesa.Http.GetStringAsync("/agenda/11");
        return $"{status},{painel}";
    }
}
