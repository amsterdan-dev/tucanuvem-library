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
        Exigir(alerta.Contains(42) && await Ler(cliente,42) == Sim,"reproduzir o incidente");
        if (voltar) painel.Ligar(false);
        Console.WriteLine($"alerta={string.Join(",",alerta)} volta={(await Ler(cliente,42)).Corpo}");
        Exigir(await Ler(cliente,42) == Nao && await Pedir(cliente,42) == 409,
            "preservar as duas entregas do plantão");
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
        var finais = await Diferencas(tela,[Nao,Nao,Nao,Nao,Sim,Ausente]);
        var linhas = (string)(await Valor(db,"""
            select string_agg(id||'='||estado,',' order by id) from ficha
            """))!;
        Console.WriteLine(linhas);
        Exigir(finais == 0 && await Pedir(tela,42) == 409 && await Pedir(tela,41) == 409 &&
            linhas == "41=entregue,42=entregue,43=entregue,44=lavando,45=pronta",
            "preservar as duas entregas do plantão");
    }
}
