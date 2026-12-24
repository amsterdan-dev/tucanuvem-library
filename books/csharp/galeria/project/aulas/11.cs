using GraphQL.Validation;
using GraphQL.Validation.Complexity;
using GraphQL.Validation.Rules.Custom;

static partial class Galeria
{
    const string Larga = """
        { a:obras { titulo autoria } b:obras { titulo autoria }
          c:obras { titulo autoria } d:obras { titulo autoria } }
        """;
    static IEnumerable<IValidationRule> Limites(int teto = 18) =>
        DocumentValidator.CoreRules.Append(new ComplexityValidationRule(new ComplexityOptions {
            MaxDepth = 4, MaxComplexity = teto, DefaultScalarImpact = 1,
            DefaultObjectImpact = 1, DefaultListImpactMultiplier = 3
        }));

    public static async Task Aula11(bool erro, string[] args)
    {
        await MontarMostra();
        var bd = new Leituras();
        using var esquema = Vitrine(bd);
        var regras = Limites(erro ? 300 : 18);
        var a = await Executar(esquema, "{ obras { titulo autoria } }", regras: regras);
        var simples = bd.Total;
        bd.Total = 0;
        var b = await Executar(esquema, Larga, regras: regras);
        Console.WriteLine($"normal={simples} larga={bd.Total}");
        Exigir(a["errors"] == null && simples == 2 && (string?)b["errors"]?[0]?["extensions"]?["code"] == "COMPLEXITY" && bd.Total == 0,
            "barrar custo antes do SQL");
        const string duas = "{ a:obras { titulo autoria } b:obras { titulo autoria } }";
        const string tres = "{ a:obras { titulo autoria } b:obras { titulo autoria } c:obras { titulo autoria } }";
        bd.Total = 0;
        var dentro = await Executar(esquema, duas, regras: regras);
        if (dentro["errors"] != null || bd.Total != 3)
            throw new Exception("duas listas devem passar com uma carga de autorias");
        bd.Total = 0;
        var fora = await Executar(esquema, tres, regras: regras);
        if ((string?)fora["errors"]?[0]?["extensions"]?["code"] != "COMPLEXITY" || bd.Total != 0)
            throw new Exception("três listas devem parar antes do SQL");
    }
}
