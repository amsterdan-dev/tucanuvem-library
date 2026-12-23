# 2. Quem atende em localhost?

Bia abre um terminal dentro do servidor e consulta `127.0.0.1:8080`. Vê o livro. Passa o endereço a Davi, que entra na bancada de desenvolvimento e recebe uma recusa. Os dois estão no mesmo computador.

Faça uma previsão antes da primeira prova. Qual informação falta na frase “a porta 8080 está aberta”? Desenhe três caixas, **máquina**, **dev** e **feira**, e guarde espaço dentro de cada uma para escrever um endereço.

## Uma máquina física, três pontos de vista

Uma **interface** liga o sistema a uma rede. Ela pode ser virtual. O sistema operacional associa endereços IP às interfaces e mantém uma tabela de rotas para escolher por onde enviar os pacotes. Um contêiner em nossa configuração tem uma visão própria dessas interfaces, rotas e portas. No Linux, esse isolamento recebe o nome de *network namespace*.

Uma interface especial, `lo`, devolve o tráfego ao próprio ambiente. É o **loopback**. O nome `localhost` costuma apontar para `127.0.0.1` em IPv4, para `::1` em IPv6 ou para ambos. Neste experimento vamos escolher explicitamente o IPv4 para que a ordem de preferência do sistema não interfira na comparação.

Retome o projeto da aula anterior e rode estes comandos. `exec` abre um processo num contêiner que já existe. `run` cria outro. `ss` consulta os sockets do sistema. As opções `-lnt` selecionam os que escutam, mostram números sem tentar resolver nomes e restringem a pesquisa a TCP, o transporte usado aqui.

```bash
# Máquina A
./m up
docker compose exec -T feira ss -lnt
docker compose run --rm -T dev ip -br addr
docker compose run --rm -T dev ip route
docker compose port feira 8080
```

Na saída de `ss`, procure `0.0.0.0:8080`. Um **socket** é o recurso do sistema que o programa usa para se comunicar. Um socket em escuta aguarda novas conexões. O [Kestrel](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/servers/kestrel/endpoints?view=aspnetcore-10.0) foi instruído a escutar na porta 8080 em todos os endereços IPv4 locais do contêiner. Escreva `8080` dentro da caixa **feira**. Para chamar o serviço, escolha um endereço específico que leve até ele.

`ip -br addr` resume interfaces e endereços. Já `ip route` mostra por qual interface alcançar redes IPv4. Em uma execução vimos estes trechos. Os números podem mudar até entre dois comandos, pois cada `run` cria um cliente.

```text
lo       UNKNOWN   127.0.0.1/8 ::1/128
eth0     UP        192.168.224.3/20

default via 192.168.224.1 dev eth0
192.168.224.0/20 dev eth0 proto kernel scope link src 192.168.224.3
```

IPv4 identifica endereços com 32 bits. Em `/20`, os primeiros 20 formam o prefixo da rede. Neste exemplo os dois primeiros grupos consomem 16 bits. Os quatro bits seguintes fixam a metade alta do terceiro grupo. Como 224 em binário é `11100000`, os terceiros grupos de 224 até 239 compartilham `1110`. Assim `192.168.224.2` pertence à rede diretamente conectada. Para `192.168.240.2`, sem rota mais específica, a máquina escolheria a rota padrão via `192.168.224.1`. A escolha de rota não garante que o destino exista.

IPv6 tem 128 bits. Os dois sinais em `::1` abreviam uma sequência de zeros. Os colchetes em `http://[::1]:8080` separam os dois-pontos do endereço dos dois-pontos da porta. A presença de um endereço IPv6 em `lo` não obriga um processo a escutar nele. Nossa escuta é IPv4.

## Uma porta publicada é outra entrada

Na última linha, `docker compose port` pergunta como alcançar a porta 8080 do serviço a partir da máquina. Com o valor padrão, complete seu desenho assim.

```text
máquina 127.0.0.1:5182 ── publicação ──┐
                                       ├── feira:8080
dev     endereço:porta temporária ─────┘

dev     127.0.0.1:8080 ─── volta para dev
```

Na [rede do Compose](https://docs.docker.com/compose/how-tos/networking/), os serviços descobrem uns aos outros pelo nome. A publicação oferece outro caminho. Em redes bridge, o Docker pode aplicar tradução de endereços e portas, chamada NAT, para encaminhar a conexão ao destino interno. Uma implementação também pode usar um processo intermediário. O comportamento varia entre Engine e Desktop. O endereço visto pelo servidor nem sempre identifica o programa original.

Vinculamos a entrada da máquina a `127.0.0.1` para [restringir a publicação](https://docs.docker.com/engine/network/port-publishing/) à máquina local. Isso não separa os serviços entre si. Se só houver clientes na rede do Compose, podemos retirar `ports` e dispensar a entrada externa. Para uma equipe que quer abrir a feira na própria máquina, vale mantê-la.

## Pergunte ao servidor quem chamou

Vamos usar o estado deixado pelo capítulo 1. Acrescente uma rota didática no fim do programa. `HttpContext` descreve a requisição atual. `Connection` expõe os endereços da conexão no ponto onde o Kestrel a recebeu. `Request.Host` é a autoridade que chegou pelo protocolo HTTP. Um cliente pode escolher esse valor. Nunca o use sozinho como prova de identidade.

**Em `Feira/Program.cs`, substitua**

```csharp
app.Run();
```

**Por**

```csharp
app.MapGet("/conexao", (HttpContext http) =>
{
    var c = http.Connection;
    return new
    {
        destino = c.LocalIpAddress?.ToString(),
        porta = c.LocalPort,
        origem = c.RemoteIpAddress?.ToString(),
        temporaria = c.RemotePort,
        autoridade = http.Request.Host.Value
    };
});

app.Run();
```

Aplique a alteração e compare três chamadas. Deixe o erro da segunda aparecer. Digite o `echo` logo depois dela.

```bash
# Máquina A
./m up
docker compose exec -T feira curl -fsS http://127.0.0.1:8080/conexao
docker compose run --rm -T dev curl -fsS http://127.0.0.1:8080/conexao
echo "$?"
docker compose run --rm -T dev curl -fsS http://feira:8080/conexao
```

A primeira chamada mostra origem e destino `127.0.0.1`. Na segunda, o curl devolve 7. Em um contêiner de cliente recém-criado não há ninguém escutando nessa porta. Não espere um 404 nos logs da feira. Para receber um status HTTP, o cliente teria de chegar a um servidor HTTP. O código 7 sozinho informa falha de conexão. A diferença entre as duas chamadas e a inspeção de sockets fundamentam a hipótese de loopback errado.

Na terceira, o serviço vê números parecidos com estes.

```json
{"destino":"192.168.224.2","porta":8080,"origem":"192.168.224.3","temporaria":55742,"autoridade":"feira:8080"}
```

O sistema escolheu a porta de origem 55742 ao abrir a conexão. Ela é chamada **efêmera** porque está associada ao uso temporário pelo cliente. Para distinguir duas conexões TCP ao mesmo servidor, considere os endereços e as portas de ambas as pontas. Dois clientes podem até usar a mesma porta de origem quando seus endereços diferem. Uma porta de origem que apareceu duas vezes, sozinha, não prova que o servidor reaproveitou uma conexão.

## A primeira operação da Sonda

Copiar números do terminal ajuda a entender a primeira chamada. Na próxima mudança alguém precisará decidir se a topologia continua a mesma. Vamos criar um programa de console em C# que devolve zero quando o percurso observado satisfaz nosso contrato. Como os IPs são dinâmicos, compararemos relações entre os valores.

**Arquivo `Sonda/Sonda.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
```

`OutputType` produz um executável. O padrão `["pontas"]` exige exatamente um argumento. O código 2 indica uso incorreto. A operação propriamente dita fica em outra classe para que as próximas investigações compartilhem a mesma porta de entrada.

**Arquivo `Sonda/Program.cs`**

```csharp
if (args is ["pontas"])
    return await Pontas.Medir();

Console.Error.WriteLine("Uso: pontas");
return 2;
```

A opção `UseProxy = false` mantém o percurso direto no laboratório. `GetFromJsonAsync` pede o recurso, exige sucesso HTTP e desserializa a resposta no registro. O limite de cinco segundos evita esperar indefinidamente. Se essa chamada lançar uma exceção, a medição falhou antes de produzirmos um resultado interpretável. Mais adiante vamos separar essas fases.

**Arquivo `Sonda/Pontas.cs`**

```csharp
using System.Net;
using System.Net.Http.Json;

static class Pontas
{
    private record Observacao(string Destino, int Porta, string Origem,
        int Temporaria, string Autoridade);

    public static async Task<int> Medir()
    {
        const string servidor = "feira";
        using var http = new HttpClient(new HttpClientHandler { UseProxy = false });
        http.Timeout = TimeSpan.FromSeconds(5);
        var visto = await http.GetFromJsonAsync<Observacao>(
            $"http://{servidor}:8080/conexao")
            ?? throw new InvalidDataException("Sem observação");

        Console.WriteLine($"{visto.Origem}:{visto.Temporaria} -> {visto.Destino}:{visto.Porta}");
        Console.WriteLine($"HTTP pediu {visto.Autoridade}");
        if (visto.Porta != 8080 || visto.Autoridade != "feira:8080" ||
            visto.Temporaria is <= 0 or > 65535 ||
            !IPAddress.TryParse(visto.Origem, out var origem) ||
            !IPAddress.TryParse(visto.Destino, out var destino) ||
            IPAddress.IsLoopback(origem) || IPAddress.IsLoopback(destino) ||
            origem.Equals(IPAddress.Any) || origem.Equals(IPAddress.IPv6Any) ||
            destino.Equals(IPAddress.Any) || destino.Equals(IPAddress.IPv6Any) ||
            origem.Equals(destino))
        {
            Console.Error.WriteLine("Percurso diferente do esperado");
            return 1;
        }
        return 0;
    }
}
```

A Sonda usa `TryParse` para recusar endereços ausentes ou inválidos. Recusa também o loopback e os endereços genéricos de escuta, como `0.0.0.0`. Eles não identificam as duas pontas desta conexão.

A restrição a endereços diferentes faz sentido nesta topologia com dois contêineres. Uma aplicação que se consulta por loopback violaria esse teste mesmo estando saudável. Escrevemos uma verificação para a configuração da feira. A saída de texto assume IPv4, como o servidor desta aula.

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Sonda -- pontas
./m tela
```

O primeiro `run` é do Compose. O segundo é da CLI do .NET. `--project Sonda` escolhe o projeto de console e `--` encerra as opções da CLI. `pontas` chega ao nosso programa. Espere uma seta entre dois endereços diferentes e `HTTP pediu feira:8080`. O teste do navegador continua conferindo as duas visitas da aula anterior.

Agora acrescente o atalho. Em Bash, duas ocorrências de ponto e vírgula encerram cada alternativa do `case`.

**Em `m`, substitua**

```bash
  help) echo "build | up | logs | tela | curl | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "build | up | logs | tela | curl | dotnet | shell | down | pontas" ;;
  pontas) dev dotnet run --project Sonda -- pontas "$@" ;;
```

```bash
# Máquina A
./m pontas
./m curl -fsS http://127.0.0.1:8080/conexao
echo "$?"
./m curl -fsS http://feira:8080/conexao
```

Você acaba de repetir a falha e a recuperação sem alterar o código. Os contêineres de cliente são descartáveis. O erro de conexão deve continuar devolvendo 7 mesmo pelo atalho. Mudar a saúde do servidor seria uma correção para o problema errado.

## Mude uma condição de cada vez

1. Em uma cópia com nome de projeto próprio, altere só a porta publicada por meio de `SONDA_PORT`. Recrie o serviço e compare `docker compose port feira 8080` com `./m pontas`. Se a porta ocupada mudou, que endereço precisa mudar no cliente?
2. Um banco escuta em 5432 e foi publicado em `127.0.0.1:15432`. Uma API no serviço `pedidos` tenta `localhost:15432`. Proponha uma alteração mínima e duas evidências que justifiquem sua decisão. O serviço do banco se chama `dados`.

### Depois da tentativa

A máquina usa a porta publicada. O cliente interno continua buscando a 8080. Para o banco, comece por `dados:5432`. Verifique a escuta no contêiner do banco e tente uma operação de leitura a partir da rede do serviço de pedidos. Um login recusado e uma conexão recusada exigem investigações diferentes. Se apenas serviços internos precisam do banco, considere remover a publicação. Reconsidere quando uma ferramenta externa precisar de acesso local.

Volte à conversa entre Bia e Davi. Ambos falavam da porta certa, cada um a partir de um lugar diferente. Ainda falta uma peça no desenho. Como o cliente converteu a palavra `feira` em um número?

[Voltar ao sumário](Sum%C3%A1rio.md)
