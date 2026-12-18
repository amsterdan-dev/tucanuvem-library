using System.Net;
using System.Net.Sockets;
using System.Text;

static class Datagramas
{
    public static async Task<int> Medir()
    {
        using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var ct = limite.Token;
        using var servidor = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        using var cliente = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        cliente.Connect((IPEndPoint)servidor.Client.LocalEndPoint!);
        foreach (string aviso in new[] { "1:abriu", "2:lotou", "3:fechou" })
        {
            byte[] dados = Encoding.UTF8.GetBytes(aviso);
            await cliente.SendAsync(dados, ct);
            var recebido = await servidor.ReceiveAsync(ct);
            if (!dados.SequenceEqual(recebido.Buffer))
                throw new InvalidDataException("Datagrama divergente");

            bool descartar = aviso.StartsWith("2:", StringComparison.Ordinal);
            if (!descartar)
                await servidor.SendAsync(recebido.Buffer, recebido.RemoteEndPoint, ct);
            else
                Console.WriteLine("Simulador suprimiu a resposta 2");

            using var prazo = CancellationTokenSource.CreateLinkedTokenSource(ct);
            if (descartar) prazo.CancelAfter(TimeSpan.FromMilliseconds(300));
            try
            {
                var eco = await cliente.ReceiveAsync(prazo.Token);
                if (descartar || !dados.SequenceEqual(eco.Buffer))
                    throw new InvalidDataException("Resposta inesperada");
                Console.WriteLine($"UDP eco {aviso}");
            }
            catch (OperationCanceledException) when (descartar && !ct.IsCancellationRequested)
            {
                Console.WriteLine("UDP sem eco 2 dentro do prazo");
            }
        }
        return 0;
    }
}
