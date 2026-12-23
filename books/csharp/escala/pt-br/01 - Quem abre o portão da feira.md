# 1. Quem abre o portão da feira?

Às oito da manhã, Lia e Rui abrem o portão da feira de livros. Às oito e dez, Lia pede para sair. Um segundo depois, Rui faz a mesma coisa em outro balcão. Cada atendente consulta a escala, vê duas pessoas presentes e autoriza uma saída. Os dois computadores imprimem “operação concluída”. Quem ficou no portão?

Guarde a pergunta. Antes de discutir o que um balcão consegue ver do outro, vamos provar que estamos olhando o banco certo. Uma vez, ao investigar esse incidente, a equipe abriu o terminal com uma conta de administração e não conseguiu reproduzir o erro de permissão da aplicação. Você confiaria nesse teste?

## Identifique as três peças

O programa em C# decide o que pedir. O Npgsql é o driver que leva a solicitação ao PostgreSQL e traz a resposta. O servidor mantém os dados em um volume. Descartar o contêiner do programa não apaga o banco. Reiniciar o banco também não recria automaticamente seus usuários.

Comece em uma pasta vazia chamada `escala`. Crie pelo editor as subpastas indicadas. Use Bash na raiz. Docker com Compose para Linux e um editor bastam. A primeira execução acessa os registros de imagens e o NuGet. Nenhuma porta precisa ficar livre na máquina. Se usar WSL, trabalhe no sistema de arquivos do Linux.

Vamos gerar a chave da conta de estudo uma vez. Antes de criar o arquivo, proteja-o do versionamento.

**Arquivo `.gitignore`**

```text
.env
.cache/
bin/
obj/
etapas/
core
core.*
```

```bash
# Máquina A
export DEV_UID="$(id -u)" DEV_GID="$(id -g)"
(
  set -eC
  umask 077
  chave=$(docker run --rm --network none postgres:18.7-alpine cat /proc/sys/kernel/random/uuid)
  [[ $chave =~ ^[0-9a-f-]{36}$ ]] || { echo "Falha ao gerar a chave" >&2; exit 1; }
  printf 'ESCALA_CHAVE=%s\n' "$chave" > .env
)
```

O contêiner só precisa de uma fonte de aleatoriedade do Linux. `--network none` isola essa execução, `--rm` descarta o contêiner e o redirecionamento acontece no Bash da máquina. Os parênteses limitam o alcance das opções e da variável. Com `set -eC`, o Bash sai se o Docker falhar e recusa substituir um arquivo existente. Antes de abrir o arquivo, conferimos se recebemos os 36 caracteres esperados. `umask 077` restringe o acesso. Só a pessoa dona do arquivo o lê por padrão e uma segunda execução recusa sobrescrevê-lo. Não mostre o conteúdo do `.env`. Confira o resultado com `echo "$?"` logo depois do bloco. Continue somente com zero. Se o download falhar, resolva o acesso à imagem e repita a criação. Nunca gere outra chave para retomar um volume que já tem dados. Os identificadores exportados evitam que o SDK crie arquivos como administrador na pasta montada.

## Uma identidade por finalidade

**Arquivo `db/inicio.sql`**

```sql
\getenv chave ESCALA_CHAVE
CREATE ROLE plantao LOGIN PASSWORD :'chave';
CREATE SCHEMA escala AUTHORIZATION plantao;
ALTER ROLE plantao IN DATABASE feira SET search_path = escala, pg_catalog;
```

O servidor roda esse arquivo na criação do diretório de dados. `\getenv` é um comando do cliente psql. A notação `:'chave'` insere um literal SQL com o escape necessário. O papel `plantao` pode criar as tabelas no esquema que recebe. Um esquema é um espaço de nomes dentro do banco. Vamos deixá-lo em primeiro lugar na busca. Conceder criação de tabelas facilita as aulas. Separe o papel de migração do papel que atende clientes ao projetar uma aplicação.

**Arquivo `compose.yaml`**

```yaml
name: escala
services:
  db:
    image: postgres:18.7-alpine
    entrypoint:
      - sh
      - -ec
      - |
        export POSTGRES_PASSWORD="$$(cat /proc/sys/kernel/random/uuid)"
        exec docker-entrypoint.sh postgres
    environment:
      POSTGRES_DB: feira
      ESCALA_CHAVE: ${ESCALA_CHAVE:?prepare o arquivo .env}
    volumes:
      - dados:/var/lib/postgresql
      - ./db/inicio.sql:/docker-entrypoint-initdb.d/01.sql:ro
    healthcheck:
      test: ["CMD", "pg_isready", "-h", "127.0.0.1", "-U", "plantao", "-d", "feira"]
      interval: 2s
      timeout: 4s
      retries: 30
  dev:
    image: mcr.microsoft.com/dotnet/sdk:10.0.405
    init: true
    user: "${DEV_UID:-1000}:${DEV_GID:-1000}"
    working_dir: /work
    volumes:
      - .:/work
    depends_on:
      db:
        condition: service_healthy
    environment:
      HOME: /tmp
      NUGET_PACKAGES: /work/.cache/nuget
      DOTNET_NOLOGO: "1"
      DOTNET_CLI_TELEMETRY_OPTOUT: "1"
      DOTNET_USE_POLLING_FILE_WATCHER: "1"
      ESCALA_CHAVE: ${ESCALA_CHAVE:?prepare o arquivo .env}
volumes:
  dados:
```

O serviço `db` gera uma senha de administração interna durante a inicialização. O `$$` deixa a expansão para o shell do contêiner. O script oficial prepara o banco `feira`, executa os arquivos de inicialização em um volume novo e depois aceita conexões. A montagem em `/var/lib/postgresql` segue a estrutura da [imagem oficial a partir do PostgreSQL 18](https://hub.docker.com/_/postgres). A conta de estudo usa a chave persistida no `.env`. Reiniciar o contêiner com outra variável não altera uma senha já gravada.

`dev` compartilha a rede do projeto Compose e encontra `db` pelo nome do serviço. Dentro de `dev`, `localhost` apontaria para o próprio contêiner do SDK. O caminho `/work` reflete a pasta do editor. Guardamos pacotes no diretório ignorado `.cache`. O polling permite que o observador do .NET perceba edições em volumes montados.

```bash
# Máquina A
docker compose config -q
docker compose up -d --wait db
docker compose exec -T db sh -ec 'export PGPASSWORD="$ESCALA_CHAVE"; exec psql -X -h 127.0.0.1 -U plantao -d feira -v ON_ERROR_STOP=1 "$@"' sh -c 'SELECT current_database(), current_user, current_schema();'
docker compose run --rm -T dev dotnet --version
```

`config -q` valida sem imprimir a configuração resolvida. `up -d --wait` inicia em segundo plano e aguarda saúde. `pg_isready` indica que o servidor aceita conexões. A consulta seguinte testa, de fato, a autenticação. O shell dentro do banco passa a chave só ao processo e `-X` ignora preferências de psql. `ON_ERROR_STOP` interrompe o cliente ao encontrar erro. Depois de `-ec`, o segundo `sh` ocupa o nome do programa, para que `"$@"` repasse o argumento `-c` e a consulta inteira. `-T` dispensa terminal interativo. Procure `feira`, `plantao` e `escala`. O SDK deve informar `10.0.405`.

## Faça o programa responder por conta própria

**Arquivo `Escala/Escala.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Npgsql" Version="10.0.4" />
  </ItemGroup>
</Project>
```

**Arquivo `Escala/Program.cs`**

```csharp
using Npgsql;

var config = new NpgsqlConnectionStringBuilder
{
    Host = "db", Database = "feira", Username = "plantao",
    Password = Environment.GetEnvironmentVariable("ESCALA_CHAVE"),
    Timeout = 5, CommandTimeout = 8
};
await using var fonte = NpgsqlDataSource.Create(config.ConnectionString);

if (args is ["acesso", var esperado])
{
    await using var cmd = fonte.CreateCommand("""
        SELECT current_database(), current_user, current_schema(),
               current_setting('server_version_num'), rolsuper
        FROM pg_roles WHERE rolname = current_user
        """);
    await using var leitor = await cmd.ExecuteReaderAsync();
    if (!await leitor.ReadAsync()) return 11;
    Console.WriteLine($"banco={leitor[0]} papel={leitor[1]} esquema={leitor[2]} versão={leitor[3]} super={leitor[4]}");
    return leitor.GetString(1) == esperado && !leitor.GetBoolean(4) &&
        leitor.GetString(0) == "feira" && leitor.GetString(2) == "escala" ? 0 : 10;
}

Console.Error.WriteLine("Uso: acesso papel");
return 2;
```

A [fonte de dados do Npgsql](https://www.npgsql.org/doc/basic-usage.html) administra conexões. Normalmente criamos uma por configuração e a reutilizamos. Para ler um resultado só, a fonte pode emprestar uma conexão durante a execução do comando. Mais adiante vamos segurá-la por mais de um comando para preservar uma transação. `await using` delimita a liberação mesmo no caminho de erro. O leitor só tem uma linha atual depois que `ReadAsync` consegue avançar.

Faça primeiro uma previsão errada. Passar `postgres` ao programa muda a conexão ou só muda o que esperamos dela?

```bash
# Máquina A
docker compose run --rm -T dev dotnet build Escala -c Release -warnaserror
docker compose run --rm -T dev dotnet run --project Escala -c Release -- acesso postgres
echo "$?"
docker compose run --rm -T dev dotnet run --project Escala -c Release -- acesso plantao
echo "$?"
```

`-c Release` escolhe a configuração de compilação, `-warnaserror` promove avisos de compilação a erros e o separador `--` depois de `Release` separa os argumentos da aplicação. O Bash guarda em `$?` o resultado do último comando. Consulte-o imediatamente.

```text
banco=feira papel=plantao esquema=escala versão=180007 super=False
10
banco=feira papel=plantao esquema=escala versão=180007 super=False
0
```

O programa continuou sendo `plantao`. O retorno 10 indica uma identidade ou privilégio diferente da previsão. O 11 indicaria ausência de linha. Banco indisponível e senha incorreta lançam erros do driver antes dessa comparação. Em vez de imprimir a conexão inteira, compare o serviço, o banco, o papel e o momento em que o volume foi criado.

## Escreva o atalho

Para experimentar livremente, tire o `-T` e entre em um terminal no contêiner. O comando seguinte mostra a versão do SDK a partir dali.

```bash
# Máquina A
docker compose run --rm dev bash
```

```bash
# dev
dotnet --version
exit
```

Para encerrar e voltar, use o mesmo nome de projeto. `down` remove serviços e rede, preservando o volume. Guarde a chave junto da bancada. Em outro terminal, repita as exportações de usuário antes de usar os comandos extensos.

```bash
# Máquina A
docker compose down
docker compose up -d --wait db
```

**Arquivo `m`**

```bash
#!/usr/bin/env bash
set -eu
cd "$(dirname "$0")"
export DEV_UID="$(id -u)" DEV_GID="$(id -g)"
acao=${1:-help}
if (( $# )); then shift; fi
dev() { exec docker compose run --rm -T dev "$@"; }
escala() { dev dotnet run --project Escala -c Release -- "$@"; }

case "$acao" in
  help) echo "init | up | sql | acesso | dotnet | shell | down" ;;
  init)
    chave=$(docker run --rm --network none postgres:18.7-alpine cat /proc/sys/kernel/random/uuid)
    [[ $chave =~ ^[0-9a-f-]{36}$ ]] || { echo "Falha ao gerar a chave" >&2; exit 1; }
    (set -C; umask 077; printf 'ESCALA_CHAVE=%s\n' "$chave" > .env) ;;
  up) exec docker compose up -d --wait db ;;
  sql) exec docker compose exec -T db sh -ec 'export PGPASSWORD="$ESCALA_CHAVE"; exec psql -X -h 127.0.0.1 -U plantao -d feira -v ON_ERROR_STOP=1 "$@"' sh "$@" ;;
  acesso) escala acesso "$@" ;;
  dotnet) dev dotnet "$@" ;;
  shell) exec docker compose run --rm dev bash "$@" ;;
  down) exec docker compose down ;;
  *) echo "Use ./m help" >&2; exit 2 ;;
esac
```

`shift` retira apenas a ação escolhida. `"$@"` preserva os espaços de uma consulta inteira. `exec` repassa ao chamador o código do processo iniciado. `init` é a forma curta da primeira operação de criação. Nesta pasta, só a use de novo se quiser comprovar a proteção contra sobrescrita.

```bash
# Máquina A
chmod +x m
./m help
./m up
./m sql -c 'SELECT current_user;'
./m acesso postgres
echo "$?"
./m acesso plantao
./m dotnet --version
./m shell
```

Saia com `exit`. Para depurar, troque temporariamente a mensagem que acompanha o código 10 ou registre o papel esperado antes da comparação. Para repetir após salvar, execute `docker compose run --rm dev dotnet watch --project Escala run -- acesso plantao`. Pare com Ctrl+C, restaure o texto e repita `./m acesso plantao`. Encerre com `./m down` se for parar aqui.

## A segunda bancada

Uma colega trouxe uma cópia dos fontes e quer abrir um banco vazio sem tocar no seu. Mudar o nome do diretório basta? Como distinguir o caso em que a aplicação está tentando o banco antigo com a chave nova?

### Depois da tentativa

O arquivo fixa `name: escala`. Em cada terminal da cópia, exporte `COMPOSE_PROJECT_NAME=escala-colega` antes dos comandos. Copie os fontes sem o `.env`, use `./m init`, `./m up` e compare SQL e programa. O nome do projeto separa redes e volumes locais. Se uma senha falhar, confirme primeiro a pasta, o projeto e o volume. Apagar um banco para consertar uma credencial destruiria a própria evidência.

[Voltar ao sumário](Sum%C3%A1rio.md)
