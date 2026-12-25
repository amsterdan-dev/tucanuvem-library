global using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Antiforgery;

public class Usuario : IdentityUser
{
    public required string Empresa { get; set; }
    public bool Vende { get; set; }
}

public class Sessao
{
    public Usuario Pessoa { get; set; } = null!;
    public string Empresa => Pessoa.Empresa;
    public string Contexto => Pessoa.Id + "/" + Uri.EscapeDataString(Empresa);

    public static async Task Preparar(IServiceProvider servicos, bool estudo)
    {
        using var escopo = servicos.CreateScope();
        var usuarios = escopo.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
        foreach (var nome in new[] { "Clara", "Davi", "Nara", "Bia" })
        {
            if (await usuarios.FindByNameAsync(nome) != null) continue;
            var u = new Usuario { UserName = nome, Empresa = nome == "Bia" ? "Maré" : "Aurora",
                Vende = nome != "Nara" };
            var r = estudo ? await usuarios.CreateAsync(u) :
                await usuarios.CreateAsync(u, File.ReadAllText("/run/secrets/" + nome).Trim());
            if (!r.Succeeded) throw new InvalidOperationException("Confira a conta " + nome);
        }
    }

    public static async Task Proteger(HttpContext c, RequestDelegate proximo)
    {
        if (c.GetEndpoint() == null || c.Request.Path.Value?.ToLowerInvariant() is
            "/" or "/entrar" or "/turno" or "/saude/vida" or "/saude/pronta")
        {
            await proximo(c);
            return;
        }
        var s = c.RequestServices;
        var u = await s.GetRequiredService<UserManager<Usuario>>().GetUserAsync(c.User);
        if (u == null) { c.Response.StatusCode = 401; return; }
        var sessao = s.GetRequiredService<Sessao>();
        sessao.Pessoa = u;
        if (c.Request.Headers.TryGetValue("X-Resma-Contexto", out var contexto) &&
            contexto.ToString() != sessao.Contexto)
        { c.Response.StatusCode = 409; return; }
        if (!HttpMethods.IsGet(c.Request.Method))
        {
            if (!u.Vende) { c.Response.StatusCode = 403; return; }
            if (!await s.GetRequiredService<IAntiforgery>().IsRequestValidAsync(c))
            { c.Response.StatusCode = 400; return; }
        }
        await proximo(c);
    }
}
