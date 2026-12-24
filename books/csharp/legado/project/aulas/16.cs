static partial class Legado
{
    static async Task Incidente(bool voltar)
    {
        var painel = new Painel();
        painel.Ligar(true);
        await using var app = Servidor();
        Balcao(app,Escolher(painel.Ativa,async id => (await Par(id,true)).Sombra));
        app.MapPost("/retiradas/{id:int}", async (int id) => Results.StatusCode(await Retirar(id)));
        using var cliente = await Cliente(app);
        Exigir(await Pedir(cliente,42) == 204, "entregar a primeira peça");
        var alerta = await Desvios(true);
        var par = await Ler(cliente,42);
        var impar = await Ler(cliente,43);
        Console.WriteLine($"grupo de estreia 42={par.Corpo} fora do grupo 43={impar.Corpo}");
        Exigir(alerta.SequenceEqual([42,43]) && par == Sim && impar == Nao,"reproduzir o incidente");
        if (voltar) painel.Ligar(false);
        var leitura = await Ler(cliente,42);
        Console.WriteLine($"alerta={string.Join(",",alerta)} volta={leitura.Corpo}");
        if (await Pedir(cliente,42) != 409 || (!voltar && leitura != Sim))
            throw new Exception("controle da entrega no incidente");
        Exigir(leitura == Nao,
            "recuar a leitura após a baixa da 42");
    }

    public static async Task Aula16(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Migrar(db);
        await Incidente(!erro);
        await Turno(41,"P ");
        Exigir((await Desvios(false)).Length == 0,"comparar depois do conserto");
        await Inverter(db);
        await using var novo = Servidor();
        Atual(novo);
        using var tela = await Cliente(novo);
        Exigir(await Pedir(tela,41) == 204 && await Anterior(41) == Nao,
            "refletir a segunda entrega");
        await Contrair(db);
        var repetida42 = await Pedir(tela,42);
        var repetida41 = await Pedir(tela,41);
        var finais = await Diferencas(tela,[Nao,Nao,Nao,Nao,Sim,Ausente]);
        var linhas = (string)(await Valor(db,"""
            select string_agg(id||'='||estado,',' order by id) from ficha
            """))!;
        Console.WriteLine(linhas);
        Exigir(await Valor(db,"""
            select (select string_agg(column_name, ',' order by ordinal_position)
                    from information_schema.columns
                    where table_schema='public' and table_name='ficha') = 'id,estado'
               and not exists (select 1 from information_schema.triggers
                    where event_object_schema='public' and event_object_table='ficha')
            """) is true, "encerrar sem selo e sem gatilhos");
        Exigir(repetida42 == 409 && repetida41 == 409 && finais == 0 &&
            linhas == "41=entregue,42=entregue,43=entregue,44=lavando,45=pronta",
            "conferir as cinco fichas depois das repetições");
    }
}
