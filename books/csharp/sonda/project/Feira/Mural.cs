using System.Collections.Concurrent;
using Microsoft.Net.Http.Headers;

static class Mural
{
    public static void Mapear(WebApplication app)
    {
        var titulos = new ConcurrentDictionary<Guid, int>();
        const string caminho = "/mural/{lista:guid}";
        app.MapPut(caminho, (Guid lista) =>
        {
            titulos[lista] = 2;
            return Results.NoContent();
        });
        app.MapGet(caminho + "/{perfil}", (Guid lista, string perfil, HttpContext ctx) =>
        {
            int versao = titulos.GetValueOrDefault(lista, 1);
            bool ingles = ctx.Request.Headers.AcceptLanguage.ToString() == "en";
            string idioma = ingles ? "en" : "pt";
            string texto = (versao, ingles) switch
            {
                (1, false) => "A terceira margem",
                (1, true) => "The third bank",
                (2, false) => "A terceira margem revista",
                _ => "The third bank revised"
            };
            var tag = new EntityTagHeaderValue($"\"{idioma}-{versao}\"", true);
            var cab = ctx.Response.Headers;
            cab.ETag = tag.ToString();
            cab.Vary = "Accept-Language";
            cab.CacheControl = perfil switch
            {
                "publico" => "public, max-age=120",
                "local" => "private, max-age=120",
                _ => "private, no-cache"
            };
            cab["X-Execucao"] = Guid.NewGuid().ToString();
            var condicao = ctx.Request.GetTypedHeaders().IfNoneMatch;
            if (condicao?.Any(t => t.Equals(EntityTagHeaderValue.Any) || t.Compare(tag, false)) == true)
                return Results.StatusCode(304);
            return Results.Text(texto);
        });
    }
}
