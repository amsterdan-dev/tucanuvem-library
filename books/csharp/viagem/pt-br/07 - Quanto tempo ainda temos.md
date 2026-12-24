# 7. Quanto tempo ainda temos

O ônibus de Nina sai em dez minutos. A agência tenta falar com uma pousada que está reiniciando e com uma viação que já disse “lotado”. Se repetir os dois pedidos até alguém responder diferente, quanto tempo sobrará para procurar outra saída?

Escreva as respostas em duas colunas. A pousada pode voltar sem que o pedido mude. A viação já decidiu sobre aquela oferta. Para ela, uma nova data seria uma nova intenção.

## Escolha antes de contar

O contrato do teste usa 503 para uma parada transitória e 409 para uma recusa que o cliente não deve repetir automaticamente. Esses significados pertencem à operação estudada. Um conflito de versão em outra API poderia pedir uma leitura nova antes da tentativa seguinte.

Em `aulas/07.cs` limite o atendimento a três tentativas totais ou seis segundos, o que acontecer primeiro. A espera usa o mesmo token do pedido. Assim o tempo entre tentativas também consome a parte da noite que ainda temos. Os seis segundos pertencem a uma chamada de `Tentar`, incluindo suas repetições. Cada rota do ensaio começa com seu próprio orçamento.

```csharp
using System.Net.Http.Headers;

static partial class Viagem
{
    static TimeSpan? Proxima(int n, RetryConditionHeaderValue? aviso,
                             DateTimeOffset agora, TimeSpan restante)
    {
        var local = TimeSpan.FromMilliseconds(30 * n);
        var pedido = aviso?.Delta ?? (aviso?.Date - agora) ?? TimeSpan.Zero;
        var espera = pedido > local ? pedido : local;
        return espera < restante ? espera : null;
    }

    static async Task<int> Tentar(HttpClient http, string caminho, bool erro,
                                  CancellationToken chamada = default, TimeSpan? limite = null)
    {
        var relogio = TimeProvider.System;
        var inicio = relogio.GetTimestamp();
        var total = limite ?? TimeSpan.FromSeconds(6);
        using var prazo = CancellationTokenSource.CreateLinkedTokenSource(chamada);
        prazo.CancelAfter(total);
        for (int n = 1; ; n++)
        {
            TimeSpan atraso;
            using (var r = await http.PutAsync(caminho, null, prazo.Token))
            {
                prazo.Token.ThrowIfCancellationRequested();
                int status = (int)r.StatusCode;
                if (n == 3 || r.IsSuccessStatusCode || (!erro && status != 503)) return status;
                var espera = Proxima(n, r.Headers.RetryAfter, relogio.GetUtcNow(),
                                     total - relogio.GetElapsedTime(inicio));
                if (espera is null) return status;
                atraso = espera.Value;
            }
            await Task.Delay(atraso, prazo.Token);
        }
    }

    sealed class SemResposta : HttpMessageHandler
    {
        public int Chamadas { get; private set; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage pedido, CancellationToken ct)
        {
            Chamadas++;
            await Task.Delay(Timeout.Infinite, ct).WaitAsync(TimeSpan.FromSeconds(3));
            throw new Exception("espera terminou sem cancelamento");
        }
    }

    public static async Task Aula07(bool erro, string[] args)
    {
        int falhas = 0, recusas = 0, parada = 0;
        await using var app = Servidor();
        app.MapPut("/transitoria", () => Results.StatusCode(++falhas == 1 ? 503 : 200));
        app.MapPut("/recusa", () => { recusas++; return Results.Conflict(); });
        app.MapPut("/parada", () => { parada++; return Results.StatusCode(503); });
        int adiadas = 0, interrompidas = 0;
        using var passageira = new CancellationTokenSource();
        app.MapPut("/amanha", (HttpResponse r) =>
        {
            adiadas++;
            r.Headers.RetryAfter = "10";
            return Results.StatusCode(503);
        });
        app.MapPut("/desistencia", () =>
        {
            interrompidas++;
            passageira.Cancel();
            return Results.StatusCode(503);
        });
        using var http = await Cliente(app);
        int a = await Tentar(http, "/transitoria", erro);
        int b = await Tentar(http, "/recusa", erro);
        int c = await Tentar(http, "/parada", erro);
        int d = await Tentar(http, "/amanha", erro);
        try
        {
            await Tentar(http, "/desistencia", erro, passageira.Token);
            throw new Exception("desistência ignorada");
        }
        catch (OperationCanceledException) when (passageira.IsCancellationRequested) {}
        var silencio = new SemResposta();
        using var lento = new HttpClient(silencio) { Timeout = Timeout.InfiniteTimeSpan };
        try
        {
            await Tentar(lento, "http://exemplo.invalid/", false, limite: TimeSpan.FromMilliseconds(200));
            throw new Exception("prazo ignorado");
        }
        catch (OperationCanceledException) when (silencio.Chamadas == 1) {}
        Console.WriteLine("prazo esgotado na primeira tentativa");
        var agora = DateTimeOffset.UnixEpoch;
        var aviso = new RetryConditionHeaderValue(agora.AddSeconds(2));
        Exigir(Proxima(1, aviso, agora, TimeSpan.FromSeconds(3)) == TimeSpan.FromSeconds(2) &&
               Proxima(1, aviso, agora, TimeSpan.FromSeconds(2)) is null &&
               Proxima(2, aviso, agora.AddSeconds(3), TimeSpan.FromSeconds(1)) == TimeSpan.FromMilliseconds(60),
               "data de retorno");
        Console.WriteLine($"adiadas={adiadas} interrompidas={interrompidas}");
        Exigir(d == 503 && adiadas == 1 && interrompidas == 1, "orçamento ignorado");
        Console.WriteLine($"chamadas={falhas}/{recusas}/{parada}");
        if (erro && (a != 200 || b != 409 || c != 503 || falhas != 2 || recusas != 3 || parada != 3))
            throw new Exception("controle das tentativas");
        Exigir(a == 200 && b == 409 && c == 503 && falhas == 2 && recusas == 1 && parada == 3,
               "tentativas sem critério");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 07 aula
docker compose run --rm -T dev bash montar 07 erro

./m aula 07
./m erro 07
docker compose run --rm -T dev bash validar 07
```

`chamadas=2/1/3` conta comportamentos diferentes. A primeira rota se recupera na segunda chamada. A segunda recusa uma vez. A terceira nunca volta e o cliente desiste na terceira chamada. No modo de erro o resultado HTTP final é o mesmo. Apenas a contagem da segunda rota denuncia que a agência gastou tempo e recursos repetindo a recusa.

## Faça as contas de trás para frente

Suponha um orçamento de seis segundos com três tentativas de dois segundos. Ainda cabem 30 e 60 milissegundos de espera? A soma já passou do limite. O token externo interrompe o conjunto. Se precisar reservar um segundo para responder ao passageiro, retire esse segundo antes de distribuir o restante.

Agora coloque a mesma regra de três tentativas no gateway, na agência e no fornecedor. No pior encadeamento, uma ação inicial pode produzir 27 chamadas ao último serviço. A repetição que deveria ajudar a recuperação pode manter um serviço saturado. Escolha um responsável pela repetição e propague o tempo restante.

## Vale a pena voltar em dez segundos?

A pousada responde 503 com `Retry-After: 10`. Restam seis segundos para atender Nina. Se o cliente reduzir a espera para cinco, chegará antes da hora sugerida. Se dormir dez, perderá o prazo. Neste caso devolvemos a indisponibilidade imediatamente e deixamos a agência decidir se oferece outra pousada.

A [seção 10.2.3 da RFC 9110](https://www.rfc-editor.org/rfc/rfc9110.html#section-10.2.3) permite expressar a espera em segundos ou como uma data HTTP. O cliente lê [`RetryAfter`](https://learn.microsoft.com/dotnet/api/system.net.http.headers.httpresponseheaders.retryafter?view=net-10.0). Em `Proxima`, uma data vira duração por subtração. Entre a espera indicada e a pausa local de 30 ou 60 milissegundos, escolhemos a maior. Se ela consumir todo o saldo, nem sequer haverá tempo de enviar o pedido. Por isso o teste de igualdade também encerra o laço.

Acompanhe a prova sem esperar dois segundos de verdade. Fixamos o relógio em `UnixEpoch`, apenas uma origem conveniente, e agendamos o retorno para dois segundos depois. Com três segundos de saldo cabem os dois de espera. Com dois, desistimos. Um segundo depois da hora indicada, a segunda tentativa ainda respeita a pausa local de 60 milissegundos.

Por que há duas leituras do [`TimeProvider`](https://learn.microsoft.com/dotnet/api/system.timeprovider?view=net-10.0)? A data do fornecedor exige um relógio civil em UTC, sujeito a diferenças entre máquinas. Para medir quanto da chamada já passou, usamos os marcadores de tempo do próprio processo. O relógio local não corrige um fornecedor com a data errada.

Em `/desistencia`, o servidor de ensaio dispara o pedido de Nina para parar assim que recebe a primeira tentativa. Ele alcança esse sinal porque os dois papéis vivem no mesmo processo. A fonte ligada propaga tanto a decisão dela quanto o prazo à chamada HTTP e à espera. O cancelamento encerra a espera da agência. Para saber se o fornecedor já gravou algo ainda precisamos do comprovante do capítulo 4.

Agora retire a decisão da passageira da experiência. O manipulador `SemResposta` fica esperando dentro do processo, sem enviar nada à rede. Desativamos o prazo do próprio `HttpClient` e encurtamos o de `Tentar` para 200 milissegundos. Procure `prazo esgotado na primeira tentativa`. Se `CancelAfter` faltar ou se a chamada não repassar o cancelamento, o limite de segurança de três segundos interrompe o teste com `TimeoutException`. Essa exceção indica falha da prova.

Repita `./m aula 07` e procure `adiadas=1 interrompidas=1`. Depois de guardar o original fora de `aulas`, em `aulas/07.cs` substitua apenas `r.Headers.RetryAfter` por `null` na chamada de `Proxima`. A resposta de `/amanha` permanece 503, mas a contagem vai a três e surge `FALHA 07 orçamento ignorado`. Restaure a leitura do cabeçalho. O teste das datas continua verde durante esse defeito porque ele verifica o cálculo, enquanto a rota verifica se o cálculo recebe a indicação real.

## Além do pequeno laço

O [guia de resiliência HTTP do .NET](https://learn.microsoft.com/en-us/dotnet/core/resilience/http-resilience) apresenta estratégias para limitar concorrência, aplicar prazos, repetir e abrir o circuito. Um circuito aberto deixa de mandar chamadas por um período após uma sequência relevante de falhas. A retomada gradual testa se o destino voltou. Uma variação aleatória nos intervalos evita que muitos clientes acordem juntos.

Aqui a parte local dos intervalos é fixa para facilitar a reprodução. O exercício cobre respostas HTTP, sem transformar qualquer exceção em sinal verde para repetir. Antes de repetir uma escrita, recupere o raciocínio da reserva V7. O fornecedor pode ter concluído a primeira tentativa. E se o passageiro não puder esperar? Uma agência pode guardar o pedido, entregar um protocolo de consulta e continuar depois. Para isso a próxima mensagem precisa sobreviver à ausência de quem vai lê-la.

---

[O endereço que o passageiro conhece](06%20-%20O%20endere%C3%A7o%20que%20o%20passageiro%20conhece.md) · [Sumário](Sum%C3%A1rio.md) · [Uma mensagem que espera pelo leitor](08%20-%20Uma%20mensagem%20que%20espera%20pelo%20leitor.md)
