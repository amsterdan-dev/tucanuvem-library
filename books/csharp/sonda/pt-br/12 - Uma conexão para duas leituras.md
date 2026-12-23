# 12. Uma conexão para duas leituras

Na mudança de endereço do capítulo 3, o resolvedor já retornava o servidor novo. Uma aplicação continuava enviando pedidos ao antigo. Reiniciar o cliente parecia curar o problema. Antes de suspeitar do DNS, pergunte quando foi a última vez que aquele cliente precisou de um endereço.

O catálogo cresceu. A página quer título e disponibilidade ao mesmo tempo. Se as duas respostas chegarem rapidamente, isso basta para afirmar que compartilharam a conexão? Vamos construir uma prova que não dependa da velocidade do seu computador.

## O que temos em mãos depois de ler o corpo?

Uma conexão HTTP/1.1 pode continuar aberta depois de uma resposta delimitada corretamente. No capítulo 7 pedimos fechamento explícito para simplificar a leitura. Em uso normal, o manipulador do `HttpClient` guarda conexões disponíveis em um conjunto chamado *pool*. Quando outro pedido compatível chega, o cliente pode usar uma delas. Consumir ou liberar o corpo é parte da disciplina para administrar esse recurso.

A existência de um pool não significa que haverá só uma conexão. Várias chamadas simultâneas podem exigir conexões distintas. Uma conexão parada pode expirar ou ser encerrada pelo servidor. O identificador da conexão no Kestrel e o identificador do pedido respondem a perguntas diferentes. Vamos recolher ambos.

| Situação | Conexões que esperamos observar no ensaio |
| --- | --- |
| Dois GETs completos, em sequência, HTTP/1.1 | Uma, se a primeira permanecer disponível |
| Mesmo teste com vida útil zero | Duas |
| Duas requisições sobrepostas em HTTP/2 depois de aquecer o canal | Uma com dois fluxos |

## Faça o servidor esperar a segunda chamada

No projeto do capítulo 11, crie uma rota que pode esperar outra visita ao mesmo grupo. O nome do grupo é novo por par. O contrato do experimento admite exatamente dois participantes. Evite reaproveitar a mesma chave em outro teste.

**Arquivo `Feira/Encontro.cs`**

```csharp
using System.Collections.Concurrent;

static class Encontro
{
    private sealed class Par
    {
        public int Chegadas;
        public TaskCompletionSource Pronto = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    public static void Mapear(WebApplication app)
    {
        var pares = new ConcurrentDictionary<Guid, Par>();
        app.MapGet("/transporte", async (HttpContext ctx, Guid? grupo) =>
        {
            if (grupo is Guid chave)
            {
                var par = pares.GetOrAdd(chave, _ => new());
                if (Interlocked.Increment(ref par.Chegadas) == 2)
                    par.Pronto.TrySetResult();
                try
                {
                    await par.Pronto.Task.WaitAsync(TimeSpan.FromSeconds(5), ctx.RequestAborted);
                }
                catch (TimeoutException) { return Results.StatusCode(409); }
                finally { pares.TryRemove(chave, out _); }
            }
            return Results.Ok(new
            {
                conexao = ctx.Connection.Id,
                protocolo = ctx.Request.Protocol,
                pedido = ctx.TraceIdentifier
            });
        });
    }
}
```

`GetOrAdd` dá aos dois participantes a mesma instância de `Par`. `Interlocked.Increment` torna a contagem uma operação atômica. Quando a segunda visita entra, `TrySetResult` libera a primeira. Se apenas uma chegar, ela espera no máximo cinco segundos e devolve 409 neste laboratório. `RunContinuationsAsynchronously` impede que a sinalização precise executar as continuações de quem esperava na mesma pilha. A remoção no `finally` evita reter grupos concluídos.

Imagine duas chamadas que só começam uma depois da outra. A primeira ficará presa até o prazo. Agora imagine duas conexões diferentes. Ambas chegarão e o encontro será liberado, mas os identificadores serão diferentes. **Só o encontro e a identidade em conjunto demonstram a sobreposição na mesma conexão.**

**Em `Feira/Program.cs`, substitua**

```csharp
app.Run();
```

**Por**

```csharp
Encontro.Mapear(app);

app.Run();
```

## Peça uma versão exata

A política `RequestVersionExact` torna uma negociação incompatível um erro visível. Aceitar uma versão inferior automaticamente seria razoável para um navegador que precisa abrir a feira. Seria enganoso em uma prova que promete demonstrar HTTP/2. Reaproveitamos o escopo de confiança do capítulo 6.

**Arquivo `Sonda/Versoes.cs`**

```csharp
using System.Net;
using System.Net.Http.Json;

static class Versoes
{
    private record Visita(string Conexao, string Protocolo, string Pedido);

    public static HttpClient Cliente(Version versao, bool renovar = false) =>
        new(new SocketsHttpHandler
        {
            UseProxy = false,
            AllowAutoRedirect = false,
            SslOptions = Canal.Opcoes("feira"),
            PooledConnectionLifetime = renovar ? TimeSpan.Zero : TimeSpan.FromMinutes(2)
        })
        {
            BaseAddress = new Uri("https://feira:8443"),
            DefaultRequestVersion = versao,
            DefaultVersionPolicy = HttpVersionPolicy.RequestVersionExact,
            Timeout = TimeSpan.FromSeconds(10)
        };

    private static async Task<Visita> Ver(HttpClient cliente, string rota = "/transporte")
    {
        using var r = await cliente.GetAsync(rota);
        r.EnsureSuccessStatusCode();
        var v = await r.Content.ReadFromJsonAsync<Visita>() ?? throw new InvalidDataException();
        string protocolo = r.Version == HttpVersion.Version20 ? "HTTP/2" : $"HTTP/{r.Version}";
        if (v.Protocolo != protocolo || string.IsNullOrWhiteSpace(v.Conexao) ||
            string.IsNullOrWhiteSpace(v.Pedido))
            throw new InvalidDataException("Confira o protocolo e os identificadores da visita.");
        Console.WriteLine($"{v.Protocolo} conexão={v.Conexao} pedido={v.Pedido}");
        return v;
    }

    public static async Task<int> Comparar()
    {
        using var um = Cliente(HttpVersion.Version11);
        var a = await Ver(um);
        var b = await Ver(um);
        if (a.Protocolo != "HTTP/1.1" || a.Conexao != b.Conexao || a.Pedido == b.Pedido)
            return 1;

        using var novo = Cliente(HttpVersion.Version11, true);
        var c = await Ver(novo);
        var d = await Ver(novo);
        if (c.Protocolo != "HTTP/1.1" || d.Protocolo != "HTTP/1.1" || c.Conexao == d.Conexao)
        {
            Console.Error.WriteLine("Esperava duas conexões distintas em HTTP/1.1");
            return 1;
        }

        using var dois = Cliente(HttpVersion.Version20);
        var anterior = await Ver(dois);
        using var isolada = await dois.GetAsync("/transporte?grupo=" + Guid.NewGuid());
        if (isolada.StatusCode != HttpStatusCode.Conflict)
        {
            Console.Error.WriteLine("O grupo com um único pedido deveria terminar em 409");
            return 1;
        }
        Console.WriteLine("Pedido isolado recebeu 409");
        string rota = "/transporte?grupo=" + Guid.NewGuid();
        var par = await Task.WhenAll(Ver(dois, rota), Ver(dois, rota));
        if (par.Any(v => v.Protocolo != "HTTP/2" || v.Conexao != anterior.Conexao)
            || par[0].Pedido == par[1].Pedido) return 1;
        Console.WriteLine("HTTP/1.1 reutilizado e renovado, HTTP/2 com dois pedidos em voo");
        return 0;
    }
}
```

`Ver` chama `GetAsync`. Com `AllowAutoRedirect = false`, uma resposta de redirecionamento fica visível ao cliente. No capítulo 14, isso evita atribuir ao endereço medido uma resposta obtida em outro destino. A leitura sem grupo prepara o canal de HTTP/2. Antes do par, fazemos uma chamada sozinha com uma chave exclusiva. A barreira deve esperar cinco segundos e devolver 409. Sem esse controle, um servidor que respondesse imediatamente também poderia apresentar a mesma conexão e dois identificadores distintos. Usamos uma nova chave para o par. As duas chamadas seguintes começam sem esperar o resultado uma da outra. `Task.WhenAll` aguarda as duas. A combinação com a barreira evita tirar conclusões de diferenças de alguns milissegundos.

**Em `Sonda/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: pontas | eco tcp | eco curto | eco udp");
Console.Error.WriteLine("     tcp feira | tcp recusada | tcp silencio | tcp fim | tcp pronta");
Console.Error.WriteLine("     tls cadeia | tls nome | tls ok");
Console.Error.WriteLine("     bytes corte | bytes ok");
```

**Por**

```csharp
if (args is ["versoes"])
    return await Versoes.Comparar();

Console.Error.WriteLine("Uso: pontas | eco tcp | eco curto | eco udp");
Console.Error.WriteLine("     tcp feira | tcp recusada | tcp silencio | tcp fim | tcp pronta");
Console.Error.WriteLine("     tls cadeia | tls nome | tls ok");
Console.Error.WriteLine("     bytes corte | bytes ok");
Console.Error.WriteLine("     versoes");
```

```bash
# Máquina A
./m up
docker compose run --rm -T dev dotnet run --project Sonda -- versoes
echo "$?"
```

A Sonda faz oito pedidos. Sete passam por `Ver` e imprimem os identificadores da conexão e do pedido. A chamada isolada, entre o aquecimento e o par de participantes, usa `GetAsync` diretamente e imprime `Pedido isolado recebeu 409`. Substitua os identificadores das conexões por letras em ordem de aparição. Em nosso ensaio o desenho ficou assim.

```text
1.1    A  pedido 1 → resposta → A  pedido 2
1.1    B  pedido 1 → resposta → C  pedido 1
2      D  aquecimento
       D  pedido isolado em outro grupo → 409 após cinco segundos
       D  pedido de um participante ─┐
       D  pedido do outro ───────────┴─ ambos liberados
```

Procure `HTTP/1.1 reutilizado e renovado, HTTP/2 com dois pedidos em voo` e retorno zero. Não interprete o formato interno das strings geradas pelo Kestrel. O teste compara identidades. Ele não calcula números de fluxo a partir de um trecho dessa string.

## O custo da reutilização

A [orientação sobre HttpClient](https://learn.microsoft.com/en-us/dotnet/fundamentals/networking/http/httpclient-guidelines#dns-behavior) explica que a resolução ocorre ao criar uma conexão. A vida útil no pool não acompanha automaticamente o TTL do DNS. O cliente da abertura pode continuar usando um canal aberto. Limpar o cache local de nomes não encerra esse canal.

Duas respostas sem identificador produziriam a mesma comparação que dois identificadores iguais. Antes de comparar, confira que a origem informou a conexão e o pedido e que o protocolo observado pelo cliente corresponde ao que o servidor declarou.

`PooledConnectionLifetime` limita por quanto tempo uma conexão pode continuar sendo reutilizada. Uma operação em curso pode terminar. O valor zero força a renovação neste teste. Escolhemos dois minutos no outro cliente para manter as conexões disponíveis durante a prova. Uma renovação frequente exige mais negociações, sockets e CPU. Uma janela longa prolonga o uso de destinos antigos. Compare a frequência de alterações de endereço, o tempo de convivência dos servidores e a latência de novas conexões. O teste observa renovação, sem simular uma mudança real de DNS durante uma requisição.

## Da linha de texto aos fluxos

No [HTTP/2](https://www.rfc-editor.org/rfc/rfc9113.html#section-5), os quadros binários identificam fluxos. Um quadro de dados de uma resposta pode aparecer entre quadros de outra. Campos são codificados com HPACK. Uma leitura continua tendo método, alvo e status, embora não se escreva uma linha HTTP/1.1 no fio. Todos esses fluxos compartilham o fluxo ordenado de bytes do TCP. Uma lacuna no transporte pode segurar dados de fluxos diferentes.

O [HTTP/3](https://www.rfc-editor.org/rfc/rfc9114.html) mapeia a semântica HTTP em [QUIC](https://www.rfc-editor.org/rfc/rfc9000.html), que usa datagramas UDP, integra TLS e fornece fluxos confiáveis. Uma perda em um fluxo não impõe a mesma ordenação a todos os demais. Continuam existindo recursos compartilhados, controle de congestionamento e possíveis dependências na compressão de cabeçalhos, agora QPACK. Os avisos UDP do capítulo 4 não tinham essas garantias por conta própria.

Interprete agora uma **captura de aplicação**, obtida em outro ensaio Docker com Caddy 2.11.9, loopback e certificado temporário. O primeiro trecho veio dos cabeçalhos que o curl recebeu da borda. O corpo mostra o protocolo observado pela origem, que foi configurada para ecoá-lo. O conteúdo 42 é fixo.

```text
HTTP/1.1 200 OK
Via: 3.0 Caddy

origem HTTP/3.0 GET /etiqueta 42
```

Isso seria impossível em uma única conversa direta. Aqui há dois trechos. O curl falou HTTP/1.1 com a borda e ela usou HTTP/3 para consultar a origem. A captura mostra o protocolo de cada trecho nesse ensaio separado com Caddy. As oito chamadas da Sonda ficaram na bancada com Kestrel. Estudá-la dispensa suporte local a QUIC na bancada principal.

### Reproduza os dois trechos no Docker

Crie o arquivo a seguir no projeto. A execução deste experimento é opcional e o primeiro build dele precisa de internet. O [proxy reverso do Caddy](https://caddyserver.com/docs/caddyfile/directives/reverse_proxy#the-http-transport) permite selecionar a versão 3 na direção da origem. Esse recurso é experimental. Fixamos a versão do Caddy e isolamos a prova para que uma limitação de QUIC não impeça o estudo do cliente .NET.

Antes de executar, trace duas setas. A primeira sai do curl e chega à porta 9080. A segunda sai da borda e chega à 9443. O mesmo processo faz os dois papéis em endereços distintos. Descubra qual das setas mudaria se trocássemos `versions 3` por `versions 1.1`.

Leia primeiro os dois comandos completos do Docker. O hífen no fim do `build` manda ler a receita pela entrada padrão. O Bash entrega as linhas até `IMAGEM`. A receita instala o curl e o OpenSSL pelo gerenciador de pacotes do Alpine e manda o Caddy gravar dados e configurações em `/tmp`. O argumento `-t` dá à imagem um nome que o segundo comando reutiliza. O `run` sobe um contêiner sem rede externa, com loopback e sem pasta compartilhada. O `-i` mantém a entrada aberta. Com `--entrypoint sh`, o contêiner inicia pelo interpretador `sh`, que, com `-s`, lê os comandos até `DOCKER`. A opção `-e` encerra a execução se uma etapa obrigatória falhar. As aspas nos delimitadores impedem que o Bash da máquina substitua as variáveis destinadas ao contêiner. Mantenha os delimitadores finais na primeira coluna.

**Arquivo `scripts/http3.sh`**

```bash
#!/usr/bin/env bash
# Máquina A, em um processo Bash próprio.
set -euo pipefail
docker build -t sonda-traco:2.11.9 - <<'IMAGEM'
FROM caddy:2.11.9-alpine
RUN apk add --no-cache openssl curl
ENV XDG_DATA_HOME=/tmp/dados XDG_CONFIG_HOME=/tmp/config HOME=/tmp
USER 1000:1000
IMAGEM
docker run --rm --network none -i --entrypoint sh sonda-traco:2.11.9 -es <<'DOCKER'
umask 077
cd /tmp
openssl req -x509 -newkey rsa:2048 -nodes -days 1 -subj /CN=127.0.0.1 \
  -addext 'subjectAltName=IP:127.0.0.1' -keyout folha.key -out folha.crt \
  2>emissao || { cat emissao >&2; exit 1; }
export SSL_CERT_FILE=/tmp/folha.crt
cat > Caddyfile <<'CADDY'
{
    admin off
    auto_https off
    servers {
        protocols h1 h2 h3
    }
}
https://127.0.0.1:9443 {
    bind 127.0.0.1
    tls /tmp/folha.crt /tmp/folha.key
    respond "origem {http.request.proto} {http.request.method} {http.request.uri} 42"
}
http://127.0.0.1:9080 {
    bind 127.0.0.1
    reverse_proxy https://127.0.0.1:9443 {
        transport http {
            versions 3
        }
    }
}
CADDY
caddy run --config /tmp/Caddyfile >log 2>&1 &
pid=$!
trap 'kill "$pid" 2>/dev/null || true' EXIT
curl --noproxy '*' --retry-connrefused --retry 4 --max-time 6 -fsSi \
  http://127.0.0.1:9080/etiqueta >resposta 2>cliente || {
    cat cliente log >&2
    exit 1
  }
grep -E '^(HTTP/|Via:|origem )' resposta
printf '\n'
grep -Fq 'HTTP/1.1 200 OK' resposta
grep -q '^origem HTTP/3[.]0 GET /etiqueta 42' resposta
DOCKER
```

O usuário 1000 grava em `/tmp`. `umask 077` restringe os novos arquivos ao dono. O OpenSSL emite um certificado local de um dia com o IP no SAN. A chave sem senha vive apenas no contêiner descartável. `SSL_CERT_FILE` indica ao cliente da borda em qual certificado confiar. O processo em segundo plano libera o terminal para o curl. Guardamos seu identificador em `pid` e agendamos o encerramento com `trap`. O curl pode tentar outra vez se chegar antes da inicialização do Caddy. Na falha final, o script exibe os diagnósticos.

```bash
# Máquina A
bash scripts/http3.sh
echo "$?"
```

Compare as três linhas com a captura. Os dois últimos filtros verificam a entrada e o relato da origem. Espere retorno zero. Na cópia de estudo, troque apenas `versions 3` por `versions 1.1` e repita. O cliente ainda recebe 200. A origem passa a relatar `HTTP/1.1` e o último filtro devolve 1. Restaure a linha e exija zero outra vez. Essa troca controlada ajuda a explicar por que conhecer o protocolo de um trecho não resolve o outro.

O atalho `versoes` continua executando o cliente da rede da feira. Já `http3` chama o Bash da máquina, pois ele próprio precisa iniciar o contêiner isolado. O Docker permanece fora dos contêineres de estudo.

**Em `m`, substitua**

```bash
  help) echo "build | up | logs | tela | curl | dotnet | shell | down | pontas | dns | eco | tcp | tls | bytes | metodos | contrato | proxy | cache" ;;
```

**Por**

```bash
  help) echo "build | up | logs | tela | curl | dotnet | shell | down | pontas | dns | eco | tcp | tls | bytes | metodos | contrato | proxy | cache | versoes | http3" ;;
  http3) exec bash scripts/http3.sh "$@" ;;
  versoes) dev dotnet run --project Sonda -- versoes "$@" ;;
```

```bash
# Máquina A
./m versoes
./m tls ok
# Se estiver repetindo o ensaio opcional
./m http3
```

## Desmonte a prova

1. Na cópia, troque `Task.WhenAll(Ver(dois, rota), Ver(dois, rota))` por `Task.FromResult(new[] { await Ver(dois, rota), await Ver(dois, rota) })`. O que impede a segunda chamada de chegar? Execute o modo `versoes`. O aviso `Pedido isolado recebeu 409` também aparece no ensaio saudável. Procure um segundo 409, desta vez em uma exceção, e confira a saída diferente de zero. Restaure a versão simultânea e confirme que o controle continua lá e a prova termina com sucesso.
2. Uma empresa quer desligar um provedor de imagens exatamente quando o TTL vencer. Que registros coletaria para testar essa decisão? Defenda uma janela de transição e um critério para estendê-la.

### Depois da tentativa

Os elementos do array são avaliados em ordem. O primeiro `await` aguarda resposta antes de iniciar o segundo pedido. A barreira vence e `EnsureSuccessStatusCode` recusa o 409. A recuperação exige novamente a chegada dos dois participantes. Mais núcleos de CPU não alterariam essa dependência.

Na empresa, registre o instante da resolução, os IPs usados nas conexões novas, a idade das conexões abertas e as últimas leituras no servidor antigo. Mantenha os destinos em paralelo enquanto ainda houver tráfego válido para o anterior. Um TTL expirado é só uma parte da evidência.

E se soubermos que o navegador chegou ao servidor certo, recebeu o corpo certo e ainda assim não conseguiu mostrá-lo?

[Voltar ao sumário](Sum%C3%A1rio.md)
