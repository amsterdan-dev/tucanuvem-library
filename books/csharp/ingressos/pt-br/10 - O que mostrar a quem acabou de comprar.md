# 10. O que mostrar a quem acabou de comprar

A colega que cuida do aplicativo propõe um atraso de 500 milissegundos antes de recarregar o mapa. Faça duas previsões. O que acontece quando o projetor termina em 10 milissegundos? E quando passa três segundos parado?

O cliente já tem uma medida melhor do que o relógio. O recibo informa a posição que precisa estar refletida na leitura. Vamos usar esse número como limite inferior. A requisição `GET /sessoes/{id}?minima=1` aceita um mapa na versão 1, 2 ou 20. Um mapa na versão 0 precisa de um tratamento diferente.

## Um pedido de leitura explícito

| Condição | Resposta | Ação do aplicativo |
| --- | --- | --- |
| Sem exigência | 200 com o mapa disponível | Mostrar a versão da tela |
| Versão igual ou superior | 200 com o mapa disponível | Atualizar a exibição |
| Versão inferior | 409 com atual e mínima | Manter o recibo e indicar atualização pendente |
| Mínima negativa ou inválida | 400 | Corrigir o pedido |

Escolhemos 409 para o conflito entre o requisito do cliente e o estado atual da projeção. É uma convenção desta API dentro da [semântica de HTTP](https://www.rfc-editor.org/rfc/rfc9110.html). Aqui nenhum GET cria um trabalho de atualização. Evitamos responder como se o servidor tivesse acabado de aceitar uma tarefa em segundo plano.

**Em `src/Api/Program.cs`, substitua**

```csharp
var app = builder.Build();

app.MapGet("/sessoes/{id:guid}", (Guid id, Projetor painel, CancellationToken ct) => painel.Ler(id, ct));
app.MapPost("/sessoes/{id:guid}/projetar",
    (Guid id, Projetor painel, CancellationToken ct) => painel.Avancar(id, ct));
```

**Por**

```csharp
var app = builder.Build();

app.MapGet("/sessoes/{id:guid}",
    async (Guid id, int? minima, Projetor painel, HttpResponse resposta, CancellationToken ct) =>
{
    resposta.Headers.CacheControl = "no-store";
    if (minima is < 0) return Results.BadRequest();
    var mapa = await painel.Ler(id, ct);
    if (minima is int v && mapa.Versao < v)
        return Results.Conflict(new Atraso(mapa.Versao, v));
    return Results.Ok(mapa);
});
app.MapPost("/sessoes/{id:guid}/projetar",
    (Guid id, Projetor painel, CancellationToken ct) => painel.Avancar(id, ct));
```

**Em `src/Api/Program.cs`, substitua**

```csharp

public partial class Program;
```

**Por**

```csharp

public partial class Program;
public record Atraso(int Atual, int Minima);
```

`no-store` evita guardar uma resposta que depende do progresso do mapa. O GET não toca no mecanismo de escrita nem aciona o projetor. Confira a condição de igualdade. Esperar por uma versão estritamente superior deixaria a última pessoa da fila esperando por uma venda que talvez nunca ocorra.

## Veja a diferença nos dois terminais

```bash
# Máquina A
./m watch
```

```bash
# Máquina B, depois do anúncio da porta
./m shell
```

```bash
# dev
id=$(cat /proc/sys/kernel/random/uuid)
op=$(cat /proc/sys/kernel/random/uuid)
url="http://localhost:5600/sessoes/$id"
pedido=$(jq -nc --arg op "$op" '{operacao:$op,lugar:3,esperada:0}')
curl -fsS --json "$pedido" "$url/comandos" | jq
curl -fsS "$url" | jq
curl -si "$url?minima=1"
curl -fsS -X POST "$url/projetar" | jq
curl -fsS "$url?minima=1" | jq
exit
```

Veja os resultados na ordem. Primeiro um recibo na posição 1. Depois o mapa na posição 0, ainda com o 3 livre. Usamos `-i` para observar o 409 e o corpo com `atual` e `minima`. O POST de projeção mostra três lugares livres. A última consulta já alcançou a versão do recibo. Pare o servidor de A com Ctrl+C. Execute o bloco inteiro para repetir com uma sessão inédita.

## Simule o aplicativo

**Arquivo `tests/Checks/ReciboTests.cs`**

```csharp
using System.Net;
using System.Net.Http.Json;
using Xunit;

public class ReciboTests
{
    private readonly string url = $"/sessoes/{Guid.NewGuid()}";

    [Fact]
    public async Task Aguarda()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var app = new Ensaio();
        using var http = app.CreateClient();
        var primeiro = new Pedido(Guid.NewGuid(), 3, 0);
        var r = await http.PostAsJsonAsync(url + "/comandos", primeiro, ct);
        r.EnsureSuccessStatusCode();
        var recibo = await r.Content.ReadFromJsonAsync<Recibo>(ct);
        Assert.Equal(new Recibo(primeiro.Operacao, 1), recibo);
        using var repetida = await http.PostAsJsonAsync(url + "/comandos", primeiro, ct);
        Assert.Equal(HttpStatusCode.OK, repetida.StatusCode);
        Assert.Equal(recibo, await repetida.Content.ReadFromJsonAsync<Recibo>(ct));
        using var troca = await http.PostAsJsonAsync(url + "/comandos", primeiro with { Lugar = 4 }, ct);
        Assert.Equal(HttpStatusCode.Conflict, troca.StatusCode);
        var alvo = url + $"?minima={recibo!.Versao}";
        var resposta = await http.GetAsync(alvo, ct);
        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        Assert.Equal(new Atraso(0, 1), await resposta.Content.ReadFromJsonAsync<Atraso>(ct));
        Assert.True(resposta.Headers.CacheControl?.NoStore);
        Assert.Equal(0, (await http.GetFromJsonAsync<Mapa>(url, ct))!.Versao);
        var segundo = new Pedido(Guid.NewGuid(), 1, 1);
        (await http.PostAsJsonAsync(url + "/comandos", segundo, ct)).EnsureSuccessStatusCode();
        (await http.PostAsync(url + "/projetar", null, ct)).EnsureSuccessStatusCode();
        var mapa = await http.GetFromJsonAsync<Mapa>(alvo, ct);
        Assert.Equal(2, mapa!.Versao);
        Assert.Equal([2, 4], mapa.Livres);
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync(url + "?minima=2", ct)).StatusCode);
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("x")]
    public async Task MinimaInvalida(string valor)
    {
        await using var app = new Ensaio();
        using var http = app.CreateClient();
        var r = await http.GetAsync(url + "?minima=" + valor, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }
}
```

```bash
# Máquina
./m only ReciboTests
./m test
```

Três casos novos e 38 no total. O primeiro pede a versão do recibo antes da atualização. Depois confirma outra venda e só então aciona o projetor. O mesmo endereço que devolvia atraso agora entrega a versão 2. O pedido de mínima 2 também funciona.

**Experimente.** Troque `mapa.Versao < v` por `mapa.Versao <= v` e execute `ReciboTests`. Observe qual consulta falha. Restaure a condição.

**Decisão para o cliente.** Limite a espera com um prazo, faça poucas novas consultas com intervalos crescentes e permita sair com o recibo. Guarde a maior versão vista por sessão se quiser impedir que a tela volte no tempo. O mesmo número em outra sessão não tem significado. E se a pessoa realmente quiser ver a versão 1, mesmo depois da versão 2? Vamos separar essa intenção.

## Dois conflitos, duas decisões

No teste `Aguarda` há dois pedidos com resposta 409. Qual deles pode funcionar mais tarde sem alterar um único dado? O que acontece se você atender aos dois com um botão de repetir?

**Resposta comentada.** A consulta com versão mínima pode funcionar quando o projetor alcançar o recibo. Já o envio para o lugar 4 reutiliza a operação do 3. Esperar não muda o pedido original. Mostre o recibo ao atendente e peça uma nova decisão para a troca. A repetição idêntica da reserva do 3 já devolveu 200 antes de o mapa chegar à versão 1.

**A seguir** · [11. Quatro cadeiras livres e duas vendas](11%20-%20Quatro%20cadeiras%20livres%20e%20duas%20vendas.md)
