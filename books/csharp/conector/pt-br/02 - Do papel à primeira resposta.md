# 2. Do papel à primeira resposta

Uma loja fechou sem vender nada. Outra não mandou o fechamento. É razoável escrever zero para as duas?

A primeira cumpriu a obrigação de prestar contas. A segunda precisa de acompanhamento. Se o relatório que falta virar uma resposta normal, deixa de aparecer na lista de pendências. Uma decisão de protocolo acabou de mudar o trabalho de quem fecha a loja.

## Percorra uma consulta

A loja conhece o número 7. Ela completa o caminho `/v1/relatorios/{id}` e envia uma requisição GET. O servidor HTTP do ASP.NET Core, Kestrel, recebe a requisição. O roteamento encontra o método associado ao caminho. O manipulador recebe o número convertido e pode decidir se o relatório existe. O cliente observa um código de estado, cabeçalhos e o corpo da resposta.

![O caixa pede o relatório 7, recebe 790 centavos e consulta o 8. O serviço informa a ausência com 404.](imagens/caixa.png)

Abra `Base.cs`. `Servidor` cria a aplicação de estudo. A porta zero pede ao sistema uma porta livre, acessível aqui só no endereço local. `Cliente` inicia a aplicação e lê o endereço escolhido. Assim usamos uma conexão de verdade e evitamos escolher uma porta que outra aula já esteja usando.

Em `aulas/02.cs`, transcreva os quatro papéis para `Diario`. O campo `Minuto` conta minutos desde o início do dia e será importante quando buscarmos uma lista de vendas. O `Id` da venda distingue os papéis. O 7 identifica o fechamento a que todos pertencem neste exemplo.

```csharp
static partial class Conector
{
    record Venda(int Id, int Minuto, int Centavos, bool Confirmada);
    static readonly Venda[] Diario = [
        new(1, 600, 500, true), new(2, 605, 300, false),
        new(3, 610, 210, true), new(4, 610, 80, true)
    ];

    static void VersaoUm(WebApplication app, bool inventar = false,
        bool renomear = false, bool misturar = false)
    {
        app.MapGet(Rota, (int id) =>
        {
            if (id != 7 && !inventar)
                return Results.Problem(statusCode: 404, title: "Fechamento indisponível");
            int total = Diario.Where(x => misturar || x.Confirmada).Sum(x => x.Centavos);
            if (renomear) return Results.Ok(new { id, total });
            return Results.Ok(new { id, totalCentavos = total });
        });
    }

    public static async Task Aula02(bool erro, string[] args)
    {
        await using var app = Servidor();
        VersaoUm(app, inventar: erro);
        using var http = await Cliente(app);
        var certo = await http.GetFromJsonAsync<JsonElement>("/v1/relatorios/7");
        if (certo.GetProperty("totalCentavos").GetInt32() != 790) throw new Exception("caixa");
        using var falta = await http.GetAsync("/v1/relatorios/8");
        Console.WriteLine($"caixa={certo} ausente={(int)falta.StatusCode}");
        Exigir(falta.StatusCode == HttpStatusCode.NotFound &&
               falta.Content.Headers.ContentType?.MediaType == "application/problem+json",
               "ausência virou sucesso");
    }
}
```

## Decida o significado do 404

O serviço é dono de um único fechamento. Qualquer outra identificação válida mas desconhecida deve produzir 404. `Results.Problem` constrói uma resposta padronizada de erro. O tipo de mídia `application/problem+json` permite ao cliente reconhecer a estrutura. O [RFC 9457](https://www.rfc-editor.org/rfc/rfc9457.html) descreve campos como `type` para identificar uma espécie de problema e `title` para explicá-lo brevemente. Evite tomar decisões pela frase do título. Uma edição de texto ou uma tradução quebraria o consumidor.

Neste caso o código já distingue a situação necessária. Se pedirmos um identificador que nem cabe no inteiro, a [vinculação de parâmetros do ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/parameter-binding?view=aspnetcore-10.0) pode recusar a entrada antes da nossa função. Esse é outro teste. Não prometa que todas as rejeições da infraestrutura terão exatamente o corpo que você desenhou no manipulador.

```bash
docker compose run --rm -T dev bash montar 02 aula
docker compose run --rm -T dev bash montar 02 erro

./m aula 02
./m erro 02
docker compose run --rm -T dev bash validar 02
```

O caminho defeituoso deixa o relatório 8 passar pela mesma soma do 7. O primeiro teste continua verde, inclusive com 790 centavos. Só o segundo pedido revela `ausente=200`. Restaure a verificação e procure `ausente=404`.

## Experimento no balcão

Troque temporariamente todas as confirmações por `false`. Qual asserção da aula deve mudar? Qual permanece?

**Resposta.** A soma esperada do fechamento 7 cai para zero. O relatório 8 continua ausente. Se o teste de ausência mudar junto, investigue onde o programa confundiu existência com presença de vendas. Restaure o diário. Até agora foi o próprio autor do serviço quem escreveu a consulta em C#. A seguir vamos entregar o mesmo endereço a um programa construído apenas a partir do acordo da loja.

---

[Que valor a loja prometeu](01%20-%20Que%20valor%20a%20loja%20prometeu.md) · [Sumário](Sum%C3%A1rio.md) · [A loja que não pode atualizar](03%20-%20A%20loja%20que%20n%C3%A3o%20pode%20atualizar.md)
