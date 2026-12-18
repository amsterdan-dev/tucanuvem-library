# 4. Uma leitura não é uma mensagem

A primeira etiqueta saiu da impressora com a letra A seguida de um símbolo estranho. O catálogo mandou a palavra **Ação** e o número **42** em uma única escrita. A impressora leu uma vez e mandou imprimir. O fornecedor garante que usa TCP, que entrega os bytes em ordem.

Se nada se perdeu na rede, de onde veio a etiqueta incompleta? Pense numa correção antes de ver os bytes. Aumentar o espaço de leitura para 4 KB resolveria para sempre?

## Escolha a unidade certa

Nas aulas anteriores, o curl, o navegador e o `HttpClient` interpretavam as regras de HTTP. Agora vamos descer uma camada. Um processo enviará dados e outro papel, o de servidor de eco, devolverá o que entendeu. Vamos colocar cliente e servidor dentro do mesmo programa, em sockets diferentes. O tráfego atravessa o sistema operacional pelo loopback. Isso remove DNS, portas publicadas e HTTP do experimento.

O [TCP](https://www.rfc-editor.org/rfc/rfc9293.html#section-2.2) fornece um fluxo ordenado de bytes entre duas pontas. Ele numera posições no fluxo, recebe confirmações e pode retransmitir dados perdidos. O receptor organiza os bytes na ordem correta. Se a conexão falhar de modo irrecuperável, a aplicação ainda pode terminar com erro. Uma confirmação do transporte não atesta que a impressora concluiu o trabalho.

**Uma escrita do remetente não delimita uma leitura do destinatário.** O sistema pode disponibilizar parte do que foi enviado ou reunir bytes de escritas distintas. Precisamos de uma regra de aplicação que determine onde termina cada unidade de informação. Essa regra se chama enquadramento.

Para etiquetas curtas, combinamos uma linha por campo. A quebra LF, representada por `\n`, ocupa o byte hexadecimal `0A`. Limitamos o conteúdo a 64 bytes por linha. O limite evita acumular indefinidamente se o remetente esquecer o separador. Veja os dados na codificação UTF-8, em que uma letra pode ocupar mais de um byte.

```text
A    ç     ã    o   LF  4   2   LF
41  C3 A7 C3 A3 6F  0A  34  32  0A
```

Imagine agora que só caibam dois bytes por leitura. Cubra as próximas linhas e simule uma leitura de cada vez.

| Bytes recebidos | Estado que o leitor deve conservar |
| --- | --- |
| `41 C3` | Um A e o início de outro caractere |
| `A7 C3` | O ç se completou, o próximo caractere começou |
| `A3 6F` | Todos os caracteres da primeira linha, ainda sem delimitador |
| `0A 34` | Primeira linha completa e início do número |
| `32 0A` | Segunda linha completa |

Tratar cada pedaço como uma string independente quebraria o ç na primeira linha. Guardaremos bytes até o LF. Esse valor não pode estar escondido entre os bytes de uma sequência UTF-8 multibyte válida. Se quisermos aceitar quebras de linha dentro do campo, será preciso definir escape ou outra forma de enquadramento.

## Construa o receptor e conserve o erro para comparação

Na raiz do capítulo 3, adicione a classe abaixo. `IPAddress.Loopback` mantém o serviço local e a porta zero pede uma porta disponível ao sistema. Depois de `Start`, `LocalEndpoint` revela qual foi escolhida. O sistema pode completar a conexão e deixá-la na fila até o código chamar `AcceptTcpClientAsync`.

O laboratório envia dez bytes. Conseguimos escrevê-los antes de começar a receber sem esgotar os buffers locais. Para volumes grandes ou um diálogo de duração indefinida, programe leitura e escrita de acordo com o protocolo. Duas partes que tentam terminar um envio enorme antes de ler podem bloquear uma à outra.

**Arquivo `Sonda/Fluxo.cs`**

```csharp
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
```

Percorra o laço com o par `0A34`. Ao ver 10 em decimal, ele decodifica o que estava pendente e esvazia a lista. O `for` ainda precisa guardar `34` para o campo seguinte. Um `return` no primeiro delimitador perderia justamente esse byte. `UTF8Encoding(false, true)` pede codificação sem preâmbulo e tratamento estrito de sequências inválidas.

Observe outros três detalhes.

- O [resultado de ReadAsync](https://learn.microsoft.com/en-us/dotnet/api/system.net.sockets.networkstream.readasync?view=net-10.0) é a quantidade de bytes efetivamente copiada. Iterar até `bloco.Length` poderia incluir um byte da rodada anterior. Com o buffer não vazio deste exemplo, zero sinaliza fim do fluxo recebido após fechamento ordenado.
- [Shutdown com Send](https://learn.microsoft.com/en-us/dotnet/api/system.net.sockets.socket.shutdown?view=net-10.0) encerra o envio naquela direção. O cliente ainda lê o eco. Se o cliente esperasse o eco sem sinalizar o fim e o servidor esperasse o fim para responder, ambos ficariam parados até o prazo.
- Na volta sabemos exatamente quantos bytes queremos. `ReadExactlyAsync` reúne tantas leituras quantas forem necessárias ou falha se o fluxo acabar cedo demais. A leitura extra verifica a ausência de bytes excedentes num protocolo que prevê o fechamento. Um servidor que mantém a conexão aberta exigiria outra regra.

## E se o próprio transporte preservar a fronteira?

O [UDP](https://www.rfc-editor.org/rfc/rfc768.html) oferece datagramas. Cada envio representa uma unidade distinta. A aplicação pode receber um datagrama inteiro por vez, sem precisar achar LF. Em troca, o protocolo não promete entrega, ordem ou supressão de duplicatas. Um datagrama grande demais para o caminho ainda traz riscos de fragmentação e perda. Para este estudo usaremos mensagens muito pequenas.

No segundo eco, os avisos chegam numerados. O simulador recebe o aviso 2 e decide ficar calado. Assim conhecemos a causa do silêncio porque controlamos ambos os lados. Registre o que o cliente concluiria se só visse suas próprias mensagens.

**Arquivo `Sonda/Datagramas.cs`**

```csharp
using System.Net;
using System.Net.Sockets;
using System.Text;

static class Datagramas
{
    public static async Task<int> Medir()
    {
        using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var ct = limite.Token;
        using var servidor = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        using var cliente = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        cliente.Connect((IPEndPoint)servidor.Client.LocalEndPoint!);
        foreach (string aviso in new[] { "1:abriu", "2:lotou", "3:fechou" })
        {
            byte[] dados = Encoding.UTF8.GetBytes(aviso);
            await cliente.SendAsync(dados, ct);
            var recebido = await servidor.ReceiveAsync(ct);
            if (!dados.SequenceEqual(recebido.Buffer))
                throw new InvalidDataException("Datagrama divergente");

            bool descartar = aviso.StartsWith("2:", StringComparison.Ordinal);
            if (!descartar)
                await servidor.SendAsync(recebido.Buffer, recebido.RemoteEndPoint, ct);
            else
                Console.WriteLine("Simulador suprimiu a resposta 2");

            using var prazo = CancellationTokenSource.CreateLinkedTokenSource(ct);
            if (descartar) prazo.CancelAfter(TimeSpan.FromMilliseconds(300));
            try
            {
                var eco = await cliente.ReceiveAsync(prazo.Token);
                if (descartar || !dados.SequenceEqual(eco.Buffer))
                    throw new InvalidDataException("Resposta inesperada");
                Console.WriteLine($"UDP eco {aviso}");
            }
            catch (OperationCanceledException) when (descartar && !ct.IsCancellationRequested)
            {
                Console.WriteLine("UDP sem eco 2 dentro do prazo");
            }
        }
        return 0;
    }
}
```

O `Connect` do cliente UDP define o par remoto para essas chamadas. Não estabelece uma sessão TCP. Para a mensagem 2, o prazo de 300 ms é local e ligado ao limite total de cinco segundos. Se o limite global vencer, o filtro da exceção deixa o teste falhar. Uma máquina travada não deve receber crédito por ter demonstrado a ausência de uma resposta.

O descarte é feito pela aplicação, depois do recebimento. Não forçamos perda de pacote na rede. O terceiro aviso confirma que o receptor continuou funcionando. A sequência observada decorre também da decisão de só enviar o próximo aviso depois de observar o resultado do anterior. Ela não demonstra uma garantia de ordenação do UDP.

## Faça os testes em ordem

Exponha os dois experimentos na entrada da Sonda. O argumento `curto` ativa a decisão defeituosa de sair do laço depois da primeira leitura.

**Em `Sonda/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: pontas");
```

**Por**

```csharp
if (args is ["eco", "tcp"] or ["eco", "curto"])
    return await Fluxo.Medir(args[1] == "curto");
if (args is ["eco", "udp"])
    return await Datagramas.Medir();

Console.Error.WriteLine("Uso: pontas | eco tcp | eco curto | eco udp");
```

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Sonda -- eco curto
echo "$?"
docker compose run --rm -T dev dotnet run --project Sonda -- eco tcp
docker compose run --rm -T dev dotnet run --project Sonda -- eco udp
```

A primeira execução deve terminar com código 1 e `Linhas incompletas`. O erro é previsível mesmo que o sistema já tenha recebido os dez bytes. A área de destino fornecida pela aplicação só admite dois. A correção lê até completar o protocolo. Procure estas últimas linhas nas duas execuções seguintes, ambas com saída zero.

```text
TCP recebeu Ação e 42, eco íntegro
UDP eco 1:abriu
Simulador suprimiu a resposta 2
UDP sem eco 2 dentro do prazo
UDP eco 3:fechou
```

O TCP precisou de pelo menos cinco leituras com dados. O primeiro trecho observado foi `41C3`. É válido que sua execução devolva só um byte em uma das leituras. O tamanho do buffer restringe a cópia para a aplicação. Ele não determina quantos segmentos cruzaram a rede.

**Em `m`, substitua**

```bash
  help) echo "build | up | logs | tela | curl | dotnet | shell | down | pontas | dns" ;;
```

**Por**

```bash
  help) echo "build | up | logs | tela | curl | dotnet | shell | down | pontas | dns | eco" ;;
  eco) dev dotnet run --project Sonda -- eco "$@" ;;
```

```bash
# Máquina A
./m eco curto
echo "$?"
./m eco tcp
./m eco udp
./m tela
```

O atalho encaminha o modo escolhido. O servidor da feira pode até estar parado para os ecos. A última prova, que volta ao navegador, requer `./m up` se ele foi encerrado.

## Uma escolha para a feira

Para um painel de ocupação que recebe uma contagem completa por segundo, descartar uma leitura atrasada pode ser melhor do que exibir a fila de ontem. Mesmo nesse caso, precisamos identificar a atualização mais recente e indicar quando o valor envelheceu. Para emitir uma etiqueta, uma repetição cega pode imprimir duas cópias. Eu usaria um protocolo confiável, identificação do trabalho e confirmação da impressora. A escolha também depende do suporte dos equipamentos e do custo operacional. As [orientações para aplicações UDP](https://www.rfc-editor.org/rfc/rfc8085.html) discutem controle de congestionamento e confiabilidade.

## Tente quebrar a conclusão

1. Em uma cópia, mude `new byte[2]` para `new byte[1]`. Conte as leituras com dados e compare o texto recuperado. Depois use 32. Se `curto` funcionar com 32, o que você provou? Restaure o 2 antes de executar a suíte.
2. Uma oficina quer mandar várias fotografias pela mesma conexão TCP sem encerrá-la entre imagens. Proponha uma regra de separação e dois testes capazes de detectar danos. Inclua o caso de um emissor que anunciou mais bytes do que entregou.

### Depois da tentativa

Com um byte, há dez leituras com dados. Com 32, o exemplo pode caber numa só leitura. Uma entrega conveniente não torna esse comportamento obrigatório. Aumentar o buffer diminui algumas cópias, mas não resolve o defeito da impressora.

Para fotografias, uma opção é prefixar cada imagem com seu tamanho em quatro bytes em uma ordem combinada. Recuse tamanhos além de um teto antes de alocar. Teste um prefixo dividido entre leituras e duas imagens recebidas juntas. Para um corpo interrompido, exija término com erro ou cancelamento pelo prazo. A imagem incompleta não pode chegar ao álbum. Um delimitador também é possível com codificação e escape adequados, ao custo de mais processamento.

A palavra da etiqueta agora chega inteira. Se o receptor ficar em silêncio, como distinguir uma conexão que nunca se estabeleceu de uma conexão estabelecida que ainda não entregou um único byte?

[Voltar ao sumário](Sum%C3%A1rio.md)
