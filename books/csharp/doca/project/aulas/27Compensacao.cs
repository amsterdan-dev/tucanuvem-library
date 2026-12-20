public sealed class Compensacao() : Etapa(27, "cancelada,0", "cancelada,1")
{
    public static Task<int> Liberar(Banco db) => db.Mudar("""
        delete from equipamento e using agenda a
        where e.carga=a.carga and a.estado='cancelada'
        """);

    public override void Mapear(WebApplication app,Banco db)
    {
        app.MapPost("/reconciliar", () => Liberar(db));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        Mesa.Exigir(await Combo.Marcar(db,new Pedido(20,"C20","Lua"))==201,"combo");
        Mesa.Exigir(await Portaria.Mover(db,new Movimento("C20",1,"cancelada"))==204,"cancelar");
        if (!risco)
        {
            Mesa.Exigir(await Liberar(db)==1 && await Liberar(db)==0,"liberação repetida");
            Mesa.Exigir(await mesa.Post("/guindaste",new Uso(1200,1230,"C20"))==409,
                "uma carga cancelada retomou o guindaste");
            Mesa.Exigir(await mesa.Post("/guindaste",new Uso(1200,1230,"VIZINHA"))==201,
                "o intervalo continuou bloqueado");
        }
        return await db.Ler("""
            select estado || ',' || (select count(*) from equipamento where carga='C20')
            from agenda where carga='C20'
            """);
    }
}
