# 6. Quem está do outro lado?

Lia abre o link do catálogo e vê um aviso de certificado. A Sonda do capítulo anterior conecta em milissegundos. Um colega sugere aceitar qualquer certificado até a feira acabar. Se uma máquina errada também pudesse atender naquela porta, qual das duas você conseguiria identificar depois da mudança?

Guarde uma previsão para três pedidos que chegam **ao mesmo socket de escuta**. No primeiro, o cliente desconhece o emissor. No segundo, conhece o emissor e espera outro nome. No terceiro, nome e emissor estão corretos. Em qual deles você mandaria o número de inscrição de Lia?

## O que muda depois do TCP

Em uma conexão HTTPS sobre TCP, o cliente primeiro estabelece o transporte. Então o TLS negocia parâmetros e protege a conversa. Eis uma primeira conexão TLS 1.3 simplificada, sem retomada nem autenticação do cliente.

```text
cliente                                   servidor
ClientHello, nome, protocolos, chave pública efêmera →
                       ← ServerHello e material de chave
                       ← parâmetros, certificado, prova e Finished
confere cadeia, identidade e prova
Finished →
dados da aplicação protegidos ↔ dados da aplicação protegidos
```

No `ClientHello`, a extensão SNI (*Server Name Indication*) indica o nome que o cliente quer alcançar. Isso permite que um servidor com vários sites selecione um certificado. Com ALPN (*Application-Layer Protocol Negotiation*), o cliente oferece protocolos de aplicação como `h2` e `http/1.1`. O servidor escolhe um protocolo compatível. A prova de identidade ainda precisa acontecer.

A parte pública do certificado identifica uma chave. O servidor demonstra que controla a chave privada ao assinar dados da negociação. As pontas derivam chaves de sessão e verificam se concordam com o histórico da troca. A [RFC 8446](https://www.rfc-editor.org/rfc/rfc8446.html#section-4) descreve os detalhes. Um observador ainda pode perceber endereços, tamanhos e tempos. Não coloque informações sensíveis em registros de diagnóstico.

Há duas perguntas independentes. A cadeia termina em uma autoridade em que decidi confiar? O nome que eu pretendia visitar aparece entre as identidades permitidas? Segundo a [RFC 9525](https://www.rfc-editor.org/rfc/rfc9525.html), o cliente deve verificar a identidade esperada. Confiar na autoridade que emitiu um certificado para outra loja não transfere à loja o direito de se passar pela feira.

## Nossa autoridade dura uma sessão

Retome a pasta do capítulo 5. O servidor criará uma autoridade certificadora, ou CA, com permissão de assinar um certificado final. Uma autoridade real pode delegar a intermediárias. Aqui a raiz assina diretamente a folha do servidor. O arquivo compartilhado contém **só o certificado público da raiz**. As duas chaves privadas ficam na memória do processo.

**Arquivo `Feira/Certificados.cs`**

```csharp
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
```

Observe quatro escolhas. `KeyCertSign` permite assinar certificados. O limite de caminho zero expressa a intenção de emitir certificados finais diretamente, sem CAs intermediárias. O identificador terminado em `3.1` declara o uso para autenticar um servidor. O campo SAN, de nomes alternativos, autoriza `feira` na rede do Compose e `feira.test` no experimento com nome explícito. Um endereço IP literal precisaria de uma entrada apropriada para IP.

A validade da folha começa um minuto antes da emissão e termina em um dia. O pequeno recuo acomoda diferenças pequenas entre relógios. Verifique hora e validade antes de culpar a rede. A cada reinício nasce outra raiz. Refaça as consultas com um processo novo depois de recriar a feira.

**Em `Feira/Program.cs`, substitua**

```csharp
var app = WebApplication.CreateBuilder(args).Build();
```

**Por**

```csharp
var builder = WebApplication.CreateBuilder(args);
using var certificado = Certificados.Emitir();
builder.WebHost.ConfigureKestrel(k =>
{
    k.Listen(System.Net.IPAddress.Any, 8080);
    k.Listen(System.Net.IPAddress.Any, 8443, ponta => ponta.UseHttps(certificado));
});
var app = builder.Build();
```

Configuramos as portas no [Kestrel](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/servers/kestrel/endpoints?view=aspnetcore-10.0). A 8080 preserva todas as provas anteriores. A 8443 ficará disponível apenas na rede dos serviços. Retire a opção de URL da linha de inicialização para que haja uma única fonte das portas.

**Em `compose.yaml`, substitua**

```yaml
    command: dotnet run --project Feira --no-launch-profile --urls http://0.0.0.0:8080
```

**Por**

```yaml
    command: dotnet run --project Feira --no-launch-profile
```

```bash
# Máquina A
./m up
docker compose run --rm -T dev openssl x509 -in .cache/raiz.pem -noout -subject -dates
```

O OpenSSL lê um certificado X.509. `-in` escolhe o arquivo e `-noout` evita despejar o conteúdo codificado. Localize o sujeito Raiz da feira e os limites de validade. O cliente de console e o servidor Web podem começar em diretórios diferentes. Por isso ambos usarão um caminho absoluto na montagem, com a possibilidade de mudar a pasta por `SONDA_CACHE` no ensaio editorial.

O diretório compartilhado é uma decisão de confiança. Quem consegue substituir o arquivo consegue mudar em quem a Sonda confia. Em produção, distribua as âncoras por um canal administrativo protegido, mantenha a chave de emissão separada do servidor e trate rotação e revogação. Nunca instale a raiz do exercício no computador.

## Conferir e diagnosticar sem ignorar a falha

**Arquivo `Sonda/Canal.cs`**

```csharp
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
```

A [política de cadeia do SslStream](https://learn.microsoft.com/en-us/dotnet/api/system.net.security.sslclientauthenticationoptions.certificatechainpolicy?view=net-10.0) delimita a raiz para essa conexão. Desligamos consultas externas de revogação neste cenário privado sem serviço de revogação. A validação de assinatura, uso, validade e nome continua ativa. A função de inspeção guarda os erros e só aceita `None`. Uma função que sempre devolve verdadeiro destruiria a experiência.

O cliente sempre conecta em `feira:8443`. A variação `nome` muda apenas a identidade esperada. A variação `cadeia` remove a política particular, deixando o sistema verificar a folha com suas raízes habituais. Não trocamos o nome de serviço do Compose, portanto o teste de identidade não vira acidentalmente um teste de DNS.

**Em `Sonda/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: pontas | eco tcp | eco curto | eco udp");
Console.Error.WriteLine("     tcp feira | tcp recusada | tcp silencio | tcp fim | tcp pronta");
```

**Por**

```csharp
if (args is ["tls", "nome" or "cadeia" or "ok"])
    return await Canal.Verificar(args[1]);

Console.Error.WriteLine("Uso: pontas | eco tcp | eco curto | eco udp");
Console.Error.WriteLine("     tcp feira | tcp recusada | tcp silencio | tcp fim | tcp pronta");
Console.Error.WriteLine("     tls cadeia | tls nome | tls ok");
```

Rode uma linha de cada vez no Bash interativo. Use o retorno imediatamente após cada tentativa.

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Sonda -- tls cadeia
echo "$?"
docker compose run --rm -T dev dotnet run --project Sonda -- tls nome
echo "$?"
docker compose run --rm -T dev dotnet run --project Sonda -- tls ok
echo "$?"
```

| Situação | Sinal na bancada | Retorno |
| --- | --- | --- |
| Raiz privada ausente | `RemoteCertificateChainErrors` | 22 |
| Nome divergente | `RemoteCertificateNameMismatch` | 21 |
| Confiança e nome corretos | `TLS aceito Tls13 ALPN=h2` | 0 |

O código 22 agrupa outros erros da política também. Registre sempre as flags. Outra instalação pode negociar outra versão. Nenhum pedido HTTP foi enviado nesta prova. A negociação de `h2` indica qual protocolo poderíamos falar em seguida.

**Em `m`, substitua**

```bash
  help) echo "build | up | logs | tela | curl | dotnet | shell | down | pontas | dns | eco | tcp" ;;
```

**Por**

```bash
  help) echo "build | up | logs | tela | curl | dotnet | shell | down | pontas | dns | eco | tcp | tls" ;;
  tls) dev dotnet run --project Sonda -- tls "$@" ;;
```

```bash
# Máquina A
./m tls cadeia
./m tls nome
./m tls ok
./m tela
```

A tela continua funcionando em HTTP na rota original. O terceiro comando confirma a recuperação do TLS. São garantias separadas. Se a falha de Lia for de nome, instale o certificado correto para o site ou corrija um link incorreto. Se for de cadeia, investigue emissor, intermediárias e confiança antes de tocar no cliente.

## Que certificado pediria para a loja?

1. Em uma cópia isolada, retire só a entrada SAN de `feira.test` e recrie o serviço. Preveja o resultado do modo `ok`. Restaure a entrada e repita.
2. Uma rede escolar quer usar o mesmo certificado em `boletim.escola.test` e `matricula.escola.test`. A autoridade é legítima. Que evidências você pediria antes de aprovar a troca? Quando preferiria certificados separados?

### Depois da tentativa

O modo `ok` espera `feira.test`. Mesmo que o nome comum ainda mencione esse endereço, a lista SAN restante autoriza apenas `feira`. Procure o erro 21. A restauração seguida de `./m up` e `./m tls ok` deve recuperar a negociação.

Para a escola, verifique cada nome no SAN, cadeia entregue, uso de servidor, datas e controle da chave. Teste as duas negociações e um nome alheio que deve falhar. Uma única chave simplifica a renovação conjunta e amplia o impacto de um vazamento. Equipes com ciclos de acesso diferentes têm um argumento forte para separar as chaves.

[Voltar ao sumário](Sum%C3%A1rio.md)
