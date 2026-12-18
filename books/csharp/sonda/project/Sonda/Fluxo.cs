using System.Net;
using System.Net.Sockets;
using System.Text;

static class Fluxo
{
    public static async Task<int> Medir(bool umaLeitura)
    {
        using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var ct = limite.Token;
        using var escuta = new TcpListener(IPAddress.Loopback, 0);
        escuta.Start();
        using var cliente = new TcpClient(AddressFamily.InterNetwork);
        await cliente.ConnectAsync((IPEndPoint)escuta.LocalEndpoint, ct);
        using var servidor = await escuta.AcceptTcpClientAsync(ct);

        byte[] pedido = Encoding.UTF8.GetBytes("Ação\n42\n");
        var envio = cliente.GetStream();
        await envio.WriteAsync(pedido, ct);
        cliente.Client.Shutdown(SocketShutdown.Send);

        var canal = servidor.GetStream();
        var bloco = new byte[2];
        var pendente = new List<byte>();
        var linhas = new List<string>();
        var utf8 = new UTF8Encoding(false, true);
        int n;
        while ((n = await canal.ReadAsync(bloco, ct)) > 0)
        {
            Console.WriteLine($"TCP leu {n} byte(s): {Convert.ToHexString(bloco, 0, n)}");
            for (int i = 0; i < n; i++)
            {
                if (bloco[i] == 10)
                {
                    linhas.Add(utf8.GetString(pendente.ToArray()));
                    pendente.Clear();
                }
                else
                {
                    if (pendente.Count >= 64) throw new InvalidDataException("Linha longa");
                    pendente.Add(bloco[i]);
                }
            }
            if (umaLeitura) break;
        }

        if (pendente.Count != 0 || !linhas.SequenceEqual(["Ação", "42"]))
        {
            Console.Error.WriteLine("Linhas incompletas");
            return 1;
        }
        var eco = utf8.GetBytes(string.Join("\n", linhas) + "\n");
        await canal.WriteAsync(eco, ct);
        servidor.Client.Shutdown(SocketShutdown.Send);
        var volta = new byte[pedido.Length];
        await envio.ReadExactlyAsync(volta, ct);
        if (!volta.SequenceEqual(pedido) || await envio.ReadAsync(bloco, ct) != 0)
            throw new InvalidDataException("Eco divergente");
        Console.WriteLine("TCP recebeu Ação e 42, eco íntegro");
        return 0;
    }
}
