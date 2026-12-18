using Microsoft.AspNetCore.HttpOverrides;
using System.Net;

static class Origem
{
    public static void Configurar(WebApplication app)
    {
        if (app.Configuration["PROXY"] is not string ip) return;
        var opcoes = new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor |
                               ForwardedHeaders.XForwardedProto,
            ForwardLimit = 1,
            RequireHeaderSymmetry = true
        };
        opcoes.KnownProxies.Add(IPAddress.Parse(ip));
        app.UseForwardedHeaders(opcoes);
        app.MapGet("/origem", (HttpContext c) =>
            Results.Text($"{c.Request.Scheme} {c.Connection.RemoteIpAddress}\n"));
    }
}
