using Microsoft.Extensions.AI;
using OllamaSharp;

if (args.Contains("verificar"))
{
    using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };
    using var r = await http.GetAsync("http://127.0.0.1:8080/saude/pronta");
    r.EnsureSuccessStatusCode();
    return;
}
var builder = WebApplication.CreateBuilder(args);
Medidas.Configurar(builder);
builder.Services.AddSingleton<IChatClient>(_ =>
    new OllamaApiClient(new Uri("http://modelo:11434"), "qwen3:0.6b"));
builder.Services.AddTransient<LeitorDeMensagem>();
builder.Services.AddTransient<Separador>();
builder.Services.AddTransient<Responder>();
builder.Services.AddSingleton<Relogio>();
var modo = new Modo(builder.Configuration["RESMA_MODO"] ??
    (builder.Environment.IsDevelopment() ? "assistido" : "manual"));
if (modo.Nome is not ("manual" or "regras" or "assistido"))
    throw new InvalidOperationException("Modo desconhecido.");
builder.Services.AddSingleton(modo);
builder.Services.AddSingleton<Cota>();
builder.Services.AddRazorPages();
var conexao = Entrega.Conexao(builder, args);
builder.Services.AddDbContext<ResmaDb>(o => o.UseNpgsql(conexao, pg => pg.UseVector()));
builder.Services.AddIdentity<Usuario, IdentityRole>().AddEntityFrameworkStores<ResmaDb>();
builder.Services.AddScoped<Sessao>();
builder.Services.AddAntiforgery(o => o.HeaderName = "X-CSRF");
var app = builder.Build();
if (args.Contains("migrar"))
{
    using var escopo = app.Services.CreateScope();
    await escopo.ServiceProvider.GetRequiredService<ResmaDb>().Database.MigrateAsync();
    return;
}
if (Entrega.Final)
{
    app.Use(async (c, next) =>
    {
        if (!c.Request.IsHttps && !c.Request.Path.StartsWithSegments("/saude"))
        { c.Response.StatusCode = 400; return; }
        c.Response.Headers.CacheControl = "no-store";
        await next();
    });
}
Entrega.Saude(app);
if (args.FirstOrDefault() is "indexar" or "ativar")
{
    using var escopo = app.Services.CreateScope();
    await Indice.Carregar(escopo.ServiceProvider.GetRequiredService<ResmaDb>(),
        args[1], args[0] == "ativar", args.Length > 2 ? int.Parse(args[2]) : int.MaxValue);
    return;
}
if (args.Contains("saldo"))
{
    var estoque = new Ferramenta(Precos.Lista("Aurora","Ipê",1), DateTimeOffset.UtcNow);
    var posicao = await estoque.Perguntar(app.Services.GetRequiredService<IChatClient>(),
        "Consulte o saldo do código P75-R usando a ferramenta.", default);
    Console.WriteLine(posicao == null ? "Sem chamada válida" : posicao.ToString());
    Console.WriteLine($"Chamadas aceitas: {estoque.Consultas}");
    Console.WriteLine(new Ferramenta(Precos.Lista("Aurora","Ipê",1), DateTimeOffset.UtcNow).Direta("P75-R"));
    return;
}
if (args.Contains("medir")) { await Vetorizador.Medir(); return; }
if (args.Contains("contas"))
{
    await Sessao.Preparar(app.Services, app.Environment.IsDevelopment());
    return;
}
if (args.Contains("ensaiar"))
{
    using var escopo = app.Services.CreateScope();
    var db = escopo.ServiceProvider.GetRequiredService<ResmaDb>();
    if (!app.Environment.IsDevelopment() || db.Database.GetDbConnection().Database != "provas")
        throw new InvalidOperationException("Use o banco descartável.");
    await db.Database.MigrateAsync();
    await Sessao.Preparar(app.Services, true);
}
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.Use(Sessao.Proteger);
app.UseAuthorization();
app.MapRazorPages();
app.MapGet("/", () => Results.Redirect("/entrar"));
app.MapGet("/turno", () => "Mesa aberta · 01");
app.MapGet("/sessao", (HttpContext c, Microsoft.AspNetCore.Antiforgery.IAntiforgery a, Sessao s)
    => new { s.Empresa, s.Pessoa.Vende, token = a.GetAndStoreTokens(c).RequestToken });
Api.Mapear(app);
app.Run();
public partial class Program { }
