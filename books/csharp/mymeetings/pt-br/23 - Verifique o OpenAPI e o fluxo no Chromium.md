# 23. Verifique o OpenAPI e o fluxo no Chromium

O nome de uma operação mudou ontem. Os testes da regra de aprovação continuam passando. Hoje o site nem consegue preparar a chamada. Em qual etapa deveríamos ter percebido?

## Mapa do capítulo

- Comparar o contrato servido pela API em Release com o JSON versionado.
- Regenerar o cliente TypeScript com Orval e conferir quais mudanças chegam à interface.
- Subir API, PostgreSQL, Mailpit, interface SSR e Chromium em um projeto Docker descartável.
- Acompanhar o cadastro, a proposta e a aprovação com sessões separadas.
- Provocar uma divergência no contrato e outra no cliente para localizar a etapa que deve falhar.

## Uma mudança, três lugares para investigar

No [capítulo 22](22%20-%20Teste%20as%20fronteiras%20com%20PostgreSQL%20em%20Release.md), verificamos dependências entre módulos e a persistência de propostas. Agora Lia altera o nome de uma operação que o frontend usa para confirmar o cadastro. Queremos saber se o ASP.NET Core publicou a alteração, se o cliente TypeScript foi atualizado e se uma pessoa continua conseguindo confirmar a conta pelo navegador.

Essas perguntas pedem evidências diferentes. Podemos encontrar a origem de uma falha conferindo o contrato emitido pela API, o código produzido pelo gerador e o comportamento que o usuário vê ao executar o fluxo completo.

![Diagrama C4 desta edição com o navegador, o servidor web TanStack Start e SolidJS, a API .NET, o PostgreSQL e o Mailpit.](imagens/c4-containers-atual.png)

*Figura 1. O fluxo do navegador chega ao servidor web, que chama a API. A figura desta edição adapta o C4 original de Kamil Grzybek.*

## 1. Ligue o controller ao cliente gerado

No [capítulo 18](18%20-%20Formalize%20o%20contrato%20HTTP%20com%20OpenAPI.md), o ASP.NET Core passou a gerar `/openapi/v1.json`. No [capítulo 19](19%20-%20Gere%20o%20cliente%20TypeScript%20e%20renderize%20a%20primeira%20interface.md), o Orval passou a ler a cópia versionada desse documento e gerar as chamadas usadas pelo servidor web. A operação de confirmação mostra a ligação entre as duas pontas.

```csharp
[HttpPost("confirm", Name = "confirmRegistration")]
[EndpointSummary("Confirme o e-mail da conta")]
[ProducesResponseType(StatusCodes.Status204NoContent)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
```

O atributo `Route("api/registrations")` da classe fornece o começo do caminho. O atributo do método acrescenta `confirm` e declara o nome da operação. No OpenAPI, esse nome aparece como `operationId`. O cliente gerado exporta `confirmRegistration`, envia um POST com o identificador da conta e o código e espera `204` como resposta de sucesso. A indicação de `400` documenta a resposta de erro que a interface precisa tratar. [OpenAPI no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/overview?view=aspnetcore-10.0) · [Cliente Fetch no Orval](https://orval.dev/docs/guides/fetch/)

O script compara os dois arquivos de referência em etapas.

| Comparação | O que uma divergência mostra |
| --- | --- |
| `/openapi/v1.json` da API em Release com `contracts/mymeetings.openapi.json` | O contrato que a API expõe difere do snapshot versionado. O comparador organiza as chaves do JSON e mostra o diff. |
| Saída atual do Orval com `apps/web/src/api/generated.ts` | O cliente versionado difere do que o contrato e a configuração atuais geram. O comando `check:client` mostra o diff e volta a colocar o arquivo inicial no lugar. |

As duas verificações exigem igualdade. Uma mudança compatível, como acrescentar uma operação, também aparece no diff e precisa ser revisada. Se a mudança for intencional, exporte novamente o contrato com o procedimento do capítulo 18, regenere o cliente como no capítulo 19 e ajuste os consumidores que precisarem mudar. O roteiro também constrói a imagem web após as comparações, incluindo quando você usa `bash scripts/test-web.sh --contract-only`. O Vite gera a árvore de rotas do TanStack Start durante o build. Em seguida, `npm run check` verifica os tipos do frontend com essa árvore já presente. A checagem de tipos vem depois das duas comparações para que o diff do contrato ou do código gerado apareça antes de qualquer erro nas chamadas TypeScript.

Repare que o OpenAPI descreve a resposta `403` ao aprovar propostas, mas a presença desse status no documento só registra o contrato. Para saber se um membro comum consegue acessar a moderação e se um moderador autorizado consegue aprovar, precisamos exercitar as duas sessões.

## 2. Monte o ambiente em que o Chromium fará as chamadas

Ao executar `bash scripts/test-web.sh`, você cria um projeto Compose descartável, com banco e chaves de sessão próprios. O migrador DbUp prepara o PostgreSQL 18 antes de iniciar a API. O arquivo `compose.openapi.yaml` habilita o endpoint de documentação no laboratório, e o `compose.web-tests.yaml` acrescenta um healthcheck que espera a rota `/entrar` responder pelo servidor web.

O Playwright roda na imagem de testes que contém o Chromium e as suas dependências de sistema. A versão dessa imagem acompanha a versão fixada de `@playwright/test` no frontend. O serviço de testes compartilha a rede do serviço web. Dentro dos testes, `http://127.0.0.1:3000` é o servidor TanStack Start, `http://api:8080` é a API e `http://mail:8025` é o Mailpit. O exportador lê o OpenAPI por `http://api:8080` dentro da rede do Compose. Consulte `scripts/lab.py` para ver como ele resolve o endereço da API. As portas temporárias no loopback permitem acessar os serviços pelo computador. Ao terminar, remove os containers e os volumes daquele ensaio. [Playwright no Docker](https://playwright.dev/docs/docker)

Antes de iniciar o navegador, o script cria uma conta de moderação pelo comando de operador do capítulo 20. A senha temporária é entregue pela entrada padrão. O membro do cenário faz cadastro e confirma a conta pelos formulários. O teste lê o e-mail no Mailpit para preencher os campos de confirmação com o código que o próprio sistema enviou.

## 3. Libere os formulários quando a página estiver pronta

A primeira resposta do TanStack Start traz o HTML do formulário. O Solid conecta esse HTML aos eventos quando hidrata a página. Se o botão já estiver habilitado no primeiro HTML, um clique rápido pode ocorrer antes de a função de submissão estar pronta. Vimos esse comportamento ao repetir o cadastro em um ambiente Docker ocupado.

Os controles que dependem de JavaScript agora verificam `useHydrated()`. No cadastro, na confirmação e na moderação, `createFormAction` combina essa informação com o estado da requisição. Um cenário do Playwright abre o cadastro com JavaScript desativado e confere que o formulário está visível com os controles desabilitados. O cenário completo usa o navegador normal e interage assim que os controles estão disponíveis. A configuração dá até 15 segundos para as verificações da interface que aguardam estado assíncrono. O transporte de uma chamada à API tem limite de 12 segundos. Alinhar os prazos permite observar a resposta ou a mensagem de erro antes de o teste desistir. [Hidratação e interações no Playwright](https://playwright.dev/docs/navigations#hydration)

## 4. Siga o estado com duas sessões

Em `apps/web/tests/onboarding.spec.ts`, o primeiro contexto representa o membro. Ele começa sem conta, cadastra-se, vê o login ser recusado antes da confirmação e consegue entrar depois de confirmar o e-mail. Ao enviar uma proposta, vê **Em avaliação**. A suíte consulta o catálogo e confirma que o grupo ainda está ausente. Depois acessa a página de moderação e observa a mensagem de indisponibilidade para aquela conta.

O segundo contexto representa o moderador em uma janela de 390 pixels de largura. Os dois contextos possuem armazenamento e cookies separados. O moderador entra, espera a proposta aparecer na fila, aprova pelo botão e vê **Aprovação registrada**. Esse texto corresponde à decisão de Administration. O teste também abre uma segunda aba de moderação antes do primeiro clique. Ela ainda exibe o botão e, ao tentar aprovar depois, recebe da interface **Esta proposta já recebeu uma decisão.** A mensagem é a tradução do HTTP `409` devolvido pela API. Ao recarregar, a segunda aba vê a aprovação registrada. A sessão do membro espera o grupo aparecer uma vez no catálogo e a proposta mudar para **Aprovada**. Nesse ponto, Meetings já aplicou a decisão ao seu próprio estado.

A fila e o catálogo podem mudar em instantes diferentes, pois cada módulo processa as suas mensagens. O teste usa `expect.poll` com recarregamentos para observar a condição, em vez de assumir que ela terá ocorrido após um atraso fixo. Por exemplo, a verificação final do catálogo procura exatamente uma ocorrência da proposta daquele cenário. [Assertions no Playwright](https://playwright.dev/docs/test-assertions)

A segunda suíte, `apps/web/tests/ssr.spec.ts`, complementa o fluxo com o acesso a uma rota que exige sessão, a submissão pelo servidor web, a presença da proposta no HTML sem JavaScript e o logout. Assim os casos verificam tanto o fluxo entre módulos quanto detalhes do caminho entre navegador, SSR e API.

## Três paradas antes de abrir o navegador

Use o exemplo de confirmação de e-mail desta seção em uma cópia. Preveja o primeiro erro em cada tentativa e guarde as diferenças separadas.

| Mudança acumulada | Onde parar | O que a falha ensina |
| --- | --- | --- |
| Mudar o nome público da operação na API | Comparação do OpenAPI | A aplicação descreve uma operação diferente da versão guardada |
| Atualizar o JSON e manter o TypeScript antigo | Comparação do cliente | A geração produz outro nome para a função |
| Atualizar também o cliente e manter a chamada antiga | Compilação da interface | O consumidor ainda pede a função anterior |

Só então corrija a chamada e execute a jornada no Chromium. Se a primeira comparação falhar, não use a ausência de falhas do navegador como prova de sucesso. Ele pode nem ter sido iniciado. Se o nome da operação mudou sem alterar a URL, uma chamada HTTP manual ainda pode funcionar nas três tentativas.

## Exercício 1 · Rode o contrato e a jornada completa

Continue na pasta `mymeetings-livro` do capítulo 22. Baixe o [anexo incremental do capítulo 23](arquivos/mymeetings-capitulo-23-openapi-chromium.tar.gz) ao lado de `MyMeetings.slnx`. Os comandos usam Bash e Docker com Compose. O .NET, o Node e o Chromium rodam nos containers.

```bash
./m tar -tzf mymeetings-capitulo-23-openapi-chromium.tar.gz
./m tar -xzf mymeetings-capitulo-23-openapi-chromium.tar.gz
bash scripts/test-web.sh
```

Espere a confirmação das duas comparações, da checagem do TypeScript e de três testes aprovados no Chromium. Para repetir as verificações sem rodar o navegador, use `bash scripts/test-web.sh --contract-only`.

## Exercício 2 · Localize a divergência da API

Em `src/MyMeetings.Api/Modules/Registrations/RegistrationsController.cs`, substitua temporariamente o atributo de confirmação por este.

```csharp
[HttpPost("confirm", Name = "confirmRegistrationLab")]
```

```bash
bash scripts/test-web.sh --contract-only
```

O caminho HTTP continua igual. A mudança aparece no diff do `operationId` porque o contrato publicado pela API passou a anunciar outro nome de operação. O roteiro deve encerrar nessa primeira comparação. Se a alteração fosse intencional, uma regeneração também mudaria o nome da função TypeScript, o que exigiria atualizar quem a importa. Restaure `confirmRegistration` no atributo antes de continuar.

## Exercício 3 · Localize a divergência do cliente e confirme o fluxo

Acrescente temporariamente a linha `// Alteração manual do laboratório.` ao final de `apps/web/src/api/generated.ts` e rode `bash scripts/test-web.sh --contract-only`. A comparação com o OpenAPI deve passar. A segunda etapa deve apontar o comentário que sumiu ao regenerar o cliente. O comando de comparação preserva a edição original para que você possa revisar a diferença.

Retire o comentário e repita a jornada completa.

```bash
bash scripts/test-web.sh
```

Leia o cenário de cadastro no teste do Chromium e localize três verificações. A primeira procura a proposta apenas em **Minhas propostas**. A segunda confirma o registro da decisão na moderação e observa a recusa na aba desatualizada. A terceira confirma a publicação do grupo no catálogo. Para cada uma, identifique a sessão que faz a leitura e o módulo que é dono dos dados exibidos.

Depois de conhecer as duas execuções, use `./m contract` para parar antes do navegador ou `./m web` para ir até o fim. Insira no `case` de `m`, antes de `*)`.

```bash
# Encontros · comando
  contract) bash scripts/test-web.sh --contract-only ;;
  web) bash scripts/test-web.sh ;;
```

No [próximo capítulo](24%20-%20Leve%20as%20verifica%C3%A7%C3%B5es%20para%20a%20CI.md), vamos organizar essas verificações em um pipeline de CI para detectar regressões antes da publicação.
