# 5. O processo acabou e o aviso sumiu

A equipe viu a caixa esvaziar corretamente na parada programada. Nina pergunta se o mesmo vale quando alguém interrompe o processo sem dar ao plantão tempo de terminar. Para tirar a dúvida, vamos deixar o programa que aceita o pedido sair de cena. Um segundo programa contará o que sobrou.

## Um laboratório com dois processos

Crie o executável `Central`. Referencie a biblioteca que contém a caixa. Os testes precisam localizar o executável já compilado para iniciar outro processo do .NET. Atualize também a solução.

**Arquivo `src/Central/Central.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="../Fluxo/Fluxo.csproj" />
  </ItemGroup>
</Project>
```

**Em `tests/Checks/Checks.csproj`, substitua**

```xml
    <ProjectReference Include="../../src/Provedor/Provedor.csproj" />
    <ProjectReference Include="../../src/Fluxo/Fluxo.csproj" />
    <PackageReference Include="xunit.v3" Version="4.0.4" />
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.0.16" />
```

**Por**

```xml
    <ProjectReference Include="../../src/Provedor/Provedor.csproj" />
    <ProjectReference Include="../../src/Fluxo/Fluxo.csproj" />
    <ProjectReference Include="../../src/Central/Central.csproj" />
    <PackageReference Include="xunit.v3" Version="4.0.4" />
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.0.16" />
```

**Em `Avisos.slnx`, substitua**

```xml
  <Project Path="tests/Checks/Checks.csproj" />
  <Project Path="src/Fluxo/Fluxo.csproj" />
</Solution>
```

**Por**

```xml
  <Project Path="tests/Checks/Checks.csproj" />
  <Project Path="src/Fluxo/Fluxo.csproj" />
  <Project Path="src/Central/Central.csproj" />
</Solution>
```

O caminho `volatil cair` coloca um aviso na memória e encerra o processo com código 91, sem iniciar o leitor. O caminho `volatil ler` abre uma caixa, fecha a escrita e conta os itens disponíveis. Mantemos o tratamento de Ctrl+C separado dessa falha deliberada. Reservamos o código 2 para argumentos inválidos.

**Arquivo `src/Central/Comandos.cs`**

```csharp
using Fluxo;

namespace Central;

public static class Comandos
{
    public static async Task<int> Main(string[] args)
    {
        using var fim = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) => { e.Cancel = true; fim.Cancel(); };
        try { return await Rodar(args, fim.Token); }
        catch (OperationCanceledException) when (fim.IsCancellationRequested) { return 130; }
    }

    private static async Task<int> Rodar(string[] args, CancellationToken ct)
    {
        if (args is ["volatil", "cair" or "ler"])
        {
            var caixa = new Caixa(1);
            if (args[1] == "cair")
            {
                var entrou = caixa.Tentar(new Aviso(Guid.NewGuid(), "Exame pronto", true));
                Console.WriteLine($"aceito={entrou}");
                Environment.Exit(91);
            }
            caixa.Fechar();
            int quantidade = 0;
            await foreach (var aviso in caixa.Ler(ct)) quantidade++;
            Console.WriteLine($"restantes={quantidade}");
            return 0;
        }
        return 2;
    }
}
```

Usar `Environment.Exit` dentro do próprio executor de testes derrubaria a suíte. Inicie o programa em um filho, capture a saída e confira também o código de término. A comparação usa os dois porque uma falha de inicialização poderia encerrar o processo sem ter aceitado o aviso.

O processo filho herda o ambiente da central. Nas próximas aulas uma variável vai apontar para o arquivo do estudante. Dê a cada filho um caminho novo em `ArquivoAvisos` e exija que o arquivo continue ausente ao sair. Até o comando desconhecido precisa falhar sem tocar no banco.

**Arquivo `tests/Checks/PerdaTests.cs`**

```csharp
using System.Diagnostics;
using Central;
using Xunit;

public class PerdaTests
{
    private static async Task<(int Codigo, string Texto)> Filho(string comando)
    {
        var inicio = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            ArgumentList = { typeof(Comandos).Assembly.Location, "volatil", comando }
        };
        var arquivo = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.db");
        inicio.Environment["ArquivoAvisos"] = arquivo;
        using var processo = Process.Start(inicio)!;
        var ct = TestContext.Current.CancellationToken;
        var texto = await processo.StandardOutput.ReadToEndAsync(ct);
        await processo.WaitForExitAsync(ct);
        Assert.False(File.Exists(arquivo), "O comando volátil abriu o banco.");
        return (processo.ExitCode, texto.Trim());
    }

    [Fact]
    public async Task AceiteNaoSobreviveAoProcesso()
    {
        Assert.Equal((91, "aceito=True"), await Filho("cair"));
        Assert.Equal((0, "restantes=0"), await Filho("ler"));
    }

    [Fact]
    public async Task ComandoDesconhecidoFalha() =>
        Assert.Equal(2, (await Filho("estranho")).Codigo);
}
```

## Provoque a queda

O primeiro `--` separa os argumentos de `dotnet run` daqueles que entregamos à central. Guardamos o código esperado mesmo se a sessão estiver configurada para parar em caso de erro.

```bash
# Máquina
docker compose exec dev dotnet run --project src/Central -- volatil cair || echo "$?"
docker compose exec dev dotnet run --project src/Central -- volatil ler
```

Espere `aceito=True`, `91` e `restantes=0`. Os dois comandos usaram o mesmo contêiner, com o mesmo diretório e volume. A caixa vivia no espaço de memória do primeiro processo. Nenhum byte do aviso foi escrito no volume.

## Dê um nome curto ao executável

Vamos chamar a central muitas vezes. Conserve `"$@"` depois do separador para que uma frase com espaços continue sendo um argumento. Atualize também a ajuda.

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
    central) dev dotnet run --project src/Central -- "$@" ;;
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
  central [argumentos]  Rodar a central de avisos
HELP
        ;;
```

```bash
# Máquina
./m central volatil cair || echo "$?"
./m central volatil ler
./m only PerdaTests
./m test
```

Os atalhos devem reproduzir toda a sequência. Espere 22 testes aprovados.

**Desafio.** Se trocarmos o código de saída 91 por zero, o sistema passa a garantir a entrega? Altere a linha, rode `./m only PerdaTests` e desfaça a alteração.

**Resposta comentada.** Zero esconde a interrupção do supervisor. A segunda leitura continua vazia. Aumentar a capacidade também deixaria o mesmo ponto de perda. Para poder responder “registrado” com confiança, vamos guardar trabalho suficiente para retomar o envio.

**A seguir** · [6. O pedido e a obrigação de enviar](06%20-%20O%20pedido%20e%20a%20obriga%C3%A7%C3%A3o%20de%20enviar.md)
