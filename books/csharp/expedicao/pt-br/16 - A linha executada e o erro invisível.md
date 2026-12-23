# 16. A linha executada e o erro invisível

Na revisão alguém traz um relatório animador. Todas as linhas da tarifa foram executadas. Você encontra uma troca de sinal no preço e pede para repetir os testes. O relatório continua verde. Como as duas coisas podem ser verdade?

Escolha o pacote de 500 g. A parcela adicional é zero. Somar ou subtrair zero leva ao mesmo preço. Escreva quanto o cálculo incorreto cobraria por 501 g antes de iniciar as ferramentas.

## Reduza o laboratório a uma pergunta

Copie a regra efetiva para um projeto mínimo em uma pasta temporária a cada execução. Assim podemos enfraquecer deliberadamente a suíte sem apagar os exemplos que a protegem. A pasta `Rate` recebe `Postage.cs` no momento da prova. Nunca edite uma segunda implementação da tarifa.

**Arquivo `labs/Metrics/Rate/Rate.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
```

Vamos escrever o mesmo tipo de tabela com dois outros executores. No [MSTest](https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-mstest-intro), os dados vêm de `DataRow` e a expectativa vem primeiro em `AreEqual`. Comece com **uma** linha.

**Arquivo `labs/Metrics/Ms/Ms.csproj`**

```xml
<Project Sdk="MSTest.Sdk/4.5.3">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <TestingExtensionsProfile>Default</TestingExtensionsProfile>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../Rate/Rate.csproj" />
  </ItemGroup>
</Project>
```

**Arquivo `labs/Metrics/Ms/Cost.cs`**

```csharp
using Shipping;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public class Cost
{
    [TestMethod]
    [DataRow(500, 1200)]
    public void Tarifa(int grams, int cents) =>
        Assert.AreEqual(cents, Postage.Cents(grams));
}
```

No [NUnit](https://docs.nunit.org/articles/nunit/getting-started/dotnet-core-and-dotnet-standard.html), `TestCase` carrega os argumentos. `Assert.That` recebe o resultado e uma restrição. Compare com `Theory`, `InlineData` e `Assert.Equal` no xUnit do capítulo 3.

**Arquivo `labs/Metrics/Nu/Nu.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <EnableNUnitRunner>true</EnableNUnitRunner>
    <TestingPlatformDotnetTestSupport>true</TestingPlatformDotnetTestSupport>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../Rate/Rate.csproj" />
    <PackageReference Include="NUnit" Version="4.6.1" />
    <PackageReference Include="NUnit3TestAdapter" Version="6.4.0" />
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="18.13.0" />
  </ItemGroup>
</Project>
```

**Arquivo `labs/Metrics/Nu/Tariff.cs`**

```csharp
using NUnit.Framework;
using Shipping;

public class Tariff
{
    [TestCase(500, 1200)]
    [TestCase(501, 1440)]
    public void Tarifa(int grams, int cents) =>
        Assert.That(Postage.Cents(grams), Is.EqualTo(cents));
}
```

O projeto NUnit executa os dois exemplos como comparação de escrita e descoberta. Para medir a mudança, manteremos o mesmo executor MSTest nas duas rodadas. Trocar ferramenta e dados simultaneamente tornaria difícil explicar o que influenciou a diferença. As pastas de `labs/Metrics` são modelos. Execute os testes na cópia montada abaixo, que recebe o arquivo da tarifa.

## Faça a primeira medição à mão

Se deixou a bancada desligada durante o exercício do navegador, execute `./m up` na máquina antes de entrar em `dev`.

```bash
# Máquina
docker compose exec dev bash
```

```bash
# dev
(
  set -eu
  root=$(mktemp -d)
  trap 'rm -r -- "$root"' EXIT
  cp -R labs/Metrics/. "$root/"
  cp src/Shipping/Postage.cs "$root/Rate/"
  cp global.json "$root/"
  cd "$root"
  dotnet test --project Nu --minimum-expected-tests 2
  dotnet tool install --tool-path "$root/tools" dotnet-stryker --version 5.2.0
  cd Ms
  dotnet test --project . --coverage --coverage-output-format cobertura --coverage-output "$root/one.xml"
  grep 'filename=.*Postage.cs' "$root/one.xml"
  "$root/tools/dotnet-stryker" --test-runner mtp --concurrency 2 --reporter json --skip-version-check --output "$root/run"
  jq '.files[].mutants[] | select(.status=="Survived") | .replacement' "$root/run/reports/mutation-report.json"
)
exit
```

O [coletor de cobertura](https://learn.microsoft.com/en-us/dotnet/core/testing/microsoft-testing-platform-code-coverage) produz um XML no formato Cobertura. Leia a classe `Postage`. `line-rate` mede linhas cobertas e `branch-rate` trata dos caminhos de decisão. O [Stryker.NET](https://stryker-mutator.io/docs/stryker-net/configuration/) transforma a implementação e verifica se os testes detectam as mudanças. Limitamos a concorrência a dois trabalhadores. Nesta versão a ferramenta sinaliza que o executor MTP está em prévia. Confira um resultado importante reproduzindo a mudança manualmente.

## Mude uma única coisa

O script insere o exemplo de 501 g na cópia e exige evidência da troca de sinal nos dois relatórios. Se uma versão futura gerar outra expressão, examine o relatório antes de adaptar essa busca.

**Arquivo `scripts/metrics.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail
root=$(mktemp -d)
trap 'rm -r -- "$root"' EXIT
cp -R labs/Metrics/. "$root/"
cp src/Shipping/Postage.cs "$root/Rate/"
cp global.json "$root/"
cd "$root"
dotnet test --project Nu --minimum-expected-tests 2
dotnet tool install --tool-path "$root/tools" dotnet-stryker --version 5.2.0
cd Ms
measure() {
    dotnet test --project . --minimum-expected-tests "$1" --coverage \
        --coverage-output-format cobertura --coverage-output "$root/$1.xml"
    grep 'filename=.*Postage.cs' "$root/$1.xml"
    "$root/tools/dotnet-stryker" --test-runner mtp --concurrency 2 \
        --reporter json --skip-version-check --output "$root/run$1"
    jq -r '.files[].mutants[] | [.location.start.line, .replacement, .status] | @tsv' \
        "$root/run$1/reports/mutation-report.json"
}
measure 1
sed -i '/DataRow(500/a\    [DataRow(501, 1440)]' Cost.cs
measure 2
for state in 1:Survived 2:Killed; do
    jq -e --arg status "${state#*:}" '
        any(.files[].mutants[];
            .replacement == "1200 - 240 * blocks" and .status == $status)
    ' "$root/run${state%:*}/reports/mutation-report.json" >/dev/null
done
echo 'OK — 501 g revelou a troca de sinal'
```

```bash
# Máquina
docker compose exec dev bash scripts/metrics.sh
```

Este atalho volta a usar `dev`. Os resultados são impressos no terminal antes de a pasta temporária ser removida.

**Em `m`, substitua**

```bash
    browser) fixed "$@"; bash scripts/browser.sh ;;
    help|-h|--help)
```

**Por**

```bash
    browser) fixed "$@"; bash scripts/browser.sh ;;
    metrics) fixed "$@"; dev bash scripts/metrics.sh ;;
    help|-h|--help)
```

**Em `m`, substitua**

```bash
  browser             Percorrer o balcão no Chromium
HELP
```

**Por**

```bash
  browser             Percorrer o balcão no Chromium
  metrics             Comparar cobertura e mutação em cópias
HELP
```

```bash
# Máquina
./m metrics
```

Para estudar a saída com calma, você também pode executar `./m metrics > medidas.log` no terminal da máquina.

| Casos MSTest | Linhas | Ramos | Pontuação de mutação observada | Troca de soma por subtração |
| --- | --- | --- | --- | --- |
| 500 | 100% | 50% | 50,00% | Sobreviveu |
| 500 e 501 | 100% | 50% | 71,43% | Detectada |

## Exercício · Interprete um sobrevivente

O limite `>= 1` virou `> 1`. É equivalente? Que entrada falta? E se alguém trocar `>= 1` por `> 0` em uma regra de gramas inteiras?

**Resposta comentada.** Um grama distingue o primeiro par. O segundo par aceita exatamente os mesmos inteiros. Não vale fabricar um teste dependente da grafia para eliminar uma transformação equivalente. A troca de sinal, por sua vez, cobra 960 em vez de 1.440 centavos em 501 g. Um caso novo revelou o erro mesmo sem mudar a cobertura de linhas ou de ramos.

## Volte ao chamado de Bia

Um relatório aponta que o retorno da segunda tentativa foi executado. Como demonstrar que o teste protege o número impresso?

**Resposta comentada.** Repita a alteração do capítulo 2 que zera o número só na volta. A execução alcança o mesmo retorno e o depósito ainda tem uma emissão. A comparação com a primeira confirmação deve falhar. A linha executada informa onde o programa passou. A recusa da alteração mostra qual observação a suíte realmente exige.

**A seguir** · [A fila das cinco da tarde](17%20-%20A%20fila%20das%20cinco%20da%20tarde.md)
