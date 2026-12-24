static partial class Condominio
{
    record Vinculo(string Pessoa, string Empresa, bool Gerente);
    static readonly Vinculo[] Equipe = [
        new("lia", "ipe", true), new("lia", "mare", false), new("rui", "mare", true)
    ];

    // Emissor local do teste. Os valores vivem só nesta execução.
    static readonly Dictionary<string, string> Sessoes = new()
    {
        ["lia"] = Guid.NewGuid().ToString("N"), ["rui"] = Guid.NewGuid().ToString("N")
    };

    static void Identificar(WebApplication app)
    {
        app.Use(async (ctx, seguir) =>
        {
            string? nome = Sessoes.FirstOrDefault(p =>
                ctx.Request.Headers.Authorization.ToString() == "Bearer " + p.Value).Key;
            if (nome is null) { ctx.Response.StatusCode = 401; return; }
            ctx.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, nome)], "teste"));
            await seguir();
        });
    }

    static Vinculo? Resolver(HttpContext ctx, string loja, bool ignorarHost = false)
    {
        if (!ignorarHost && !ctx.Request.Host.Host.Equals(loja + ".oficina.test",
                                                   StringComparison.OrdinalIgnoreCase)) return null;
        return Equipe.SingleOrDefault(v => v.Pessoa == ctx.User.Identity?.Name && v.Empresa == loja);
    }

    static Task<HttpResponseMessage> Chamar(HttpClient http, string pessoa, string host,
                                           string loja, HttpMethod? metodo = null)
    {
        var req = new HttpRequestMessage(metodo ?? HttpMethod.Get, $"/lojas/{loja}/fichas/7");
        req.Headers.Host = host + ".oficina.test";
        if (Sessoes.TryGetValue(pessoa, out var token)) req.Headers.Authorization = new("Bearer", token);
        return http.SendAsync(req);
    }

    public static async Task Aula02(bool erro, string[] args)
    {
        await using var app = Servidor();
        Identificar(app);
        app.MapGet("/lojas/{loja}/fichas/7", (HttpContext ctx, string loja) =>
            Resolver(ctx, loja, erro) is null ? Results.StatusCode(403) : Results.Ok(loja));
        using var http = await Cliente(app);
        using var ok = await Chamar(http, "lia", "ipe", "ipe");
        using var visitante = await Chamar(http, "x", "ipe", "ipe");
        using var estranho = await Chamar(http, "rui", "ipe", "ipe");
        using var duvida = await Chamar(http, "lia", "ipe", "mare");
        int[] codigos = [(int)ok.StatusCode, (int)visitante.StatusCode,
                         (int)estranho.StatusCode, (int)duvida.StatusCode];
        Console.WriteLine(string.Join(",", codigos));
        if (erro && !codigos.SequenceEqual([200, 401, 403, 200]))
            throw new Exception("controle do domínio");
        Exigir(codigos.SequenceEqual([200, 401, 403, 403]), "contexto incoerente");
    }
}
