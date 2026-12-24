# 12. Dois terminais no balcão

Rui abre o orçamento no computador. Bia consulta a ordem pelo tablet. Ambos veem um botão azul. Que informação precisa atravessar a rede para que um toque no tablet não aceite o serviço errado?

## Faça o contrato contar a história

| Pedido | Dado que pertence ao chamador | Resposta esperada |
| --- | --- | --- |
| POST `/atendimentos` | Serviço e centavos | 201 e endereço em Location |
| GET `/atendimentos/{id}` | Identidade | 200 ou 404 |
| POST `/atendimentos/{id}/revisoes` | Versão lida e novo escopo | 200 ou conflito |
| POST `/atendimentos/{id}/aceites` | Versão lida pelo cliente | 200 ou conflito |
| POST `/atendimentos/{id}/pareceres` | Referência, edição e código do parceiro | 200, conflito ou erro de entrada |
| POST `/painel/atualizacoes` | Pedido de atualização, sem corpo | 200 e quantidade de cartões novos |
| GET `/painel` | Nenhum filtro | 200 e lista atual |

Vamos enviar intenções específicas. Experimente acrescentar `"liberada":true` ao pedido de abertura. Nesta API o leitor de JSON ignora o campo extra e você recebe `201` com `liberada:false`. A decisão depende do aceite e da garantia. Tampouco devemos deduzir a versão a partir da última edição no banco. Isso esconderia uma tela desatualizada.

**Arquivo `src/Api/Api.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../Dados/Dados.csproj" />
  </ItemGroup>
</Project>
```

**Em `Oficina.slnx`, substitua**

```xml
  <Project Path="src/Aplicacao/Aplicacao.csproj" />
  <Project Path="src/Dados/Dados.csproj" />
</Solution>
```

**Por**

```xml
  <Project Path="src/Aplicacao/Aplicacao.csproj" />
  <Project Path="src/Dados/Dados.csproj" />
  <Project Path="src/Api/Api.csproj" />
</Solution>
```

**Em `tests/Checks/Checks.csproj`, substitua**

```xml
    <ProjectReference Include="../../src/Aplicacao/Aplicacao.csproj" />
    <ProjectReference Include="../../src/Dados/Dados.csproj" />
  </ItemGroup>
</Project>
```

**Por**

```xml
    <ProjectReference Include="../../src/Aplicacao/Aplicacao.csproj" />
    <ProjectReference Include="../../src/Dados/Dados.csproj" />
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.0.16" />
    <ProjectReference Include="../../src/Api/Api.csproj" />
  </ItemGroup>
</Project>
```

**Arquivo `src/Api/Program.cs`**

```csharp
using Aplicacao;
using Dados;
using Execucao;
using Orcamentos;

var builder = WebApplication.CreateBuilder(args);
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = false);
builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.AllowDuplicateProperties = false;
    o.SerializerOptions.RespectRequiredConstructorParameters = true;
    o.SerializerOptions.RespectNullableAnnotations = true;
});
builder.Services.AddSingleton(services =>
{
    var config = services.GetRequiredService<IConfiguration>();
    return new Banco(config["ArquivoOficina"] ?? Path.Combine(Path.GetTempPath(), "oficina.db"));
});
builder.Services.AddScoped<IAtendimentos, Arquivo>();
builder.Services.AddScoped<Recepcao>();
builder.Services.AddScoped<Painel>();
var app = builder.Build();
app.Services.GetRequiredService<Banco>().Preparar();

app.MapGet("/pronto", () => new { servico = "oficina" });
var casos = app.MapGroup("/atendimentos");
casos.MapPost("/", (Pedido pedido, Recepcao balcao) => Executar(() =>
{
    var estado = balcao.Abrir(new Escopo(pedido.Servico, pedido.Centavos));
    return Results.Created($"/atendimentos/{estado.Id}", estado);
}));
casos.MapGet("/{id:guid}", (Guid id, Recepcao balcao) =>
    Executar(() => Results.Ok(balcao.Consultar(id))));
casos.MapPost("/{id:guid}/aceites", (Guid id, Aceite entrada, Recepcao balcao) =>
    entrada.Versao <= 0 ? Results.BadRequest() :
        Executar(() => Results.Ok(balcao.Aceitar(id, entrada.Versao))));
casos.MapPost("/{id:guid}/pareceres", (Guid id, Parecer entrada, Recepcao balcao) =>
    Executar(() => Results.Ok(balcao.Receber(id, entrada))));
casos.MapPost("/{id:guid}/revisoes", (Guid id, Revisao entrada, Recepcao balcao) =>
    entrada.Versao <= 0 ? Results.BadRequest() :
        Executar(() => Results.Ok(balcao.Revisar(id, entrada.Versao,
            new Escopo(entrada.Servico, entrada.Centavos)))));

app.MapGet("/painel", (Painel painel) => painel.Ler());
app.MapPost("/painel/atualizacoes", (Painel painel) => new { novos = painel.Atualizar() });
app.Run();

static IResult Executar(Func<IResult> acao)
{
    try { return acao(); }
    catch (KeyNotFoundException) { return Results.NotFound(); }
    catch (MensagemInvalida) { return Results.BadRequest(); }
    catch (ArgumentException e) when (e.ParamName is "servico" or "centavos")
    {
        return Results.BadRequest();
    }
    catch (InvalidOperationException e) when (e is VersaoDivergente or
        ReferenciaIncompativel or ReparoJaLiberado or ConflitoDeGravacao)
    {
        return Results.Conflict();
    }
}

public sealed record Pedido(string Servico, int Centavos);
public sealed record Aceite(int Versao);
public sealed record Revisao(int Versao, string Servico, int Centavos);
public partial class Program;
```

O contêiner de injeção de dependência compartilha `Banco`, que guarda um caminho e abre uma conexão por operação. O repositório, a recepção e o painel vivem no escopo da requisição. `Executar` traduz os erros conhecidos. Uma entrada inválida recebe 400. Na revisão e no aceite, isso inclui omitir a versão ou escrever zero ou um número negativo. As versões começam em 1. Sem um número possível, Bia precisa corrigir o pedido. Agora imagine que ela entregou a ficha 1 e Rui já está na 2. O número 1 existe, mas usar o aceite antigo mudaria o combinado. Por isso devolvemos 409.

### O que faltou no formulário de Bia?

Compare três pedidos. O primeiro omite `servico`. O segundo envia `"servico":null`. O terceiro envia `"servico":"Correia\u0000 e tensor"`. Um único status `400` serve ao cliente, mas a causa muda o ponto do código que você precisa investigar.

No .NET 10, habilitamos a [exigência dos parâmetros obrigatórios do construtor](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/required-properties) e o [respeito às anotações de nulabilidade](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/nullable-annotations). O conversor JSON espera os parâmetros de `Revisao` e o serviço é um texto que não admite `null`. A primeira regra cobre a omissão, a segunda cobre o valor explícito. Com `ThrowOnBadRequest = false`, o servidor responde ao erro de conversão sem deixar a exceção chegar ao teste no ambiente de desenvolvimento.

O terceiro pedido contém texto. O conversor entrega ao programa o caractere nulo que a sequência JSON representa. A regra de `Escopo` do capítulo 2 barra a mudança. Mesmo que todas as telas enviassem formulários completos, essa regra continuaria necessária para chamadas diretas ao domínio. Já a mensagem externa `Parecer` admite campos de texto anuláveis. A tradução continua responsável por recusar referências ou códigos inválidos.

E se o parecer trouxer `edicao` duas vezes, uma com 1 e outra com 2? `AllowDuplicateProperties = false` manda o leitor de JSON recusar a mensagem ambígua antes de chamar o balcão. No teste, procure o corpo enviado com `StringContent`. Um objeto anônimo de C# com duas propriedades de mesmo nome nem compilaria. Depois do 400, a consulta precisa mostrar apenas a decisão que já estava gravada.

Versão divergente, referência incompatível, gravação concorrente e revisão após liberação recebem 409. Para investigar um 409, releia o atendimento antes de decidir se o pedido ainda faz sentido.

Esta API de estudo **não autentica** as partes. Quem alcança o serviço pode simular o cliente e a garantia. Trabalhe com exemplos fictícios na máquina local. Uma integração real precisa validar o remetente, limitar suas permissões e definir como identificar mensagens e aberturas repetidas.

Depois da primeira confirmação válida, tente as três revisões com defeito e releia a ficha. A versão 2 e os 18.500 centavos devem sobreviver. Quando Rui ouviu o cliente primeiro, apenas `aceita` deve estar marcada. Quando Bia recebeu a garantia primeiro, apenas `coberta`. Conferir só `liberada == false` também aprovaria uma rotina que apagou a única confirmação válida. O teste a seguir percorre as duas ordens.

## Dê um endereço ao arquivo da bancada

**Em `compose.yaml`, substitua**

```yaml
    environment:
      ASPNETCORE_ENVIRONMENT: Development
    volumes:
      - .:/work
```

**Por**

```yaml
    environment:
      ASPNETCORE_ENVIRONMENT: Development
      ArquivoOficina: /state/student/oficina.db
    volumes:
      - .:/work
```

Recrie o serviço com `./m up`. O arquivo de desenvolvimento ficará em `/state/student/oficina.db`. O teste troca essa configuração por um nome temporário em cada servidor. `public partial class Program` permite que a [fábrica de testes do ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests?view=aspnetcore-10.0) encontre o ponto de entrada.

**Arquivo `tests/Checks/ApiTests.cs`**

```csharp
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

public class ApiTests
{
    private sealed class Host : WebApplicationFactory<Program>
    {
        private readonly string arquivo = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.db");

        protected override void ConfigureWebHost(IWebHostBuilder builder) =>
            builder.UseSetting("ArquivoOficina", arquivo);

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing) File.Delete(arquivo);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RevisaEConfirmaSemMisturar(bool clientePrimeiro)
    {
        using var host = new Host();
        using var http = host.CreateClient();
        var ct = TestContext.Current.CancellationToken;
        using var inicio = await http.PostAsJsonAsync("/atendimentos",
            new Pedido("Correia", 18000), ct);
        Assert.Equal(HttpStatusCode.Created, inicio.StatusCode);
        var caminho = inicio.Headers.Location!.ToString();
        var foto = await http.GetFromJsonAsync<JsonElement>(caminho, ct);
        var referencia = foto.GetProperty("id").GetString();

        async Task Enviar(string rota, object corpo, int esperado = 200)
        {
            using var resposta = await http.PostAsJsonAsync(caminho + rota, corpo, ct);
            Assert.Equal(esperado, (int)resposta.StatusCode);
        }

        async Task ConferirRevisao()
        {
            var ficha = await http.GetFromJsonAsync<JsonElement>(caminho, ct);
            Assert.Equal(referencia, ficha.GetProperty("id").GetString());
            Assert.Equal(2, ficha.GetProperty("versao").GetInt32());
            Assert.Equal("Tensor", ficha.GetProperty("servico").GetString());
            Assert.Equal(18500, ficha.GetProperty("centavos").GetInt32());
        }

        var antiga = new { referencia, edicao = 1, codigo = "AUT" };
        var nova = new { referencia, edicao = 2, codigo = "AUT" };
        await Enviar("/pareceres", antiga);
        await Enviar("/revisoes", new Revisao(1, "Tensor", 18500));
        await ConferirRevisao();
        await Enviar("/aceites", new { }, 400);
        await Enviar("/revisoes", new { servico = "Bomba", centavos = 40000 }, 400);
        foreach (var valor in new[] { 0, -1 })
        {
            await Enviar("/aceites", new Aceite(valor), 400);
            await Enviar("/revisoes", new Revisao(valor, "Bomba", 40000), 400);
        }
        await Enviar("/revisoes", new Revisao(1, "Bomba", 40000), 409);
        await Enviar("/pareceres", antiga, 409);
        await Enviar("/aceites", new Aceite(1), 409);
        await Enviar("/pareceres", new { referencia, edicao = 2, codigo = "?" }, 400);
        await ConferirRevisao();
        var recusas = await http.GetFromJsonAsync<JsonElement>(caminho, ct);
        Assert.False(recusas.GetProperty("aceita").GetBoolean());
        Assert.False(recusas.GetProperty("coberta").GetBoolean());
        if (clientePrimeiro) await Enviar("/aceites", new Aceite(2));
        else await Enviar("/pareceres", nova);
        var duplicado = $$"""{"referencia":"{{referencia}}","edicao":1,"edicao":2,"codigo":"AUT"}""";
        using var corpo = new StringContent(duplicado, System.Text.Encoding.UTF8, "application/json");
        using var ambigua = await http.PostAsync(caminho + "/pareceres", corpo, ct);
        Assert.Equal(HttpStatusCode.BadRequest, ambigua.StatusCode);
        await Enviar("/revisoes", new { versao = 2, centavos = 18500 }, 400);
        await Enviar("/revisoes", new { versao = 2, servico = (string?)null, centavos = 18500 }, 400);
        await Enviar("/revisoes", new Revisao(2, "Correia\0 e tensor", 18500), 400);
        await ConferirRevisao();
        var meio = await http.GetFromJsonAsync<JsonElement>(caminho, ct);
        Assert.Equal(clientePrimeiro, meio.GetProperty("aceita").GetBoolean());
        Assert.Equal(!clientePrimeiro, meio.GetProperty("coberta").GetBoolean());
        Assert.False(meio.GetProperty("liberada").GetBoolean());

        await Enviar("/aceites", new Aceite(2));
        await Enviar("/pareceres", nova);
        await Enviar("/aceites", new Aceite(2));
        await Enviar("/revisoes", new Revisao(2, "Filtro", 4200), 409);
        await ConferirRevisao();
        var fim = await http.GetFromJsonAsync<JsonElement>(caminho, ct);
        Assert.True(fim.GetProperty("liberada").GetBoolean());
        Assert.Equal(2, fim.GetProperty("versao").GetInt32());
        var painel = await http.GetFromJsonAsync<JsonElement>("/painel", ct);
        Assert.Equal(0, painel.GetArrayLength());
        using var atualizar = await http.PostAsync("/painel/atualizacoes", null, ct);
        atualizar.EnsureSuccessStatusCode();
        var lista = await http.GetFromJsonAsync<JsonElement>("/painel", ct);
        Assert.Equal(1, lista.GetArrayLength());
        Assert.Equal(2, lista[0].GetProperty("versao").GetInt32());
    }

    [Fact]
    public async Task DistingueEntradaInvalidaDeAusencia()
    {
        using var host = new Host();
        using var http = host.CreateClient();
        var ct = TestContext.Current.CancellationToken;
        using var invalido = await http.PostAsJsonAsync("/atendimentos", new Pedido("", 500), ct);
        using var semValor = await http.PostAsJsonAsync("/atendimentos", new Pedido("Tensor", 0), ct);
        Assert.Equal(HttpStatusCode.BadRequest, semValor.StatusCode);
        using var ausente = await http.GetAsync($"/atendimentos/{Guid.NewGuid()}", ct);
        Assert.Equal(HttpStatusCode.BadRequest, invalido.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, ausente.StatusCode);
    }
}
```

```bash
# Máquina
./m up
./m only ApiTests
./m test
```

São três casos HTTP e 63 no total. Releia os campos da ordem depois da revisão, depois das recusas e ao final. O mesmo identificador deve mostrar Tensor, 18.500 centavos e versão 2. O que muda entre uma leitura e outra são as autorizações. A fábrica monta a aplicação no processo do teste. Agora abra dois terminais na raiz do projeto com as mesmas variáveis de Compose. No primeiro, espere o servidor anunciar que está ouvindo.

```bash
# Máquina A
docker compose exec dev dotnet watch --project src/Api run --no-launch-profile -- --urls http://0.0.0.0:5560
```

`--no-launch-profile` dispensa um perfil de IDE. Depois de `--` os argumentos vão para a aplicação. O processo escuta nas interfaces do container. A publicação do Compose limita o acesso pelo computador a `127.0.0.1`. No segundo terminal, entre na bancada.

```bash
# Máquina B
docker compose exec dev bash
```

```bash
# dev
base=http://localhost:5560
curl -fsS "$base/pronto" | jq .
resposta=$(curl -fsS -H 'Content-Type: application/json' \
    -d '{"servico":"Correia","centavos":18000}' "$base/atendimentos")
id=$(echo "$resposta" | jq -er .id)
caminho="$base/atendimentos/$id"
curl -fsS -H 'Content-Type: application/json' \
    -d '{"versao":1}' "$caminho/aceites" | jq .
parecer=$(jq -nc --arg id "$id" '{referencia:$id,edicao:1,codigo:"AUT"}')
curl -fsS -H 'Content-Type: application/json' \
    -d "$parecer" "$caminho/pareceres" | jq .
curl -fsS "$caminho" | jq .
```

`curl -d` envia o corpo por POST. `jq -er` extrai o identificador sem aspas e acusa uma resposta sem valor. `--arg` inclui a referência como string JSON. Observe `aceita` verdadeira com `liberada` falsa na primeira decisão. Na segunda, `coberta` e `liberada` também ficam verdadeiras.

## Separe uma falha do servidor de uma falha de recarga

Em nosso ensaio no Linux, `dotnet watch` informou `Failed to read` ao procurar `staticwebassets.development.json`. Esta API só atende requisições HTTP de dados. Para descobrir se a mensagem afetou a aula, verificamos três coisas. A compilação terminou com sucesso, `/pronto` respondeu com o nome esperado e uma edição do código C# mudou a resposta sem reiniciar o comando. Se o primeiro acesso falhar, volte ao terminal A e confira o endereço e os erros de inicialização antes de testar a recarga.

## Exercício · Um código de resposta importa

Altere apenas o texto de `/pronto` de `"oficina"` para `"oficina-teste"`. Aguarde a recarga e consulte no segundo terminal. Se a mudança não aparecer, confira se o primeiro terminal ainda está acompanhando os arquivos e se você salvou o `Program.cs` na mesma pasta montada em `/work`. Restaure o texto e repita a consulta antes de sair.

```bash
# dev
curl -fsS "$base/pronto" | jq .
```

```bash
# dev
exit
```

Encerre o acompanhamento com Ctrl+C no primeiro terminal. Troque temporariamente `Results.Conflict()` por `Results.BadRequest()` e execute `./m only ApiTests`.

**Resposta comentada.** Na recarga, o primeiro valor muda e depois volta a “oficina”. Na segunda experiência, a proposta antiga continua impedida de liberar, mas o consumidor perde a indicação de conflito. As duas sequências esperam 409 e recebem 400. Restaure a tradução e confira a classe.

Guarde o atalho de acompanhamento. Use `./m shell` no segundo terminal para repetir a experiência e encerre o acompanhamento antes do próximo capítulo.

**Em `m`, substitua**

```bash
        [ "$#" -eq 1 ] || { echo 'Informe uma classe de teste' >&2; exit 2; }
        dev dotnet test --project tests/Checks --filter-class "$1" --minimum-expected-tests 1 ;;
    revisoes) fixed "$@"; dev dotnet test --project tests/Checks --filter-class RevisaoTests --output Detailed --minimum-expected-tests 5 ;;
    help|-h|--help)
```

**Por**

```bash
        [ "$#" -eq 1 ] || { echo 'Informe uma classe de teste' >&2; exit 2; }
        dev dotnet test --project tests/Checks --filter-class "$1" --minimum-expected-tests 1 ;;
    watch) fixed "$@"; dev dotnet watch --project src/Api run --no-launch-profile -- --urls http://0.0.0.0:5560 ;;
    revisoes) fixed "$@"; dev dotnet test --project tests/Checks --filter-class RevisaoTests --output Detailed --minimum-expected-tests 5 ;;
    help|-h|--help)
```

**Em `m`, substitua**

```bash
  only Classe         Executar uma classe e exigir pelo menos um teste
  revisoes            Mostrar os cinco casos de revisão em detalhe
HELP
        ;;
```

**Por**

```bash
  only Classe         Executar uma classe e exigir pelo menos um teste
  revisoes            Mostrar os cinco casos de revisão em detalhe
  watch               Rodar a API com recarga na porta interna 5560
HELP
        ;;
```

```bash
# Máquina A
./m watch
```

**A seguir** · [13. Bia devolve a chave](13%20-%20Bia%20devolve%20a%20chave.md)
