using System.Collections.Concurrent;
using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Xunit;

public class TrailTests
{
    [Fact]
    public async Task RecusaSemRegistrarMaterialPrivado()
    {
        var sink = new Capture();
        await using var lab = new Lab();
        await using var logged = lab.WithWebHostBuilder(b =>
            b.ConfigureLogging(log => log.AddProvider(sink)));
        using var http = logged.CreateClient(new()
        {
            BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false
        });
        var queryMarker = "consulta-" + Lab.Secret();
        var bodyMarker = "corpo-" + Lab.Secret();
        using var denied = await http.Post("/conta/entrar?hint=" + queryMarker,
            new Login("visitante", bodyMarker));
        Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
        using var second = await http.Post("/conta/entrar?hint=" + queryMarker,
            new Login("visitante", bodyMarker));
        Assert.Equal(HttpStatusCode.Unauthorized, second.StatusCode);
        using var probe = logged.CreateClient(new()
        {
            BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false,
            HandleCookies = false
        });
        var headerMarker = "cabecalho-" + Guid.NewGuid().ToString("N");
        var cookieMarker = "cookie-" + Guid.NewGuid().ToString("N");
        probe.DefaultRequestHeaders.Authorization = new("Bearer", headerMarker);
        probe.DefaultRequestHeaders.Add("Cookie", "sonda=" + cookieMarker);
        using var blocked = await probe.GetAsync("/eu", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, blocked.StatusCode);
        var sawProbe = sink.Events.Any(line => line.EndsWith(" /eu 401", StringComparison.Ordinal));
        Assert.True(sawProbe);

        var entries = sink.Events.Where(line =>
            line.StartsWith("Arquivo ", StringComparison.Ordinal)
            && line.EndsWith(" /conta/entrar 401", StringComparison.Ordinal)).ToArray();
        var observed = entries.Length == 2;
        Assert.True(observed);
        bool Found(string marker) =>
            sink.Lines.Any(line => line.Contains(marker, StringComparison.Ordinal));
        Assert.False(Found(queryMarker), "Marcador no registro (consulta)");
        Assert.False(Found(bodyMarker), "Marcador no registro (corpo)");
        Assert.False(Found(headerMarker), "Marcador no registro (cabeçalho)");
        Assert.False(Found(cookieMarker), "Marcador no registro (cookie)");
        var traces = entries.Select(line => line.Split(' ')[1]).ToArray();
        Assert.True(traces.All(t => !string.IsNullOrWhiteSpace(t)));
        Assert.True(traces[0] != traces[1]);
    }

    private sealed class Capture : ILoggerProvider, ILogger
    {
        public ConcurrentQueue<string> Lines { get; } = new();
        public ConcurrentQueue<string> Events { get; } = new();
        public ILogger CreateLogger(string categoryName) => this;
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel level) => true;
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? ex,
            Func<TState, Exception?, string> format)
        {
            var line = format(state, ex);
            Lines.Enqueue(line);
            if (id.Id == 1201) Events.Enqueue(line);
            if (state is IEnumerable<KeyValuePair<string, object?>> fields)
                foreach (var field in fields)
                    if (field.Value is string value) Lines.Enqueue(value);
        }
        public void Dispose() { }
    }
}
