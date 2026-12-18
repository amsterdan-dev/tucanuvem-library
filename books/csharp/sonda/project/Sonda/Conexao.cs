using System.Diagnostics;
using System.Net;
using System.Net.Sockets;

static class Conexao
{
    public static async Task<int> Medir(IPEndPoint destino, bool esperarSaudacao)
    {
        using var cliente = new TcpClient(destino.AddressFamily);
        using var conexao = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        var tempo = Stopwatch.StartNew();
        try
        {
            await cliente.ConnectAsync(destino, conexao.Token);
        }
        catch (SocketException e) when (e.SocketErrorCode == SocketError.ConnectionRefused)
        {
            Console.WriteLine($"TCP recusado em {tempo.Elapsed.TotalMilliseconds:F2} ms");
            return 10;
        }
        catch (OperationCanceledException) when (conexao.IsCancellationRequested)
        {
            Console.WriteLine("Prazo na conexão TCP");
            return 11;
        }

        tempo.Stop();
        Console.WriteLine($"TCP conectado em {tempo.Elapsed.TotalMilliseconds:F2} ms");
        Console.WriteLine($"{cliente.Client.LocalEndPoint} -> {cliente.Client.RemoteEndPoint}");
        if (!esperarSaudacao) return 0;

        using var leitura = new CancellationTokenSource(TimeSpan.FromMilliseconds(800));
        tempo.Restart();
        byte[] primeiro = new byte[1];
        try
        {
            int n = await cliente.GetStream().ReadAsync(primeiro, leitura.Token);
            if (n == 0)
            {
                Console.WriteLine("Fim sem saudação");
                return 13;
            }
            Console.WriteLine($"Primeiro byte {primeiro[0]:X2} em {tempo.Elapsed.TotalMilliseconds:F2} ms");
            return primeiro[0] == 0x2A ? 0 : 14;
        }
        catch (OperationCanceledException) when (leitura.IsCancellationRequested)
        {
            Console.WriteLine("Prazo na leitura da saudação");
            return 12;
        }
    }
}
