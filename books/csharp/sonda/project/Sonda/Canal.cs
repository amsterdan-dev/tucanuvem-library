using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;

static class Canal
{
    public static SslClientAuthenticationOptions Opcoes(string nome)
    {
        var politica = new X509ChainPolicy
        {
            TrustMode = X509ChainTrustMode.CustomRootTrust,
            RevocationMode = X509RevocationMode.NoCheck,
            DisableCertificateDownloads = true
        };
        var raiz = Environment.GetEnvironmentVariable("SONDA_CACHE") ?? "/work/.cache";
        var pem = File.ReadAllText(Path.Combine(raiz, "raiz.pem"));
        politica.CustomTrustStore.Add(X509Certificate2.CreateFromPem(pem));
        politica.ApplicationPolicy.Add(new("1.3.6.1.5.5.7.3.1"));
        return new() { TargetHost = nome, CertificateChainPolicy = politica };
    }

    public static async Task<int> Verificar(string modo)
    {
        using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        using var tcp = new TcpClient();
        await tcp.ConnectAsync("feira", 8443, prazo.Token);
        var opcoes = Opcoes(modo == "nome" ? "outra.test" : "feira.test");
        if (modo == "cadeia") opcoes.CertificateChainPolicy = null;
        opcoes.ApplicationProtocols = [SslApplicationProtocol.Http2, SslApplicationProtocol.Http11];
        var motivo = SslPolicyErrors.None;
        using var tls = new SslStream(tcp.GetStream(), false, (_, _, _, erros) =>
        {
            motivo = erros;
            return erros == SslPolicyErrors.None;
        });
        try
        {
            await tls.AuthenticateAsClientAsync(opcoes, prazo.Token);
        }
        catch (AuthenticationException) when (motivo != SslPolicyErrors.None)
        {
            Console.Error.WriteLine(motivo);
            return motivo == SslPolicyErrors.RemoteCertificateNameMismatch ? 21 : 22;
        }
        Console.WriteLine($"TLS aceito {tls.SslProtocol} ALPN={tls.NegotiatedApplicationProtocol}");
        return 0;
    }
}
