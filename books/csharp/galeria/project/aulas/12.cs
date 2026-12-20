static partial class Galeria
{
    const string Totem = "{ obras { titulo } }";
    const string Guia = "{ obras(primeiras:3){ nome autoria cursor } }";
    static bool Cursores(JsonNode resposta) => resposta["errors"] == null &&
        resposta["data"]!["obras"]!.AsArray().Select(o => Codigo((string)o!["cursor"]!))
            .SequenceEqual([1, 2, 3]);
    static Schema Atual(Leituras bd, bool retirar = false) => Vitrine(bd, ajustar: tipo => {
        var anterior = tipo.GetField("titulo")!;
        if (retirar) anterior.Name = "nome";
        else
        {
            anterior.DeprecationReason = "Prefira nome";
            tipo.Field<NonNullGraphType<StringGraphType>>("nome").Resolve(c => c.Source.Titulo);
        }
    });

    public static async Task Aula12(bool erro, string[] args)
    {
        await MontarMostra();
        using var v1 = Vitrine(new Leituras());
        using var v2 = Atual(new Leituras(), erro);
        var antes = await Executar(v1, Totem);
        var agora = await Executar(v2, Totem);
        var guia = await Executar(v2, Guia);
        Exigir(JsonNode.DeepEquals(antes, agora) && agora["errors"] == null && Cursores(guia) &&
            (string)guia["data"]!["obras"]![0]!["nome"]! == "Vento",
            "preservar o pedido gravado no totem");
    }
}
