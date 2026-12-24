static partial class Condominio
{
    static bool PodeEditar(Vinculo v, bool global = false) =>
        global ? Equipe.Any(x => x.Pessoa == v.Pessoa && x.Gerente) : v.Gerente;

    public static async Task Aula03(bool erro, string[] args)
    {
        await using var app = Servidor();
        Identificar(app);
        var dados = Iniciais.ToDictionary(f => (f.Empresa, f.Numero));
        app.MapPut("/lojas/{loja}/fichas/7", (HttpContext ctx, string loja) =>
        {
            var v = Resolver(ctx, loja);
            if (v is null || !PodeEditar(v, erro)) return Results.StatusCode(403);
            dados[(loja, 7)] = new(loja, 7, "Entregue");
            return Results.NoContent();
        });
        using var http = await Cliente(app);
        using var a = await Chamar(http, "lia", "ipe", "ipe", HttpMethod.Put);
        using var b = await Chamar(http, "lia", "mare", "mare", HttpMethod.Put);
        Console.WriteLine($"Ipê={(int)a.StatusCode} Maré={(int)b.StatusCode}");
        if (erro && ((int)a.StatusCode != 204 || (int)b.StatusCode != 204 ||
                     dados[("ipe", 7)] != (Iniciais[0] with { Servico = "Entregue" }) ||
                     dados[("mare", 7)] != (Iniciais[1] with { Servico = "Entregue" })))
            throw new Exception("controle do vínculo");
        Exigir((int)a.StatusCode == 204 && (int)b.StatusCode == 403 &&
               dados[("ipe", 7)].Servico == "Entregue" && dados[("mare", 7)] == Iniciais[1],
               "permissão emprestada");
        using var rui = await Chamar(http, "rui", "mare", "mare", HttpMethod.Put);
        Console.WriteLine($"Rui na Maré={(int)rui.StatusCode}");
        Exigir((int)rui.StatusCode == 204 && dados[("mare", 7)] == (Iniciais[1] with { Servico = "Entregue" }),
               "gerente da Maré");
    }
}
