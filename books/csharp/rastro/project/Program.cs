global using Npgsql;
global using System.Net.Http.Json;
global using System.Diagnostics;
global using System.Text.Json;

var aulas = typeof(Etapa).Assembly.GetTypes()
    .Where(t => t.BaseType == typeof(Etapa))
    .Select(t => (Etapa)Activator.CreateInstance(t)!)
    .OrderBy(t => t.Numero).ToArray();
if (args[0] == "validar")
    Mesa.Exigir(aulas.Select(e => e.Numero).SequenceEqual(Enumerable.Range(1,40)),
        "a edição exige uma etapa de cada número, de 01 a 40");
var servir = args[0] == "api";
var falhar = args[0] == "erro";
var esquema = servir ? "terminal" : "ensaio_" + Guid.NewGuid().ToString("N");
var pg = new NpgsqlConnectionStringBuilder(
    Environment.GetEnvironmentVariable("PG") ?? throw new Exception("Falta PG"));
await using var admin = new NpgsqlConnection(pg.ConnectionString);
await admin.OpenAsync();
await new NpgsqlCommand($"create schema if not exists {esquema}", admin).ExecuteNonQueryAsync();
try
{
    pg.SearchPath = esquema;
    await using var fonte = NpgsqlDataSource.Create(pg.ConnectionString);
    var banco = new Banco(fonte);
    var builder = WebApplication.CreateBuilder();
    builder.Logging.SetMinimumLevel(LogLevel.Warning);
    await using var app = builder.Build();
    foreach (var etapa in aulas)
    {
        if (etapa.Sql.Length > 0) await banco.Mudar(etapa.Sql);
        etapa.Mapear(app, banco);
    }
    if (servir)
    {
        Console.WriteLine("API de estudo em 5080");
        await app.RunAsync("http://0.0.0.0:5080");
        return 0;
    }
    app.Urls.Add("http://127.0.0.1:0");
    await app.StartAsync();
    using var http = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
    var mesa = new Mesa(http, banco);
    var substituidas = aulas.SelectMany(e => e.Substitui).ToHashSet();
    var selecionadas = args[0] == "validar" ? aulas.Where(e => !substituidas.Contains(e.Numero)) :
        new[] { aulas.Single(e => e.Numero == int.Parse(args[1])) };
    foreach (var etapa in selecionadas)
    {
        var visto = await etapa.Medir(mesa, falhar);
        var sinal = visto == etapa.Esperado ? "OK" : "DIVERGIU";
        Console.WriteLine($"{etapa.Numero:00} {sinal} | {visto} | alvo {etapa.Esperado}");
        if (falhar && visto == etapa.Defeito && visto != etapa.Esperado) return 42;
        if (falhar || visto != etapa.Esperado) return 1;
    }
    await app.StopAsync();
    return 0;
}
finally
{
    if (!servir)
        await new NpgsqlCommand($"drop schema {esquema} cascade", admin).ExecuteNonQueryAsync();
}
