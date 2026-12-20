public sealed class Turno() : Etapa(35, "201,204,204,201,2500,1", "201,204,204,201,2500,0")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        var p = new Pedido(23,"ULT","Lua");
        var a = await mesa.Post("/combo",p);
        var chave = Guid.NewGuid().ToString("N");
        await db.Mudar("insert into cracha values($1,'portao')",chave);
        mesa.Http.DefaultRequestHeaders.Add("X-Turno",chave);
        var b = await mesa.Post("/operacao",new Movimento(p.Carga,1,"patio"));
        var c = await mesa.Post("/operacao",new Movimento(p.Carga,2,"saiu"));
        mesa.Http.DefaultRequestHeaders.Remove("X-Turno");
        var f = await mesa.Post("/faturas",Traducao.Adaptar(new Recibo("ULT",3601,"s")));
        var valor = await db.Ler("select valor from fatura where carga='ULT'");
        Mesa.Exigir(await db.Ler("""
            select count(*) from caixa where id='ULT:3' and not entregue
            and corpo->>'carga'='ULT' and corpo->>'id'=id
            """)=="1","o turno não gerou uma obrigação");
        if (!risco)
        {
            await Entrega.Enviar(db,"ULT:3",true);
            Mesa.Exigir(await db.Ler("""
                select count(*) from destino join caixa using(id)
                where id='ULT:3' and not entregue
                """) == "1", "faltou simular perda de confirmação");
            await Quarentena.Tentar(db,"ULT:3");
            Mesa.Exigir(await db.Ler("select entregue from caixa where id='ULT:3'")=="True",
                "faltou confirmar reenvio");
        }
        var recebidas = await db.Ler("select count(*) from destino where carga='ULT'");
        return $"{a},{b},{c},{f},{valor},{recebidas}";
    }
}
