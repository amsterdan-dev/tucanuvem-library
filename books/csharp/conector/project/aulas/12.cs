using System.Security.Cryptography;

static partial class Conector
{
    static readonly byte[] Segredo = RandomNumberGenerator.GetBytes(32);

    static byte[] Assinar(string id, long instante, byte[] corpo)
    {
        byte[] prefixo = Encoding.ASCII.GetBytes($"{id}.{instante}.");
        byte[] entrada = [.. prefixo, .. corpo];
        return HMACSHA256.HashData(Segredo, entrada);
    }

    static HttpRequestMessage Mensagem(string id, long instante, byte[] corpo, byte[]? trocar = null)
    {
        var req = new HttpRequestMessage(HttpMethod.Post, "/avisos");
        req.Headers.Add("webhook-id", id);
        req.Headers.Add("webhook-timestamp", instante.ToString(CultureInfo.InvariantCulture));
        req.Headers.Add("webhook-signature", "v1," + Convert.ToBase64String(Assinar(id, instante, corpo)));
        req.Content = new ByteArrayContent(trocar ?? corpo);
        req.Content.Headers.ContentType = new("application/json");
        return req;
    }

    static void Receber(WebApplication app, Func<string, byte[], HttpContext, Task> aplicar,
                        bool ignorar = false)
    {
        app.MapPost("/avisos", async (HttpContext ctx) =>
        {
            var h = ctx.Request.Headers;
            string id = h["webhook-id"].ToString(), selo = h["webhook-signature"].ToString();
            long agora = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            byte[] recebido = new byte[32];
            if (ctx.Request.ContentLength is null or <= 0 or > 4096 ||
                id.Length is < 1 or > 64 || !id.All(char.IsAsciiLetterOrDigit) ||
                !long.TryParse(h["webhook-timestamp"], NumberStyles.None,
                    CultureInfo.InvariantCulture, out var hora) || hora < agora - 300 || hora > agora + 300 ||
                !selo.StartsWith("v1,", StringComparison.Ordinal) ||
                !Convert.TryFromBase64String(selo[3..], recebido, out int n) || n != recebido.Length)
            {
                ctx.Response.StatusCode = 400;
                return;
            }
            using var dados = new MemoryStream();
            await ctx.Request.Body.CopyToAsync(dados, ctx.RequestAborted);
            byte[] bytes = dados.ToArray();
            if (!ignorar && !CryptographicOperations.FixedTimeEquals(recebido, Assinar(id, hora, bytes)))
            {
                ctx.Response.StatusCode = 401;
                return;
            }
            await aplicar(id, bytes, ctx);
        });
    }

    public static async Task Aula12(bool erro, string[] args)
    {
        await using var app = Servidor();
        int efeitos = 0;
        Receber(app, (_, _, ctx) =>
        {
            Interlocked.Increment(ref efeitos);
            ctx.Response.StatusCode = 204;
            return Task.CompletedTask;
        }, erro);
        using var http = await Cliente(app);
        long hora = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        byte[] corpo = "{\"caixa\":7}"u8.ToArray();
        using var ok = await http.SendAsync(Mensagem("A", hora, corpo));
        using var antigo = await http.SendAsync(Mensagem("B", hora - 600, corpo));
        using var falso = await http.SendAsync(Mensagem("C", hora, corpo, "{\"caixa\":8}"u8.ToArray()));
        Console.WriteLine($"legítimo={(int)ok.StatusCode} antigo={(int)antigo.StatusCode} trocado={(int)falso.StatusCode}");
        if ((int)ok.StatusCode != 204 || (int)antigo.StatusCode != 400) throw new Exception("relógio");
        Exigir((int)falso.StatusCode == 401 && efeitos == 1, "corpo não conferido");
    }
}
