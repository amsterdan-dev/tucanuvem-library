# Circula · C# para Backends

Abra esta pasta no editor. Use Docker com Compose v2 ou posterior e um terminal. O primeiro build precisa de rede para obter as imagens e os pacotes. **Todas as ferramentas de desenvolvimento ficam nos containers**, inclusive o SDK .NET 10.0.405, EF Core CLI, Bash, curl, jq, OpenSSL e Python. Git é opcional para guardar versões.

Este projeto é o estado final do [livro](../pt-br/Sumário.md). Para aprender desde a criação da solução, use uma pasta vazia e os dois arquivos de infraestrutura do capítulo 1. Aqui as duas migrations já estão prontas.

## Primeira execução

Na máquina, no diretório de `compose.yaml`, rode os comandos a seguir. Se a porta 5086 estiver em uso, defina `CIRCULA_HTTP_PORT=5089` no arquivo `.env`. Em Linux, se seu usuário ou grupo diferirem de 1000, use `DEV_UID` e `DEV_GID` nesse arquivo com os números de `id -u` e `id -g`. Para trabalhar com cópias independentes, defina também `COMPOSE_PROJECT_NAME` diferente em cada pasta. O nome padrão é `circula`.

```bash
# Máquina
docker compose up -d --build --wait dev postgres
docker compose exec dev dotnet build Circula.slnx
docker compose exec dev dotnet test Circula.slnx --no-build
docker compose exec dev dotnet run --project src/Circula.Cli --no-build -- entrada.txt
```

Espere sete testes de domínio, dez de aplicação e dois títulos. A CLI lê um arquivo regular que permita voltar ao início. Se você cancelar durante a impressão com Ctrl+C, a saída já exibida permanece e o processo termina com código 130. A CLI monta o lote em memória e recusa sequências inválidas antes de imprimir os títulos. O capítulo 6 cobre UTF-8 com ou sem marca e arquivos marcados em UTF-16 e UTF-32 nas duas ordens de bytes. O catálogo persistente recebe dados pela API. O teste `LoanStoresBothInstantsInUtc` compara instantes e deslocamentos de dois balcões.

## Primeiro o comando, depois o atalho

O [capítulo 1](../pt-br/01%20-%20Ferramentas%20e%20primeiro%20programa.md) ensina a escrever [`m`](m) aos poucos. Aqui ele já está completo. Rode-o no terminal **da máquina** com `sh`, como em Linux, macOS ou WSL com integração do Docker. Não é preciso configurar aliases. Para arquivos copiados sem permissão de execução, use `chmod +x m` ou chame `sh m help`. Mantenha finais de linha LF.

A primeira coluna mostra o que o atalho executa em uma sessão interativa. Escolha uma coluna. Na primeira linha, o arquivo principal inclui `dev` e `postgres`.

| Comando da máquina | Atalho na máquina |
| --- | --- |
| `docker compose up -d --build --wait` | `./m up` |
| `docker compose exec dev bash` | `./m shell` |
| `docker compose exec dev dotnet build Circula.slnx` | `./m build` |
| `docker compose exec dev dotnet test Circula.slnx --no-build` | `./m test --no-build` |
| `docker compose exec dev dotnet run --project src/Circula.Cli -- entrada.txt` | `./m cli entrada.txt` |
| `docker compose exec dev dotnet tool restore` | `./m dotnet tool restore` |
| `docker compose exec dev dotnet ef database update --project src/Circula.Infrastructure --startup-project src/Circula.Api` | `./m ef database update` |
| `docker compose exec dev dotnet run --project src/Circula.Api --no-launch-profile -- --urls http://0.0.0.0:5086` | `./m run` |
| `docker compose exec dev dotnet watch --project src/Circula.Api run --no-launch-profile -- --urls http://0.0.0.0:5086` | `./m watch` |
| `docker compose logs --tail 10 postgres` | `./m logs --tail 10 postgres` |
| `docker compose down` | `./m down` |

Consulte `./m help` mesmo com a bancada parada. Para executar um exemplo da documentação, como `dotnet new console --help`, use `docker compose exec dev dotnet new console --help` ou `./m dotnet new console --help`. Tudo depois de `./m dotnet` segue para o SDK em `/work`. O script preserva os argumentos e o código de saída. Quando há redirecionamento, usa `exec -T`. Dentro de `./m shell`, digite `dotnet` diretamente e mantenha variáveis na mesma sessão.

## Desenvolver e depurar

Abra dois terminais na mesma pasta e rode este comando em cada um.

```bash
# Máquina
docker compose exec dev bash
```

Você está em `/work`. Edite os arquivos no computador. Cada terminal compartilha a pasta, a rede e o volume de dados do SDK com o outro. Variáveis do Bash pertencem à sessão em que foram criadas. Em B, gere credenciais antes de iniciar a API. O comando do SDK pode editar o projeto Web e a configuração de desenvolvimento. Se quiser manter os fontes intactos, use o ensaio de integração mais abaixo.

```bash
# dev B
READ_TOKEN=$(dotnet user-jwts create --project src/Circula.Api --name reader --audience circula-local --output token)
WRITE_TOKEN=$(dotnet user-jwts create --project src/Circula.Api --name librarian --role librarian --audience circula-local --output token)
export READ_TOKEN WRITE_TOKEN
```

Em A, aplique o esquema e inicie o monitor de arquivos.

```bash
# dev A
dotnet tool restore
dotnet ef database update --project src/Circula.Infrastructure --startup-project src/Circula.Api
dotnet watch --project src/Circula.Api run --no-launch-profile -- --urls http://0.0.0.0:5086
```

Depois de `Now listening on`, confirme os códigos `200`, `401`, `201` e `200` em B.

```bash
# dev B
base=http://127.0.0.1:5086
curl -i "$base/health/ready"
curl -i "$base/books"
curl -i -H "Authorization: Bearer $WRITE_TOKEN" -H 'Content-Type: application/json' \
  -d '{"title":"O mapa da lua"}' "$base/books"
curl -i -H "Authorization: Bearer $READ_TOKEN" "$base/openapi/v1.json"
```

Salve uma mudança no texto de uma resposta, acompanhe A e repita a chamada em B. Ctrl+C para o monitor. O capítulo 8 ensina a seguir uma requisição pelos logs. A pasta `.devcontainer` oferece integração opcional para editores compatíveis com Compose. Abra `/work` no container e execute a extensão C# ali. Para inspecionar o cadastro com depurador, coloque um ponto de interrupção em `CatalogUseCases.RegisterAsync`, anexe ao processo `Circula.Api` em `dev` e envie o POST novamente. O terminal independe de extensões.

| De onde | Para onde |
| --- | --- |
| Navegador do computador | `http://127.0.0.1:5086/health/live` ou a porta externa escolhida |
| `dev` para o banco | `postgres:5432`, sem porta publicada na máquina |
| `dev` para o Keycloak do capítulo 14 | `https://issuer:8443/realms/circula`, com certificado de laboratório |
| `dev` para a imagem do capítulo 16 | `http://api:8080`, publicada no loopback do computador em 5088 por padrão |

## Integração em um ambiente novo

Na máquina, use um nome de projeto reservado para o ensaio. Não precisa iniciar a bancada. O primeiro comando constrói a imagem e devolve o resultado do serviço `testes`. O segundo remove os recursos desse projeto.

```bash
# Máquina
docker compose -p circula-ensaio -f compose.test.yaml up --build --abort-on-container-exit --exit-code-from testes
docker compose -p circula-ensaio -f compose.test.yaml down
```

Para repetir as duas operações com `./m test integration`, o script usa um projeto separado com o identificador do processo e executa `down --rmi local` ao sair. Isso também remove a imagem local do ensaio. O código de saída do teste chega à máquina, inclusive quando o teste e a limpeza falham juntos. Se apenas a limpeza falhar, o atalho devolve o erro dela. Prefira os dois comandos separados para inspecionar os containers antes da limpeza.

O serviço copia os fontes de uma montagem somente para leitura, gera credenciais, compila, roda xUnit e verifica as migrations. Dois processos ASP.NET Core usam portas livres e o mesmo PostgreSQL temporário. O teste confere prontidão, OpenAPI, autenticação e permissões. Executa a disputa duas vezes e recusa endereços duplicados. Espere `201` e `409` em cada disputa e o primeiro horário preservado ao repetir a devolução. O teste confere a lista e as páginas de um item em duas instâncias, lê o recibo logo após o 403 e chama `scripts/Conferir.cs`. Esse programa de arquivo único usa a referência de infraestrutura e confirma os códigos fictícios no banco antes e depois das últimas devoluções. O teste usa tokens do SDK. O emissor real e a contenção controlada entre sessões SQL são ensaios independentes dos capítulos 14 e 13.

## Conferir ou recuperar etapas do livro

Estes comandos editoriais usam a pasta vizinha `../pt-br`. O primeiro compara os arquivos completos, os acréscimos de C# e cada parte do script `m` com o projeto final. O segundo confere o repasse de argumentos e a limpeza em caso de falha com um substituto do Docker. Também verifica a sintaxe do script, compila os 20 estados, executa os laboratórios de C# e confere testes em pontos da sequência. O código de cada etapa é reconstruído numa pasta temporária. O verificador não executa comandos extraídos do Markdown. Revise os fontes antes de validar uma edição.

```bash
# Máquina
docker compose -f compose.editorial.yaml run --build --rm livro python3 scripts/etapas.py
docker compose -f compose.editorial.yaml run --rm livro
```

Para recuperar só a etapa 9B, monte o texto em modo de leitura e grave em uma pasta nova. Se `dev` já estiver publicado em 5086, use outra porta, como no exemplo. Mantenha o nome próprio para a nova etapa nas chamadas seguintes.

```bash
# Máquina
docker compose run --build --rm --no-deps -v ../pt-br:/pt-br:ro dev python3 scripts/etapas.py 09b /work/circula-09b
cd circula-09b
# A pasta nova não herda o .env da raiz. No Linux, preserve o dono dos arquivos.
export DEV_UID="$(id -u)" DEV_GID="$(id -g)"
CIRCULA_HTTP_PORT=5089 docker compose -p circula-09b up -d --build dev
docker compose -p circula-09b exec dev dotnet build Circula.slnx
docker compose -p circula-09b down
```

Use `02` e `09` para as partes A, `02b` e `09b` para as partes B. O gerador recupera o final do capítulo, com os projetos e as migrations da etapa. Ele omite alterações temporárias e exercícios que quebram o programa de propósito.

## Encerrar e retomar

O [capítulo 14](../pt-br/14%20-%20Autenticacao%20e%20OpenAPI.md) explica como emitir o certificado temporário e testar o Keycloak. O [capítulo 16](../pt-br/16%20-%20Publicacao%20e%20operacao.md) mostra a imagem sem SDK, a verificação de saúde e o ensaio do SQL. As senhas e os clientes de demonstração pertencem exclusivamente ao laboratório.

Os comandos `docker compose -f compose.yaml -f compose.oidc.yaml config --services` e `docker compose -f compose.yaml -f compose.api.yaml config --services` mostram os serviços de cada combinação. Use `./m oidc config --services` e `./m image config --services` para conferir as mesmas listas. Os dois atalhos repassam a operação ao Compose. O `./m down` cobre o arquivo principal. Se houver serviços opcionais ativos, use a linha completa abaixo.

Encerre processos com Ctrl+C, saia dos terminais com `exit` e volte à raiz do projeto. O comando abaixo considera também os serviços opcionais. Ele preserva os volumes do banco e do SDK. Para voltar, repita o primeiro comando da seção de primeira execução.

```bash
# Máquina
docker compose -f compose.yaml -f compose.oidc.yaml -f compose.api.yaml down
```

## Quando o relógio recua

Cada instância da API lê a hora da retirada no seu próprio relógio. O cliente envia apenas o código do leitor. Se o último recibo do exemplar terminou às 12h10 e o outro balcão registra 12h05, o servidor responde 409 e descarta a tentativa. Uma retirada às 12h10 já pode começar. O índice único impede dois empréstimos em aberto. Para detectar a sobreposição com um recibo encerrado, o PostgreSQL faz uma segunda consulta dentro da transação, após a inserção e antes do commit. O ensaio de integração roda `scripts/Relogio.cs` com horários fornecidos diretamente aos dois adaptadores, em memória e no banco descartável. Ele confere também que a tentativa rejeitada não gravou um recibo.

O teste usa o meio-dia de amanhã em UTC para deixar o relógio real da API atrás dos recibos de teste. Um PUT antecipado deve responder 409 e manter a retirada em aberto. O adaptador fecha o recibo no instante da retirada. Repetir o PUT deve responder 204 e preservar a hora gravada. Um novo POST antes dessa hora deve responder 409. O script usa a API e o token temporários de `scripts/integracao.sh`.

## Dois exemplares e três empréstimos

Na [aula 15](../pt-br/15%20-%20Integracao%20de%20ponta%20a%20ponta.md), execute o ensaio de integração acima. O cadastro testa a fronteira de 200 e 201 unidades UTF-16. Uma retirada com autorização distingue o exemplar ausente (404) do já emprestado (409). As duas rodadas precisam informar `OK — dois exemplares, três recibos e devolução repetida`. A cópia de mesmo título deve ficar disponível para outro empréstimo enquanto a primeira está fora. A devolução atrasada preserva os três recibos, incluindo o horário original. Trocar o exemplar esperado pelo do outro recibo provoca falha mesmo se o GET responder 200. O cabeçalho `Location` deve indicar o recibo vencedor. O teste também recusa dois endereços iguais quando um deles termina em barra. A disputa pode acontecer em sequência. A prova de contenção com duas sessões fica na aula 13. [Fonte do desenho da aula 9B](diagramas/balcoes.mmd).

### Leitura de um pedido ambíguo · revisão de 20/12/2026

No .NET 10, os capítulos 14 e 15 configuram [AllowDuplicateProperties](https://learn.microsoft.com/en-us/dotnet/api/system.text.json.jsonserializeroptions.allowduplicateproperties?view=net-10.0) e exercitam dois códigos válidos no mesmo corpo em `./m test integration`. A contraprova com `true` deve aceitar a retirada indevida. A recuperação exige `400`, disputa `201/409` e três linhas conferidas no banco. A prova cobre a leitura desse campo nas Minimal APIs.
