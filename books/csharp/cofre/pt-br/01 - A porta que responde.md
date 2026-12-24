# 1. A porta que responde

Ana trabalha no balcão de uma cooperativa. Cada pessoa entrega uma pequena declaração de recebimento. Antes de sair, ela pergunta se a colega da outra mesa consegue abrir seu recibo. O painel verde da operação diz que o serviço está de pé. Qual parte da pergunta de Ana esse painel responde?

Guarde sua resposta. Vamos acender uma luz verde verdadeira e descobrir exatamente quão pouco sabemos depois disso.

## Desenhe antes de instalar

Em uma folha, escreva quatro nomes, cliente, API, banco e depósito. Desenhe só três ligações. Ligue o cliente à API, a API ao banco e a API ao depósito. Sempre que um dado atravessar uma linha, pergunte quem o escolheu e quem vai acreditar nele.

| Dado | Quem oferece | Quem pode decidir |
| --- | --- | --- |
| Título do recibo | Pessoa no balcão | A API verifica forma e tamanho |
| Nome da dona | Sessão reconhecida | A API associa o nome ao registro |
| Endereço de leitura | Qualquer pessoa que recebeu uma cópia | O banco restringe a busca à dona |
| Chave do objeto | Aplicação | O depósito atende a aplicação por um canal privado |

Uma ameaça tem uma história. Alguém legítimo recebe um endereço errado, a API confunde conhecimento do endereço com permissão e uma declaração muda de mãos. A propriedade que queremos preservar é precisa. Uma leitura bem-sucedida exige que a pessoa reconhecida seja a dona do registro. Compartilhamento ainda está fora do contrato.

Usaremos a [lista de riscos de APIs da OWASP](https://api-security.owasp.org/editions/2023/en/0x11-t10/) para encontrar perguntas. API1 trata do objeto, API3 das propriedades, API4 dos recursos e API7 de requisições disparadas pelo servidor. O [ASVS 5](https://asvs.owasp.org/downloads/) ajuda a converter perguntas em verificações. Vamos selecionar controles de sessão, autorização, conteúdo, criptografia e registro. Cobrir algumas histórias não certifica conformidade.

## Monte a bancada

Para escrever o laboratório sem baixar o pacote do estudante, siga a [montagem a partir de uma pasta vazia](Montagem%20A%20-%20O%20recibo%20e%20a%20oficina.md). Depois de salvar a primeira etapa, retome em “Abra `compose.yaml`”, já dentro de `cofre/`. A extração abaixo é a alternativa pronta.

Crie uma pasta vazia e salve nela o [pacote do estudante](arquivos/cofre.tar.gz) como `cofre.tar.gz`. No Bash dessa pasta, confira Docker e Compose. Em Linux, a montagem usa seu identificador para que você possa editar o que sair do contêiner. No Windows use o Bash do WSL integrado ao Docker.

```bash
docker version
docker compose version
docker run --rm --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/entrada" -w /entrada mcr.microsoft.com/dotnet/sdk:10.0.405 \
  tar xzf cofre.tar.gz
cd cofre
```

`run` cria o contêiner, `--rm` o recolhe ao sair e `--network none` dispensa rede durante a extração. A imagem pode precisar ser baixada primeiro. `-v` projeta sua pasta e `-w` escolhe onde abrir o pacote. O arquivo traz aulas incrementais. Em cada pasta numerada, arquivos de mesmo nome substituem os anteriores. O `Program.cs` de cada etapa é completo. Pare na pasta do capítulo. Na montagem manual, os blocos no fim de cada capítulo fazem o papel da segunda cópia.

Abra `compose.yaml`. A rede interna não publica portas. A API escuta em 7443 no endereço de retorno do próprio contêiner. O cliente vive ali também. Duas bancadas em projetos distintos podem usar essa porta. PostgreSQL e o simulador já sobem por conveniência, mas só participam das provas a partir das aulas 5 e 6. Se a construção parar no download, verifique a saída do Docker e a rede antes de examinar C#.

```bash
export COMPOSE_PROJECT_NAME=cofre_estudo_01
docker compose build dev s3
docker compose run --rm -T dev dotnet --version
docker compose run --rm -T dev bash montar 01 aula
```

Use um nome próprio livre e repita o `export` em cada terminal. `build` baixa as dependências e deixa os pacotes no cache da imagem. `dev` usa o SDK como usuário `app`. `-T` dispensa terminal interativo. Espere `10.0.405` e uma linha iniciada com `OK 01`. Você acabou de fazer uma chamada HTTPS a um servidor Kestrel real, antes de escrever qualquer regra de negócio.

## O que o verde significa

Em `aulas/01/Program.cs`, encontre este recorte.

```csharp
app.MapGet("/pronto", () => Results.NoContent());
await app.StartAsync();
```

Depois da partida, `Http` compara o status com 204, sucesso sem conteúdo. Em `Base.cs` o certificado de uma hora inclui o endereço local. O cliente aceita aquele certificado específico mesmo sem uma raiz pública. Outras identidades ficam fora da comparação. Não transporte essa exceção para um cliente real. Ali a cadeia confiável e o nome do serviço devem ser validados. O servidor para no fim do ensaio. Não espere poder abri-lo do navegador.

O verde prova que cliente e rota se encontraram. O processo pode estar vivo com a política de acesso totalmente errada. Separar essa prova pequena permite localizar um erro de transporte sem misturá-lo a uma recusa de acesso.

## Construa sua própria versão

Se partiu da pasta vazia, você já tem sua própria versão. Continue em `cofre/` e use os blocos do fim de cada capítulo para conferir a etapa. A segunda pasta a seguir é opcional.

Se escolheu o pacote, reserve a pasta extraída para as comparações e crie uma segunda árvore de trabalho ao lado dela. Dentro de `cofre`, crie a pasta vazia com `mkdir ../minha-versao`. Em seguida use o contêiner para copiar a base e o primeiro programa. Assim, seu editor lida apenas com a etapa em que você está trabalhando.

```bash
docker run --rm --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/guia:ro" -v "$PWD/../minha-versao:/destino" \
  -w /guia mcr.microsoft.com/dotnet/sdk:10.0.405 bash -ec '
    cp -r LICENSE-CODE.txt .dockerignore Dockerfile Cofre.csproj packages.lock.json compose.yaml m montar validar s3 /destino/
    mkdir -p /destino/aulas
    cp -r aulas/01 /destino/aulas/
  '
```

Se você criou a cópia do pacote, entre com `cd ../minha-versao` e use outro nome livre com `export COMPOSE_PROJECT_NAME=cofre_autoria_01`. Refaça a construção dos serviços e a chamada anterior.

**Nos dois percursos**, continue na sua pasta de trabalho. Quando uma aula nova começar, monte só a próxima pasta numerada com os blocos da página ou copie essa pasta do pacote, preservando as que já escreveu. Leia primeiro a tarefa de oficina. Substitua o trecho proposto pela sua solução e só depois compare com o gabarito. Para repetir uma experiência, desfaça as mudanças nos arquivos que você alterou. Se editou uma etapa anterior, lembre-se de restaurá-la também. Na aula 4, por exemplo, a regra de JSON está em `aulas/01/Base.cs`.

O montador percorre as pastas até a indicada e sobrepõe o programa principal. Uma mudança que você fez no `Program.cs` anterior precisa ser portada explicitamente para o seguinte se desejar conservá-la. Já `Base.cs` continua ativo nas etapas posteriores. O `packages.lock.json` fixa versões e hashes do NuGet para que duas montagens usem o mesmo conjunto de bibliotecas. Uma troca intencional de dependência pede gerar e revisar outro arquivo de bloqueio. O perfil `entrega` exige as dez etapas.

## Escreva seu primeiro atalho

Primeiro veja a forma interativa. Use `exit` para sair.

```bash
docker compose run --rm dev bash
```

Construa em `m-local` esta primeira versão completa. Compare depois com `m`, a versão ampliada já incluída.

```bash
#!/usr/bin/env bash
set -euo pipefail
case "${1:-help}" in
  help) echo "aula NN | erro NN | shell | dotnet ARG..." ;;
  aula|erro) exec docker compose run --rm -T dev bash montar "$2" "$1" ;;
  shell) exec docker compose run --rm dev bash ;;
  dotnet) shift; exec docker compose run --rm -T dev dotnet "$@" ;;
  *) exit 2 ;;
esac
```

`shift` consome o nome do atalho. `"$@"` preserva os argumentos restantes, inclusive espaços. `exec` entrega ao chamador a saída e o código do processo. Confira com `chmod +x m-local m`, `./m-local dotnet --version` e `./m help`. Em uma instalação que impede executáveis na pasta, use `bash m`.

```bash
docker compose run --rm -T dev bash montar 01 aula
```

O atalho que você escreveu, `./m-local aula 01`, executa a mesma prova. Compare com `./m aula 01` da bancada. Mantenha `m-local` como exercício separado dos 38 arquivos do laboratório. Procure `OK 01 · TLS local e pulso 204` e saída zero.

Agora mude uma peça na cópia temporária, sem editar os originais. O arquivo `defeito` troca 204 por 200. Ambos indicam sucesso em HTTP. Nosso contrato é mais específico.

```bash
docker compose run --rm -T dev bash montar 01 erro
echo "$?"
```

A forma curta é `./m erro 01`. Procure `regra pulso esperado 204 obtido 200` e saída 42. Uma falha de construção não satisfaz essa previsão. Repita `./m aula 01`. O montador volta a copiar os originais para um diretório novo.

## Pare sem perder a bancada

`docker compose down`, ou `./m parar`, encerra os serviços e mantém os volumes do banco, da senha e das chaves. Os registros de teste são removidos ao fim de cada execução normal. O simulador guarda objetos em memória. Voltar com `./m aula 01` recria os serviços. Para investigar, `./m shell`, `bash montar 01`, `cd /tmp/cofre` e `dotnet run --no-restore` deixam o código montado à vista. Edite os originais no host e abra outra execução para recarregar. A montagem de origem é somente leitura para o contêiner.

**Descarte opcional.** Confira o projeto com `docker compose ps` antes de escolher `docker compose down --volumes` ou `./m descartar`. Isso elimina inclusive as chaves daquele projeto. Reserve o descarte para o fim.

## Sua vez

Imagine o serviço de emissão de diplomas. Ele responde 204. Que comparação mostraria se o endereço do diploma basta para imprimi-lo? Dê uma resposta antes de seguir.

**Comentário.** Entregue o mesmo endereço a duas pessoas reconhecidas e mude só quem pede. Uma precisa conseguir ler o próprio diploma. A outra deve ser recusada. Se ambas forem recusadas, ainda pode haver apenas uma impressora quebrada. Esse par será nossa referência quando chegarmos ao recibo.

## Arquivos da etapa

A aplicação continua de pé com uma resposta 200. Por que o cliente que esperava 204 deve acusar a troca? Siga a mesma rota do registro ao teste.

Guarde estes arquivos em `aulas/01/`. O arquivo `defeito` é entrada de `montar`. Não o execute contra os originais.

### Arquivo `aulas/01/Base.cs`

```csharp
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
```

### Arquivo `aulas/01/Program.cs`

```csharp
using static Checar;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.RateLimiting;

using var lab = new Laboratorio();
var builder = lab.Config;

await using var app = builder.Build();

app.MapGet("/pronto", () => Results.NoContent());

await app.StartAsync();
try
{
    using var ana = lab.Cliente();
    using var bia = lab.Cliente();
    await Http(ana, "GET", "/pronto", 204, "pulso");

    Console.WriteLine("OK 01 · TLS local e pulso 204");
}
catch (InvalidOperationException e) when (e.Message.StartsWith("regra "))
{
    Console.Error.WriteLine(e.Message);
    return 42;
}
finally { await app.StopAsync(); }
return 0;
```

### Arquivo `aulas/01/defeito`

```bash
sed -i 's/Results.NoContent()/Results.Ok()/' "$1/Program.cs"
```

---

[Sumário](Sum%C3%A1rio.md) · [Quem voltou com o cookie](02%20-%20Quem%20voltou%20com%20o%20cookie.md)
