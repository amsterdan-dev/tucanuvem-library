static partial class Viagem
{
    static WebApplication Hotel(bool erro = false, Action<HttpContext>? depois = null)
    {
        var app = Servidor();
        app.MapPut("/quartos/{id}", async (HttpContext ctx, string id) =>
        {
            if (id == "lotado" && !erro) return Results.Conflict();
            bool novo = await Iniciar("hotel", id, "reservado");
            depois?.Invoke(ctx);
            if (novo) return Results.Created("/quartos/" + id, new { id });
            return await Estado("hotel", id) == "reservado" ? Results.Ok(new { id }) : Results.Conflict();
        });
        app.MapGet("/quartos/{id}", async (string id) => Results.Text(await Estado("hotel", id)));
        app.MapDelete("/quartos/{id}", async (string id) =>
        {
            await using var db = await Abrir("hotel");
            await Alterar(db, "UPDATE mov SET estado='livre' WHERE id=$1 AND estado='reservado'", id);
            return await Estado("hotel", id) == "livre" ? Results.NoContent() : Results.NotFound();
        });
        return app;
    }

    public static async Task Aula03(bool erro, string[] args)
    {
        await Preparar();
        await using var app = Hotel(erro);
        using var http = await Cliente(app);
        using var a = await http.PutAsync("/quartos/V7", null);
        using var b = await http.PutAsync("/quartos/lotado", null);
        var estado = await http.GetStringAsync("/quartos/lotado");
        Console.WriteLine($"{(int)a.StatusCode} {(int)b.StatusCode} {estado}");
        if (erro && ((int)a.StatusCode != 201 || (int)b.StatusCode != 201 || estado != "reservado" ||
                     await http.GetStringAsync("/quartos/V7") != "reservado"))
            throw new Exception("controle da lotação");
        Exigir((int)a.StatusCode == 201 && (int)b.StatusCode == 409 && estado == "ausente"
               && await http.GetStringAsync("/quartos/V7") == "reservado", "reserva inventada");
    }
}
