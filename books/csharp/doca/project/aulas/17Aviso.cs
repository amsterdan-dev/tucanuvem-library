public sealed class Aviso() : Etapa(17, "1,0", "1,1")
{
    public static async Task<int> Concluir(Banco db, Movimento m, Action<string> avisar, bool sempre=false)
    {
        var codigo = await Portaria.Mover(db,m);
        if (sempre || (codigo == 204 && m.Destino == "saiu")) avisar(m.Carga);
        return codigo;
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        await Reenvio.Reservar(db,new Pedido(16,"A16","Mar"));
        await Portaria.Mover(db,new Movimento("A16",1,"patio"));
        var local = 0;
        Action<string> reagir = _ => local++;
        var a = await Concluir(db,new Movimento("A16",2,"saiu"), reagir);
        var antes = local;
        var b = await Concluir(db,new Movimento("A16",2,"saiu"), reagir,risco);
        Mesa.Exigir(a==204 && b==409,"transição");
        return $"{antes},{local-antes}";
    }
}
