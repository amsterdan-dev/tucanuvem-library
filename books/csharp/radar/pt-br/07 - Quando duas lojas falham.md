# 7. Quando duas lojas falham

A atendente vê “Sul, R$ 40,00” e pergunta se já pode fechar a compra. No console há uma exceção com status 502. Davi abre um chamado para Norte. Uma hora depois, Leste pergunta por que ninguém percebeu sua indisponibilidade.

Antes de atribuir o sumiço de uma loja ao servidor, volte ao capítulo 5. Quando `await Task.WhenAll` lança uma exceção, quantas operações já terminaram? Quantas delas você consegue descrever apenas com a exceção capturada?

## Três coisas que merecem registros distintos

A escola autorizou a compra pelo menor preço entre as três lojas. Uma oferta válida ainda é informação útil. Para autorizar a compra, porém, precisamos das outras duas ou de uma nova regra aprovada pela escola.

| Pergunta | Onde procurar |
| --- | --- |
| A comparação completou com sucesso? | Estado da tarefa combinada |
| Quantas exceções foram registradas? | `Exception` da tarefa combinada |
| Qual fornecedor falhou e qual respondeu? | Identidade e estado de cada tarefa de entrada |

[WhenAll](https://learn.microsoft.com/en-us/dotnet/api/system.threading.tasks.task.whenall?view=net-10.0) espera todas as tarefas fornecidas chegarem a um estado terminal. Uma falha basta para o conjunto falhar, mesmo se também houver cancelamento. Sem falhas, um cancelamento basta para o conjunto terminar cancelado. Só quando todas têm sucesso obtemos o array completo.

Ao observar a tarefa com `await`, normalmente recebemos uma das exceções. Inspecionar só o `catch` deixa um buraco no diagnóstico. Já `Exception` é uma `AggregateException` que podemos examinar depois da conclusão. Uma operação também pode produzir exceções aninhadas. Contar exceções e contar lojas seria a mesma coisa apenas sob condições específicas.

## Uma bancada para trocar a regra de uma rota

Retome a pasta do capítulo 6. Deixe a classe `Feira` como controle dos experimentos anteriores. Vamos variar as rotas e o cliente de prova, mantendo o ciclo de vida do Kestrel. Crie o arquivo abaixo.

**Arquivo `Radar/Bancada.cs`**

```csharp
using System.Net;

static class Bancada
{
    public static async Task<int> Rodar(Action<WebApplication> mapear,
        Func<HttpClient, Task<int>> prova)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
        await using var app = builder.Build();
        mapear(app);
        await app.StartAsync();
        try
        {
            using var cliente = new HttpClient(new SocketsHttpHandler { UseProxy = false })
            {
                BaseAddress = new Uri(app.Urls.Single()),
                Timeout = TimeSpan.FromSeconds(15)
            };
            return await prova(cliente);
        }
        finally { await app.StopAsync(); }
    }
}
```

A primeira função configura a aplicação antes de ela iniciar. A segunda só recebe um cliente quando já conhecemos o endereço. O `finally` impede que a exceção de uma prova pule a parada do servidor. A porta dinâmica e o loopback continuam permitindo o estudo com o Docker sem acesso externo.

**Arquivo `Radar/Falhas.cs`**

```csharp
static class Falhas
{
    public static Task<int> Executar(bool primeira) =>
        Bancada.Rodar(app =>
        {
            app.MapGet("/ofertas/{loja}", IResult (string loja) => loja switch
            {
                "Norte" => Results.StatusCode(502),
                "Sul" => Results.Ok(new Oferta("Sul", 3800, 200)),
                "Leste" => Results.StatusCode(503),
                _ => Results.NotFound()
            });
        }, async cliente =>
        {
            var pedidos = Cotacao.Lojas.Select(loja => Cotacao.Ler(cliente, loja)).ToArray();
            var conjunto = Task.WhenAll(pedidos);
            try { await conjunto; }
            catch (HttpRequestException erro) when (conjunto.IsFaulted)
            {
                Console.WriteLine($"await observou {(int?)erro.StatusCode}");
            }

            var falhas = new List<string>();
            int aceitas = 0;
            for (int i = 0; i < pedidos.Length; i++)
            {
                var tarefa = pedidos[i];
                if (tarefa.IsCompletedSuccessfully)
                {
                    var oferta = await tarefa;
                    Console.WriteLine($"parcial {oferta.Loja}={oferta.Total}");
                    if (oferta is { Loja: "Sul", Total: 4000 }) aceitas++;
                }
                else if (tarefa.IsFaulted &&
                    tarefa.Exception!.InnerException is HttpRequestException erro)
                {
                    if (!primeira || falhas.Count == 0)
                        falhas.Add($"{Cotacao.Lojas[i]}={(int?)erro.StatusCode}");
                }
            }
            int total = conjunto.Exception?.Flatten().InnerExceptions.Count ?? 0;
            Console.WriteLine($"agregadas={total} registradas={falhas.Count} {string.Join(" ", falhas)}");
            Console.WriteLine("Comparação incompleta. Compra suspensa.");
            return aceitas == 1 && total == 2 && falhas.SequenceEqual(["Norte=502", "Leste=503"])
                ? 0 : 20;
        });
}
```

Norte simula uma resposta inválida de uma dependência, representada pelo gateway com 502. Leste simula serviço temporariamente indisponível, com 503. Os status são produzidos pela rota. Não há uma segunda rede real atrás do gateway. `Cotacao.Ler`, do capítulo 3, pede sucesso antes de desserializar. Por isso as respostas HTTP viram exceções no cliente.

Leia o código seguindo o índice 1. A tarefa pertence a Sul, ainda que tenha sido a última a responder. O conjunto não forneceu um array, mas a tarefa individual completou com sucesso. O segundo `await` nessa tarefa já concluída recupera o valor e não faz outro GET. No índice 2, a exceção individual identifica o status de Leste. Os índices preservam a associação porque materializamos a sequência uma vez, na ordem de `Cotacao.Lojas`.

O modo `primeira` imita o erro de guardar um único incidente. Guarda a primeira falha na ordem do cadastro. Isso é reproduzível, mesmo que o `catch` tenha observado outra loja primeiro. O filtro e a inspeção de `InnerException` aqui são específicos para uma falha HTTP por loja. Ao generalizar, separe dados inválidos, indisponibilidade, cancelamento e falhas inesperadas. Não classifique automaticamente um erro de programação como estoque indisponível.

**Em `Radar/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: ambiente [esperado] | pacotes n | fila | pausa pronta|pendente | encontro fila|juntas | paralelo n grau");
```

**Por**

```csharp
if (args is ["falhas", "primeira" or "todas"])
    return await Falhas.Executar(args[1] == "primeira");

Console.Error.WriteLine("Uso: ambiente [esperado] | pacotes n | fila | pausa pronta|pendente | encontro fila|juntas | paralelo n grau | falhas primeira|todas");
```

## Prove a diferença

Rode cada comando no Bash interativo da raiz do projeto. Como no primeiro capítulo, `-c Release` seleciona a compilação otimizada e os termos após `--` pertencem ao Radar.

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Radar -c Release -- falhas primeira
echo "$?"
docker compose run --rm -T dev dotnet run --project Radar -c Release -- falhas todas
echo "$?"
```

Espere 20 na primeira execução e 0 na segunda. O retorno zero valida a forma de tratar **uma comparação incompleta**. Os dois fornecedores continuam com defeito. A saída relevante da segunda passagem é esta.

```text
parcial Sul=4000
agregadas=2 registradas=2 Norte=502 Leste=503
Comparação incompleta. Compra suspensa.
```

Uma oferta parcial também pode estar errada. Em uma cópia, troque apenas o frete da resposta simulada de Sul de 200 para 201. Rode o segundo comando. A lista de falhas continua completa, mas o parcial vale 4001 e o programa devolve 20. Restaure o frete e confira a volta a zero. Os 4000 são uma previsão para esta prova, sem impor preço fixo às lojas de uma feira real.

Se o primeiro comando devolver 20 por haver apenas uma exceção agregada, investigue o simulador. A falha que procuramos exige `agregadas=2 registradas=1`. Agora acrescente a ação ao mesmo `case` que já encaminha os argumentos. O padrão a seguir, com `"$@"`, será mantido nas demais aulas.

**Em `m`, substitua**

```bash
  help) echo "ambiente | pacotes | fila | pausa | encontro | paralelo | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "ambiente | pacotes | fila | pausa | encontro | paralelo | falhas | dotnet | shell | down" ;;
  falhas) radar falhas "$@" ;;
```

```bash
# Máquina A
./m falhas primeira
echo "$?"
./m falhas todas
echo "$?"
```

Em cada execução, procure três linhas “pedi”. Elas contam as entradas em `Ler`, antes do envio. Para saber quantos GETs chegaram ao servidor, conte na origem. Um redirecionamento, por exemplo, pode produzir outro GET sem uma nova entrada em `Ler`. Enumerar a consulta LINQ outra vez para tentar obter o preço perdido chamaria `Ler` mais três vezes e misturaria dois instantes da feira.

## E se o preço de ontem ainda estivesse disponível?

1. Uma loja guarda o último preço conhecido por uma hora. A equipe quer completar o quadro com esse preço. Como comunicaria a diferença entre a tela informativa e o compromisso de compra?
2. O setor de transporte tem três fontes de previsão de chegada. A regra permite publicar uma faixa com duas respostas. Proponha um resultado para duas respostas e um cancelamento. O que mudaria se fosse o cliente que cancelou a consulta inteira?

### Depois da tentativa

Mostre origem, idade e condição da oferta antiga. Revalide a compra no fornecedor antes de assumi-la. Mesmo que o preço antigo seja maior, ele não prova qual seria o menor agora. Uma alternativa é solicitar autorização explícita para comparar apenas lojas disponíveis e registrar essa decisão.

Duas previsões atuais podem atender ao contrato de faixa, desde que o cancelamento tenha sido local à fonte e a faixa deixe explícita a cobertura. Quando o solicitante inteiro desiste, produzir a mesma tela pode ser desperdício. Ainda falta descobrir quem, além do cliente, recebeu essa notícia.

[Voltar ao sumário](Sum%C3%A1rio.md)
