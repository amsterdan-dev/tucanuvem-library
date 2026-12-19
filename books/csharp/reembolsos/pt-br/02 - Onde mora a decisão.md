# 2. Onde mora a decisão

Paulo traz a notícia de sexta-feira. A filial do aeroporto passa o dia sem acesso ao sistema e envia as despesas em um arquivo à noite. Ele pergunta se basta chamar a função da rota para cada linha.

Feche a aba de `Program.cs`. Tente explicar a regra ao responsável pelo arquivo sem usar as palavras POST, endpoint ou status. Se ainda precisa falar em 409, tente outra vez.

## A primeira fronteira

“Uma despesa aprovada ainda em aberto permite registrar seu valor integral uma única vez.” O cadastro nos dá código, titular e centavos. A nova entrada fornece só o código. Deixar o solicitante escolher o valor mudaria o acordo.

Vamos criar uma biblioteca que pode ser compilada sem ASP.NET Core. Acrescente o projeto à solução e permita que a API e os testes o referenciem.

**Arquivo `src/Dominio/Dominio.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
```

**Em `Reembolsos.slnx`, substitua**

```xml
  <Project Path="src/Api/Api.csproj" />
  <Project Path="tests/Checks/Checks.csproj" />
</Solution>
```

**Por**

```xml
  <Project Path="src/Api/Api.csproj" />
  <Project Path="tests/Checks/Checks.csproj" />
  <Project Path="src/Dominio/Dominio.csproj" />
</Solution>
```

**Em `src/Api/Api.csproj`, substitua**

```xml
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
```

**Por**

```xml
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../Dominio/Dominio.csproj" />
  </ItemGroup>
</Project>
```

**Em `tests/Checks/Checks.csproj`, substitua**

```xml
  <ItemGroup>
    <ProjectReference Include="../../src/Api/Api.csproj" />
    <PackageReference Include="xunit.v3" Version="4.0.4" />
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.0.16" />
```

**Por**

```xml
  <ItemGroup>
    <ProjectReference Include="../../src/Api/Api.csproj" />
    <ProjectReference Include="../../src/Dominio/Dominio.csproj" />
    <PackageReference Include="xunit.v3" Version="4.0.4" />
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.0.16" />
```

**Arquivo `src/Dominio/Despesa.cs`**

```csharp
namespace Dominio;

public sealed record Lancamento(int Codigo, int Centavos);

public sealed class Despesa
{
    public int Codigo { get; }
    public string Titular { get; }
    public int Centavos { get; }
    public bool Reembolsada { get; private set; }

    public Despesa(int codigo, string titular, int centavos, bool reembolsada = false)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(codigo);
        ArgumentException.ThrowIfNullOrWhiteSpace(titular);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(centavos);
        Codigo = codigo;
        Titular = titular;
        Centavos = centavos;
        Reembolsada = reembolsada;
    }

    public Lancamento? Reembolsar()
    {
        if (Reembolsada) return null;
        Reembolsada = true;
        return new Lancamento(Codigo, Centavos);
    }
}
```

A despesa tem identidade. `Lancamento` é o valor produzido pela transição. A única operação pública que muda a marca é `Reembolsar`. O construtor permite reconstituir uma despesa já paga a partir de dados internos. Expor esse construtor como contrato de entrada HTTP permitiria ao remetente escolher o estado da despesa.

**Arquivo `tests/Checks/DespesaTests.cs`**

```csharp
using Dominio;
using Xunit;

public class DespesaTests
{
    [Theory]
    [InlineData(41, 4280)]
    [InlineData(57, 1)]
    public void SoUmaVezPeloValorOriginal(int codigo, int valor)
    {
        var despesa = new Despesa(codigo, "lia", valor);
        Assert.Equal(new Lancamento(codigo, valor), despesa.Reembolsar());
        Assert.True(despesa.Reembolsada);
        Assert.Null(despesa.Reembolsar());
    }

    [Fact]
    public void LembraDoPagamentoAnterior() =>
        Assert.Null(new Despesa(41, "lia", 4280, true).Reembolsar());

    [Theory]
    [InlineData(0, "lia", 80)]
    [InlineData(1, " ", 80)]
    [InlineData(1, "lia", 0)]
    [InlineData(1, "lia", -1)]
    public void RecusaCadastroInvalido(int codigo, string pessoa, int valor) =>
        Assert.ThrowsAny<ArgumentException>(() => new Despesa(codigo, pessoa, valor));
}
```

## Volte à rota

**Em `src/Api/Program.cs`, substitua**

```csharp
using System.Collections.Concurrent;

```

**Por**

```csharp
using Dominio;
using System.Collections.Concurrent;

```

**Em `src/Api/Program.cs`, substitua**

```csharp
{
    if (codigo != 41) return Results.NotFound();
    const int centavos = 4280;
    if (!pagos.TryAdd(codigo, centavos)) return Results.Conflict();
    return Results.Ok(new { codigo, centavos });
});

```

**Por**

```csharp
{
    if (codigo != 41) return Results.NotFound();
    var despesa = new Despesa(codigo, "lia", 4280, pagos.ContainsKey(codigo));
    var item = despesa.Reembolsar();
    if (item is null || !pagos.TryAdd(codigo, item.Centavos)) return Results.Conflict();
    return Results.Ok(item);
});

```

Parece que verificamos a repetição duas vezes. Faça uma pausa antes de apagar uma das verificações. Desenhe dois pedidos que leem o dicionário antes de qualquer inserção. Cada um constrói uma despesa aberta. As duas instâncias tomam uma decisão válida com a informação disponível. `TryAdd` decide qual gravação vence. Uma entidade sozinha não coordena duas cópias.

O [artigo de Robert C. Martin sobre Clean Architecture](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html) propõe que as dependências do código apontem para as políticas mais internas. Temos a primeira evidência concreta. A API conhece `Despesa`. A biblioteca de domínio pode ser usada por alguém que nunca instalou um servidor web no próprio projeto.

```bash
# Máquina
./m only DespesaTests
./m test
```

Espere sete casos da entidade e onze no conjunto. Os quatro anteriores continuam exercitando a resposta HTTP. A menor unidade monetária permitida aparece no caso de um centavo.

## Onde fica a lembrança do primeiro pedido?

Desenhe dois quadrados. No primeiro, crie uma despesa aberta e chame `Reembolsar` duas vezes no mesmo objeto. No outro, crie duas despesas abertas com os mesmos dados e faça uma chamada em cada uma. Quantos lançamentos cada quadrado consegue produzir? Localize a linha que guarda a resposta da primeira chamada.

**Confira o raciocínio.** No primeiro quadrado, o objeto guarda a marca `Reembolsada`. A segunda chamada a encontra. No segundo, cada cópia ainda se vê em aberto. Você obteve duas autorizações em memória para o mesmo código. Ainda falta alguém decidir quantos desses lançamentos podem ser guardados.

## Exercício · Uma proteção esconde a falta da outra

Troque `Reembolsada = true` por `Reembolsada = false`. Antes de executar, escolha qual classe deve acusar o erro. Rode `./m only BalcaoTests` e `./m only DespesaTests`.

**Resposta comentada.** A rota pode continuar passando porque a segunda requisição constrói outro objeto a partir do dicionário. A classe de domínio usa a mesma instância duas vezes e percebe a marca ausente. Restaure a transição. O importador ainda não tem como pedir o reembolso sem conhecer o dicionário.

**A seguir** · [3. A seta que volta](03%20-%20A%20seta%20que%20volta.md)
