using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

static partial class Conector
{
    public static async Task Aula14(bool erro, string[] args)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.Services.AddRateLimiter(op =>
        {
            op.AddPolicy("lojas", ctx =>
            {
                string parceiro = ctx.User.Identity!.Name!;
                return RateLimitPartition.GetFixedWindowLimiter(erro ? "todos" : parceiro,
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 2, Window = TimeSpan.FromMinutes(1), QueueLimit = 0
                    });
            });
            op.OnRejected = (recusa, _) =>
            {
                var resposta = recusa.HttpContext.Response;
                resposta.StatusCode = 429;
                if (recusa.Lease.TryGetMetadata(MetadataName.RetryAfter, out var espera))
                    resposta.Headers.RetryAfter = Math.Ceiling(espera.TotalSeconds)
                        .ToString(CultureInfo.InvariantCulture);
                return ValueTask.CompletedTask;
            };
        });
        await using var app = builder.Build();
        app.Urls.Clear();
        app.Urls.Add("http://127.0.0.1:0");
        app.UseRouting();
        app.Use(async (ctx, seguir) =>
        {
            // Identidades fictícias exclusivas da prova local.
            string? nome = ctx.Request.Headers["LojaDeTeste"].ToString() switch
                { "1" => "padaria", "2" => "armazem", _ => null };
            if (nome is null) { ctx.Response.StatusCode = 401; return; }
            ctx.User = new(new System.Security.Claims.ClaimsIdentity(
                [new(System.Security.Claims.ClaimTypes.Name, nome)], "ensaio"));
            await seguir();
        });
        app.UseRateLimiter();
        app.MapGet("/consulta", () => Results.Ok()).RequireRateLimiting("lojas");
        using var http = await Cliente(app);
        async Task<int> Visitar(string nome)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, "/consulta");
            req.Headers.Add("LojaDeTeste", nome);
            using var r = await http.SendAsync(req);
            if ((int)r.StatusCode == 429 && r.Headers.RetryAfter is null) throw new Exception("prazo");
            return (int)r.StatusCode;
        }
        int[] codigos = [await Visitar("1"), await Visitar("1"), await Visitar("1"), await Visitar("2")];
        Console.WriteLine(string.Join(",", codigos));
        Exigir(codigos.SequenceEqual([200, 200, 429, 200]), "cota compartilhada");
    }
}
