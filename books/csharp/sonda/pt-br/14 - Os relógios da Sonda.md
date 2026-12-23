# 14. Os relógios da Sonda

A primeira consulta de Lia levou cerca de 113 ms e a segunda menos de quatro. A equipe quer colocar no relatório que “o DNS demorou zero na segunda vez”. O que seria preciso observar para sustentar essa frase? A resposta muda se o programa simplesmente não tiver acesso aos eventos de DNS?

Vamos deixar o terminal responder com a identidade da conexão, os intervalos medidos e as fases que não conseguimos observar. No final, compare a Sonda com um cronômetro iniciado antes de `docker compose run`. Eles não medem a mesma coisa.

## Defina onde o relógio começa

Retome o capítulo 13. Se a Feira estiver parada ou você tiver voltado a uma cópia sem `.cache/raiz.pem`, execute `./m up` na raiz do projeto antes do primeiro `probe`. O atalho recria a Feira e espera que ela esteja pronta. Ao iniciar, ela grava a raiz de confiança usada pelo cliente.

Vamos seguir dois GETs sucessivos da ficha 42 no mesmo processo e no mesmo cliente HTTPS. A API é a do primeiro capítulo. Desta vez o relatório observa uma operação real do `HttpClient` por vez. As provas isoladas de DNS, TCP e TLS continuam disponíveis para investigar hipóteses.

| Medição | Início | Fim |
| --- | --- | --- |
| Tempo até os cabeçalhos | Imediatamente antes do GET | Retorno com `ResponseHeadersRead` |
| Leitura do corpo | Retorno com os cabeçalhos | Bytes disponíveis no cliente |
| Total | Antes do GET | Leitura do último byte pelo programa |
| Eventos de rede | Notificação de início da fase | Notificação de fim da mesma fase |

A primeira linha inclui o preparo da conexão quando ele foi necessário. A leitura do corpo pode consumir bytes que já chegaram ao sistema. O primeiro intervalo não é uma medição exata do instante em que o primeiro bit chegou à placa de rede. Nenhuma linha mede o tempo de compilar o projeto, iniciar o contêiner ou desenhar uma página.

## Escute sem abrir uma segunda conexão

O runtime publica [eventos de rede do .NET](https://learn.microsoft.com/en-us/dotnet/fundamentals/networking/telemetry/events). `EventListener` recebe notificações do processo. Vamos ativar só quatro fontes e guardar uma lista curta de eventos. Evitaremos capturar conteúdo, credenciais e todos os cabeçalhos de um usuário.

**Arquivo `Sonda/Rede.cs`**

```csharp
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Tracing;

sealed class Rede : EventListener
{
    public record Marco(string Nome, double Ms, string? Id, string? Ip, string? Tls);
    readonly ConcurrentQueue<Marco> eventos = new();
    readonly Stopwatch relogio = Stopwatch.StartNew();

    protected override void OnEventSourceCreated(EventSource fonte)
    {
        if (fonte.Name is "System.Net.NameResolution" or "System.Net.Sockets"
            or "System.Net.Security" or "System.Net.Http")
            EnableEvents(fonte, EventLevel.Informational);
    }

    protected override void OnEventWritten(EventWrittenEventArgs e)
    {
        if (e.EventName is not ("ResolutionStart" or "ResolutionStop"
            or "ConnectStart" or "ConnectStop" or "HandshakeStart" or "HandshakeStop"
            or "ConnectionEstablished" or "RequestHeadersStart")) return;
        string? Campo(string nome)
        {
            int i = e.PayloadNames?.IndexOf(nome) ?? -1;
            return i < 0 ? null : e.Payload?[i]?.ToString();
        }
        eventos.Enqueue(new(e.EventName, relogio.Elapsed.TotalMilliseconds,
            Campo("connectionId"), Campo("remoteAddress"), Campo("protocol")));
    }

    public void Iniciar()
    {
        eventos.Clear();
        relogio.Restart();
    }

    public double Agora => relogio.Elapsed.TotalMilliseconds;
    public Marco[] Ler() => eventos.ToArray();
}
```

`OnEventSourceCreated` inclui fontes que já estavam disponíveis quando o observador nasceu. `OnEventWritten` pode rodar em threads diferentes. A fila concorrente protege a escrita, mas não adivinha a qual requisição um evento pertence. `Campo` lê valores pelo nome para evitar depender da posição no vetor de argumentos. Se algum valor faltar, deixamos a lacuna visível.

O observador serve a um programa curto, com um destino IPv4 do Compose e uma chamada por vez. Em uma API com cem solicitações simultâneas, a primeira abertura e o último fechamento podem pertencer a clientes distintos. A fila sozinha produziria uma história falsa. Em um serviço, prefira correlação por operação e conexão e estude as [atividades nativas do .NET](https://learn.microsoft.com/en-us/dotnet/core/diagnostics/distributed-tracing-builtin-activities). Uma abertura de conexão pode atender múltiplas requisições.

## Decida quando declarar reutilização

O evento `ConnectionEstablished` informa o identificador local da conexão criada pelo cliente e o endereço remoto. `RequestHeadersStart` permite relacionar um envio à conexão escolhida. Não espere que esse número coincida com a string do Kestrel no capítulo 12. Cada processo dá nomes aos próprios recursos.

- Um estabelecimento observado com o mesmo identificador conhecido do envio é evidência de abertura. Dois valores ausentes também seriam iguais em C#. Por isso a comparação exige antes um identificador de envio.
- Se os dois envios usam o mesmo identificador conhecido, a segunda operação aproveitou a conexão. O IP exibido na segunda visita vem da observação anterior.
- Se não encontramos o identificador ou os marcadores de uma fase, não inventamos uma duração. `indisponível` é uma resposta útil.

O relatório aceita apenas dois endereços previstos para a bancada. Essa decisão deixa o diagnóstico reproduzível e mantém o domínio do certificado fixo. O manipulador usa a raiz pública do capítulo 6 e a política de versão do 12. O protocolo TLS mostrado foi negociado em um canal que passou pela validação. Falhas de transporte continuam sendo erros, que você pode investigar com `tcp` e `tls`.

**Arquivo `Sonda/Relatorio.cs`**

```csharp
using System.Net;
using System.Text.Json;
using System.Security.Authentication;

static class Relatorio
{
    private record Ficha(int Id, string Titulo);

    private static bool FichaValida(byte[] corpo)
    {
        try
        {
            return JsonSerializer.Deserialize<Ficha>(corpo, JsonSerializerOptions.Web)
                is { Id: 42, Titulo: "A terceira margem" };
        }
        catch (JsonException) { return false; }
    }

    public static async Task<int> Medir(string alvo)
    {
        if (alvo is not ("https://feira:8443/api/livros/42" or "https://feira:8443/api/livros/43"))
            return 2;
        using var rede = new Rede();
        using var http = Versoes.Cliente(HttpVersion.Version20);
        string? anterior = null;
        string? ipAnterior = null;
        for (int visita = 1; visita <= 2; visita++)
        {
            using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(12));
            var ct = limite.Token;
            rede.Iniciar();
            using var r = await http.GetAsync(alvo, HttpCompletionOption.ResponseHeadersRead, ct);
            double cabecalhos = rede.Agora;
            var corpo = await r.Content.ReadAsByteArrayAsync(ct);
            double fim = rede.Agora;
            var marcos = rede.Ler();
            var envio = marcos.LastOrDefault(m => m.Nome == "RequestHeadersStart");
            var abertura = marcos.LastOrDefault(m => m.Nome == "ConnectionEstablished"
                && envio?.Id != null && m.Id == envio.Id);
            bool reaproveitou = envio?.Id != null && envio.Id == anterior;
            string? ip = reaproveitou ? ipAnterior : abertura?.Ip;
            Console.WriteLine($"Visita {visita} {alvo} IP={ip ?? "indisponível"}");
            Console.WriteLine($"Conexão {envio?.Id ?? "?"} " +
                (reaproveitou ? "reutilizada" : abertura != null ? "nova" : "indisponível"));

            foreach (var (nome, evento) in new[] {
                ("DNS", "Resolution"), ("TCP", "Connect"), ("TLS", "Handshake") })
            {
                var inicio = marcos.FirstOrDefault(m => m.Nome == evento + "Start");
                var final = marcos.LastOrDefault(m => m.Nome == evento + "Stop");
                if (inicio != null && final != null && final.Ms >= inicio.Ms)
                    Console.WriteLine($"{nome} [{inicio.Ms:F2}, {final.Ms:F2}] ms");
                else Console.WriteLine(nome + (reaproveitou ? " dispensado pelo pool" : " indisponível"));
            }
            var tls = marcos.LastOrDefault(m => m.Nome == "HandshakeStop");
            if (int.TryParse(tls?.Tls, out int versao))
                Console.WriteLine($"TLS negociado {(SslProtocols)versao}");
            Console.WriteLine($"HTTP/{r.Version} {(int)r.StatusCode} {r.Content.Headers.ContentType}");
            Console.WriteLine($"Até cabeçalhos {cabecalhos:F2} ms, leitura {fim - cabecalhos:F2} ms");
            Console.WriteLine($"Total {fim:F2} ms, {corpo.Length} bytes");
            if (!r.IsSuccessStatusCode) return 24;
            if (r.StatusCode != HttpStatusCode.OK ||
                !string.Equals(r.Content.Headers.ContentType?.MediaType,
                    "application/json", StringComparison.OrdinalIgnoreCase) ||
                !FichaValida(corpo))
            {
                Console.Error.WriteLine("Esperava 200 com a ficha 42 em JSON.");
                return 1;
            }
            anterior = envio?.Id;
            ipAnterior = ip;
        }
        return 0;
    }
}
```

Duas fichas podem ter o mesmo tamanho. A de número 43 também caberia nos 38 bytes do exemplo se trocássemos apenas o último algarismo do número. Depois de parar o relógio, confira o status 200, o tipo JSON sem os parâmetros, o identificador e o título. Se uma resposta 2xx falhar nessa conferência, a Sonda retorna 1. A leitura usa as convenções Web de JSON, como nas rotas da Feira.

O primeiro relógio é reiniciado depois da criação do cliente. O último instante é registrado antes de escrever no terminal. O caminho de sucesso faz duas visitas. Um status fora de 2xx imprime a medição recebida e termina com 24. Esse número pertence à CLI do projeto. O status HTTP real aparece em outra linha.

A variável `fim` representa uma leitura de um relógio monotônico, adequado para medir intervalos mesmo se o relógio civil for ajustado. Os marcadores medem o momento das notificações. O custo de observar também entra na amostra. Como a resposta é pequena, podemos guardar os bytes e contá-los. Para dados não controlados, acrescente um limite e leitura por blocos.

**Em `Sonda/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: pontas | eco tcp | eco curto | eco udp");
Console.Error.WriteLine("     tcp feira | tcp recusada | tcp silencio | tcp fim | tcp pronta");
Console.Error.WriteLine("     tls cadeia | tls nome | tls ok");
Console.Error.WriteLine("     bytes corte | bytes ok");
Console.Error.WriteLine("     versoes");
```

**Por**

```csharp
if (args is ["probe", var alvo])
    return await Relatorio.Medir(alvo);

Console.Error.WriteLine("Uso: pontas | eco tcp | eco curto | eco udp");
Console.Error.WriteLine("     tcp feira | tcp recusada | tcp silencio | tcp fim | tcp pronta");
Console.Error.WriteLine("     tls cadeia | tls nome | tls ok");
Console.Error.WriteLine("     bytes corte | bytes ok");
Console.Error.WriteLine("     versoes");
Console.Error.WriteLine("     probe https://feira:8443/api/livros/42 (ou 43)");
```

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Sonda -- probe https://feira:8443/api/livros/43
echo "$?"
docker compose run --rm -T dev dotnet run --project Sonda -- probe https://feira:8443/api/livros/42
echo "$?"
```

No 43, espere `HTTP/2.0 404` e retorno 24. A conexão funcionou mesmo que o livro não exista. Para o 42, espere retorno zero. Leia um recorte de uma execução local. Valores em milissegundos e identificadores variam.

```text
Conexão 0 nova
DNS [32.60, 35.16] ms
TCP [37.43, 39.58] ms
TLS [41.43, 93.82] ms
TLS negociado Tls13
HTTP/2.0 200 application/json; charset=utf-8
Até cabeçalhos 111.76 ms, leitura 1.23 ms
Total 112.99 ms, 38 bytes

Conexão 0 reutilizada
DNS dispensado pelo pool
TCP dispensado pelo pool
TLS dispensado pelo pool
HTTP/2.0 200 application/json; charset=utf-8
Até cabeçalhos 3.86 ms, leitura 0.06 ms
Total 3.92 ms, 38 bytes
```

O endereço pode aparecer com o prefixo `::ffff:`, uma representação IPv6 de um endereço IPv4. O destino selecionado e o total de bytes ajudam a comparar visitas. O tamanho aqui é o do corpo devolvido à aplicação. Ele não soma cabeçalhos, segmentos, registros de TLS ou retransmissões.

## O erro de somar relógios

Refaça a conta da primeira visita. DNS observado consumiu 35,16 menos 32,60, ou 2,56 ms. O TLS consumiu 52,39 ms. Esses tempos já estão **dentro** dos 111,76 ms até os cabeçalhos. Somá-los outra vez fabricaria uma demora. Podemos somar 111,76 e 1,23 porque as duas medições partilham uma fronteira e cobrem intervalos consecutivos. Pequenas diferenças de arredondamento são possíveis.

Não atribua os 32,60 ms iniciais ao servidor. Há trabalho local anterior à resolução. Também seria inadequado chamar todo o tempo depois do TLS de “tempo de banco”. Trânsito, agendamento local e trabalho do servidor podem contribuir. Seriam necessários registros correlacionados na origem para separá-los. Duas visitas não constituem uma avaliação estatística de desempenho.

**Em `m`, substitua**

```bash
  help) echo "build | up | logs | tela | curl | dotnet | shell | down | pontas | dns | eco | tcp | tls | bytes | metodos | contrato | proxy | cache | versoes | http3 | cors" ;;
```

**Por**

```bash
  help) echo "build | up | logs | tela | curl | dotnet | shell | down | pontas | dns | eco | tcp | tls | bytes | metodos | contrato | proxy | cache | versoes | http3 | cors | probe" ;;
  probe) dev dotnet run --project Sonda -- probe "$@" ;;
```

```bash
# Máquina A
./m probe https://feira:8443/api/livros/43
echo "$?"
./m probe https://feira:8443/api/livros/42
```

A diferença entre os dois relatórios do 42 ocorre dentro do mesmo comando. Executar o atalho duas vezes cria dois processos e, portanto, dois pools. Não use a primeira visita de um processo para explicar a segunda de outro.

## Retire uma evidência

Faça uma cópia sem `bin`, `obj` nem `.cache`, como no capítulo 1. Em outro terminal, entre na raiz da cópia. A feira gera a raiz de confiança ao iniciar. Sem ela, o cliente pode parar ao abrir `raiz.pem` antes de medir o DNS. Escolha uma porta local livre e confira primeiro o resultado com o código intacto.

```bash
# Máquina B, na cópia
export COMPOSE_PROJECT_NAME=sonda-erro14 SONDA_PORT=15194
./m up
./m probe https://feira:8443/api/livros/42
```

Espere 200 e duas visitas. A porta 15194 pertence à máquina. Entre os serviços continua valendo `feira:8443`. As duas alterações de código a seguir afetam só o cliente, que o atalho recompila a cada execução. Ao terminar, rode `./m down` nesse mesmo terminal.

1. Na cópia, remova apenas `"System.Net.NameResolution" or` da seleção de fontes em `Sonda/Rede.cs`. Execute o modo `probe` para o livro 42. Preveja o texto da linha DNS nas duas visitas. Restaure a fonte e confira os marcadores.
2. Com o DNS restaurado, troque apenas `Campo("connectionId")` por `null` em `Sonda/Rede.cs`. Que evidência sobra para afirmar que a conexão foi reutilizada? Repita o comando `probe` do livro 42, restaure a leitura do campo e execute outra vez.
3. Um aluno soma 70 ms de conexão, 80 de TLS e 200 até os cabeçalhos e anuncia 350 ms. Mostre a ambiguidade em uma linha do tempo. Que dado adicional pediria para responsabilizar o servidor?

### Depois da tentativa

Na primeira visita, o DNS fica indisponível para o observador. Na segunda, a identidade repetida da conexão ainda indica que a chamada dispensou uma nova abertura. Não aprendemos se o cache de DNS estava quente. O programa não precisou perguntar.

Sem o identificador, espere `Conexão ? indisponível` nas duas visitas, mesmo com HTTP 200. Dois valores ausentes não provam reuso. Ao restaurar a coleta, confira se o mesmo identificador aparece nos dois envios.

No relatório do aluno, se os 200 ms começam antes de conectar, as parcelas podem já estar incluídas. Peça a origem de cada relógio e os instantes inicial e final. Para medir a duração no servidor, siga uma identidade de pedido até a aplicação, registre início e fim do processamento lá e distinga essa duração da espera percebida pelo cliente.

No plantão final você receberá uma reclamação e uma URL. Escolher o primeiro relógio e o primeiro destinatário da pergunta já faz parte da solução.

[Voltar ao sumário](Sum%C3%A1rio.md)
