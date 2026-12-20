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
        var entries = sink.Lines.Where(line =>
            line.StartsWith("Arquivo ", StringComparison.Ordinal)
            && line.EndsWith(" /conta/entrar 401", StringComparison.Ordinal)).ToArray();
        var observed = entries.Length == 2;
        Assert.True(observed);
        bool Found(string marker) =>
            sink.Lines.Any(line => line.Contains(marker, StringComparison.Ordinal));
        Assert.False(Found(queryMarker));
        Assert.False(Found(bodyMarker));
        var traces = entries.Select(line => line.Split(' ')[1]).ToArray();
        Assert.True(traces.All(t => !string.IsNullOrWhiteSpace(t)));
        Assert.True(traces[0] != traces[1]);
    }

    private sealed class Capture : ILoggerProvider, ILogger
    {
        public ConcurrentQueue<string> Lines { get; } = new();
        public ILogger CreateLogger(string categoryName) => this;
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel level) => true;
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? ex,
            Func<TState, Exception?, string> format) => Lines.Enqueue(format(state, ex));
        public void Dispose() { }
    }
}
