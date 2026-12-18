using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

static class Certificados
{
    public static X509Certificate2 Emitir()
    {
        var agora = DateTimeOffset.UtcNow;
        using var chaveCA = RSA.Create(2048);
        var pedidoCA = Pedido("Raiz da feira", chaveCA);
        pedidoCA.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, true, 0, true));
        pedidoCA.CertificateExtensions.Add(new X509KeyUsageExtension(
            X509KeyUsageFlags.KeyCertSign, true));
        using var raiz = pedidoCA.CreateSelfSigned(agora.AddMinutes(-5), agora.AddDays(2));

        using var chave = RSA.Create(2048);
        var pedido = Pedido("feira.test", chave);
        var nomes = new SubjectAlternativeNameBuilder();
        nomes.AddDnsName("feira.test");
        nomes.AddDnsName("feira");
        pedido.CertificateExtensions.Add(nomes.Build());
        pedido.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        pedido.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(
            new OidCollection { new Oid("1.3.6.1.5.5.7.3.1") }, false));
        using var folha = pedido.Create(raiz, agora.AddMinutes(-1), agora.AddDays(1),
            RandomNumberGenerator.GetBytes(16));

        var pasta = Environment.GetEnvironmentVariable("SONDA_CACHE") ?? "/work/.cache";
        Directory.CreateDirectory(pasta);
        File.WriteAllText(Path.Combine(pasta, "raiz.pem"), raiz.ExportCertificatePem());
        return folha.CopyWithPrivateKey(chave);
    }

    private static CertificateRequest Pedido(string nome, RSA chave) =>
        new($"CN={nome}", chave, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
}
