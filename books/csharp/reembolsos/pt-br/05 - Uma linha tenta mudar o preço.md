# 5. Uma linha tenta mudar o preço

Chega um arquivo de teste. Paulo abre no editor. A primeira linha traz a despesa 41. A segunda traz a mesma despesa e um campo chamado `centavos`. A terceira traz a despesa 43.

Se ignorarmos o campo extra, o valor cadastrado continuará protegido. Então por que rejeitar a linha? A filial pode acreditar que o arquivo renegociou o preço. Paulo prefere devolver um erro explícito e preservar as demais linhas.

## Defina o idioma do arquivo

Usaremos JSON Lines em UTF-8, com um objeto por linha. A única propriedade admitida é `despesa`, um inteiro positivo. O nome está em minúsculas. Uma linha em branco conta como inválida. Não há cabeçalho. A identidade vem de quem dispara o processamento e vale para todas as linhas daquela execução. O turno pode misturar titulares. Lia só consegue pedir os próprios reembolsos. As linhas de Rui precisam ser processadas por ele.

```text
{"despesa":41}
{"despesa":41,"centavos":1}
{"despesa":43}
```

Para um registro novo e a operadora Lia, espere sucesso, erro de formato e sucesso. Agora troque 43 por 42. O formato continua correto. O titular muda. Marque qual dessas respostas cabe ao leitor de JSON e qual pertence ao caso de uso.

**Arquivo `src/Importacao/Importacao.csproj`**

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

**Em `tests/Checks/Checks.csproj`, substitua**

```xml
    <ProjectReference Include="../../src/Aplicacao/Aplicacao.csproj" />
    <ProjectReference Include="../../src/Infra/Infra.csproj" />
    <PackageReference Include="xunit.v3" Version="4.0.4" />
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.0.16" />
```

**Por**

```xml
    <ProjectReference Include="../../src/Aplicacao/Aplicacao.csproj" />
    <ProjectReference Include="../../src/Infra/Infra.csproj" />
    <ProjectReference Include="../../src/Importacao/Importacao.csproj" />
    <PackageReference Include="xunit.v3" Version="4.0.4" />
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.0.16" />
```

**Em `Reembolsos.slnx`, substitua**

```xml
  <Project Path="src/Aplicacao/Aplicacao.csproj" />
  <Project Path="src/Infra/Infra.csproj" />
</Solution>
```

**Por**

```xml
  <Project Path="src/Aplicacao/Aplicacao.csproj" />
  <Project Path="src/Infra/Infra.csproj" />
  <Project Path="src/Importacao/Importacao.csproj" />
</Solution>
```

**Arquivo `src/Importacao/Importar.cs`**

```csharp
using System.Text.Json;
using System.Text.Json.Serialization;
using Aplicacao.Solicitacoes;

namespace Importacao;

public sealed record Retorno(int Numero, int? Codigo, Situacao? Resultado);

public sealed class Importar(Solicitar solicitar)
{
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    private sealed record Linha([property: JsonPropertyName("despesa")] int Despesa);

    private static readonly JsonSerializerOptions Opcoes = new() { AllowDuplicateProperties = false };

    private static int? Ler(string texto)
    {
        try
        {
            var linha = JsonSerializer.Deserialize<Linha>(texto, Opcoes);
            return linha?.Despesa > 0 ? linha.Despesa : null;
        }
        catch (JsonException) { return null; }
    }

    public IEnumerable<Retorno> Executar(TextReader arquivo, string operador)
    {
        int numero = 0;
        while (arquivo.ReadLine() is { } texto)
        {
            numero++;
            var codigo = Ler(texto);
            var resultado = codigo is int id
                ? solicitar.Executar(id, operador).Situacao
                : (Situacao?)null;
            yield return new Retorno(numero, codigo, resultado);
        }
    }
}
```

`Linha` existe só para transportar o que veio escrito no arquivo. Terminou a leitura do número, o objeto cumpriu seu papel. Um objeto assim recebe o nome de **objeto de transferência de dados** ou DTO. `JsonUnmappedMemberHandling.Disallow` rejeita campos desconhecidos. No .NET 10 podemos também [recusar propriedades duplicadas](https://learn.microsoft.com/en-us/dotnet/api/system.text.json.jsonserializeroptions.allowduplicateproperties?view=net-10.0). Experimente prever o que aconteceria se uma linha declarasse 43 e depois 41 com a mesma chave.

`Ler` captura apenas erros de JSON. Um código válido e ausente no cadastro chega a `Solicitar` e produz `Inexistente`. Um erro de leitura do arquivo precisa chegar ao programa responsável pela execução.

## Uma sutileza na hora de observar

`yield return` entrega um resultado de cada vez. Só chamar `Executar` e guardar o enumerável não processa o arquivo. Percorrê-lo consome o `TextReader` e pode fazer gravações. Guarde os resultados se precisar revisá-los. `ToArray` percorre tudo antes de devolver o resultado. Serve para comparar um relatório pronto. Será que nos deixaria perceber se a segunda despesa tivesse sido paga antes da hora?

Desenhe uma coluna para a 41 e outra para a 43. Marque as despesas pagas ao pedir a sequência, depois de ler uma linha e depois de ler duas. No teste `SoUmaLinha`, `MoveNext` pede o próximo resultado e `Current` deixa examiná-lo.

**Conferência.** Primeiro as duas estão abertas. Depois só a 41 está paga. Por último as duas aparecem pagas. Se alguém passar a montar todo o relatório antes de devolvê-lo, a última medição continuará correta. É a medição no meio do trabalho que protege quem interrompe a leitura. Compare a [execução de um iterador em C#](https://learn.microsoft.com/pt-br/dotnet/csharp/language-reference/statements/yield) com as três medições.

**Arquivo `tests/Checks/ImportarTests.cs`**

```csharp
using Aplicacao.Solicitacoes;
using Importacao;
using Infra;
using Xunit;

public class ImportarTests
{
    private static Retorno[] Ler(Solicitar caso, string linhas) =>
        new Importar(caso).Executar(new StringReader(linhas), "lia").ToArray();

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void MesmaDespesaPorDuasEntradas(bool arquivoPrimeiro)
    {
        var dados = new Memoria();
        var caso = new Solicitar(dados);
        const string linha = """{"despesa":41}""";
        if (arquivoPrimeiro) Assert.Equal(Situacao.Registrado, Ler(caso, linha).Single().Resultado);
        var direta = caso.Executar(41, "lia");
        Assert.Equal(arquivoPrimeiro ? Situacao.Repetido : Situacao.Registrado, direta.Situacao);
        Assert.Equal(Situacao.Repetido, Ler(caso, linha).Single().Resultado);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("quebrou")]
    [InlineData("{}")]
    [InlineData("{\"despesa\":43,\"despesa\":41}")]
    [InlineData("{\"despesa\":0}")]
    [InlineData("{\"despesa\":41,\"operador\":\"rui\"}")]
    [InlineData("{\"despesa\":41,\"centavos\":1}")]
    public void LinhaRuimNaoConsomeDespesa(string invalida)
    {
        var dados = new Memoria();
        var linhas = Ler(new Solicitar(dados), invalida + "\n{\"despesa\":41}");
        Assert.Equal(new Retorno(1, null, null), linhas[0]);
        Assert.Equal(new Retorno(2, 41, Situacao.Registrado), linhas[1]);
    }

    [Fact]
    public void DistingueDonoDeAusencia()
    {
        var linhas = Ler(new Solicitar(new Memoria()), """
            {"despesa":42}
            {"despesa":999}
            """);
        Assert.Equal(Situacao.Proibido, linhas[0].Resultado);
        Assert.Equal(Situacao.Inexistente, linhas[1].Resultado);
    }

    [Fact]
    public void SoUmaLinha()
    {
        var dados = new Memoria();
        var leitor = new StringReader("{\"despesa\":41}\n{\"despesa\":43}");
        var r = new Importar(new Solicitar(dados)).Executar(leitor, "lia");
        Assert.False(dados.Obter(41)!.Reembolsada);
        Assert.False(dados.Obter(43)!.Reembolsada);
        using var it = r.GetEnumerator();
        Assert.True(it.MoveNext());
        Assert.Equal(new Retorno(1, 41, Situacao.Registrado), it.Current);
        Assert.True(dados.Obter(41)!.Reembolsada);
        Assert.False(dados.Obter(43)!.Reembolsada);
        Assert.True(it.MoveNext());
        Assert.Equal(new Retorno(2, 43, Situacao.Registrado), it.Current);
        Assert.True(dados.Obter(43)!.Reembolsada);
        Assert.False(it.MoveNext());
    }
}
```

```bash
# Máquina
./m only ImportarTests
./m test
```

Espere onze casos novos e 31 no conjunto. Os testes combinam uma chamada direta e o leitor de linhas sobre a mesma memória. Ainda não envolvem a pilha HTTP real. A prova com os dois programas vem depois.

## Exercício · Duas chaves iguais

Altere `AllowDuplicateProperties` para `true`. Rode a classe e observe o exemplo com dois campos `despesa`. Preveja o resultado da linha seguinte antes de consultar a resposta. A primeira asserção que falha interrompe o teste, embora `ToArray()` já tenha processado as duas linhas.

**Resposta comentada.** O desserializador aceita o último código, 41. Na primeira linha sai `Registrado` e na segunda sai `Repetido`. Um erro de formato mudou a decisão seguinte. Para ver a segunda divergência, inverta temporariamente as duas asserções de `LinhaRuimNaoConsomeDespesa` e rode `./m only ImportarTests` de novo. Você esperava `Registrado` na linha 2. Reponha a ordem e restaure `false`. Confirme os onze casos. Repare que o arquivo não precisou saber como a API produz um 409.

**A seguir** · [6. O arquivo das seis](06%20-%20O%20arquivo%20das%20seis.md)
