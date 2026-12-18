# 1. Qual versão está rodando?

Às 17h59, Bia chega de bicicleta à oficina. Precisa reservar a revisão de sábado. Às 18h entra no ar a correção que impede duas pessoas de levar o último horário. O terminal de Bia aceita o pedido. O celular de Caio aceita o mesmo horário. No canal de plantão alguém responde “a entrega ficou verde”.

Pegue um papel. Que evidência você pediria antes de concluir que a versão corrigida atendeu Bia? A mensagem de que a compilação passou? Uma captura da tela da oficina? O nome da imagem que a equipe pretendia instalar?

Vamos construir o **Virada** para responder por etapas. A primeira pergunta é pequena, mas elimina boa parte dos palpites em um incidente. O que o processo em execução consegue dizer sobre a própria origem?

## A primeira bancada

Use um editor, Bash e Docker com o comando `docker compose` para contêineres Linux. A primeira construção baixa imagens e, mais adiante, pacotes NuGet. Comece em uma pasta vazia chamada `virada`. Crie as subpastas indicadas e grave os arquivos em UTF-8 com finais de linha LF. Em WSL, prefira o sistema de arquivos do Linux. Nenhum comando requer a instalação local do SDK ou de um cliente de banco de dados.

**Máquina A** é o Bash na raiz desse projeto. **dev** é um terminal aberto dentro do contêiner. Mantenha os comandos na raiz indicada. Se quiser abrir duas cópias simultâneas, defina um `COMPOSE_PROJECT_NAME` distinto por cópia e mantenha esse valor em todos os terminais daquela bancada. Vamos fixar o nome padrão em `virada`.

**Arquivo `.gitignore`**

```text
.env
.cache/
saida/
bin/
obj/
etapas/
core
core.*
```

**Arquivo `compose.yaml`**

```yaml
name: virada
services:
  dev:
    image: mcr.microsoft.com/dotnet/sdk:10.0.405
    working_dir: /work
    user: "${DEV_UID:-1000}:${DEV_GID:-1000}"
    init: true
    volumes:
      - .:/work
    environment:
      HOME: /tmp
      NUGET_PACKAGES: /work/.cache/nuget
      DOTNET_NOLOGO: "1"
      DOTNET_CLI_TELEMETRY_OPTOUT: "1"
      DOTNET_USE_POLLING_FILE_WATCHER: "1"
```

A imagem contém as ferramentas de compilação. `working_dir` faz o terminal começar em `/work`. A montagem `.:/work` dá ao contêiner acesso à pasta em que você edita. Um arquivo criado ali continua no computador quando o contêiner termina. `HOME` aponta para um lugar gravável e temporário. Já o cache de pacotes fica de propósito em `.cache`, para não baixar tudo a cada comando. Ele é descartável e não deve ir para o Git.

`init` ajuda a encaminhar sinais e recolher processos filhos. A variável de monitoramento usa consultas periódicas para detectar edições mesmo em montagens que não encaminham eventos de arquivo. Essa conveniência pode consumir CPU. Reserve-a ao desenvolvimento.

```bash
# Máquina A
export DEV_UID="$(id -u)" DEV_GID="$(id -g)"
docker compose config -q
docker compose run --rm -T dev dotnet --version
```

Execute o Bash com uma conta comum. Os identificadores de usuário e grupo fazem os arquivos da compilação pertencerem a essa conta. Repita o `export` ao abrir outro terminal para usar comandos longos. `config -q` verifica a estrutura do Compose. `run` inicia um contêiner para a tarefa, `--rm` o remove no fim e `-T` dispensa o terminal interativo. A saída esperada é `10.0.405`. Essa é a versão da ferramenta que vai compilar a API. Ainda não sabemos a versão da API.

## Escreva a identidade no binário

**Arquivo `Virada/Virada.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <InformationalVersion>dev</InformationalVersion>
    <IncludeSourceRevisionInInformationalVersion>false</IncludeSourceRevisionInInformationalVersion>
  </PropertyGroup>
</Project>
```

O SDK Web inclui a infraestrutura de ASP.NET Core. `TargetFramework` indica o alvo .NET 10. `InformationalVersion` grava uma indicação de versão no assembly, o arquivo compilado que contém nosso programa. Escolhemos `dev` para a primeira construção. Suprimimos o acréscimo automático do identificador do Git para reproduzir a experiência também em uma pasta sem repositório. Na entrega real interessa **preservar a ligação com a revisão**. Vamos fornecer uma identificação explícita ao empacotar. Confira as [propriedades do SDK](https://learn.microsoft.com/en-us/dotnet/core/project-sdk/msbuild-props#includesourcerevisionininformationalversion).

**Arquivo `Virada/Identidade.cs`**

```csharp
using System.Reflection;

static class Identidade
{
    public static string Versao => typeof(Identidade).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;

    public static int Conferir(string esperada)
    {
        bool linux = OperatingSystem.IsLinux();
        if (!linux) return 11;
        var linha = File.ReadLines("/proc/self/status").First(x => x.StartsWith("Uid:"));
        var uid = linha.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)[2];
        Console.WriteLine($"versão={Versao} linux={linux} raiz={uid == "0"}");
        if (uid == "0") return 11;
        return Versao == esperada ? 0 : 10;
    }
}
```

A primeira propriedade usa reflexão para ler o atributo da própria compilação. Uma variável recebida na inicialização poderia afirmar “nova versão” até quando o arquivo executado fosse antigo. Ler o atributo elimina essa troca acidental. A etiqueta ainda pode ser reutilizada em duas construções. Vamos precisar de outra evidência para falar de bytes idênticos.

O segundo teste examina [o estado do processo no Linux](https://man7.org/linux/man-pages/man5/proc_pid_status.5.html). Em `Uid:` vêm os identificadores real, efetivo, salvo e do sistema de arquivos. Depois de separar os campos, o índice zero contém o rótulo e o dois contém o UID efetivo. Zero significa execução como root dentro do contêiner. A prova exige uma conta comum. Isso não demonstra que as permissões restantes sejam mínimas.

**Arquivo `Virada/Program.cs`**

```csharp
if (args is ["versao", var esperada]) return Identidade.Conferir(esperada);

if (args is ["servir"])
{
    var builder = WebApplication.CreateBuilder();
    var app = builder.Build();
    app.MapGet("/versao", () => Results.Text(Identidade.Versao));
    await app.RunAsync("http://0.0.0.0:8080");
    return 0;
}

Console.Error.WriteLine("Uso: versao valor | servir");
return 2;
```

O mesmo programa aceita dois usos. `versao` termina depois da verificação. `servir` cria uma aplicação ASP.NET Core e mantém o servidor Kestrel atendendo a `GET /versao`. Um argumento desconhecido devolve 2. Os retornos inteiros serão a linguagem de decisão da nossa futura esteira.

## Faça uma previsão errada de propósito

```bash
# Máquina A
docker compose run --rm -T dev dotnet build Virada -c Release -warnaserror
docker compose run --rm -T dev dotnet run --project Virada -c Release -- versao "candidata 1"
echo "$?"
docker compose run --rm -T dev dotnet run --project Virada -c Release -- versao dev
echo "$?"
```

`Release` escolhe a configuração de compilação. `-warnaserror` faz avisos da construção exigirem atenção. `--project` aponta a pasta do projeto e o separador `--` repassa o restante ao programa. As aspas preservam as duas palavras em um só argumento. Leia `$?` imediatamente depois de cada tentativa.

```text
versão=dev linux=True raiz=False
10
versão=dev linux=True raiz=False
0
```

As duas compilações podem terminar com sucesso. O código 10 vem da expectativa errada. Se você retirar as aspas do primeiro caso, chegarão argumentos demais e a resposta será 2. Um 11 pede conferir Linux e o usuário que executa o processo. A rotina de CI precisará parar pelo motivo certo.

## Dê um terminal ao servidor

```bash
# Máquina A
docker compose run --rm dev dotnet run --project Virada -c Release -- servir
```

Procure `Now listening on: http://0.0.0.0:8080` e encerre com Ctrl+C. Aqui deixamos o terminal interativo para que a interrupção chegue ao processo. Na bancada de revisão, executar o servidor com `-T` deixou o processo rodando depois da interrupção do cliente. Se acontecer algo parecido, confira `docker compose ps -a` antes de agir. Não faça uma limpeza geral do Docker.

A mensagem de escuta ainda não prova que seu navegador alcance o serviço. Nenhuma porta foi publicada na máquina. O próximo capítulo fará uma chamada a partir de outro contêiner.

Para inspecionar o ambiente, entre no shell do SDK e saia dele.

```bash
# Máquina A
docker compose run --rm dev bash
```

```bash
# dev
dotnet --version
exit
```

Para acompanhar edições, use o comando abaixo. Troque temporariamente a mensagem da versão, salve e observe a nova execução. Restaure o arquivo e pare com Ctrl+C. Para encerrar a rede da bancada depois de sair, execute `docker compose down`.

```bash
# Máquina A
docker compose run --rm dev dotnet watch --project Virada run -- versao dev
```

## Só agora encurte a digitação

**Arquivo `m`**

```bash
#!/usr/bin/env bash
set -eu
cd "$(dirname "$0")"
export DEV_UID="$(id -u)" DEV_GID="$(id -g)"
acao=${1:-help}
if (( $# )); then shift; fi
dev() { exec docker compose run --rm -T dev "$@"; }
virada() { dev dotnet run --project Virada -c Release -- "$@"; }

case "$acao" in
  help) echo "versao | servir | dotnet | shell | down" ;;
  versao) virada versao "$@" ;;
  servir) exec docker compose run --rm dev dotnet run --project Virada -c Release -- servir ;;
  dotnet) dev dotnet "$@" ;;
  shell) exec docker compose run --rm dev bash "$@" ;;
  down) exec docker compose down ;;
  *) echo "Use ./m help" >&2; exit 2 ;;
esac
```

O script pertence ao projeto. `shift` retira o nome da ação e `"$@"` mantém os limites dos argumentos restantes. `exec` transfere o controle ao comando chamado e preserva seu retorno. `./m dotnet` deixa a CLI livre para experimentar qualquer comando da documentação. `./m shell` e `./m servir` mantêm o terminal interativo. O atalho completo sempre pode ser substituído pelo comando que acabamos de usar.

```bash
# Máquina A
chmod +x m
./m help
./m dotnet --version
./m versao "candidata 1"
echo "$?"
./m versao dev
echo "$?"
./m servir
```

Pare o servidor. Experimente `./m shell`, volte com `exit` e encerre com `./m down`. O script deverá produzir os mesmos códigos 10 e 0. Se aparecer 2 na primeira comparação, confira as aspas no comando e no encaminhamento dos parâmetros.

## Sua vez

Outro computador mostra `10.0.405` e o mesmo texto `dev`. Um está em homologação e o outro atende clientes. Que duas conclusões são defensáveis? Como você provaria que as respostas vieram de processos diferentes?

### Depois da tentativa

Você conhece a versão declarada da ferramenta consultada e a identificação declarada pela compilação. Ainda não comparou as imagens nem identificou os processos que responderam. Duas instâncias podem executar a mesma imagem. Duas imagens podem ter a mesma identificação humana. Um registro de atendimento que relacione pedido, instância e artefato ajudará na investigação de Bia. Primeiro precisamos provar de onde o cliente consegue chegar à API.

[Voltar ao sumário](Sum%C3%A1rio.md)
