# 7. Quanto tempo ainda temos

O ônibus de Nina sai em dez minutos. A agência tenta falar com uma pousada que está reiniciando e com uma viação que já disse “lotado”. Se repetir os dois pedidos até alguém responder diferente, quanto tempo sobrará para procurar outra saída?

Escreva as respostas em duas colunas. A pousada pode voltar sem que o pedido mude. A viação já decidiu sobre aquela oferta. Para ela, uma nova data seria uma nova intenção.

## Escolha antes de contar

O contrato do teste usa 503 para uma parada transitória e 409 para uma recusa que o cliente não deve repetir automaticamente. Esses significados pertencem à operação estudada. Um conflito de versão em outra API poderia pedir uma leitura nova antes da tentativa seguinte.

Em `aulas/07.cs` limite o atendimento a três tentativas totais ou seis segundos, o que acontecer primeiro. A espera usa o mesmo token do pedido. Assim o tempo entre tentativas também consome a parte da noite que ainda temos.

```csharp
static partial class Viagem
{
    static async Task<int> Tentar(HttpClient http, string caminho, bool erro)
    {
        using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(6));
        for (int n = 1; ; n++)
        {
            using var r = await http.PutAsync(caminho, null, prazo.Token);
            int status = (int)r.StatusCode;
            if (n == 3 || r.IsSuccessStatusCode || (!erro && status != 503)) return status;
            await Task.Delay(TimeSpan.FromMilliseconds(30 * n), prazo.Token);
        }
    }

    public static async Task Aula07(bool erro, string[] args)
    {
        int falhas = 0, recusas = 0, parada = 0;
        await using var app = Servidor();
        app.MapPut("/transitoria", () => Results.StatusCode(++falhas == 1 ? 503 : 200));
        app.MapPut("/recusa", () => { recusas++; return Results.Conflict(); });
        app.MapPut("/parada", () => { parada++; return Results.StatusCode(503); });
        using var http = await Cliente(app);
        int a = await Tentar(http, "/transitoria", erro);
        int b = await Tentar(http, "/recusa", erro);
        int c = await Tentar(http, "/parada", erro);
        Console.WriteLine($"chamadas={falhas}/{recusas}/{parada}");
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

## Além do pequeno laço

O [guia de resiliência HTTP do .NET](https://learn.microsoft.com/en-us/dotnet/core/resilience/http-resilience) apresenta estratégias para limitar concorrência, aplicar prazos, repetir e abrir o circuito. Um circuito aberto deixa de mandar chamadas por um período após uma sequência relevante de falhas. A retomada gradual testa se o destino voltou. Uma variação aleatória nos intervalos evita que muitos clientes acordem juntos.

Aqui os intervalos são fixos para facilitar a reprodução. O exercício cobre respostas HTTP, sem transformar qualquer exceção em sinal verde para repetir. Antes de repetir uma escrita, recupere o raciocínio da reserva V7. O fornecedor pode ter concluído a primeira tentativa. E se o passageiro não puder esperar? Uma agência pode guardar o pedido, entregar um protocolo de consulta e continuar depois. Para isso a próxima mensagem precisa sobreviver à ausência de quem vai lê-la.

---

[O endereço que o passageiro conhece](06%20-%20O%20endere%C3%A7o%20que%20o%20passageiro%20conhece.md) · [Sumário](Sum%C3%A1rio.md) · [Uma mensagem que espera pelo leitor](08%20-%20Uma%20mensagem%20que%20espera%20pelo%20leitor.md)
