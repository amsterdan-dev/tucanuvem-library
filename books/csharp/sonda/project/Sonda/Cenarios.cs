using System.Net;
using System.Net.Sockets;

static class Cenarios
{
    public static async Task<int> Executar(string modo)
    {
        if (modo == "feira")
        {
            using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(3));
            var ips = await Dns.GetHostAddressesAsync("feira",
                AddressFamily.InterNetwork, limite.Token);
            var ip = ips.First();
            Console.WriteLine($"DNS do laboratório selecionou {ip}");
            return await Conexao.Medir(new IPEndPoint(ip, 8080), false);
        }

        if (modo == "recusada")
        {
            using var reservado = new Socket(AddressFamily.InterNetwork,
                SocketType.Stream, ProtocolType.Tcp);
            reservado.Bind(new IPEndPoint(IPAddress.Loopback, 0));
            return await Conexao.Medir((IPEndPoint)reservado.LocalEndPoint!, true);
        }

        using var servidor = new TcpListener(IPAddress.Loopback, 0);
        servidor.Start();
        using var limiteLocal = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var aceitando = servidor.AcceptTcpClientAsync(limiteLocal.Token);
        var resultado = Conexao.Medir((IPEndPoint)servidor.LocalEndpoint, true);
        using var par = await aceitando;
        Console.WriteLine("Servidor aceitou");
        if (modo == "pronta")
            await par.GetStream().WriteAsync(new byte[] { 0x2A }, limiteLocal.Token);
        if (modo == "fim")
            par.Client.Shutdown(SocketShutdown.Send);
        return await resultado;
    }
}
