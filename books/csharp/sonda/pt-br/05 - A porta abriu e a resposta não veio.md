# 5. A porta abriu e a resposta não veio

O terminal da gráfica espera um sinal de prontidão antes de mandar a fila de etiquetas. A tela ficou parada. A pessoa de plantão responde que “a conexão deu timeout” e pede que liberem a porta. O operador da gráfica mostra um registro de que o servidor aceitou a conexão.

Qual relógio venceu? Escreva duas hipóteses que continuem possíveis mesmo se o registro for verdadeiro. Ao fim do capítulo, sua Sonda terá como indicar em que etapa a conversa parou.

## Antes do primeiro byte da aplicação

No capítulo 2 vimos uma porta em escuta. O sistema operacional mantém esse socket disponível enquanto cria sockets conectados para conversas específicas. Uma conexão TCP comum começa com a troca conhecida como *three-way handshake*. O desenho é um modelo, com números inventados, do [estabelecimento descrito na RFC 9293](https://www.rfc-editor.org/rfc/rfc9293.html#section-3.5). Aqui não há dados de aplicação nesses segmentos.

```text
cliente, porta temporária                         servidor, porta 8080

   SYN  seq=100          ───────────────────────────────→
                         ←─────────────────────────────── SYN ACK  seq=700 ack=101
   ACK  ack=701          ───────────────────────────────→
```

SYN inicia a sincronização do número de sequência em uma direção. No segundo passo o servidor reconhece a posição do cliente e anuncia sua própria posição. ACK indica reconhecimento. Como o SYN ocupa uma posição, quem viu 100 espera 101. O último ACK confirma o SYN da outra direção. Quando houver dados, cada byte fará o número de sequência avançar.

O cliente levou aproximadamente uma ida e volta para receber o segundo segmento, no caso simples sem perdas. Chamamos esse intervalo de **RTT**, do inglês *round-trip time*. O tempo de `ConnectAsync` medido por um programa também inclui a execução local, a fila do sistema e o intervalo até o código voltar a rodar. Uma retransmissão pode aumentá-lo. Não trate o cronômetro do aplicativo como uma captura da rede.

Organize as hipóteses por aquilo que já aconteceu.

| O que o cliente observa | Até onde podemos afirmar que chegou |
| --- | --- |
| Recusa explícita ao conectar | A tentativa recebeu uma resposta negativa. Investigue a escuta e eventuais intermediários |
| Fim do prazo ao conectar | O cliente não confirmou a conexão dentro de seu orçamento. Só isso não identifica quem deixou de responder |
| Conexão concluída, leitura pendente | O transporte foi estabelecido. O processo pode estar ocupado ou esperando dados do cliente |
| Leitura de zero bytes em buffer não vazio | O fluxo de entrada terminou normalmente sem mais dados |
| Um byte recebido | Houve dados, mas ainda precisamos conferir se são os esperados |

Uma recusa pode chegar imediatamente quando o sistema responde com uma reinicialização, sinalizada por RST. No encerramento normal, FIN sinaliza que uma direção terminou. O outro lado ainda pode enviar seus próprios dados. Foi essa possibilidade que permitiu ao cliente receber o eco depois do `Shutdown`. O estado `TIME_WAIT` ao final de certas conexões ajuda a tratar retransmissões do encerramento e segmentos antigos. Encontrá-lo depois do ensaio não significa que o serviço continue escutando.

## Construa um diagnóstico por fase

Mantenha o console do capítulo anterior. Vamos começar com um destino já resolvido, um endereço IP e uma porta. Isso deixa a resolução de nomes fora do primeiro cronômetro. `esperarSaudacao` informa se o protocolo promete falar primeiro. Em nossa gráfica o sinal combinado é um único byte `2A` em hexadecimal, o número 42 em decimal.

**Arquivo `Sonda/Conexao.cs`**

```csharp
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;

static class Conexao
{
    public static async Task<int> Medir(IPEndPoint destino, bool esperarSaudacao)
    {
        using var cliente = new TcpClient(destino.AddressFamily);
        using var conexao = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        var tempo = Stopwatch.StartNew();
        try
        {
            await cliente.ConnectAsync(destino, conexao.Token);
        }
        catch (SocketException e) when (e.SocketErrorCode == SocketError.ConnectionRefused)
        {
            Console.WriteLine($"TCP recusado em {tempo.Elapsed.TotalMilliseconds:F2} ms");
            return 10;
        }
        catch (OperationCanceledException) when (conexao.IsCancellationRequested)
        {
            Console.WriteLine("Prazo na conexão TCP");
            return 11;
        }

        tempo.Stop();
        Console.WriteLine($"TCP conectado em {tempo.Elapsed.TotalMilliseconds:F2} ms");
        Console.WriteLine($"{cliente.Client.LocalEndPoint} -> {cliente.Client.RemoteEndPoint}");
        if (!esperarSaudacao) return 0;

        using var leitura = new CancellationTokenSource(TimeSpan.FromMilliseconds(800));
        tempo.Restart();
        byte[] primeiro = new byte[1];
        try
        {
            int n = await cliente.GetStream().ReadAsync(primeiro, leitura.Token);
            if (n == 0)
            {
                Console.WriteLine("Fim sem saudação");
                return 13;
            }
            Console.WriteLine($"Primeiro byte {primeiro[0]:X2} em {tempo.Elapsed.TotalMilliseconds:F2} ms");
            return primeiro[0] == 0x2A ? 0 : 14;
        }
        catch (OperationCanceledException) when (leitura.IsCancellationRequested)
        {
            Console.WriteLine("Prazo na leitura da saudação");
            return 12;
        }
    }
}
```

Leia a assinatura de [ConnectAsync](https://learn.microsoft.com/en-us/dotnet/api/system.net.sockets.tcpclient.connectasync?view=net-10.0). Escolhemos a variante que recebe `IPEndPoint` e aceita cancelamento. Uma exceção de socket pode significar várias coisas. O filtro só chama de recusa o código `ConnectionRefused`. Um erro diferente permanece visível como exceção. Transformar toda falha em “porta fechada” nos faria consertar o lugar errado.

O primeiro `CancellationTokenSource` permite esperar até três segundos para estabelecer TCP. O segundo nasce só na fase de leitura. Ele permite esperar mais 800 ms. A operação de leitura recebe apenas esse segundo token. Se a conexão consumisse 2,9 s e a saudação demorasse 0,6 s, a regra permitiria uma operação de 3,5 s. Para uma tela que promete concluir em três segundos, deveríamos propagar também um prazo global e aplicar a cada fase o menor orçamento restante.

`Stopwatch` mede intervalos. Paramos a primeira contagem antes de imprimir os endereços e reiniciamos para ler. O segundo intervalo mede a espera observada pelo cliente a partir daquele ponto. Um byte já entregue ao sistema pode estar esperando no buffer. Nesse caso, uma leitura quase instantânea não prova que a gráfica o produziu rapidamente.

## Dê ao servidor quatro comportamentos

Como montar uma recusa sem experimentar portas de outros programas? Crie um socket TCP no loopback e peça uma porta efêmera com `Bind`. Mantenha o socket reservado sem chamar `Listen`. Não há serviço aceitando conexões ali. Nos outros modos, comece a aceitar antes de chamar o cliente e controle exatamente o que o servidor faz após aceitar.

**Arquivo `Sonda/Cenarios.cs`**

```csharp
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
```

Repare na linha `var resultado = Conexao.Medir(...)`. Ela inicia o cliente e conserva a tarefa. Se colocássemos `await` ali, esperaríamos o cliente concluir antes de executar a linha que manda a saudação. O modo saudável passaria a simular uma aplicação paralisada pela nossa própria sequência de instruções.

No modo `silencio`, o socket aceito permanece aberto até o cliente encerrar a medição. Nenhum atraso arbitrário do servidor precisa disputar uma corrida com o relógio do cliente. Já `fim` fecha só o envio. A diferença entre não falar e declarar que terminou de falar se torna observável.

O modo `feira` consulta o resolvedor normal do contêiner e usa o primeiro IPv4 encontrado. Isso é deliberadamente simples numa rede com um único destino. Uma ferramenta para serviços com várias réplicas ou IPv6 precisaria informar quais endereços tentou e como escolheu entre eles. O servidor HTTP espera uma requisição antes de enviar a ficha. Esperar espontaneamente um `2A` dele seria inventar um defeito.

**Em `Sonda/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: pontas | eco tcp | eco curto | eco udp");
```

**Por**

```csharp
if (args is ["tcp", "feira" or "recusada" or "silencio" or "fim" or "pronta"])
    return await Cenarios.Executar(args[1]);

Console.Error.WriteLine("Uso: pontas | eco tcp | eco curto | eco udp");
Console.Error.WriteLine("     tcp feira | tcp recusada | tcp silencio | tcp fim | tcp pronta");
```

O padrão de argumentos restringe os destinos aos cenários conhecidos. Nenhum modo precisa consultar serviços de terceiros. Se o serviço da feira estiver parado, retome-o com `./m up`.

## Execute antes de interpretar

Rode cada linha no Bash interativo. Os retornos não zero são parte do ensaio. `echo "$?"` precisa vir imediatamente depois do comando investigado. Compare o resultado com sua hipótese antes de passar ao próximo.

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Sonda -- tcp feira
echo "$?"
docker compose run --rm -T dev dotnet run --project Sonda -- tcp recusada
echo "$?"
docker compose run --rm -T dev dotnet run --project Sonda -- tcp silencio
echo "$?"
docker compose run --rm -T dev dotnet run --project Sonda -- tcp fim
echo "$?"
docker compose run --rm -T dev dotnet run --project Sonda -- tcp pronta
echo "$?"
```

| Modo | Retorno | Sinal decisivo |
| --- | --- | --- |
| `feira` | 0 | `TCP conectado` com destino 8080, sem pedido HTTP |
| `recusada` | 10 | `TCP recusado` antes de qualquer leitura |
| `silencio` | 12 | `Servidor aceitou` e `Prazo na leitura da saudação` |
| `fim` | 13 | `Fim sem saudação` |
| `pronta` | 0 | `Primeiro byte 2A` |

Uma execução local registrou `TCP conectado em 4.10 ms` no modo silencioso. Depois a leitura venceu. Também apareceu `Servidor aceitou` antes da mensagem de conexão no cliente. As duas tarefas registram seus resultados quando voltam a executar, e essa ordem pode mudar. O que precisamos demonstrar é a aceitação e a ausência da saudação no prazo.

O retorno 11 representa cancelamento pelo prazo de conexão. Não produzimos descarte silencioso de SYN nesta bancada. Uma porta recusada exercita outro caminho. Não conclua que o código 11 foi testado por ter obtido 10. O retorno 14 indica byte incompatível com o combinado e pode ser exercitado alterando o emissor.

### Reúna os comandos no script

**Em `m`, substitua**

```bash
  help) echo "build | up | logs | tela | curl | dotnet | shell | down | pontas | dns | eco" ;;
```

**Por**

```bash
  help) echo "build | up | logs | tela | curl | dotnet | shell | down | pontas | dns | eco | tcp" ;;
  tcp) dev dotnet run --project Sonda -- tcp "$@" ;;
```

```bash
# Máquina A
./m tcp recusada
echo "$?"
./m tcp silencio
echo "$?"
./m tcp fim
echo "$?"
./m tcp pronta
./m tcp feira
./m pontas
./m tela
```

As três últimas verificações alcançam o mesmo serviço, mas respondem a perguntas diferentes. A primeira termina após conectar. A segunda exige a rota de inspeção e um JSON coerente com os dois contêineres. A terceira exige que a ficha correta seja exibida e que a ausência de outra seja tratada. Se o título da ficha mudar sem atualização do teste, a última falha mesmo com TCP perfeito.

## A gráfica voltou. O sinal está correto?

Em uma cópia do projeto, altere **apenas em `Sonda/Cenarios.cs`** o byte enviado de `0x2A` para `0x2B`. Use um nome de projeto exclusivo nessa cópia. Este ensaio usa somente o loopback do cliente.

```bash
# Máquina B, na cópia
export COMPOSE_PROJECT_NAME=sonda-erro05
./m tcp pronta
echo "$?"
```

Espere o primeiro byte 2B e código 14. O servidor aceitou. A leitura terminou. O contrato falhou. Restaure `0x2A` no emissor, rode `./m tcp pronta` novamente, confirme 2A e zero, depois encerre a cópia com `./m down`. Alterar também o valor esperado pelo cliente faria o teste aprovar outra convenção e esconderia a regressão.

O plantão agora pode escrever uma conclusão precisa sobre o terminal da gráfica. “A conexão completou, o servidor registrou o aceite e nenhum byte da saudação chegou durante os 800 ms de leitura.” Uma hipótese é que o processo esteja esperando um recurso. Outra é que esperasse um pedido primeiro. Consulte o protocolo e correlacione os registros antes de aumentar o prazo.

## Plantão de encerramento da primeira parte

1. O responsável propõe trocar a saudação de um byte por um texto de três letras. Que alteração no receptor impediria que uma primeira letra válida fosse confundida com sucesso? Retome a experiência da etiqueta.
2. Uma escola informa que o boletim parou após mudar de endereço. Uma pessoa obteve 200 para o documento. Outra só relata que “demorou demais”. Monte um roteiro que inclua duas hipóteses incompatíveis, uma medição que as separe e a prova que encerraria o incidente. Indique um limite da sua prova.
3. Explique em dois minutos o caminho de uma visita até o primeiro byte. Faça uma segunda explicação supondo a informação de DNS ainda válida e uma conexão já aberta. Diga onde entram as portas e por que o fragmento não ajuda o servidor a distinguir dois visitantes.

### Depois da tentativa

Para três bytes conhecidos em ASCII, leia exatamente três e confira todos. Se o acordo admitir caracteres multibyte, “três letras” já não determina a quantidade de bytes. Especifique a codificação e o enquadramento e preserve o limite da espera.

Na escola, uma possibilidade é o resolvedor de uma rede conservar o endereço antigo. Outra é a mesma origem responder corretamente e o programa consultar uma ficha inexistente. Compare a autoridade e o resolvedor do cliente afetado, registre o destino realmente usado e separe o documento do pedido da ficha. Um erro antes da conexão com o novo servidor e um 404 produzido por ele no mesmo pedido requerem explicações diferentes. Confirme a recuperação na rede afetada com um boletim de teste cujo conteúdo você conhece. Isso não prova o funcionamento em todas as redes.

Na segunda explicação, uma conexão disponível pode dispensar tanto uma consulta de nome quanto um novo handshake. A conversa ainda pode falhar ao enviar ou receber dados. Mesmo quando o servidor responde, falta responder outra pergunta. Como saber se ele é realmente quem o endereço dizia ser?

Quando terminar, encerre o projeto principal. A próxima sessão poderá recomeçar com `./m up`.

```bash
# Máquina A
./m down
```

[Voltar ao sumário](Sum%C3%A1rio.md)
