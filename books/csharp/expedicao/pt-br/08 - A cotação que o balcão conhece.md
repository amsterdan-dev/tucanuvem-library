# 8. A cotação que o balcão conhece

O painel antigo lê `cents` e divide por cem. Um colega quer trocar o nome por `amount`. Ele mudou só o nome no JSON. A propriedade em C# continua sendo `Cents` e o teste do capítulo 6 continua lendo o mesmo tipo da aplicação. Você aprovaria a troca?

Abra o painel imaginário no papel. Com 501 g, escreva **R$ 14,40**. Agora peça o documento que permite ao painel chegar a esse valor.

```bash
# Máquina, terminal A
./m up
./m run
```

```bash
# Máquina, terminal B
docker compose exec dev bash
```

```bash
# dev B
for i in 1 2; do
  curl -isS -X POST http://127.0.0.1:5097/cotacoes/501
done
exit
```

Pare A com Ctrl+C. Compare os dois corpos e o cabeçalho `Location` de cada um. A identidade muda. O preço deve permanecer igual. O vencimento varia com a hora do pedido, mas a duração prometida é sempre a mesma. Apagar todos os campos que mudaram esconderia uma cotação válida por dez **horas**.

## Escolha o que merece ficar registrado

Um teste de caracterização registra o que a versão em uso faz. Pode até documentar um erro que teremos de negociar com quem depende dele. Neste caso conhecemos o preço por uma segunda fonte, a tabela do capítulo 3. Vamos aprovar a representação que transporta esse preço. O registro de referência, também chamado de *snapshot*, cabe no próprio teste.

1. Fixe a hora da compra. Você consegue prever a expiração sem repetir a implementação.
2. Leia o identificador como um GUID, rejeite o valor vazio e siga a correspondência com o endereço. Só então substitua o valor aleatório por um marcador.
3. Compare a árvore JSON. Espaços e ordem das propriedades de um objeto não interessam ao painel. Já o número `1440` e o texto `"1440"` têm tipos diferentes.

**Arquivo `tests/Checks/SnapshotTests.cs`**

```csharp
using System.Net;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Shipping;
using Xunit;

public class SnapshotTests
{
    [Fact]
    public async Task BalcaoRecebeUmaCotacaoEmCentavos()
    {
        var clock = new FakeTimeProvider(DateTimeOffset.UnixEpoch);
        await using var factory = new WebApplicationFactory<Desk>();
        await using var server = factory.WithWebHostBuilder(b =>
            b.ConfigureTestServices(s => s.AddSingleton<TimeProvider>(clock)));
        using var http = server.CreateClient();
        var ct = TestContext.Current.CancellationToken;
        using var response = await http.PostAsync("/cotacoes/501", null, ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var actual = JsonNode.Parse(await response.Content.ReadAsStringAsync(ct))!.AsObject();

        var id = actual["id"]!.GetValue<Guid>();
        Assert.NotEqual(Guid.Empty, id);
        Assert.Equal($"/cotacoes/{id}", response.Headers.Location?.OriginalString);
        actual["id"] = "<cotacao>";

        var approved = JsonNode.Parse("""
            {
              "id": "<cotacao>",
              "grams": 501,
              "cents": 1440,
              "expiresAt": "1970-01-01T00:10:00+00:00"
            }
            """);
        Assert.True(JsonNode.DeepEquals(approved, actual),
            $"Aprovado {approved}{Environment.NewLine}Recebido {actual}");
    }
}
```

O [comparador de nós do .NET](https://learn.microsoft.com/en-us/dotnet/api/system.text.json.nodes.jsonnode.deepequals?view=net-10.0) percorre os descendentes. A mensagem inclui as duas árvores para quem investiga uma falha. Aqui os dados são inventados. Em uma resposta com endereços de clientes, selecione ou anonimize os campos antes de guardar uma amostra ou produzir um log.

```bash
# Máquina
docker compose exec dev dotnet test --project tests/Checks --filter-class SnapshotTests --minimum-expected-tests 1
./m only SnapshotTests
./m test
```

A seleção executa um caso. A suíte chega a 29. Os comandos completos e os atalhos são alternativas. Se executar ambos, aqui o servidor e o relógio são recriados a cada caso. Para levar uma opção nova da documentação à bancada, experimente `dotnet test --project tests/Checks --output Detailed` em `dev` ou `./m dotnet test --project tests/Checks --output Detailed` na máquina. O segundo encaminha tudo depois de `dotnet` ao SDK.

O teste do capítulo 6 continua valioso. Ele segue o endereço e volta depois de dez minutos. Este aqui mantém uma cópia independente dos nomes que o balcão conhece.

## Exercício · Faça o painel perder o preço

Guarde uma cópia de `Quotes.cs` fora da árvore do projeto para o compilador não encontrar duas definições. No arquivo que a API compila, coloque `[property: System.Text.Json.Serialization.JsonPropertyName("amount")]` imediatamente antes de `int Cents` no registro `Quote`. Rode `./m only HttpTests` e `./m only SnapshotTests`. Qual deles ainda consegue ler o preço? Reverta e repita.

**Resposta comentada.** O primeiro conhece o atributo usado para escrever e para ler. O segundo mostra `cents` na árvore aprovada e `amount` na recebida. Atualizar a referência por reflexo aceitaria a quebra. Peça um exemplo ao responsável pelo painel antes de mudar o acordo. Até um campo adicional reprova esta comparação estrita. Quando vários clientes independentes consomem a API, vale registrar também o subconjunto que cada um exige.

**A seguir** · [Quem prometeu o número da etiqueta](09%20-%20Quem%20prometeu%20o%20n%C3%BAmero%20da%20etiqueta.md)
