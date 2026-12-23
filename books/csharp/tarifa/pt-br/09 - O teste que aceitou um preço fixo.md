# 9. O teste que aceitou um preço fixo

O visor da guarita agora vai conversar por HTTP com o balcão. Ele enviará o instante de entrada e espera receber um número inteiro de centavos. O servidor escolhe a saída. Para o primeiro exemplo, volte a um dia comum, às doze horas no pátio, com 41 minutos de permanência. A resposta deve ser 850.

## Vermelho · O que o consumidor consegue perguntar

Acrescente um projeto Web e a referência da suíte. O projeto Web conhece a biblioteca, e o executável de testes consegue iniciar a API. A solução na raiz ajuda a fábrica a localizar a aplicação.

**Arquivo `src/Booth/Booth.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../Tarifa/Tarifa.csproj" />
  </ItemGroup>
</Project>
```

**Em `Tarifa.slnx`, substitua**

```xml
  <Project Path="src/Tarifa/Tarifa.csproj" />
  <Project Path="tests/Checks/Checks.csproj" />
</Solution>
```

**Por**

```xml
  <Project Path="src/Tarifa/Tarifa.csproj" />
  <Project Path="tests/Checks/Checks.csproj" />
  <Project Path="src/Booth/Booth.csproj" />
</Solution>
```

**Em `tests/Checks/Checks.csproj`, substitua**

```xml
    <PackageReference Include="xunit.v3" Version="4.0.4" />
    <PackageReference Include="Microsoft.Extensions.TimeProvider.Testing" Version="10.11.1" />
  </ItemGroup>
</Project>
```

**Por**

```xml
    <PackageReference Include="xunit.v3" Version="4.0.4" />
    <PackageReference Include="Microsoft.Extensions.TimeProvider.Testing" Version="10.11.1" />
    <ProjectReference Include="../../src/Booth/Booth.csproj" />
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.0.16" />
  </ItemGroup>
</Project>
```

Comece com um sinal de prontidão. A declaração parcial torna o tipo gerado para o programa acessível aos testes.

**Arquivo `src/Booth/Program.cs`**

```csharp
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
app.MapGet("/pronto", () => new { service = "tarifa" });
app.Run();

public partial class Program;
```

A [WebApplicationFactory](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests?view=aspnetcore-10.0) inicia a aplicação para um cliente em memória. A fábrica de teste registra o relógio por último. Ao resolver um único `TimeProvider`, o balcão recebe o relógio que fixamos ao meio-dia. O teste repassa o sinal de cancelamento do xUnit ao envio e à leitura da resposta. Isso permite interromper uma operação assíncrona sem ter de aguardar todo o prazo do cliente.

**Arquivo `tests/Checks/ApiTests.cs`**

```csharp
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Xunit;

public class ApiTests
{
    private static readonly DateTimeOffset Noon =
        new(2026, 12, 17, 15, 0, 0, TimeSpan.Zero);

    private static WebApplicationFactory<Program> Open() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
            host.ConfigureServices(services =>
                services.AddSingleton<TimeProvider>(new FakeTimeProvider(Noon))));

    [Fact]
    public async Task SaidaDepoisDeQuarentaEUmMinutos()
    {
        using var app = Open();
        using var client = app.CreateClient();
        var ticket = new { entry = Noon.AddMinutes(-41) };
        using var response = await client.PostAsJsonAsync("/saidas", ticket, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal(850, body.GetProperty("cents").GetInt32());
    }
}
```

**Etapa `09r` · vermelho**

```bash
# Máquina
./m build -warnaserror
./m only ApiTests
```

Espere `NotFound` no lugar de `OK`. Uma asserção sobre o corpo teria tentado ler JSON onde a rota ainda nem existe. Começar pelo status reduz o caminho até o diagnóstico.

## Verde · Tente enganar seu próprio teste

**Em `src/Booth/Program.cs`, substitua**

```csharp
var app = builder.Build();
app.MapGet("/pronto", () => new { service = "tarifa" });
app.Run();

```

**Por**

```csharp
var app = builder.Build();
app.MapGet("/pronto", () => new { service = "tarifa" });
app.MapPost("/saidas", () => Results.Ok(new { cents = 850 }));
app.Run();

```

**Etapa `09g` · verde**

```bash
# Máquina
./m test
```

Os 29 testes passam. Que perigo concreto existe aqui? Se o visor esquecer a entrada, ainda receberá um orçamento plausível. Se o relógio do emissor estiver adiantado, o servidor também cobrará. Volte ao atendimento e descubra qual resposta permite corrigir o registro.

## Vermelho · A recusa também faz parte do contrato

Nando quer que o visor distinga uma placa sem entrada de uma saída gratuita. Combinamos devolver 400 com um documento de problema para um objeto vazio ou para instantes fora da janela. Mantenha a entrada de 41 minutos como controle positivo.

**Em `tests/Checks/ApiTests.cs`, substitua**

```csharp
                services.AddSingleton<TimeProvider>(new FakeTimeProvider(Noon))));

    [Fact]
    public async Task SaidaDepoisDeQuarentaEUmMinutos()
```

**Por**

```csharp
                services.AddSingleton<TimeProvider>(new FakeTimeProvider(Noon))));

    [Theory]
    [InlineData(null)]
    [InlineData(1)]
    [InlineData(-44641)]
    public async Task RecusaEntradaInvalida(int? minutes)
    {
        using var app = Open();
        using var client = app.CreateClient();
        object ticket = minutes is int value ? new { entry = Noon.AddMinutes(value) } : new { };
        using var response = await client.PostAsJsonAsync("/saidas", ticket, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task SaidaDepoisDeQuarentaEUmMinutos()
```

**Etapa `09b` · vermelho**

```bash
# Máquina
./m only ApiTests
```

As três novas linhas recebem 200. Os testes do calendário e de duração ainda passam. A dúvida está na ligação do HTTP com a regra.

## Verde · Devolva ao balcão a decisão sobre o preço

**Em `src/Booth/Program.cs`, substitua**

```csharp
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
app.MapGet("/pronto", () => new { service = "tarifa" });
app.MapPost("/saidas", () => Results.Ok(new { cents = 850 }));
app.Run();

public partial class Program;
```

**Por**

```csharp
using Tarifa;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<Desk>();
var app = builder.Build();
app.MapGet("/pronto", () => new { service = "tarifa" });
app.MapPost("/saidas", (Ticket ticket, Desk desk) =>
{
    if (ticket.Entry is not { } entry) return Invalid();
    try
    {
        var amount = desk.Now(entry);
        return Results.Ok(new { amount.Cents });
    }
    catch (ArgumentOutOfRangeException)
    {
        return Invalid();
    }
});
app.Run();

static IResult Invalid() =>
    Results.Problem(statusCode: 400, title: "Informe uma entrada nas últimas 744 horas.");

public record Ticket(DateTimeOffset? Entry);
public partial class Program;
```

**Etapa `09h` · verde**

```bash
# Máquina
./m test
```

A propriedade anulável preserva a ausência da entrada até a validação. Uma saída no mesmo instante continua válida. A exceção de intervalo é traduzida perto da chamada ao balcão. Se a aplicação crescer, evite envolver trabalho alheio nesse mesmo tratamento. Um erro de configuração não deve virar uma acusação ao usuário.

A suíte chegou a 32 casos. Envie datas com `Z` ou deslocamento explícito. O vinculador padrão também pode aceitar outras representações. No capítulo 12, um pedido sem fuso vai nos levar a exigir esse formato na API. Tratar JSON malformado em detalhe e identificar o operador ficam para outro contrato.

## A outra metade do caminho

Queremos observar também a porta, o processo e uma edição no computador. Abra dois terminais na raiz. O primeiro acompanha os arquivos e ignora perfis locais de inicialização. Depois do separador `--` vão as opções da aplicação.

```bash
# Máquina A
docker compose exec dev dotnet watch --project src/Booth run --no-launch-profile -- --urls http://0.0.0.0:5540
```

```bash
# Máquina B
docker compose exec dev bash
```

```bash
# dev
set -o pipefail
curl -fsS http://localhost:5540/pronto | jq .
entry=$(date -u -d "3 minutes ago" +%FT%TZ)
curl -fsS -H "Content-Type: application/json" -d "{\"entry\":\"$entry\"}" http://localhost:5540/saidas | jq .
exit
```

Em algumas execuções no Linux, `dotnet watch` avisou que não conseguiu ler `staticwebassets.development.json`. Aguarde a mensagem de que a API está escutando. Use `/pronto` para conferir a inicialização e a mudança do nome do serviço, logo abaixo, para conferir a recarga. Se o processo encerrar ou se a resposta não mudar, volte ao terminal A e investigue o primeiro erro de compilação ou de inicialização.

No Bash, `set -o pipefail` faz o comando inteiro sinalizar falha se o `curl` falhar e o `jq` terminar com sucesso sem receber dados. Confira `echo $?` logo após o pedido que estiver investigando. O endereço é local ao container. `-f` faz o cliente falhar diante de um erro HTTP, `-sS` omite o progresso e mantém o diagnóstico. O segundo pedido deve custar zero. Na máquina, você também pode abrir `http://localhost:5540/pronto` no navegador, ajustando a porta se a alterou. Troque temporariamente `"tarifa"` por `"tarifa-teste"` na resposta de prontidão. Aguarde a recarga, confira o valor, desfaça a edição e confira outra vez. Encerre o acompanhamento com Ctrl+C.

## Guarde o atalho

**Em `m`, substitua**

```bash
        [ "$#" -eq 1 ] || { echo 'Informe uma classe de teste' >&2; exit 2; }
        dev dotnet test --project tests/Checks --filter-class "$1" --minimum-expected-tests 1 ;;
    help|-h|--help)
        cat <<'HELP'
```

**Por**

```bash
        [ "$#" -eq 1 ] || { echo 'Informe uma classe de teste' >&2; exit 2; }
        dev dotnet test --project tests/Checks --filter-class "$1" --minimum-expected-tests 1 ;;
    watch) fixed "$@"; dev dotnet watch --project src/Booth run --no-launch-profile -- --urls http://0.0.0.0:5540 ;;
    help|-h|--help)
        cat <<'HELP'
```

**Em `m`, substitua**

```bash
  test [opções]       Executar a suíte em dev
  only Classe         Executar uma classe e exigir pelo menos um teste
HELP
        ;;
```

**Por**

```bash
  test [opções]       Executar a suíte em dev
  only Classe         Executar uma classe e exigir pelo menos um teste
  watch               Iniciar a API com recarga na porta interna 5540
HELP
        ;;
```

**Etapa `09f` · atalho**

```bash
# Máquina
./m help
./m watch
```

A opção fixa evita iniciar em uma porta que o Compose não publica. Pare com Ctrl+C. Para investigar uma falha no teste use `./m only ApiTests`, leia a primeira comparação divergente e repita o caso com o relógio fixo do teste. No terminal, a API usa a hora real. Uma data copiada do teste pode ficar fora das 744 horas permitidas. Para verificar a comunicação use o exemplo de três minutos atrás. Mesmo um pedido de 41 minutos atrás pode atravessar a meia-noite do pátio e ter preço diferente do caso de meio-dia.

## Exercício · Desconecte o relógio

Substitua temporariamente o registro de teste por um relógio fixado um dia depois. Quais testes sabem que o tempo mudou?

**Resposta comentada.** A saída de 41 minutos atravessa outra data e já não custa 850. A entrada que estava um minuto no futuro se torna válida. Os testes que chamam `Meter` com instantes explícitos continuam verdes. Restaure o meio-dia original e confirme a suíte antes de prosseguir.

## Um teste passa pelo caminho errado

A resposta trouxe 850 centavos. Escolha uma segunda duração que demonstre se o serviço usou a hora de entrada ou simplesmente devolveu o mesmo preço para todo mundo.

Faça a experiência em `tests/Checks/ApiTests.cs`. No teste da saída de 41 minutos, troque temporariamente `Noon.AddMinutes(-41)` por `Noon.AddMinutes(-40)` e `Assert.Equal(850, body` por `Assert.Equal(600, body`. Mantenha o nome do teste para localizar o resultado. Execute `./m only ApiTests`. Os quatro casos devem passar.

Agora, em `src/Booth/Program.cs`, troque apenas `new { amount.Cents }` por `new { Cents = 850 }` e repita o comando. As entradas inválidas continuam sendo rejeitadas. Qual comparação denuncia o erro? Agora troque a constante 850 por 600. O caso de 40 minutos ainda acusa o erro? Restaure só o teste original de 41 minutos e repita. Por fim, reponha `new { amount.Cents }` na aplicação e confirme os quatro casos antes de continuar.

**Resposta comentada.** Fixe o relógio e peça 40 e 41 minutos. A primeira saída ainda custa 600 e a outra custa 850. Cada uma denuncia uma das respostas fixas e deixa passar a outra. Por isso, numa suíte de regressão vale conservar os dois exemplos, por exemplo como duas entradas de uma teoria. Mudar o horário do servidor junto com o horário de entrada pode conservar a duração e esconder um valor fixo.

**A seguir** · [Dois caminhos para uma cortesia](10%20-%20Dois%20caminhos%20para%20uma%20cortesia.md)
