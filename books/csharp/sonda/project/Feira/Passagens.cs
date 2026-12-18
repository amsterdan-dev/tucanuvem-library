using System.Collections.Concurrent;

static class Passagens
{
    public static void Mapear(WebApplication app)
    {
        var vistas = new ConcurrentDictionary<Guid, string>();
        app.MapDelete("/passagens/{id:guid}", (Guid id) =>
            vistas.TryRemove(id, out var modo) ? Results.Text(modo) : Results.NotFound());

        app.MapGet("/origem/{modo}", async (string modo, HttpContext ctx) =>
        {
            if (!Guid.TryParse(ctx.Request.Headers["X-Visita"], out var visita))
                return Results.BadRequest();

            vistas[visita] = modo;
            app.Logger.LogInformation("Origem {Visita} {Modo}", visita, modo);
            ctx.Response.Headers["X-Origem"] = visita.ToString();
            if (modo == "corte")
            {
                ctx.Abort();
                return Results.Empty;
            }
            if (modo == "espera")
                await Task.Delay(TimeSpan.FromSeconds(8), ctx.RequestAborted);
            if (modo == "ausente") return Results.NotFound();
            return Results.Ok(new { id = 42, titulo = "A terceira margem" });
        });
    }
}
