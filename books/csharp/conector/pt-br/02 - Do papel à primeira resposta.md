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
        if (certo.GetProperty("id").GetInt32() != 7 || certo.GetProperty("totalCentavos").GetInt32() != 790) throw new Exception("caixa");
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

O documento da v1 promete 404 nesse caso. A nossa implementação ainda devolve `application/problem+json` e a prova local cobra esse detalhe. Um parceiro que conheça só o documento não pode depender desse corpo. Na versão seguinte vamos conferir outra forma de representar a ausência.

Neste caso o código já distingue a situação necessária. Se pedirmos um identificador que nem cabe no inteiro, a [vinculação de parâmetros do ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/parameter-binding?view=aspnetcore-10.0) pode recusar a entrada antes da nossa função. Esse é outro teste. Não prometa que todas as rejeições da infraestrutura terão exatamente o corpo que você desenhou no manipulador.

Escolha um caminho para as próximas aulas. As duas primeiras linhas executam a experiência passo a passo. As duas seguintes repetem a mesma experiência com o atalho. O modo `erro` liga um defeito só naquela execução. Espere o código de saída 42. A última linha faz o ciclo completo sozinha. Ela confere o caso correto, exige o defeito esperado e volta a conferir o caso correto. Só restaure arquivos se você mesmo os editou numa oficina.

```bash
docker compose run --rm -T dev bash montar 02 aula
docker compose run --rm -T dev bash montar 02 erro

./m aula 02
./m erro 02
docker compose run --rm -T dev bash validar 02
```

O caminho defeituoso deixa o relatório 8 passar pela mesma soma do 7. O primeiro teste continua verde, inclusive com 790 centavos. Só o segundo pedido revela `ausente=200`. Rode `./m aula 02` de novo e procure `ausente=404`.

## Experimento no balcão

Troque temporariamente todas as confirmações por `false`. Qual asserção da aula deve mudar? Qual permanece?

**Resposta.** A soma esperada do fechamento 7 cai para zero. O relatório 8 continua ausente. Se o teste de ausência mudar junto, investigue onde o programa confundiu existência com presença de vendas. Para observar o 404 no experimento, ajuste a comparação de `totalCentavos` de 790 para 0. Caso contrário o teste para antes do segundo pedido. No fim restaure tanto o diário quanto a comparação com 790 e repita `./m aula 02`. Até agora foi o próprio autor do serviço quem escreveu a consulta em C#. A seguir vamos entregar o mesmo endereço a um programa construído apenas a partir do acordo da loja.

---

[Que valor a loja prometeu](01%20-%20Que%20valor%20a%20loja%20prometeu.md) · [Sumário](Sum%C3%A1rio.md) · [A loja que não pode atualizar](03%20-%20A%20loja%20que%20n%C3%A3o%20pode%20atualizar.md)
