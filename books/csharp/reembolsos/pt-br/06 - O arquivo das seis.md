# 6. O arquivo das seis

Às seis, Paulo quer executar uma importação sem abrir o navegador. Precisa levar à filial uma lista das linhas recusadas. O agendador da empresa também precisa saber se deve chamar alguém.

Desenhe duas saídas do programa. Numa, escreva o relatório que uma pessoa consegue ler. Na outra, um único inteiro para quem lançou o processo. O que fazer com um lote em que só uma linha falhou?

## Um segundo ponto de partida

Crie um executável com uma classe de entrada explícita. O projeto `Lote` conhece o adaptador que interpreta as linhas e a infraestrutura que fornecerá os dados. `Importacao` continua compilando sem conhecer arquivos físicos ou `Console`.

**Arquivo `src/Lote/Lote.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../Importacao/Importacao.csproj" />
    <ProjectReference Include="../Infra/Infra.csproj" />
  </ItemGroup>
</Project>
```

**Em `tests/Checks/Checks.csproj`, substitua**

```xml
    <ProjectReference Include="../../src/Infra/Infra.csproj" />
    <ProjectReference Include="../../src/Importacao/Importacao.csproj" />
    <PackageReference Include="xunit.v3" Version="4.0.4" />
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.0.16" />
```

**Por**

```xml
    <ProjectReference Include="../../src/Infra/Infra.csproj" />
    <ProjectReference Include="../../src/Importacao/Importacao.csproj" />
    <ProjectReference Include="../../src/Lote/Lote.csproj" />
    <PackageReference Include="xunit.v3" Version="4.0.4" />
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.0.16" />
```

**Em `Reembolsos.slnx`, substitua**

```xml
  <Project Path="src/Infra/Infra.csproj" />
  <Project Path="src/Importacao/Importacao.csproj" />
</Solution>
```

**Por**

```xml
  <Project Path="src/Infra/Infra.csproj" />
  <Project Path="src/Importacao/Importacao.csproj" />
  <Project Path="src/Lote/Lote.csproj" />
</Solution>
```

**Arquivo `src/Lote/Entrada.cs`**

```csharp
using Aplicacao.Solicitacoes;
using Importacao;
using Infra;

namespace Lote;

public static class Entrada
{
    public static int Main(string[] args) =>
        Rodar(args, () => new Memoria(), Console.Out);

    public static int Rodar(string[] args, Func<IRegistro> criar, TextWriter saida)
    {
        if (args.Length != 2 || args[0] is not ("lia" or "rui") || string.IsNullOrEmpty(args[1]))
        {
            saida.WriteLine("Informe lia ou rui e um arquivo.");
            return 2;
        }

        try
        {
            using var arquivo = File.OpenText(args[1]);
            var importar = new Importar(new Solicitar(criar()));
            var falhou = false;
            foreach (var linha in importar.Executar(arquivo, args[0]))
            {
                var nome = linha.Resultado?.ToString() ?? "Invalida";
                saida.WriteLine($"{linha.Numero} {linha.Codigo?.ToString() ?? "-"} {nome}");
                falhou |= linha.Resultado != Situacao.Registrado;
            }
            return falhou ? 3 : 0;
        }
        catch (Exception erro) when (erro is IOException or UnauthorizedAccessException)
        {
            saida.WriteLine("Falha de acesso ao arquivo.");
            return 4;
        }
    }
}
```

`Main` escolhe as dependências reais dessa versão. `Rodar` aceita uma fábrica de registro e um destino de texto. A fábrica adia a abertura do registro até termos argumentos e um arquivo legível. Nos testes, `StringWriter` permite inspecionar a saída sem redirecionar o console global.

| Saída | Significado nesta etapa |
| ---: | --- |
| 0 | Nenhuma linha recusada, inclusive arquivo vazio |
| 2 | Argumentos ausentes, caminho vazio ou identidade desconhecida |
| 3 | Pelo menos uma linha inválida ou recusada |
| 4 | Falha de acesso ao arquivo |

O número 3 diz que é preciso ler o relatório. A variável `falhou` conserva qualquer recusa anterior, mesmo quando a última linha é válida. Uma repetição pode ser a confirmação de que o trabalho já estava feito. O setor decidiu mostrá-la ao operador.

**Arquivo `tests/Checks/EntradaTests.cs`**

```csharp
using Infra;
using Lote;
using Xunit;

public class EntradaTests
{
    [Theory]
    [InlineData("lia", 0, "1 41 Registrado")]
    [InlineData("rui", 3, "1 41 Proibido")]
    [InlineData("ana", 2, "Informe lia ou rui")]
    public void InformaResultadoPorLinha(string quem, int codigo, string trecho)
    {
        var caminho = Path.GetTempFileName();
        try
        {
            File.WriteAllText(caminho, """{"despesa":41}""");
            using var saida = new StringWriter();
            var rc = Entrada.Rodar([quem, caminho], () => new Memoria(), saida);
            Assert.Equal(codigo, rc);
            Assert.Contains(trecho, saida.ToString());
        }
        finally { File.Delete(caminho); }
    }

    [Fact]
    public void ArquivoAusenteNaoAbreRegistro()
    {
        var caminho = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Assert.Equal(4, Entrada.Rodar(["lia", caminho],
            () => throw new InvalidOperationException(), TextWriter.Null));
    }

    [Fact]
    public void FaltaCaminho() =>
        Assert.Equal(2, Entrada.Rodar(["lia"], () => new Memoria(), TextWriter.Null));

    [Fact]
    public void CaminhoVazioNaoAbreRegistro()
    {
        using var saida = new StringWriter();
        var rc = Entrada.Rodar(["lia", ""],
            () => throw new InvalidOperationException(), saida);
        Assert.Equal(2, rc);
        Assert.Contains("Informe lia ou rui", saida.ToString());
    }
}
```

**Arquivo `amostras/turno A.jsonl`**

```text
{"despesa":41}
{"despesa":41}
{"despesa":42}
{}
{"despesa":43}
```

O lote deste livro usa UTF-8. A leitura com `File.OpenText` também pode reconhecer outras codificações pela marca no início do arquivo. Em nosso ensaio, o lote em UTF-16 com essa marca foi processado. Se a entrega exigir exclusivamente UTF-8, a equipe precisa validar a codificação dos bytes antes de interpretar as linhas.

## Duas execuções que deveriam divergir

A loja mandou a Paulo uma lista com duas despesas de Lia e uma de Rui. Paulo quer testar a parte do programa que já conhece a regra de Lia. Ele vai representar Lia no primeiro ensaio. É isso que significa escrever `lia` no comando.

Antes de executar, anote o que espera da linha 3. A despesa 42 existe e pertence a Rui. Ela precisa desaparecer da lista? Interromper o trabalho? Ou aparecer no relatório com uma explicação?

Execute o arquivo. Compare a terceira e a quarta linhas. Em qual delas o programa conseguiu procurar a despesa?

```bash
# Máquina
./m only EntradaTests
./m test
docker compose exec dev dotnet run --project src/Lote -- lia "amostras/turno A.jsonl"
echo $?
```

Confira seis casos novos e 37 no total. `dotnet run` compila e executa o projeto. Depois do separador `--` vêm os argumentos do programa. As aspas conservam o caminho com espaço. Confira o código imediatamente, pois o próximo comando o substituirá.

```text
1 41 Registrado
2 41 Repetido
3 42 Proibido
4 - Invalida
5 43 Registrado
```

A despesa 42 foi encontrada. Lia não é sua titular. O relatório diz `Proibido`. A quarta linha nem sequer forneceu o número da despesa. A resposta é `Invalida`. As duas permitem prosseguir até a 43. Se a empresa quiser permitir que Paulo solicite pagamentos por outras pessoas, terá de definir essa autorização.

A saída é 3. Vamos repassar os dois argumentos pelo atalho e usar a repetição como experimento.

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
    lote)
        [ "$#" -eq 2 ] || { echo 'Use ./m lote pessoa arquivo' >&2; exit 2; }
        dev dotnet run --project src/Lote -- "$@" ;;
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
  lote pessoa arquivo  Processar um arquivo JSON Lines
HELP
        ;;
```

```bash
# Máquina
./m help
./m lote lia "amostras/turno A.jsonl"
echo $?
```

Em um script com `set -e`, capture a saída diferente de zero com `rc=0` seguido de `./m lote lia "amostras/turno A.jsonl" || rc=$?`. Assim você ainda poderá examinar `$rc` e decidir como prosseguir.

O primeiro e o quinto registros voltaram a aparecer como novos. Os programas executam a mesma regra. Cada um ganhou uma memória vazia. Nem o volume que guarda o cache do SDK nem o fato de estarmos dentro do mesmo container transforma um dicionário em armazenamento compartilhado.

## E quando o nome do arquivo desaparece?

Uma variável pode estar vazia. As aspas preservam o argumento mesmo assim. Preveja qual das saídas 0, 2 ou 4 representa essa situação.

```bash
# Máquina
arquivo=""
docker compose exec -T dev dotnet run --project src/Lote -- lia "$arquivo"
echo $?
./m lote lia "$arquivo"
echo $?
```

Ambos devolvem 2. Não há nome para procurar. Já um nome válido que aponta para um arquivo inexistente produz 4. Um arquivo legível, mas sem linhas, produz 0. Em `CaminhoVazioNaoAbreRegistro`, a fábrica lança uma exceção se for chamada. Por que manter essa armadilha mesmo conferindo o código de saída?

**Resposta comentada.** Alguém poderia abrir o banco antes de validar os argumentos. Uma pane no banco passaria a esconder até um simples erro de uso. A fábrica denuncia essa inversão. Conservamos espaços no caminho porque fazem parte de nomes como `turno A.jsonl`.

## Exercício · Uma execução verde demais

Inverta os números da expressão `falhou ? 3 : 0`, rode `./m only EntradaTests` e restaure o código. Depois explique por que um agendador não deveria usar só a existência do relatório como sinal de sucesso.

**Resposta comentada.** Um arquivo de Rui contendo a despesa 41 produz uma linha legível com `Proibido`. A inversão devolve zero mesmo assim. O relatório e a saída atendem a consumidores diferentes. Precisamos testar os dois.

Uma última linha bem-sucedida também pode esconder um erro. Nesta etapa em memória, troque só `falhou |=` por `falhou =` em `Entrada.cs`. Rode outra vez `./m lote lia "amostras/turno A.jsonl"` e confira `echo $?` imediatamente. As cinco linhas do relatório continuam iguais. Agora a quinta, `5 43 Registrado`, apaga o sinal das recusas anteriores e o processo devolve zero. Reponha `|=` e confirme a saída 3 com o mesmo arquivo. Um teste de uma linha só não revela essa diferença.

**A seguir** · [7. Uma chave compartilhada](07%20-%20Uma%20chave%20compartilhada.md)
