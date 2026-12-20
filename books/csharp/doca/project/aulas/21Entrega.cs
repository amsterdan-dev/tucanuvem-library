public sealed class Entrega() : Etapa(21, "1,True", "1,False")
{
    public static async Task Enviar(Banco db,string id,bool interromper)
    {
        var json = await db.Ler("select corpo::text from caixa where id=$1 and not entregue",id);
        if (json == "-") return;
        var s = Ponte.Ler(json) ?? throw new InvalidDataException();
        await Destino.Receber(db,s);
        if (interromper) return;
        await db.Mudar("update caixa set entregue=true where id=$1",id);
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        await Ponte.Sair(db,19,"TR19");
        await Enviar(db,"TR19:3",true);
        if (!risco) await Enviar(db,"TR19:3",false);
        var n = await db.Ler("select count(*) from destino where id='TR19:3'");
        var ok = await db.Ler("select entregue from caixa where id='TR19:3'");
        return $"{n},{ok}";
    }
}
