using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Antiforgery;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using static Checar;

public record Entrada(string Nome, string Senha);

public sealed class Identidade
{
    readonly PasswordHasher<string> hasher = new();
    readonly Dictionary<string,string> contas = new();

    public void Configurar(WebApplicationBuilder builder)
    {
        builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo("/chaves"))
            .SetApplicationName("Cofre.Lab");
        builder.Services.AddAuthentication("sessao").AddCookie("sessao", o => {
            o.Cookie.Name = "__Host-cofre";
            o.Cookie.HttpOnly = true;
            o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            o.Cookie.SameSite = SameSiteMode.Strict;
            o.ExpireTimeSpan = TimeSpan.FromMinutes(30);
            o.SlidingExpiration = false;
            o.Events.OnRedirectToLogin = c => { c.Response.StatusCode = 401; return Task.CompletedTask; };
        });
        builder.Services.AddAuthorization();
        builder.Services.AddAntiforgery(o => {
            o.HeaderName = "X-Cofre";
            o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        });
    }

    public string Cadastrar(string nome)
    {
        var senha = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        contas.Add(nome, hasher.HashPassword(nome, senha));
        return senha;
    }

    public bool Conferir(string nome, string segredo) =>
        hasher.VerifyHashedPassword(nome, contas[nome], segredo) != PasswordVerificationResult.Failed;

    public string Renovar(string nome)
    {
        var nova = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        contas[nome] = hasher.HashPassword(nome, nova);
        return nova;
    }

    public async Task<IResult> Entrar(HttpContext c, Entrada dados)
    {
        if (string.IsNullOrEmpty(dados.Nome) || string.IsNullOrEmpty(dados.Senha))
            return Results.Unauthorized();
        var existe = contas.TryGetValue(dados.Nome, out var hash);
        var resultado = hasher.VerifyHashedPassword(hash is null ? "ana" : dados.Nome,
            hash ?? contas["ana"], dados.Senha);
        if (!existe || resultado == PasswordVerificationResult.Failed) return Results.Unauthorized();
        var identidade = new ClaimsIdentity([new Claim(ClaimTypes.Name, dados.Nome)], "sessao");
        await c.SignInAsync("sessao", new ClaimsPrincipal(identidade));
        return Results.NoContent();
    }

    public static async ValueTask<object?> Origem(EndpointFilterInvocationContext ctx,
        EndpointFilterDelegate proximo)
    {
        var c = ctx.HttpContext;
        var defesa = c.RequestServices.GetRequiredService<IAntiforgery>();
        if (!await defesa.IsRequestValidAsync(c)) return Results.BadRequest();
        return await proximo(ctx);
    }

    public static async Task<string> Login(HttpClient cliente, string nome, string senha)
    {
        var token = await Http(cliente, "GET", "/ficha", 200, "ficha");
        await Http(cliente, "POST", "/entrar", 204, "entrada",
            JsonSerializer.Serialize(new Entrada(nome, senha)), token);
        return await Http(cliente, "GET", "/ficha", 200, "nova ficha");
    }
}
