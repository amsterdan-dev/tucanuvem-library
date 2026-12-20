static partial class Central
{
    public static async Task Aula04(bool erro, string[] args)
    {
        await using var app = Servidor();
        app.MapGet("/retomar", async (HttpContext ctx) =>
        {
            string inicio = ctx.Request.Headers["Last-Event-ID"].ToString();
            if (inicio == "") inicio = "0";
            if (!long.TryParse(inicio, out var p) || p < 0 || p > 3)
            {
                ctx.Response.StatusCode = 400;
                return;
            }
            ctx.Response.ContentType = "text/event-stream";
            foreach (var m in Historico.Where(m => m.Sala == "azul" && (erro ? m.Posicao >= p : m.Posicao > p)))
                await ctx.Response.WriteAsync(Evento(m));
        });
        using var http = await Cliente(app);
        var desdeInicio = await http.GetStringAsync("/retomar");
        http.DefaultRequestHeaders.Add("Last-Event-ID", "3");
        var noFim = await http.GetStringAsync("/retomar");
        bool limites = desdeInicio == string.Concat(Historico.Take(3).Select(m => Evento(m))) && noFim == "";
        http.DefaultRequestHeaders.Remove("Last-Event-ID");
        http.DefaultRequestHeaders.Add("Last-Event-ID", "1");
        var texto = await http.GetStringAsync("/retomar");
        http.DefaultRequestHeaders.Remove("Last-Event-ID");
        http.DefaultRequestHeaders.Add("Last-Event-ID", "-1");
        using var invalido = await http.GetAsync("/retomar");
        Console.WriteLine(texto.TrimEnd());
        Exigir(limites && texto == Evento(Historico[1]) + Evento(Historico[2]) &&
            (int)invalido.StatusCode == 400, "retomada duplicada");
    }
}
