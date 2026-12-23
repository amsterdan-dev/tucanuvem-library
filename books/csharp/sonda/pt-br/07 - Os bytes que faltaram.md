# 7. Os bytes que faltaram

A gráfica passou a baixar o título de cada etiqueta por HTTPS. O relatório diz 200 OK. A impressora só recebeu um A. Na primeira parte, consertamos um leitor que parava cedo demais. Agora há outra possibilidade. E se o remetente tivesse prometido seis bytes e fechado a conexão depois de enviar um?

Escreva o menor conjunto de evidências que separaria essas falhas. Contar caracteres na tela pode enganar. Para começar, recupere a sequência em UTF-8 de **Ação**.

## A carta que vamos entregar ao TLS

Vamos usar HTTP/1.1 pelo canal confiável do capítulo 6. Uma vantagem didática dessa versão é que podemos ler a linha inicial e os campos como texto. O desenho mostra o conteúdo antes da proteção pelo TLS. O símbolo ↵ marca um par de bytes, CR seguido de LF, escritos em C# como `\r\n`.

```text
GET /etiqueta HTTP/1.1↵
Host: feira:8443↵
Connection: close↵
↵
```

1. A linha inicial pede uma leitura por GET, indica o alvo e a versão. Em uma conexão direta usamos o caminho e, se existir, a consulta.
2. `Host` identifica a autoridade. Um servidor que atende vários sites precisa distinguir pedidos destinados ao mesmo IP. O SNI ajudou na negociação anterior. Agora é o HTTP que recebe a autoridade.
3. `Connection: close` pede o fechamento após essa troca. Abrir uma conexão por etiqueta custa caro. Aqui queremos uma única resposta e um fim observável.
4. A linha vazia encerra a seção de cabeçalhos. O servidor que ainda aguarda essa linha pode parecer travado enquanto o cliente espera a resposta.

Nesta resposta de exemplo, a primeira linha contém a versão, o status e uma frase para leitura humana. Decida pelo número. O texto da frase pode variar.

```text
HTTP/1.1 200 OK
Content-Type: text/plain; charset=utf-8
Content-Length: 6

Ação
```

`Content-Type` informa como interpretar a representação. `Content-Length` informa um número de octetos. Um octeto tem oito bits. Em UTF-8, A e o ocupam um octeto cada. O ç e o ã ocupam dois cada. A string em C# tem quatro unidades UTF-16 neste exemplo. Nem mesmo essa última medida coincide sempre com o número de símbolos percebidos pelo leitor.

## Um servidor normal e um remetente defeituoso

Retome o projeto do capítulo 6. Acrescente uma rota que conhece a representação inteira antes de enviar o primeiro byte. O Kestrel pode calcular seu comprimento.

**Em `Feira/Program.cs`, substitua**

```csharp
app.Run();
```

**Por**

```csharp
app.MapGet("/etiqueta", () => Results.Text("Ação"));

app.Run();
```

No console, `Medir` escreve uma única requisição de formato conhecido. Escolhemos apenas HTTP/1.1 no ALPN. `Connection: close` nos permite ler até o fim, com proteção de tamanho e prazo. Na segunda chamada, `HttpClient` processa o protocolo. As duas requisições são independentes. A comparação é significativa porque a rota devolve um valor fixo.

Já `Interromper` cria uma origem HTTP em loopback sem TLS. O objetivo é isolar o enquadramento HTTP. Ela lê o pedido até a linha vazia, devolve um cabeçalho válido e fecha o envio após um único byte. Esse servidor só recebe o pedido produzido pelo próprio ensaio.

**Arquivo `Sonda/Bytes.cs`**

```csharp
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Text;

static class Bytes
{
    public static async Task<int> Medir(bool truncar)
    {
        using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        var ct = prazo.Token;
        if (truncar) return await Interromper(ct);

        using var tcp = new TcpClient();
        await tcp.ConnectAsync("feira", 8443, ct);
        using var tls = new SslStream(tcp.GetStream());
        var opcoes = Canal.Opcoes("feira");
        opcoes.ApplicationProtocols = [SslApplicationProtocol.Http11];
        await tls.AuthenticateAsClientAsync(opcoes, ct);
        var pedido = "GET /etiqueta HTTP/1.1\r\nHost: feira:8443\r\nConnection: close\r\n\r\n";
        await tls.WriteAsync(Encoding.ASCII.GetBytes(pedido), ct);
        using var dados = new MemoryStream();
        var buffer = new byte[256];
        int n;
        while ((n = await tls.ReadAsync(buffer, ct)) > 0)
        {
            if (dados.Length + n > 4096) throw new InvalidDataException("Resposta grande");
            dados.Write(buffer, 0, n);
        }
        var resposta = Encoding.UTF8.GetString(dados.ToArray());
        Console.WriteLine(pedido + resposta);
        using var http = new HttpClient(new SocketsHttpHandler
        {
            UseProxy = false, SslOptions = Canal.Opcoes("feira")
        });
        var corpo = await http.GetStringAsync("https://feira:8443/etiqueta", ct);
        int tamanho = Encoding.UTF8.GetByteCount(corpo);
        Console.WriteLine($"{corpo.Length} unidades UTF-16, {tamanho} bytes");
        return corpo == "Ação" && resposta.StartsWith("HTTP/1.1 200 ") &&
            resposta.Contains($"\r\nContent-Length: {tamanho}\r\n") &&
            resposta.EndsWith("\r\n\r\n" + corpo, StringComparison.Ordinal) ? 0 : 1;
    }

    static async Task<int> Interromper(CancellationToken ct)
    {
        using var origem = new TcpListener(IPAddress.Loopback, 0);
        origem.Start();
        using var http = new HttpClient(new HttpClientHandler { UseProxy = false });
        var chamada = http.GetAsync($"http://{origem.LocalEndpoint}/",
            HttpCompletionOption.ResponseHeadersRead, ct);
        using var par = await origem.AcceptTcpClientAsync(ct);
        var canal = par.GetStream();
        using var leitor = new StreamReader(canal);
        while (await leitor.ReadLineAsync(ct) is { Length: > 0 }) { }
        await canal.WriteAsync("HTTP/1.1 200 OK\r\nContent-Length: 6\r\n\r\nA"u8.ToArray(), ct);
        par.Client.Shutdown(SocketShutdown.Send);
        using var resposta = await chamada;
        resposta.EnsureSuccessStatusCode();
        Console.WriteLine("Cabeçalhos 200 recebidos");
        try
        {
            await resposta.Content.ReadAsByteArrayAsync(ct);
            return 1;
        }
        catch (HttpRequestException e) when
            (e.InnerException is HttpIOException { HttpRequestError: HttpRequestError.ResponseEnded })
        {
            Console.Error.WriteLine("Corpo interrompido após 200");
            return 23;
        }
    }
}
```

`ResponseHeadersRead` permite ao cliente voltar do `GetAsync` quando os cabeçalhos estão disponíveis. É o ponto em que um painel apressado registraria sucesso. `EnsureSuccessStatusCode` aprova o status. Só a leitura do conteúdo encontra o fim inesperado. O filtro da exceção exige `ResponseEnded`. Uma falha de DNS não satisfaz a prova.

O prazo explícito acompanha a leitura do corpo porque, com essa opção de conclusão, o [timeout da operação HTTP](https://learn.microsoft.com/en-us/dotnet/api/system.net.http.httpcompletionoption?view=net-10.0) não cobre sozinho todo o trabalho posterior. O exercício usa um corpo pequeno. Em um download grande seria melhor processar o fluxo em partes e só promover o arquivo temporário após validar sua integridade.

**Em `Sonda/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: pontas | eco tcp | eco curto | eco udp");
Console.Error.WriteLine("     tcp feira | tcp recusada | tcp silencio | tcp fim | tcp pronta");
Console.Error.WriteLine("     tls cadeia | tls nome | tls ok");
```

**Por**

```csharp
if (args is ["bytes", "ok" or "corte"])
    return await Bytes.Medir(args[1] == "corte");

Console.Error.WriteLine("Uso: pontas | eco tcp | eco curto | eco udp");
Console.Error.WriteLine("     tcp feira | tcp recusada | tcp silencio | tcp fim | tcp pronta");
Console.Error.WriteLine("     tls cadeia | tls nome | tls ok");
Console.Error.WriteLine("     bytes corte | bytes ok");
```

```bash
# Máquina A
./m up
docker compose run --rm -T dev dotnet run --project Sonda -- bytes corte
echo "$?"
docker compose run --rm -T dev dotnet run --project Sonda -- bytes ok
echo "$?"
```

Procure `Cabeçalhos 200 recebidos`, `Corpo interrompido após 200` e o retorno 23. No caminho saudável, encontre a linha `GET /etiqueta HTTP/1.1`, o cabeçalho de comprimento, uma linha vazia e o título. O resultado final deve dizer `4 unidades UTF-16, 6 bytes` e sair com zero. Se o cliente receber 404 na feira, confirme que o novo código foi carregado e examine `./m logs`.

## Quando parar de ler

A [seção 6.3 da RFC 9112](https://www.rfc-editor.org/rfc/rfc9112.html#section-6.3) define uma ordem de decisões. Três exemplos explicam por que o primeiro leitor não pode virar uma biblioteca HTTP.

| Resposta | Como encontrar o fim |
| --- | --- |
| HEAD ou status 204 ou 304 | Termine após os cabeçalhos, mesmo que haja metadados da representação |
| Corpo com `Content-Length: 6` válido, sem codificação de transferência | Leia exatamente seis octetos. Fechar antes disso deixa uma mensagem incompleta |
| HTTP/1.1 com transferência final `chunked` | Leia o tamanho hexadecimal de cada parte e seus dados. A parte de tamanho zero inicia o término, que ainda pode incluir campos finais |

Em algumas respostas sem tamanho explícito o fechamento delimita o corpo. Aí é difícil separar um fechamento legítimo de uma interrupção. O código manual presume cabeçalhos e texto conhecidos, uma resposta curta e fechamento combinado. Entregue os casos gerais ao `HttpClient`. A [regra de mensagens incompletas](https://www.rfc-editor.org/rfc/rfc9112.html#section-8) é especialmente importante antes de guardar uma representação para reutilização.

**Em `m`, substitua**

```bash
  help) echo "build | up | logs | tela | curl | dotnet | shell | down | pontas | dns | eco | tcp | tls" ;;
```

**Por**

```bash
  help) echo "build | up | logs | tela | curl | dotnet | shell | down | pontas | dns | eco | tcp | tls | bytes" ;;
  bytes) dev dotnet run --project Sonda -- bytes "$@" ;;
```

```bash
# Máquina A
./m bytes corte
echo "$?"
./m bytes ok
```

Volte à gráfica. Se o emissor entregou seis bytes e o cliente leu apenas dois, a correção está no laço de leitura. Se o cliente tentou ler os seis e encontrou fim após um, aumentar o buffer não pode recuperar os cinco que faltam. Preserve o erro e descarte a etiqueta parcial.

## Antes da próxima impressão

1. Em uma cópia, ajuste o comprimento da resposta defeituosa para um. O que acontece com o retorno 23? O texto fica correto? Restaure seis e repita.
2. Um serviço entrega um PDF do tamanho declarado, mas o arquivo veio de outra edição do livro. Que verificação adicional permitiria aceitar ou rejeitar o download?

### Depois da tentativa

Com um byte declarado e um entregue, o enquadramento fica íntegro. A prova negativa passa a devolver 1 porque esperava detectar uma interrupção. Ainda falta validar o conteúdo pretendido. Para o PDF, compare o identificador da edição e um resumo criptográfico obtido de um manifesto confiável. Comparar apenas o tamanho deixaria passar dois arquivos diferentes de mesmo comprimento.

Se uma resposta se perder, é tentador pedir de novo. Para uma etiqueta consultada por GET isso costuma fazer sentido. E para inscrever uma pessoa na lista de interesse?

[Voltar ao sumário](Sum%C3%A1rio.md)
