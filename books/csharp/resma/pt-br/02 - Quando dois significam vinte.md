# 2. Quando dois significam vinte

“Me vê duas.” Antes de tocar em C#, escreva duas linhas de uma nota. Uma resma custa R$ 30. Uma caixa com dez resmas custa R$ 300. Quanto sai do estoque e quanto entra na conta?

| Venda | Embalagens | Resmas equivalentes | Centavos cobrados |
| --- | ---: | ---: | ---: |
| Avulsa | 2 | 2 | 6.000 |
| Fechada | 2 | 20 | 60.000 |

Multiplique as colunas mentalmente com os nomes das unidades. Caixas vezes centavos **por caixa** cancelam a unidade caixa. Se aparecer um fator dez depois disso, cobramos o conteúdo pela segunda vez.

**Arquivo `src/Resma.Web/Comercial/Linha.cs`**

```csharp
public record Linha(int Quantidade, int Conteudo, int Centavos)
{
    public int Pecas => checked(Quantidade * Conteudo);
    public int Total => checked(Quantidade * Centavos);
}

public record Entrada(int Quantidade, string? Unidade, int? Gramatura)
{
    public Linha? Calcular() => (Quantidade, Unidade, Gramatura) switch
    {
        (>= 1 and <= 999, "resma", 75) => new(Quantidade, 1, 3000),
        (>= 1 and <= 999, "caixa", 75) => new(Quantidade, 10, 30000),
        _ => null
    };
}
```

`record` dá nome aos dados e compara seus valores. O ponto de interrogação admite ausência. Um caso fora da tabela fica sem cálculo. `checked` interrompe a multiplicação se ela estourar o limite de um inteiro. Experimente na calculadora mental o que ocorreria com dois bilhões de caixas.

**Em `src/Resma.Web/Program.cs`, substitua**

```csharp
app.Run();
```

**Por**

```csharp
app.MapPost("/previas", (Entrada e) => e.Quantidade is < 1 or > 999
    ? Results.BadRequest()
    : Results.Ok(new { total = e.Calcular()?.Total }));
app.Run();
```

`POST` recebe um corpo JSON. Um número impossível volta como erro 400. Uma quantidade aceitável sem unidade devolve 200 com total nulo. O operador `?.` só lê `Total` quando existe uma linha.

## Uma testemunha que podemos executar

**Arquivo `tests/Resma.Tests/Resma.Tests.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <UseMicrosoftTestingPlatformRunner>true</UseMicrosoftTestingPlatformRunner>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../../src/Resma.Web/Resma.Web.csproj" />
    <PackageReference Include="xunit.v3" Version="4.0.4" />
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.0.16" />
  </ItemGroup>
</Project>
```

**Arquivo `tests/Resma.Tests/Contas.cs`**

```csharp
global using Xunit;

public class Contas
{
    [Theory]
    [InlineData("resma", 2, 6000)]
    [InlineData("caixa", 20, 60000)]
    public void CobraUmaVez(string unidade, int pecas, int total)
    {
        var linha = new Entrada(2, unidade, 75).Calcular()!;
        Assert.Equal(pecas, linha.Pecas);
        Assert.Equal(total, linha.Total);
    }

    [Fact]
    public void SemUnidade() => Assert.Null(new Entrada(2, null, 75).Calcular());
}
```

`Theory` corre uma vez por exemplo. `Fact` verifica um único comportamento. O `!` diz ao compilador que esperamos uma linha. Se ela faltar, a execução ainda falha. Para experimentar o erro, mude temporariamente o cálculo do total para `checked(Pecas * Centavos)`.

```bash
./m dotnet sln Resma.slnx add tests/Resma.Tests
docker compose run --rm -T dev dotnet run --project tests/Resma.Tests
```

Espere **600000** em vez de 60000 só na caixa. Se nada falhou, confira qual propriedade mudou. Se nem compilou, leia o primeiro nome de arquivo e a linha indicada. Restaure `Quantidade * Centavos`. Nosso executor de testes é um programa de console, por isso usamos `run`.

**Em `m`, substitua**

```bash
  shell) dc run --rm dev bash ;;
```

**Por**

```bash
  shell) dc run --rm dev bash ;;
  testar) dev dotnet run --project tests/Resma.Tests -- "$@" ;;
```

Rode `./m testar`. Os três exemplos devem passar. Suba `docker compose up dev` como no capítulo 1. Em B, inspecione a fronteira HTTP.

```bash
docker compose exec -T dev curl -i http://localhost:8080/previas \
  -H 'Content-Type: application/json' -d '{"quantidade":2,"gramatura":75}'
```

Repita com `"unidade":"caixa"` dentro do objeto e depois troque 2 por 0. Confira nulo, 60000 e 400, nessa ordem. Pare A.

**Outro fornecedor.** A caixa em promoção custa 28000 centavos. Qual coluna muda? Escreva uma asserção antes de seguir.

**Conferência.** `Assert.Equal(56000, new Linha(2, 10, 28000).Total);` mantém vinte resmas. Derivar o preço pelo conteúdo perderia a promoção. Na próxima etapa a questão é como tornar visível o nulo que vimos no terminal.

[Sumário](Sum%C3%A1rio.md) · [A tela que deixa uma dúvida em aberto](03%20-%20A%20tela%20que%20deixa%20uma%20d%C3%BAvida%20em%20aberto.md)
