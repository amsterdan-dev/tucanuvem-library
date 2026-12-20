# 3. Três lojas em fila

Lia pesquisou o mesmo livro em três balcões. O primeiro anunciou R$ 34. Ela quase confirmou a compra antes de perguntar pela entrega. Enquanto isso, Davi colocou `async` e `await` no código do painel e garantiu que as consultas agora saem juntas.

Temos duas promessas a conferir. A escola vai pagar o menor preço entregue? Alguma livraria recebeu seu pedido enquanto outra ainda preparava a resposta?

## Desenhe as dependências

Para este pedido, as três lojas têm o exemplar em estoque, o mesmo endereço de entrega e preços independentes. Todos os valores estão em centavos. Os atrasos são parâmetros de um simulador. A troca de mensagens será HTTP real.

| Loja | Livro | Frete | Espera programada |
| --- | --- | --- | --- |
| Norte | 3400 | 900 | 300 ms |
| Sul | 3800 | 200 | 180 ms |
| Leste | 4100 | 0 | 60 ms |

Em papel, desenhe uma seta de cada consulta para a escolha final. Agora tente justificar uma seta da resposta de Norte para o início da consulta de Sul. Algum campo recebido de Norte precisa ser enviado a Sul?

O cálculo do melhor preço depende das três respostas. As consultas são independentes entre si. Ainda assim, vale implementar uma versão sequencial. Há menos estados para entender, a operação visita uma loja por vez e as condições de erro têm uma ordem simples. Para três passos dependentes, como pedir um orçamento, aprová-lo e emitir o recibo, essa seria uma excelente primeira opção.

## Observe dos dois lados

Usaremos um cliente HTTP e um servidor ASP.NET Core dentro do mesmo processo. As lojas são três destinos lógicos no mesmo servidor. Compartilhamos CPU, memória e o pool de threads. Essa escolha permite observar a ordem sem depender de contas externas, relógios em máquinas diferentes ou portas livres no computador. Falhas de rede entre regiões ficam de fora do experimento.

```text
Bash → Compose → processo Radar
                  ├─ cliente HttpClient  ── GET /ofertas/Norte ─┐
                  └─ Kestrel em 127.0.0.1:porta  ←───────────────┘
                          └─ registra entrada, aguarda, registra saída
```

Retome o projeto do capítulo 2. O primeiro arquivo cuida da pergunta do cliente.

**Arquivo `Radar/Cotacao.cs`**

```csharp
using System.Net.Http.Json;
using System.Text.Json.Serialization;

record Oferta(string Loja, [property: JsonRequired] int Livro,
    [property: JsonRequired] int Frete)
{
    public int Total => checked(Livro + Frete);
}

static class Cotacao
{
    public static readonly string[] Lojas = ["Norte", "Sul", "Leste"];

    public static async Task<Oferta> Ler(HttpClient cliente, string loja)
    {
        Console.WriteLine($"pedi {loja}");
        var oferta = await cliente.GetFromJsonAsync<Oferta>("/ofertas/" + loja);
        if (oferta == null || oferta.Loja != loja || oferta.Livro < 0 || oferta.Frete < 0)
            throw new InvalidDataException(loja);
        Console.WriteLine($"recebi {loja} total={oferta.Total}");
        return oferta;
    }

    public static async Task<Oferta[]> EmFila(HttpClient cliente)
    {
        var lista = new List<Oferta>();
        foreach (string loja in Lojas)
            lista.Add(await Ler(cliente, loja));
        return lista.ToArray();
    }

    public static int Escolher(Oferta[] ofertas)
    {
        if (!ofertas.Select(o => o.Loja).SequenceEqual(Lojas)) return 13;
        var melhor = ofertas.OrderBy(o => o.Total)
            .ThenBy(o => o.Loja, StringComparer.Ordinal).First();
        Console.WriteLine($"escolha={melhor.Loja} entregue={melhor.Total}");
        return melhor == new Oferta("Sul", 3800, 200) ? 0 : 14;
    }
}
```

`Oferta` põe a regra de custo ao lado dos dados. A leitura espera status de sucesso, desserializa o JSON e confere a identidade da loja. Uma resposta válida para outro balcão seria perigosa. Os números pequenos são dados do nosso laboratório. Num contrato aberto, defina moeda, máximos, política de arredondamento e validação de cada campo obrigatório. Por exemplo, um campo numérico ausente pode aparecer com o valor padrão zero.

Uma loja pode declarar frete zero e outra pode esquecer de informar o frete. Se o segundo caso também virasse zero, uma cotação incompleta ganharia a disputa. `JsonRequired` exige que as duas parcelas apareçam no JSON. O prefixo `property:` aplica a regra à propriedade que o registro cria para cada parâmetro. E se os dois valores couberem em `int`, mas a soma não couber? `checked` interrompe a soma em vez de deixar o preço dar a volta e aparecer negativo. No capítulo 14 vamos enviar esses casos por um cliente de teste.

Em `EmFila`, o `foreach` chega a `Ler`, que inicia uma chamada. O valor necessário para `Add` só estará disponível quando a tarefa devolver uma oferta. O corpo do laço precisa terminar antes da próxima iteração. Mesmo que a thread aproveite o intervalo para fazer outra coisa, esse fluxo ainda não pediu Sul. O próximo capítulo vai tornar essa pausa observável.

`SequenceEqual` confere quantidade, identidade e ordem dos resultados. Teremos interesse em preservar a ordem de entrada mesmo quando as lojas terminarem em ordem diferente. Em seguida criamos outra ordenação só para decidir o vencedor. Em empate, escolhemos pelo nome com comparação ordinal. Isso mantém o resultado estável entre configurações de idioma. O último retorno compara todos os campos com um resultado calculado independentemente a partir da tabela.

## Uma testemunha no servidor

Se o cliente imprimir três vezes “pedi”, o que terá provado? Ele pode ter chegado às três linhas e, mesmo assim, algum trabalho estar parado antes da rede. Queremos medir a quantidade de operações **dentro** da rota. Cada uma ocupa o intervalo entre `Entrar` e `Sair`.

**Arquivo `Radar/Diario.cs`**

```csharp
sealed class Diario
{
    readonly object chave = new();
    int ativos, pico, visitas;

    public void Entrar(string loja)
    {
        lock (chave)
        {
            visitas++;
            ativos++;
            pico = Math.Max(pico, ativos);
            Console.WriteLine($"entrou {loja} ativos={ativos}");
        }
    }

    public void Sair()
    {
        lock (chave) ativos--;
    }

    public bool Conferir(int esperado)
    {
        lock (chave)
        {
            Console.WriteLine($"visitas={visitas} pico={pico} ativos={ativos}");
            return visitas == 3 && pico == esperado && ativos == 0;
        }
    }
}
```

`visitas` só aumenta. `ativos` sobe e desce. `pico` guarda o maior valor que `ativos` alcançou. Se as três passagens forem sequenciais, teremos 1, 0, 1, 0, 1, 0 em `ativos`. Ao final serão três visitas, pico um e zero ativos. O valor final zero, sozinho, também serviria para um servidor que nunca recebeu nenhuma visita.

A chave privada em `lock` deixa uma thread por vez atualizar os contadores como um conjunto. Imagine que uma thread calculasse o novo número de ativos e outra saísse antes de a primeira registrar o pico. Poderíamos perder a sobreposição no próprio instrumento. Mantemos a espera da loja fora desse trecho. Registrar no console dentro da região protegida simplifica a ordem dos relatos em três requisições. Em um serviço com tráfego intenso, fazer isso também pode prejudicar a medição.

## Ligue o laboratório pelo tempo de uma cotação

**Arquivo `Radar/Feira.cs`**

```csharp
using System.Diagnostics;
using System.Net;

static class Feira
{
    static readonly Dictionary<string, (int Preco, int Frete, int Ms)> Vitrine = new()
    {
        ["Norte"] = (3400, 900, 300),
        ["Sul"] = (3800, 200, 180),
        ["Leste"] = (4100, 0, 60)
    };

    public static async Task<int> Medir(Func<HttpClient, Task<Oferta[]>> consultar, int pico)
    {
        var diario = new Diario();
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
        await using var app = builder.Build();

        app.MapGet("/ofertas/{loja}", async Task<IResult> (string loja, CancellationToken ct) =>
        {
            if (!Vitrine.TryGetValue(loja, out var dado)) return Results.NotFound();
            diario.Entrar(loja);
            try
            {
                await Task.Delay(dado.Ms, ct);
                return Results.Ok(new Oferta(loja, dado.Preco, dado.Frete));
            }
            finally { diario.Sair(); }
        });

        await app.StartAsync();
        try
        {
            using var cliente = new HttpClient(new SocketsHttpHandler { UseProxy = false })
            {
                BaseAddress = new Uri(app.Urls.Single()),
                Timeout = TimeSpan.FromSeconds(12)
            };
            var inicio = Stopwatch.GetTimestamp();
            var ofertas = await consultar(cliente);
            Console.WriteLine($"consulta={Stopwatch.GetElapsedTime(inicio).TotalMilliseconds:F1} ms");
            if (!diario.Conferir(pico)) return 15;
            return Cotacao.Escolher(ofertas);
        }
        finally { await app.StopAsync(); }
    }
}
```

Leia de dentro para fora.

1. A rota busca uma entrada de um dicionário criado uma vez, usado apenas para leitura. Se a loja existe, conta a visita, simula a espera com `Task.Delay` e produz o resultado. O token `ct` permite que a espera perceba um pedido abortado. O `finally` desconta a visita inclusive numa saída excepcional. O intervalo observado termina quando o manipulador devolve o resultado, antes da serialização completa e da entrega ao cliente.
2. [Kestrel](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/servers/kestrel/endpoints?view=aspnetcore-10.0) escuta apenas no loopback. A porta zero pede ao sistema uma porta disponível. Após `StartAsync`, lemos o único endereço efetivamente associado. Limpamos os provedores de log para enxergar os registros do exercício. Em um serviço real preserve os registros de operação.
3. Um único [HttpClient](https://learn.microsoft.com/en-us/dotnet/fundamentals/networking/http/httpclient-guidelines) serve às três chamadas. Evitamos que um proxy de ambiente redirecione tráfego local. O prazo de doze segundos protege cada operação. Esse processo curto termina com a consulta. Em uma API longa, criar um novo cliente com um novo manipulador para cada pedido descartaria a oportunidade de reutilizar conexões. Considere clientes duradouros com renovação de conexões ou `IHttpClientFactory`.
4. `consultar` é uma função que recebe o cliente e devolve uma tarefa com o conjunto de ofertas. Essa pequena separação nos permitirá manter servidor e dados fixos ao trocar a estratégia. O segundo `finally` pede a parada do servidor. `await using` cuida do descarte assíncrono ao sair do escopo.

**Em `Radar/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: ambiente [esperado] | pacotes n");
```

**Por**

```csharp
if (args is ["fila"])
    return await Feira.Medir(Cotacao.EmFila, 1);

Console.Error.WriteLine("Uso: ambiente [esperado] | pacotes n | fila");
```

A entrada do programa agora usa `await`. O compilador prepara um ponto de entrada assíncrono que entrega ao sistema o código final do comando.

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Radar -c Release -- fila
echo "$?"
```

Anote em que momento aparece `pedi Sul`. Na bancada, o começo e o encerramento da saída foram os seguintes.

```text
pedi Norte
entrou Norte ativos=1
recebi Norte total=4300
pedi Sul
```

```text
visitas=3 pico=1 ativos=0
escolha=Sul entregue=4000
```

O retorno é zero. Um conjunto em ordem incorreta produz 13, a escolha inesperada produz 14 e uma divergência nos contadores produz 15. Uma exceção de conexão ou de leitura interromperia antes a operação. Reserve a classificação desses problemas para quando tivermos consultas concorrentes.

Os atrasos em fila somam 540 ms. O relógio da consulta marcou 660,7 ms em uma execução e 685,2 ms em outra, sob cota de duas CPUs. Iniciamos o relógio depois de subir o servidor e paramos antes de escolher o vencedor. A primeira conexão, a preparação do JSON, o registro de eventos e o agendamento também custam tempo. Não é possível atribuir toda a diferença à rede.

**Em `m`, substitua**

```bash
  help) echo "ambiente | pacotes | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "ambiente | pacotes | fila | dotnet | shell | down" ;;
  fila) radar fila "$@" ;;
```

```bash
# Máquina A
./m fila
RADAR_CPUS=1 ./m fila
./m pacotes 2
```

O segundo caso deve continuar com pico um. O terceiro assegura que o cálculo anterior continua acessível. Se a duração mudar, procure a ordem e os contadores antes de concluir que a relação entre consultas mudou.

## Mesma execução, escola prejudicada

Em uma cópia, troque `OrderBy(o => o.Total)` por `OrderBy(o => o.Livro)`. Rode `./m fila` e consulte `echo "$?"`. Que parte da evidência vai permanecer idêntica? Restaure a linha e repita.

O servidor continuou com três visitas e pico um. A escolha mudou para Norte a 4.300 centavos entregues. A saída 14 registrou um custo adicional de R$ 3,00. Ao restaurar a regra, Sul a 4.000 precisa voltar com saída zero. Uma medição de velocidade que ignorasse essa coluna poderia aprovar uma mudança que a escola recusaria.

## E se a entrega dependesse de outra chamada?

1. Suponha que as três lojas precisam do CEP obtido de um cadastro. Redesenhe as setas. Qual espera poderia se sobrepor?
2. Duas transportadoras podem receber o mesmo pedido de cotação. Para efetivar uma coleta, cada uma cobra uma taxa. Você usaria a mesma estratégia para cotar e contratar?

### Depois da tentativa

A leitura do cadastro vem antes das três consultas. Obtido o CEP, elas continuam independentes, salvo outra regra comercial. Só a decisão final exige os três resultados. Se uma cotação puder falhar, será preciso ainda definir quando uma comparação parcial é aceitável.

Consultar duas tarifas pode ser apropriado. Contratar as duas e ignorar uma resposta deixa a taxa e a reserva reais. Separe a leitura da efetivação e defina como recuperar uma confirmação perdida. Antes de sobrepor trabalho, determine o que pode ficar pendente com segurança. E antes de escrever a nova versão, vamos examinar o que uma tarefa pendente faz com a execução do método.

[Voltar ao sumário](Sum%C3%A1rio.md)
