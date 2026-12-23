var builder = WebApplication.CreateBuilder(args);
using var certificado = Certificados.Emitir();
builder.WebHost.ConfigureKestrel(k =>
{
    k.Listen(System.Net.IPAddress.Any, 8080);
    k.Listen(System.Net.IPAddress.Any, 8081);
    k.Listen(System.Net.IPAddress.Any, 8082);
    k.Listen(System.Net.IPAddress.Any, 8443, ponta => ponta.UseHttps(certificado));
});
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.AllowDuplicateProperties = false);
builder.Services.AddControllers(o => o.ReturnHttpNotAcceptable = true)
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.RespectRequiredConstructorParameters = true;
        o.JsonSerializerOptions.AllowDuplicateProperties = false;
    });
builder.Services.AddResponseCaching();
Origens.Preparar(builder.Services);
var app = builder.Build();
Origens.Ativar(app);
app.UseResponseCaching();
Mural.Mapear(app);
app.MapControllers();
app.MapGet("/atalho", () => Results.Redirect("/livros/42"));

app.MapGet("/api/livros/{id:int}", (int id) =>
    id == 42
        ? Results.Ok(new { id, titulo = "A terceira margem" })
        : Results.NotFound());

app.MapGet("/livros/{id:int}", (int id, HttpRequest pedido, HttpResponse resposta) =>
{
    resposta.Headers["X-Alvo"] = $"{pedido.Path}{pedido.QueryString}";
    return Results.Content($$"""
        <!doctype html>
        <html lang="pt-BR">
        <meta charset="utf-8">
        <title>Feira de livros</title>
        <link rel="icon" href="data:,">
        <h1>Feira de livros</h1>
        <p id="ficha" role="status">Consultando…</p>
        <script>
        async function carregar() {
            const ficha = document.querySelector("#ficha")
            try {
                const r = await fetch("/api/livros/{{id}}")
                if (!r.ok) {
                    ficha.textContent = "Ficha indisponível (" + r.status + ")"
                    return
                }
                const livro = await r.json()
                ficha.textContent = livro.titulo
            } catch {
                ficha.textContent = "Falha ao obter os dados"
            }
        }
        carregar()
        </script>
        </html>
        """, "text/html");
});

app.MapGet("/conexao", (HttpContext http) =>
{
    var c = http.Connection;
    return new
    {
        destino = c.LocalIpAddress?.ToString(),
        porta = c.LocalPort,
        origem = c.RemoteIpAddress?.ToString(),
        temporaria = c.RemotePort,
        autoridade = http.Request.Host.Value
    };
});

app.MapGet("/etiqueta", () => Results.Text("Ação"));

Interesses.Mapear(app);

Passagens.Mapear(app);

Encontro.Mapear(app);

Plantao.Mapear(app);

app.Run();
