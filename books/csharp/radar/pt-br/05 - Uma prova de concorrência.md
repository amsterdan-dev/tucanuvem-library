# 5. Uma prova de concorrência

A nova versão encontrou a oferta em menos de meio segundo. A equipe comemora as três consultas simultâneas. Lia pergunta se uma das lojas apenas respondeu do cache. Um cronômetro conseguiria encerrar a discussão?

Vamos construir um teste que uma versão sequencial não consegue vencer nem em uma máquina mais rápida. Depois vamos limitar a capacidade do contêiner a uma CPU e verificar se a prova continua passando.

## Mude a regra da porta, sem mudar os preços

Peça a três pessoas que entrem na sala. A primeira só pode sair depois que as outras duas entrarem. Uma pessoa que espera a anterior voltar para convidar a próxima ficará presa na primeira visita.

Na loja simulada, cada chamada se registra no diário, chega a um ponto de encontro e aguarda. A terceira chegada abre o portão para todas. Depois disso, cada loja ainda cumpre sua própria demora. O diário e o portão respondem a perguntas complementares. O portão força uma oportunidade de sobreposição e o diário mede o pico e a saída.

```text
cliente em fila    Norte entra e espera ─────────────── prazo esgota
                   Sul só seria pedida depois de Norte

cliente concorrente      entrada no portão        preparação
Norte              ───────●·············┬────────── 300 ms
Sul                ───────────●·········┼────────── 180 ms
Leste              ────────────────●····┴──────────  60 ms
                                    três chegaram
```

As posições de entrada são ilustrativas. Uma chamada enviada primeiro pode ser a última a alcançar o manipulador. O que a prova requer é a interseção dos três intervalos. O portão é uma ferramenta de teste. Instalá-lo no fluxo de pedidos reais faria duas pessoas dependerem da chegada de uma terceira.

## Conserve o caso de controle

Retome o capítulo 4. Em `Feira.Medir`, ofereça uma espera opcional. A versão antiga continua passando apenas a estratégia e o pico esperado. O novo argumento recebe uma função capaz de aguardar o encontro e perceber cancelamento.

**Em `Radar/Feira.cs`, substitua**

```csharp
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
```

**Por**

```csharp
    public static async Task<int> Medir(Func<HttpClient, Task<Oferta[]>> consultar, int pico,
        Func<CancellationToken, Task>? reunir = null)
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
                if (reunir != null)
                {
                    try { await reunir(ct); }
                    catch (TimeoutException) { return Results.Conflict(); }
                }
```

A nova espera fica depois de `Entrar` e dentro do `try`. Assim, o `finally` existente conta a saída mesmo quando a rota devolve um erro. O contrato particular deste simulador escolhe **409 Conflict** para sinalizar que a composição do grupo não permitiu avançar. O navegador não é obrigado a traduzir um atraso em 409. Este é um resultado deliberado do servidor local.

A chamada com `reunir` ausente continua sem portão. Esse controle é valioso. Se a estratégia antiga deixar de funcionar até em `./m fila`, investigue o que mudou na bancada antes de atribuir a falha à concorrência.

## Inicie as leituras e só depois aguarde o conjunto

**Arquivo `Radar/Encontro.cs`**

```csharp
using System.Net;

sealed class Encontro
{
    readonly TaskCompletionSource abrir = new(
        TaskCreationOptions.RunContinuationsAsynchronously);
    int chegadas;

    async Task Aguardar(CancellationToken ct)
    {
        if (Interlocked.Increment(ref chegadas) == 3)
            abrir.TrySetResult();
        await abrir.Task.WaitAsync(TimeSpan.FromSeconds(4), ct);
    }

    static Task<Oferta[]> Juntas(HttpClient cliente)
    {
        Task<Oferta>[] pedidos = Cotacao.Lojas
            .Select(loja => Cotacao.Ler(cliente, loja))
            .ToArray();
        return Task.WhenAll(pedidos);
    }

    public static async Task<int> Provar(bool emFila)
    {
        var encontro = new Encontro();
        Func<HttpClient, Task<Oferta[]>> consultar = emFila ? Cotacao.EmFila : Juntas;
        try
        {
            return await Feira.Medir(consultar, 3, encontro.Aguardar);
        }
        catch (HttpRequestException erro) when (erro.StatusCode == HttpStatusCode.Conflict)
        {
            Console.Error.WriteLine($"Encontro incompleto: {encontro.chegadas}/3 (409)");
            return 17;
        }
    }
}
```

Três decisões no cliente merecem uma leitura lenta.

**A primeira operação acontece em `Ler`.** `Select` descreve como mapear um nome para uma tarefa. Para essa sequência, a avaliação é adiada. `ToArray` percorre os três nomes uma vez, chama `Ler` para cada um e guarda as tarefas. Cada chamada executa seu início síncrono e pode devolver uma tarefa pendente. O método de seleção não contém um `await` que espere o resultado antes de avançar.

**O array fixa a identidade das chamadas.** Passar a sequência diretamente a `WhenAll` também a enumeraria. Guardamos o array para poder inspecionar as mesmas tarefas mais tarde. Se guardássemos apenas a consulta LINQ e a enumerássemos uma vez para diagnosticar e outra para combinar os resultados, poderíamos emitir seis GETs. Ao revisar um código desse tipo, circule o ponto de enumeração.

**[Task.WhenAll](https://learn.microsoft.com/en-us/dotnet/api/system.threading.tasks.task.whenall?view=net-10.0) acompanha o conjunto.** Ele devolve uma tarefa que completa quando todas terminam. Quem iniciou o HTTP foi cada chamada a `Ler`. O método `Juntas` já tem a tarefa que precisa devolver e não precisa de `async`. O `await` em `Feira.Medir` observa essa tarefa. No sucesso, os valores vêm na ordem das tarefas fornecidas. É por isso que `SequenceEqual` continua sendo um bom teste do nosso contrato mesmo quando a resposta de Leste chega primeiro.

Esse arranjo funciona para três chamadas. Com cem mil nomes, materializar tudo de uma vez cria uma grande quantidade de operações pendentes. `WhenAll` não impõe um limite de concorrência. Também não interrompe as outras operações ao receber uma falha. Se houver uma falha, a tarefa combinada registra falha depois de terminarem as demais. Se houver apenas sucessos e pelo menos um cancelamento, termina cancelada. Não presuma que todo pedido obteve uma resposta válida porque uma das lojas já respondeu.

## Por que o portão abre só uma vez?

O objeto `Encontro` pertence a uma única prova. `Interlocked.Increment` incrementa o contador e devolve o novo valor como uma operação atômica. Se dois trabalhadores tentarem registrar a mesma posição, a operação os distingue. Um incremento comum pode ler, calcular e gravar em passos separados. Duas threads que leem 1 antes de gravar podem ambas armazenar 2. O terceiro participante jamais seria reconhecido.

`TrySetResult` conclui a fonte sem valor. As chamadas já pendentes podem prosseguir e a terceira encontra a tarefa pronta. É a diferença do capítulo 4 aplicada à rota. A operação atômica basta para a contagem simples. No diário, `lock` preserva a relação entre vários campos. Escolha a proteção olhando para o conjunto de valores que precisa permanecer coerente.

[WaitAsync](https://learn.microsoft.com/en-us/dotnet/api/system.threading.tasks.task.waitasync?view=net-10.0) limita a espera de cada participante a quatro segundos e aceita o token daquela requisição. Esgotar o prazo individual não conclui nem cancela a fonte compartilhada. Usamos uma fonte nova para o próximo ensaio. Reutilizar uma fonte já aberta deixaria os pedidos seguintes passar sozinhos.

O cliente tem um prazo maior para observar o 409. A leitura de JSON exige sucesso HTTP e lança `HttpRequestException` nessa resposta. O filtro captura apenas o conflito previsto. Uma rota ausente, por exemplo, não deve parecer uma demonstração de execução em fila.

**Em `Radar/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: ambiente [esperado] | pacotes n | fila | pausa pronta|pendente");
```

**Por**

```csharp
if (args is ["encontro", "fila" or "juntas"])
    return await Encontro.Provar(args[1] == "fila");

Console.Error.WriteLine("Uso: ambiente [esperado] | pacotes n | fila | pausa pronta|pendente | encontro fila|juntas");
```

## Produza a falha primeiro

Execute as linhas separadamente. Durante o primeiro comando, depois de “entrou Norte”, a pausa faz parte da prova.

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Radar -c Release -- encontro fila
echo "$?"
docker compose run --rm -T dev dotnet run --project Radar -c Release -- encontro juntas
echo "$?"
```

O primeiro comando deve produzir `Encontro incompleto: 1/3 (409)` e 17. Se o segundo também falhar, procure quantos pedidos foram iniciados antes da primeira resposta. Um limite de conexões no cliente, uma espera inserida na enumeração ou uma máquina severamente sobrecarregada merecem investigação. O prazo sozinho não aponta a causa. No nosso controle, conhecemos a dependência que impediu Sul de começar.

Uma execução de `juntas` apresentou a seguinte ordem. Leia uma vez do ponto de vista do cliente e outra contando as entradas na origem.

```text
pedi Norte
pedi Sul
pedi Leste
entrou Norte ativos=1
entrou Leste ativos=2
entrou Sul ativos=3
recebi Leste total=4100
recebi Sul total=4000
recebi Norte total=4300
consulta=384.2 ms
visitas=3 pico=3 ativos=0
escolha=Sul entregue=4000
```

As tarefas entraram no array na ordem Norte, Sul, Leste. A origem registrou Norte, Leste, Sul. As respostas foram lidas como Leste, Sul, Norte. A ordenação comercial escolheu Sul. Há quatro ordens nessa tela. Qual seu teste deveria fixar? Para este cliente, o contrato exige o array na ordem pedida, o conjunto completo e o menor total entregue. A ordem dos eventos de rede é observação livre.

**Em `m`, substitua**

```bash
  help) echo "ambiente | pacotes | fila | pausa | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "ambiente | pacotes | fila | pausa | encontro | dotnet | shell | down" ;;
  encontro) radar encontro "$@" ;;
```

```bash
# Máquina A
./m encontro fila
echo "$?"
./m encontro juntas
RADAR_CPUS=1 ./m encontro juntas
./m fila
```

Confirme 17, depois três sucessos. Com cota de uma CPU o laboratório chegou a três visitas ativas e devolveu o mesmo preço. Para iniciar o terceiro pedido, basta que os anteriores tenham devolvido o controle enquanto aguardam. A evidência de três pedidos pendentes não exige três núcleos executando instruções ao mesmo tempo.

Como estimativa inicial, os atrasos em fila somam 540 ms. Depois do encontro, a preparação mais demorada toma 300 ms. Na mesma bancada de duas CPUs, medimos 384,2 e 384,6 ms com o portão e 670,8 ms em uma nova passagem de `fila` sem ele. São percursos diferentes. O portão sincroniza o início das preparações, e cada processo cria um cliente novo. Estes tempos ajudam a localizar o trabalho sobreposto. Para estimar o ganho de trocar a estratégia em produção, retire o portão das duas versões, mantenha a mesma carga, aqueça e repita as medições. Não estabeleça um limite de milissegundos como prova de concorrência.

## Uma tela com pré-requisitos

1. Uma matrícula busca o cadastro e só então descobre o curso. O curso permite consultar horários e vagas. A foto depende apenas do número da matrícula já informado. Faça um plano em que nenhuma consulta espere sem necessidade. Que operação pode terminar com erro sem impedir a matrícula?
2. A livraria que responde primeiro quer comprar o destaque do painel. O responsável propõe trocar `WhenAll` por `WhenAny`. Isso preserva a promessa feita à escola?

### Depois da tentativa

Comece a foto e o cadastro. Assim que o cadastro chegar, inicie horários e vagas, ainda que a foto esteja pendente. Esperar foto e cadastro com uma única barreira antes de consultar o curso criaria uma dependência artificial. Uma falha na foto pode permitir um ícone provisório. Vagas indisponíveis exigem uma decisão comercial explícita. A tarefa da foto ainda precisa de tratamento, mesmo se o cadastro falhar.

A primeira resposta observada veio de Leste e custaria 4.100. A segunda custou 4.000. `WhenAny` pode ajudar a exibir progresso, mas não sabe se um preço melhor ainda está a caminho. Conservar a promessa exige aguardar as ofertas necessárias ou provar um limite que torne as restantes irrelevantes. Na próxima decisão, as tarefas deixam de esperar respostas e passam a disputar CPU.

[Voltar ao sumário](Sum%C3%A1rio.md)
