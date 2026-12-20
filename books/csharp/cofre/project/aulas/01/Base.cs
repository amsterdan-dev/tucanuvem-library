using System.Net;
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

public sealed class Laboratorio : IDisposable
{
    readonly RSA rsa = RSA.Create(2048);
    readonly X509Certificate2 cert;
    public readonly WebApplicationBuilder Config = WebApplication.CreateBuilder();
    public Laboratorio()
    {
        var pedido = new CertificateRequest("CN=localhost", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var san = new SubjectAlternativeNameBuilder();
        san.AddIpAddress(IPAddress.Loopback);
        pedido.CertificateExtensions.Add(san.Build());
        cert = pedido.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-1), DateTimeOffset.UtcNow.AddHours(1));
        Config.Logging.ClearProviders();
        Config.Services.ConfigureHttpJsonOptions(o =>
            o.SerializerOptions.AllowDuplicateProperties = false);
        Config.WebHost.ConfigureKestrel(k => {
            k.Limits.MaxRequestBodySize = 16384;
            k.Listen(IPAddress.Loopback, 7443, p => p.UseHttps(cert));
        });
    }
    public HttpClient Cliente()
    {
        var handler = new HttpClientHandler { AllowAutoRedirect = false };
        handler.ServerCertificateCustomValidationCallback = (_, recebido, _, erros) =>
            recebido != null && recebido.Equals(cert) &&
            (erros & ~SslPolicyErrors.RemoteCertificateChainErrors) == 0;
        return new HttpClient(handler) { BaseAddress = new Uri("https://127.0.0.1:7443") };
    }
    public void Dispose() { cert.Dispose(); rsa.Dispose(); }
}

public static class Checar
{
    public static void Exigir(bool ok, string nome)
    {
        if (!ok) throw new InvalidOperationException("regra " + nome);
    }
    public static async Task<string> Http(HttpClient c, string verbo, string rota, int esperado,
        string nome, string? json = null, string? token = null)
    {
        using var req = new HttpRequestMessage(new HttpMethod(verbo), rota);
        if (json != null) req.Content = new StringContent(json, Encoding.UTF8, "application/json");
        if (token != null) req.Headers.Add("X-Cofre", token);
        using var resp = await c.SendAsync(req);
        Exigir((int)resp.StatusCode == esperado, $"{nome} esperado {esperado} obtido {(int)resp.StatusCode}");
        return await resp.Content.ReadAsStringAsync();
    }
}
