# 3. A seta que volta

Paulo tenta reaproveitar `Despesa`. Consegue criar o objeto e pedir o reembolso. Em seguida pergunta de onde vem a despesa e o que fazer se outra pessoa já tiver registrado o pagamento. Até aqui, só o endpoint sabia a sequência completa.

Escreva em três cartões “obter”, “decidir” e “tentar gravar”. Onde estaria o cartão “responder 409” se o destinatário fosse um arquivo?

## Escreva o contrato de quem precisa dos dados

Paulo já sabe o que pedir. “Procure a despesa 41. Se ainda estiver em aberto, tente guardar o lançamento.” Agora cubra com a mão o código do dicionário. Que duas perguntas ainda precisam de resposta?

A primeira é “qual é a situação da 41?”. A segunda é “consegui guardar o lançamento?”. Vamos escrever essas duas perguntas no projeto que toma a decisão. Elas viram os métodos `Obter` e `TentarGravar` de `IRegistro`.

Vamos chamar a sequência de **caso de uso**. `Aplicacao` passa a referenciar `Dominio`. `Infra` vai fornecer a memória e referenciar `Aplicacao`. É a aplicação que especifica do que depende para trabalhar.

**Arquivo `src/Aplicacao/Aplicacao.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../Dominio/Dominio.csproj" />
  </ItemGroup>
</Project>
```

**Arquivo `src/Infra/Infra.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../Aplicacao/Aplicacao.csproj" />
  </ItemGroup>
</Project>
```

**Em `src/Api/Api.csproj`, substitua**

```xml
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../Dominio/Dominio.csproj" />
  </ItemGroup>
</Project>
```

**Por**

```xml
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../Aplicacao/Aplicacao.csproj" />
    <ProjectReference Include="../Infra/Infra.csproj" />
  </ItemGroup>
</Project>
```

**Em `tests/Checks/Checks.csproj`, substitua**

```xml
    <ProjectReference Include="../../src/Api/Api.csproj" />
    <ProjectReference Include="../../src/Dominio/Dominio.csproj" />
    <PackageReference Include="xunit.v3" Version="4.0.4" />
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.0.16" />
```

**Por**

```xml
    <ProjectReference Include="../../src/Api/Api.csproj" />
    <ProjectReference Include="../../src/Dominio/Dominio.csproj" />
    <ProjectReference Include="../../src/Aplicacao/Aplicacao.csproj" />
    <ProjectReference Include="../../src/Infra/Infra.csproj" />
    <PackageReference Include="xunit.v3" Version="4.0.4" />
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.0.16" />
```

**Em `Reembolsos.slnx`, substitua**

```xml
  <Project Path="tests/Checks/Checks.csproj" />
  <Project Path="src/Dominio/Dominio.csproj" />
</Solution>
```

**Por**

```xml
  <Project Path="tests/Checks/Checks.csproj" />
  <Project Path="src/Dominio/Dominio.csproj" />
  <Project Path="src/Aplicacao/Aplicacao.csproj" />
  <Project Path="src/Infra/Infra.csproj" />
</Solution>
```

**Arquivo `src/Aplicacao/Solicitacoes/Solicitar.cs`**

```csharp
using Dominio;

namespace Aplicacao.Solicitacoes;

public interface IRegistro
{
    Despesa? Obter(int codigo);
    bool TentarGravar(Lancamento item);
}

public enum Situacao { Registrado, Inexistente, Repetido }

public sealed record Resposta(Situacao Situacao, Lancamento? Item = null);

public sealed class Solicitar(IRegistro registro)
{
    public Resposta Executar(int codigo)
    {
        var despesa = registro.Obter(codigo);
        if (despesa is null) return new(Situacao.Inexistente);

        var item = despesa.Reembolsar();
        if (item is null || !registro.TentarGravar(item))
            return new(Situacao.Repetido);
        return new(Situacao.Registrado, item);
    }
}
```

`Solicitar` depende de duas respostas. Ele pode pedi-las a qualquer objeto que cumpra `IRegistro`. Essa interface, escrita por quem precisa das respostas, é uma **porta de saída**. O código que atende a esses pedidos com o dicionário será o **adaptador**. O contrato de `TentarGravar` é estreito. Verdadeiro confirma a inclusão. Falso significa que a chave já foi ocupada. Uma pane de armazenamento precisa seguir outro caminho. Traduzir toda exceção para falso faria Paulo investigar duplicidades fictícias.

O método público de `Solicitar` já é uma porta de entrada. Seus tipos podem ser usados pelo importador. Uma interface adicional para cada classe teria pouco efeito aqui. Em [Ports and Adapters, de Alistair Cockburn](https://alistair.cockburn.us/hexagonal-architecture/), observe quem inicia a conversa e quem é chamado pela aplicação.

**Arquivo `src/Infra/Memoria.cs`**

```csharp
using System.Collections.Concurrent;
using Aplicacao.Solicitacoes;
using Dominio;

namespace Infra;

public sealed class Memoria : IRegistro
{
    private readonly ConcurrentDictionary<int, Lancamento> pagos = new();

    public Despesa? Obter(int codigo) => codigo switch
    {
        41 => new(41, "lia", 4280, pagos.ContainsKey(41)),
        42 => new(42, "rui", 15500, pagos.ContainsKey(42)),
        43 => new(43, "lia", 870, pagos.ContainsKey(43)),
        _ => null
    };

    public bool TentarGravar(Lancamento item) => pagos.TryAdd(item.Codigo, item);
}
```

`Memoria` é um adaptador. Cada leitura produz outra despesa. O dicionário só muda se a tentativa de gravar vencer. Estendemos o cadastro com a despesa 42 de Rui e a 43 de Lia.

## Desenhe duas vezes

**Em `src/Api/Program.cs`, substitua**

```csharp
using Dominio;
using System.Collections.Concurrent;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var pagos = new ConcurrentDictionary<int, int>();
app.MapPost("/despesas/{codigo:int}/reembolsos", (int codigo) =>
{
    if (codigo != 41) return Results.NotFound();
    var despesa = new Despesa(codigo, "lia", 4280, pagos.ContainsKey(codigo));
    var item = despesa.Reembolsar();
    if (item is null || !pagos.TryAdd(codigo, item.Centavos)) return Results.Conflict();
    return Results.Ok(item);
});

```

**Por**

```csharp
using Aplicacao.Solicitacoes;
using Infra;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<IRegistro, Memoria>();
builder.Services.AddScoped<Solicitar>();
var app = builder.Build();

app.MapPost("/despesas/{codigo:int}/reembolsos", (int codigo, Solicitar caso) =>
{
    var resposta = caso.Executar(codigo);
    return resposta.Situacao switch
    {
        Situacao.Registrado => Results.Ok(resposta.Item),
        Situacao.Inexistente => Results.NotFound(),
        Situacao.Repetido => Results.Conflict(),
        _ => throw new InvalidOperationException()
    };
});

```

O código que escolhe as implementações fica na inicialização do programa, a **raiz de composição**. Mantemos o dicionário por toda a vida do servidor com `AddSingleton` e criamos o caso de uso no escopo da requisição com `AddScoped`. Se a memória também nascesse a cada pedido, o segundo clique encontraria uma conta vazia. Vale conferir os [tempos de vida da injeção de dependência do .NET](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection).

## Leia uma seta de cada vez

Quando o pedido chega, `Solicitar` chama `Obter`. `Memoria` atende. Se a despesa existe e permite o reembolso, `Solicitar` tenta gravar. Cubra o desenho e nomeie quem recebe cada chamada.

![Durante o pedido, Solicitar usa Memoria para obter a despesa, consulta a Despesa e volta a Memoria para gravar.](imagens/chamadas.png)

Agora feche a aplicação e abra os arquivos `.csproj`. Como `Aplicacao` consegue compilar sem citar `Infra`? O compilador precisa conhecer as perguntas e os tipos das respostas. Eles já estão em `Aplicacao` e `Dominio`. Quem implementa o acordo é que precisa conhecê-lo.

![Na compilação, Api referencia Infra e Aplicacao. Infra referencia Aplicacao. Aplicacao referencia Dominio.](imagens/referencias.png)

O segundo desenho lista as referências declaradas nos arquivos de projeto. O SDK também permite usar tipos de dependências transitivas. `Infra` usa `Despesa` através da referência a `Aplicacao`. Observe a seta que mudou de sentido. `Solicitar` chama uma implementação que seu código não precisa nomear. O compilador conhece `IRegistro`, declarado do lado de dentro.

**Arquivo `tests/Checks/SolicitarTests.cs`**

```csharp
using Aplicacao.Solicitacoes;
using Dominio;
using Infra;
using Xunit;

public class SolicitarTests
{
    [Theory]
    [InlineData(41, 4280)]
    [InlineData(43, 870)]
    public void CompartilhaAEscritaEntreInstancias(int codigo, int valor)
    {
        var dados = new Memoria();
        var a = new Solicitar(dados).Executar(codigo);
        var b = new Solicitar(dados).Executar(codigo);
        Assert.Equal(new Resposta(Situacao.Registrado, new Lancamento(codigo, valor)), a);
        Assert.Equal(new Resposta(Situacao.Repetido), b);
    }

    private sealed class Disputa : IRegistro
    {
        public Despesa? Obter(int codigo) => new(codigo, "lia", 4280);
        public bool TentarGravar(Lancamento item) => false;
    }

    [Fact]
    public void PerdeuNaGravacao()
    {
        var resultado = new Solicitar(new Disputa()).Executar(41);
        Assert.Equal(Situacao.Repetido, resultado.Situacao);
        Assert.Null(resultado.Item);
    }

    [Fact]
    public void SemCadastroNaoGeraLancamento() =>
        Assert.Equal(Situacao.Inexistente, new Solicitar(new Memoria()).Executar(99).Situacao);
}
```

```bash
# Máquina
./m only SolicitarTests
./m test
```

Confira quatro casos novos e 15 no conjunto. `Disputa` simula a leitura bem-sucedida seguida de uma gravação perdida. É possível testar essa janela sem depender da velocidade da máquina.

## Exercício · Uma resposta precipitada

Inverta o teste da gravação, retirando `!` de `!registro.TentarGravar(item)`. Qual valor apareceria se a leitura ainda mostrasse a despesa em aberto e a escrita perdesse?

**Resposta comentada.** `PerdeuNaGravacao` recebe `Registrado` no lugar de `Repetido`. A decisão em memória sozinha não autoriza anunciar sucesso. Reponha a negação e confira o conjunto.

**A seguir** · [4. Lia consegue pedir a despesa de Rui](04%20-%20Lia%20consegue%20pedir%20a%20despesa%20de%20Rui.md)
