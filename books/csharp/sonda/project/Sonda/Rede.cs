using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Tracing;

sealed class Rede : EventListener
{
    public record Marco(string Nome, double Ms, string? Id, string? Ip, string? Tls);
    readonly ConcurrentQueue<Marco> eventos = new();
    readonly Stopwatch relogio = Stopwatch.StartNew();

    protected override void OnEventSourceCreated(EventSource fonte)
    {
        if (fonte.Name is "System.Net.NameResolution" or "System.Net.Sockets"
            or "System.Net.Security" or "System.Net.Http")
            EnableEvents(fonte, EventLevel.Informational);
    }

    protected override void OnEventWritten(EventWrittenEventArgs e)
    {
        if (e.EventName is not ("ResolutionStart" or "ResolutionStop"
            or "ConnectStart" or "ConnectStop" or "HandshakeStart" or "HandshakeStop"
            or "ConnectionEstablished" or "RequestHeadersStart")) return;
        string? Campo(string nome)
        {
            int i = e.PayloadNames?.IndexOf(nome) ?? -1;
            return i < 0 ? null : e.Payload?[i]?.ToString();
        }
        eventos.Enqueue(new(e.EventName, relogio.Elapsed.TotalMilliseconds,
            Campo("connectionId"), Campo("remoteAddress"), Campo("protocol")));
    }

    public void Iniciar()
    {
        eventos.Clear();
        relogio.Restart();
    }

    public double Agora => relogio.Elapsed.TotalMilliseconds;
    public Marco[] Ler() => eventos.ToArray();
}
