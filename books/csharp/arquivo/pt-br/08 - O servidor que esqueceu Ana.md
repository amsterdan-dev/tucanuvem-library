# 8. O servidor que esqueceu Ana

Um cliente entra sem dificuldade. Na chamada seguinte recebe 401. Ao tentar de novo funciona. Há três instâncias atrás do mesmo nome. Uma delas foi instalada ontem. Qual experimento separa senha incorreta de uma diferença entre as instâncias?

Conserve o endereço que o cliente enxerga e o cookie emitido. Mude apenas o processo que recebe a conexão. Dois processos usarão as mesmas chaves. O terceiro terá seu próprio conjunto. Todos consultarão o mesmo cadastro.

## Publique a aplicação para uma prova local

**Arquivo `.dockerignore`**

```text
**
!global.json
!src/Arquivo/*.csproj
!src/Arquivo/*.cs
```

**Arquivo `Dockerfile`**

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /work
COPY global.json .
COPY src/Arquivo/*.csproj src/Arquivo/
RUN dotnet restore src/Arquivo
COPY src/Arquivo/*.cs src/Arquivo/
RUN dotnet publish src/Arquivo --no-restore -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
COPY --from=build /out .
USER $APP_UID
ENTRYPOINT ["dotnet", "Arquivo.dll"]
```

A primeira imagem contém o SDK e prepara uma publicação Release. A segunda contém o runtime web. O diretório de trabalho do estudante e o perfil de desenvolvimento ficam fora da imagem de execução. O processo final roda com o usuário sem privilégios da imagem.

Precisamos de uma conta para o cliente HTTPS. O modo de preparação abaixo só existe na combinação de um argumento de partida e o ambiente `Lab`. Ele cria uma conta fictícia com a senha gerada pela bancada e encerra antes de atender requisições. Nenhum endereço do site cria essa conta.

**Em `src/Arquivo/Program.cs`, substitua**

```csharp
    if (!db.Papers.Any()) Cabinet.Seed(db);
}
app.Use(async (ctx, next) =>
{
```

**Por**

```csharp
    if (!db.Papers.Any()) Cabinet.Seed(db);
}
if (args is ["invite-demo"] && app.Environment.IsEnvironment("Lab"))
{
    using var scope = app.Services.CreateScope();
    var manager = scope.ServiceProvider.GetRequiredService<UserManager<Member>>();
    var member = new Member
    {
        Id = "ana", UserName = "ana", Email = "ana@example.invalid", EmailConfirmed = true
    };
    var password = File.ReadAllText("/exchange/login").Trim();
    if (!(await manager.CreateAsync(member, password)).Succeeded)
        throw new InvalidOperationException("Falha ao preparar convite de laboratório");
    return;
}
app.Use(async (ctx, next) =>
{
```

## Separe os arquivos que cada processo pode ler

**Arquivo `compose.lab.yaml`**

```yaml
x-server: &server
  build: .
  environment: &settings
    ASPNETCORE_ENVIRONMENT: Lab
    ASPNETCORE_URLS: https://+:8443
    Kestrel__Certificates__Default__Path: /private/api.crt
    Kestrel__Certificates__Default__KeyPath: /private/api.key
    DataDir: /private/db
    KeyDir: /private/keys
  volumes:
    - private:/private

services:
  init:
    build: ./dev
    user: "0:0"
    volumes:
      - private:/private
      - exchange:/exchange
      - ./scripts:/proof:ro
    command: ["bash", "/proof/init.sh"]
  seed:
    <<: *server
    volumes:
      - private:/private
      - exchange:/exchange:ro
    command: ["invite-demo"]
  api:
    <<: *server
  replica:
    <<: *server
  solo:
    <<: *server
    environment:
      <<: *settings
      KeyDir: /tmp/other
  client:
    build: ./dev
    user: "1654:1654"
    volumes:
      - exchange:/exchange
      - ./scripts:/proof:ro

volumes:
  private:
  exchange:
```

`&server` dá um nome ao bloco de configuração. `<<: *server` reutiliza esse bloco. Em `solo` alteramos o diretório efetivo de chaves. O serviço ainda enxerga o volume privado neste laboratório. A diferença é de configuração, sem pretensão de isolamento contra um processo comprometido.

O cliente só monta a área de troca e os scripts. Os servidores recebem o certificado com a chave privada, o cadastro e o diretório de proteção. O serviço de preparação da conta também lê a área de troca uma vez. Em uma instalação real, restrinja o alcance das credenciais e proteja as chaves armazenadas. Especificar um diretório de persistência exige planejar também a proteção em repouso.

**Arquivo `scripts/init.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail
umask 077
openssl req -x509 -newkey rsa:2048 -nodes -days 1 -subj /CN=api \
    -addext 'subjectAltName=DNS:api' \
    -keyout /private/api.key -out /private/api.crt 2>/dev/null
cp /private/api.crt /exchange/
{ openssl rand -hex 32; } | tr -d '\n' > /exchange/login
printf 'Az3!' >> /exchange/login
chmod 700 /private /exchange
chown -R 1654:1654 /private /exchange
```

Só o inicializador trabalha como administrador dentro do container para acertar permissões nos volumes novos. `1654` é o UID do usuário da imagem de runtime desta edição. O certificado de curta duração tem `api` como nome de destino. A senha aleatória vai diretamente ao arquivo descartável. Não abra esse arquivo nem imprima cabeçalhos de autenticação para depurar.

## Mude a conexão mantendo o endereço

**Arquivo `scripts/visit.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail
node=${1:?Servidor}
expected=${2:?Status esperado}
url=https://api:8443
request() {
    curl -sS --max-time 5 --cacert /exchange/api.crt \
        --connect-to "api:8443:$node:8443" "$@"
}
request --fail --retry 25 --retry-all-errors --retry-delay 1 "$url/pronto" |
    jq -e '.service=="arquivo"' >/dev/null
jar=/exchange/session
if [[ $node == api ]]; then
    umask 077
    request --fail -c "$jar" "$url/csrf" |
        jq -er '"X-CSRF: " + .token' > /tmp/header
    status=$(jq -nc --rawfile password /exchange/login '{user:"ana",password:$password}' |
        request -H @/tmp/header -b "$jar" -c "$jar" --json @- \
            -o /dev/null -w '%{http_code}' "$url/conta/entrar")
    test "$status" = 204
fi
status=$(request -b "$jar" -o /tmp/body -w '%{http_code}' "$url/documentos/1")
echo "$node recebeu $status"
test "$status" = "$expected"
if [[ $status == 200 ]]; then
    jq -e '.id==1 and .title=="Ata da escola"' /tmp/body >/dev/null
else
    test ! -s /tmp/body
fi
```

`--cacert` confia no certificado do laboratório. `--connect-to` muda o destino da conexão mantendo `api` como nome para TLS, HTTP e cookies. Se mudássemos o endereço para `replica`, o cliente poderia omitir o cookie restrito ao primeiro host. Estaríamos testando outra pergunta.

`-c` grava o estado do cliente e `-b` o lê. O cabeçalho antifalsificação entra por arquivo, e o corpo de login entra pela entrada padrão. O cliente registra apenas o nome da instância e o status. Esperamos a prontidão com consultas de leitura antes de emitir o pedido sensível.

Cada execução lê um identificador aleatório em um contêiner sem rede. O nome impresso separa os recursos descartáveis da bancada de desenvolvimento. A função `dc` usa o mesmo nome em todos os comandos. O vetor `args` guarda as opções comuns e `"$@"` repassa os argumentos de cada chamada.

Deixe `ARQUIVO_REDE` sem valor para o Docker escolher a sub-rede. Se a máquina já esgotou as faixas automáticas, peça uma sub-rede livre em `10.0.0.0/8`, com prefixo entre 24 e 28. Exporte essa faixa apenas no terminal do ensaio. A função confere o formato e envia ao Compose uma configuração adicional usando `-f -`, que lê a entrada padrão. A escolha de uma faixa livre continua sendo sua. Os próximos exercícios com o provedor usam a mesma alternativa.

```bash
# Máquina, na raiz
(
  set -eu
  id=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
  project="arquivo-aula-${id:?}"
  echo "Ensaio $project"
  dc() {
      local args=(-p "$project" -f compose.lab.yaml)
      if [[ -z ${ARQUIVO_REDE:-} ]]; then
          docker compose "${args[@]}" "$@"
          return
      fi
      [[ $ARQUIVO_REDE =~ ^10\.[0-9]{1,3}\.[0-9]{1,3}\.[0-9]{1,3}/2[4-8]$ ]] || {
          echo 'Confira ARQUIVO_REDE' >&2
          return 2
      }
      printf 'networks:\n  default:\n    ipam:\n      config:\n        - subnet: "%s"\n' "$ARQUIVO_REDE" |
          docker compose "${args[@]}" -f - "$@"
  }
  trap 'dc down --volumes --rmi local' EXIT
  dc build init seed api replica solo client
  dc run --rm -T init
  dc run --rm -T seed
  dc up -d api
  dc run --rm -T client bash /proof/visit.sh api 200
  dc up -d replica solo
  dc run --rm -T client bash /proof/visit.sh replica 200
  dc run --rm -T client bash /proof/visit.sh solo 401
)
```

O nome com `-p` separa o ensaio da bancada. O primeiro servidor emite a sessão antes da partida dos demais. Assim a réplica encontra o conjunto de chaves já criado. A subshell agenda a limpeza dos volumes e das imagens locais desse projeto ao terminar. Um aviso de conexão recusada durante a prontidão pode ocorrer antes da primeira escuta. A decisão depende das três verificações concluídas.

## Transforme a sequência em uma tarefa repetível

**Arquivo `scripts/cluster.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail
id=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
project="arquivo-cluster-${id:?}"
echo "Ensaio $project"
dc() {
    local args=(-p "$project" -f compose.lab.yaml)
    if [[ -z ${ARQUIVO_REDE:-} ]]; then
        docker compose "${args[@]}" "$@"
        return
    fi
    [[ $ARQUIVO_REDE =~ ^10\.[0-9]{1,3}\.[0-9]{1,3}\.[0-9]{1,3}/2[4-8]$ ]] || {
        echo 'Confira ARQUIVO_REDE' >&2
        return 2
    }
    printf 'networks:\n  default:\n    ipam:\n      config:\n        - subnet: "%s"\n' "$ARQUIVO_REDE" |
        docker compose "${args[@]}" -f - "$@"
}
trap 'dc down --volumes --rmi local' EXIT
dc build init seed api replica solo client
dc run --rm -T init
dc run --rm -T seed
dc up -d api
dc run --rm -T client bash /proof/visit.sh api 200
dc up -d replica solo
dc run --rm -T client bash /proof/visit.sh replica 200
dc run --rm -T client bash /proof/visit.sh solo 401
echo 'OK — sessão reconhecida apenas com o mesmo conjunto de chaves'
```

O novo ramo de `m` roda o Bash da máquina porque o Compose coordena processos irmãos. Nenhum serviço recebe o socket do Docker. O segundo trecho atualiza a ajuda.

**Em `m`, substitua**

```bash
    watch) fixed "$@"; dev dotnet watch --project src/Arquivo run --no-launch-profile -- --urls http://0.0.0.0:5509 ;;
    run) fixed "$@"; dev dotnet run --project src/Arquivo --no-launch-profile -- --urls http://0.0.0.0:5509 ;;
    help|-h|--help)
        cat <<'HELP'
```

**Por**

```bash
    watch) fixed "$@"; dev dotnet watch --project src/Arquivo run --no-launch-profile -- --urls http://0.0.0.0:5509 ;;
    run) fixed "$@"; dev dotnet run --project src/Arquivo --no-launch-profile -- --urls http://0.0.0.0:5509 ;;
    cluster) fixed "$@"; bash scripts/cluster.sh ;;
    help|-h|--help)
        cat <<'HELP'
```

**Em `m`, substitua**

```bash
  watch               Acompanhar alterações da API
  run                 Iniciar a API na porta interna 5509
HELP
        ;;
```

**Por**

```bash
  watch               Acompanhar alterações da API
  run                 Iniciar a API na porta interna 5509
  cluster             Testar a sessão em três servidores HTTPS
HELP
        ;;
```

```bash
# Máquina, alternativa à sequência anterior
./m cluster
```

## Exercício · Faça a instância nova lembrar

Troque apenas o `KeyDir` de `solo` por `/private/keys` em uma cópia. Mantenha inicialmente o 401 esperado. Qual é a primeira evidência de que o ajuste funcionou?

**Resposta comentada.** O roteiro reclama porque `solo` recebeu 200. A sessão de Ana voltou a funcionar sem nova senha. Restaure a separação dos diretórios e confirme a sequência 200, 200, 401. As instâncias compartilham um arquivo SQLite no mesmo computador. Esse arranjo ensina a comparar configurações de sessão. Para servidores em máquinas distintas use armazenamento apropriado para o cadastro e para as chaves.

## Qual peça foi trocada?

Uma sessão é reconhecida no primeiro servidor e recusada no segundo. Que duas mudanças feitas juntas deixariam o diagnóstico inconclusivo?

**Resposta comentada.** Se mudar o endereço usado pelo cliente e o conjunto de chaves ao mesmo tempo, talvez o cliente nem envie o mesmo cookie. Conserve o endereço, confirme que o pedido chegou ao processo esperado e compare a configuração de proteção de dados. Só então repita com a configuração compartilhada.

**A seguir** · [Para quem foi emitido o token](09%20-%20Para%20quem%20foi%20emitido%20o%20token.md)
