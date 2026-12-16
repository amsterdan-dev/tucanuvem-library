# 1. Do editor ao primeiro executável

## Mapa do capítulo

- Instalar e distinguir SDK, runtime e editor.
- Criar a solução e executar o primeiro programa do Circula.
- Seguir o código e os arquivos gerados durante restore, build e execução.
- Ler um diagnóstico do compilador e identificar qual arquivo precisa de correção.

## O programa que vamos construir

Uma biblioteca de bairro quer acompanhar seus exemplares físicos. Quando alguém leva um livro, a bibliotecária precisa saber qual exemplar saiu e impedir que outra pessoa o retire ao mesmo tempo. Quando ele volta, o exemplar deve ficar disponível de novo. Vamos chamar o sistema de **Circula**.

Nesta primeira etapa o Circula roda no terminal. O console permite observar tipos, estado e regras com poucas peças. A mesma regra de empréstimo chegará à API e depois ao PostgreSQL. Quando houver menor e maior complexidade, vamos comparar o que cada versão resolve.

## Ambiente de trabalho

Instale o [SDK do .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) e o [Zed](https://zed.dev/download). Em Linux e macOS, os exemplos de terminal funcionam em Bash. Quem estiver no Windows pode usar o terminal de uma distribuição WSL com o SDK instalado nela. Use o mesmo ambiente para editar o projeto, compilar e executar. Ao usar o Zed de outro ambiente, confira se ele consegue abrir os arquivos e localizar o SDK correspondente.

No Zed, instale a extensão **C#**, abra a pasta do projeto e aguarde o carregamento do language server. A extensão usa Roslyn por padrão. Diagnósticos, renomeações e navegação dependem de o servidor conseguir analisar o projeto. A compilação que usaremos como referência sempre parte do terminal. [Configuração oficial de C# no Zed](https://zed.dev/docs/languages/csharp)

```bash
dotnet --version
dotnet --list-sdks
dotnet --list-runtimes
```

O **SDK** inclui o compilador C#, o sistema de build MSBuild e comandos para criar, testar e publicar projetos. O **runtime** executa o binário gerenciado e fornece bibliotecas. Uma máquina pode conseguir executar aplicações e ainda não ter SDK para compilá-las. O comando `dotnet --version` mostra o SDK selecionado a partir do diretório atual. O resultado de referência é `10.0.405`. Atualizações de segurança da linha 10.0 podem selecionar outro patch compatível.

## Inicie a solução

Crie a pasta de trabalho fora da pasta da Margem. Cada linha parte do estado deixado pela anterior.

```bash
mkdir circula
cd circula
dotnet new globaljson --sdk-version 10.0.405 --roll-forward latestFeature
dotnet new sln --name Circula
dotnet new gitignore
dotnet new console --framework net10.0 --output src/Circula.Cli
dotnet sln Circula.slnx add src/Circula.Cli/Circula.Cli.csproj
```

A solução `Circula.slnx` agrupa projetos. O `.csproj` de cada projeto contém o framework de destino, referências e opções de compilação. A solução ajuda a compilar e testar o conjunto. A execução seleciona o projeto executável. O `global.json` pede o SDK 10.0.405 ou uma versão disponível compatível no mesmo nível major/minor. O `net10.0` é o alvo do projeto e controla as APIs que o compilador disponibiliza.

Abra a pasta `circula` no Zed, pela interface ou com `zed .` se o comando estiver disponível. Substitua o conteúdo inicial pelo arquivo abaixo. Uma indicação de **Arquivo** no livro significa criar ou substituir o arquivo inteiro. Os caminhos são relativos à raiz da solução.

**Arquivo `src/Circula.Cli/Program.cs`**

```csharp
Console.WriteLine("Circula — biblioteca de bairro");
Console.WriteLine("Acompanhe seus exemplares e empréstimos.");
```

```bash
dotnet build Circula.slnx
dotnet run --project src/Circula.Cli --no-build
```

## O que o SDK lê

Abra `src/Circula.Cli/Circula.Cli.csproj` no Zed. O template gera um projeto no formato SDK. A primeira linha declara `Microsoft.NET.Sdk`, que fornece regras para encontrar os arquivos C# da pasta, compilar, copiar os artefatos e incluir as bibliotecas de referência. Observe estas propriedades no arquivo gerado.

| Propriedade | Efeito |
| --- | --- |
| `OutputType` com valor `Exe` | O compilador procura um ponto de entrada no programa. |
| `TargetFramework` com valor `net10.0` | O projeto compila contra as APIs disponibilizadas para .NET 10. |
| `ImplicitUsings` com valor `enable` | O SDK disponibiliza namespaces comuns. É por isso que `Console` funciona aqui sem escrever `using System;`. |
| `Nullable` com valor `enable` | Ativa a análise de referências possivelmente nulas. Vamos observá-la no capítulo de domínio. |

O `global.json` escolhe o SDK que executará os comandos, enquanto `TargetFramework` escolhe as APIs vistas pelo projeto durante a compilação. A solução agrupa projetos. O build do projeto também pode ser invocado diretamente.

## Siga os arquivos que aparecem

```bash
dotnet restore Circula.slnx
ls src/Circula.Cli/obj/project.assets.json
dotnet build Circula.slnx --no-restore
ls src/Circula.Cli/bin/Debug/net10.0/
dotnet src/Circula.Cli/bin/Debug/net10.0/Circula.Cli.dll
```

1. **Restore.** O SDK resolve o grafo de dependências. O resultado aparece em `obj/project.assets.json`. Nos primeiros capítulos usamos a biblioteca base, e mais tarde o mesmo passo resolve pacotes NuGet para os testes e a API.
2. **Build.** O MSBuild aciona o compilador C#. Ele verifica a sintaxe e os tipos, depois gera IL (*Intermediate Language*) e metadados na assembly `Circula.Cli.dll`. Os metadados descrevem coisas como os métodos e tipos do programa. O arquivo `.pdb` relaciona esse código a lugares no texto-fonte para a depuração. O `runtimeconfig.json` indica o framework necessário para rodar, e o `deps.json` descreve as dependências usadas.
3. **Execução.** `dotnet` carrega a assembly com um runtime compatível e invoca o ponto de entrada. O compilador criou esse ponto de entrada a partir das instruções do topo de `Program.cs`. Na execução habitual, o JIT traduz métodos para código de máquina conforme necessário. `Console.WriteLine` escreve na saída padrão do processo.

`dotnet build` normalmente faz restore primeiro. `dotnet run --project ...` normalmente compila e executa. Com `--no-build`, ele usa o resultado do último build. O comando com o caminho da DLL usa diretamente aquele artefato. [dotnet build](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-build) · [dotnet run](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-run)

## Confira e experimente

A saída deve ter duas linhas. Troque a segunda mensagem e execute com e sem `--no-build`. Depois tire o ponto e vírgula de uma instrução e rode o build. Leia primeiro o caminho, a linha e a coluna. O diagnóstico `CS1002` indica que o compilador esperava um ponto e vírgula. Comece pelo primeiro diagnóstico, pois uma falha de sintaxe pode causar mensagens adicionais na sequência. Recoloque o ponto e vírgula antes de continuar.

No [próximo capítulo](02%20-%20Valores%20e%20decisoes.md) vamos entender os tipos que representam as quantidades de exemplares.
