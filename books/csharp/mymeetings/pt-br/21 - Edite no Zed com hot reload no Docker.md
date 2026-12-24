# 21. Edite no Zed com hot reload no Docker

Você salvou uma frase nova e a página mudou. Depois mudou o endereço de uma rota e o antigo continuou respondendo. O que precisa acontecer entre salvar um arquivo e o programa passar a usá-lo?

## Mapa do capítulo

- Sobrepor um Compose de desenvolvimento ao ambiente da API e do frontend.
- Entender como um arquivo salvo no Zed chega aos processos dentro dos containers.
- Usar Vite HMR na interface e `dotnet watch` no backend.
- Diferenciar sincronização, recompilação e reconstrução da imagem.
- Verificar as duas atualizações no Docker sem instalar os runtimes na máquina.

## O ciclo entre salvar e conferir

No [capítulo 20](20%20-%20Cadastre%2C%20confirme%20e%20aprove%20pelo%20navegador.md), subimos imagens compiladas para testar o fluxo completo. Agora Lia precisa mudar uma tela e um controller durante o trabalho diário. Recompilar a imagem manualmente a cada alteração alongaria esse ciclo. Vamos acrescentar uma configuração na qual o Docker copia os arquivos alterados, e os processos de desenvolvimento reagem dentro dos próprios containers.

![Diagrama C4 desta edição mostrando o navegador, o frontend, a API .NET, o PostgreSQL e o Mailpit.](imagens/c4-containers-atual.png)

*Figura 1. Serviço web, API e dependências do laboratório, adaptados do C4 original de Kamil Grzybek.*

O Zed trabalha no diretório `mymeetings-livro` no host. O processo do Compose Watch observa os caminhos configurados e sincroniza as alterações para os containers `api` e `web`. O Vite e o SDK .NET leem suas cópias. O PostgreSQL continua em seu volume. A rede mantém os endereços internos `http://api:8080` e `postgres`. [Compose Watch no Docker](https://docs.docker.com/compose/how-tos/file-watch/)

## 1. Monte o ambiente de desenvolvimento com os três arquivos

`compose.yaml` define a API, o migrador, o PostgreSQL e o Mailpit. `compose.web.yaml` acrescenta a aplicação web e os alvos usados pelo teste Chromium. `compose.dev.yaml` seleciona os alvos de build que iniciam os dois serviços em modo de desenvolvimento. O migrador conserva seu próprio alvo e o PostgreSQL conserva o volume dentro do projeto de desenvolvimento.

| Serviço | No desenvolvimento | No build publicado |
| --- | --- | --- |
| API | Imagem com SDK .NET e fontes. O processo inicial é `dotnet watch`. | Imagem ASP.NET com artefatos compilados em Release. |
| Web | Imagem com Node, dependências do lockfile e Vite servindo SSR em desenvolvimento. | Imagem Node que executa o bundle SSR produzido pelo Nitro. |
| Banco | PostgreSQL 18 e volume nomeado do projeto `mymeetings-dev`. | PostgreSQL com a configuração e os volumes do ambiente correspondente. |

Os processos da API e da interface executam como usuários sem privilégios. Os Dockerfiles dão a eles acesso aos diretórios de trabalho do container para compilar e receber as cópias do Watch. As portas publicadas nesta etapa continuam no loopback. O nome padrão `mymeetings-dev` separa seus volumes dos de outros projetos Compose. Encerrar com `down` mantém o volume do banco para a próxima sessão.

## 2. Siga uma alteração da interface até a aba aberta

Imagine a página **Entrar** aberta com o Watch ativo. Você vai abrir a aba depois de iniciar o ambiente no exercício 1. Ao salvar uma alteração no componente, o Compose aplica a regra `sync`, que copia o arquivo para o container web. O Vite percebe a mudança, transforma o módulo e avisa o cliente pelo WebSocket de desenvolvimento. A atualização de um componente Solid pode acontecer na mesma aba sem carregar o documento novamente. Se uma mudança exigir recarregar a página, o Vite pode seguir esse caminho. [Hot Module Replacement no Vite](https://vite.dev/guide/features.html#hot-module-replacement)

```yaml
- action: sync
  path: ./apps/web/src
  target: /workspace/apps/web/src
  ignore: [routeTree.gen.ts]
```

O TanStack Router gera a árvore de rotas no ambiente que está executando o Vite. Por isso a regra ignora `routeTree.gen.ts` na sincronização. As dependências continuam instaladas no container. Quando o lockfile ou um arquivo de configuração listado muda, a ação `rebuild` refaz a imagem correspondente para carregar o novo ambiente. Salvar um componente usa o caminho curto do `sync`. [Regras de desenvolvimento do Compose](https://docs.docker.com/reference/compose-file/develop/)

## 3. Siga uma alteração no backend

A regra da API sincroniza o código C# e os projetos referenciados. O `dotnet watch` vê a cópia atualizada, recompila as partes que mudaram e tenta aplicar a alteração ao processo ativo. Quando uma edição não puder ser aplicada em execução, configuramos o watcher para reiniciar a aplicação dentro do container. O log distingue um Hot Reload aplicado de um reinício causado pela edição. Suprimimos a atualização de navegador e o tratamento de arquivos estáticos no `dotnet watch`. O Vite cuida dos recursos da interface e da atualização da aba. [Comando dotnet watch](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-watch)

Arquivos `bin/` e `obj/` ficam fora da sincronização. Uma mudança em `.csproj` passa pela regra de reconstrução, que restaura as dependências no build. Mudanças no banco continuam sendo migrations explícitas. Rodar de novo o migrador é o passo que aplica um script novo. Isso permite saber quando o código mudou e quando o schema mudou.

## O arquivo chegou. A mudança entrou em vigor?

Separe três perguntas. O arquivo novo chegou ao contêiner? O processo aplicou a alteração? A aba aberta usou o resultado? Um “sim” para a primeira ainda deixa duas perguntas em aberto.

No exercício do controller, mantenha o Watch em um terminal. Em outro, na mesma pasta e com as mesmas variáveis, rode `docker compose -f compose.yaml -f compose.web.yaml -f compose.dev.yaml exec -T api grep X-MyMeetings-Watch /src/src/MyMeetings.Api/Modules/UserAccess/SessionsController.cs` depois de salvar. Compare a linha encontrada com o cabeçalho da resposta. O arquivo prova a sincronização. O cabeçalho prova que a nova chamada executou o método alterado.

Agora pense num registro de rota feito na partida. Mudar o arquivo que contém esse registro pode exigir executar a partida de novo. Em uma cópia, compare a rota antiga e a nova antes e depois de `docker compose -f compose.yaml -f compose.web.yaml -f compose.dev.yaml restart api`. Se a ferramenta já tiver reiniciado o processo, confira o log. O mesmo ID de contêiner não garante que o processo interno seja o mesmo.

## Exercício 1 · Abra o ambiente no seu editor

Continue na pasta `mymeetings-livro` com os arquivos do capítulo 20. Baixe o [anexo incremental do capítulo 21](arquivos/mymeetings-capitulo-21-hot-reload.tar.gz) ao lado de `MyMeetings.slnx`. Abra a pasta no editor de sua escolha. O Zed é opcional. Use Bash e Docker com Compose Watch. Os builds e os processos de desenvolvimento usam .NET e Node dentro do Docker.

```bash
./m tar -tzf mymeetings-capitulo-21-hot-reload.tar.gz
./m tar -xzf mymeetings-capitulo-21-hot-reload.tar.gz

docker compose -f compose.yaml -f compose.web.yaml -f compose.dev.yaml config --quiet
docker compose -f compose.yaml -f compose.web.yaml -f compose.dev.yaml up --build --watch
```

Mantenha o terminal aberto para ver os logs. Com as portas padrão, abra [MyMeetings no navegador](http://127.0.0.1:5085/entrar) e a [caixa de e-mail do laboratório](http://127.0.0.1:8027/). A API fica em `http://127.0.0.1:5084`. Caso já esteja usando uma dessas portas, defina `MYMEETINGS_WEB_PORT`, `MYMEETINGS_MAIL_PORT` ou `MYMEETINGS_HTTP_PORT` antes de subir.

## Exercício 2 · Salve um componente e um controller

Em `apps/web/src/routes/entrar.tsx`, altere o texto do título `<h1>Entrar</h1>` e salve no Zed. Observe se a mudança aparece na aba aberta. Antes de devolver o texto original, compare o momento em que o Compose sincroniza a alteração com a atualização que o Vite envia ao navegador.

Depois, abra `src/MyMeetings.Api/Modules/UserAccess/SessionsController.cs`. Substitua temporariamente a declaração completa de `Csrf`, da assinatura até o ponto e vírgula da expressão, pelo trecho abaixo. Mantenha os atributos acima do método. Faça a chamada em outro terminal para observar somente o header de teste.

```csharp
public ActionResult<CsrfTokenResponse> Csrf()
{
    Response.Headers["X-MyMeetings-Watch"] = "api-recarregada";
    return Ok(new CsrfTokenResponse(antiforgery.GetAndStoreTokens(HttpContext).RequestToken!));
}
```

```bash
./m curl -fsS -D - -o /dev/null \
  "http://127.0.0.1:${MYMEETINGS_HTTP_PORT:-5084}/api/userAccess/csrf" |
  grep -i '^X-MyMeetings-Watch:'
```

Espere `X-MyMeetings-Watch: api-recarregada`. Volte os dois trechos aos valores do capítulo e confirme que o título e o header de teste também voltaram ao estado inicial. Encerre o processo do Watch com **Ctrl+C**. Se precisar remover a rede e os containers dessa sessão, execute `docker compose -f compose.yaml -f compose.web.yaml -f compose.dev.yaml down`.

## Exercício 3 · Verifique as duas atualizações automaticamente

O roteiro cria uma cópia descartável dos arquivos e sobe os mesmos três arquivos Compose com portas temporárias. Primeiro altera o controller e confirma o novo header, a mensagem de Hot Reload no .NET e o mesmo container. Depois altera o título enquanto o Chromium está aberto. Uma marca no próprio documento prova que a atualização chegou à mesma aba sem carregar um documento novo. Ao final, o roteiro restaura os arquivos de teste e encerra apenas o projeto descartável.

```bash
bash scripts/check-dev-reload.sh
```

Na próxima sessão, `./m dev` abre o ambiente e `./m watch` repete a verificação em uma cópia. Insira no `case` de `m`, antes de `*)`.

```bash
# Encontros · comando
  dev) docker compose -f compose.yaml -f compose.web.yaml -f compose.dev.yaml up --build --watch ;;
  watch) bash scripts/check-dev-reload.sh ;;
```

No [próximo capítulo](22%20-%20Teste%20as%20fronteiras%20com%20PostgreSQL%20em%20Release.md), vamos preparar os testes de arquitetura e integração do MyMeetings, verificar as dependências entre módulos e reproduzir os fluxos de escrita com PostgreSQL em Release.
