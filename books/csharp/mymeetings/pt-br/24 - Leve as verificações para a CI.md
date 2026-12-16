# 24. Leve as verificações para a CI

## Mapa do capítulo

- Ler o desenho de integração contínua do MyMeetings original e reconhecer as decisões que usamos nesta edição.
- Encadear os testes do backend, a verificação de contrato e a jornada no navegador.
- Usar os mesmos alvos de Make na máquina e nos jobs do GitHub Actions.
- Executar o workflow localmente em um checkout limpo.
- Introduzir uma dependência proibida e conferir por que a etapa de interface fica bloqueada.

## Que evidência deve acompanhar uma mudança?

Lia quer adicionar um campo à proposta de grupo. Em sua máquina, a interface abre, o banco já tem o schema e a sessão de moderação ainda está ativa. Uma pessoa que acabou de clonar o projeto precisa conseguir partir das migrations, criar sua própria sessão e passar pelo mesmo fluxo. Na integração contínua, cada mudança precisa produzir evidências a partir do código enviado. Os comandos que aprendemos nos capítulos anteriores já conseguem produzir essas evidências. Agora vamos dar a eles uma ordem de execução.

![Pipeline histórico do MyMeetings, com testes de build, domínio e arquitetura antes do job de integração, que prepara o banco e aplica migrations.](imagens/ci-original.jpg)

*Figura 1. Pipeline histórico do MyMeetings, de Kamil Grzybek, licença MIT. A figura mostra a época em que o projeto usava SQL Server e a branch se chamava master.*

Siga a seta entre os jobs da figura. O segundo dependia do resultado do primeiro. Dentro dele, o banco precisava aceitar conexões e receber as migrations antes dos testes. O autor também descreve uma implementação com NUKE que expressa as etapas como alvos de build. Nesta edição, o Make chama os scripts de laboratório, o Docker Compose prepara os serviços e o GitHub Actions liga os jobs. [Integração contínua no MyMeetings original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/README.md#317-continuous-integration)

## 1. Dê a cada job uma responsabilidade

| Job | Comando | Evidência que produz |
| --- | --- | --- |
| `release` | `make test-release` | A solução compila em Release, as regras de domínio e as fronteiras passam e os adaptadores gravam corretamente em um PostgreSQL recém-migrado, inclusive sob concorrência. |
| `web` | `make test-web` | O OpenAPI publicado e o cliente regenerado batem com os arquivos versionados. O TypeScript passa na checagem e o Chromium cobre cadastro, proposta, aprovação, nova tentativa por uma aba desatualizada e publicação do grupo. |

O primeiro job usa o laboratório do [capítulo 22](22%20-%20Teste%20as%20fronteiras%20com%20PostgreSQL%20em%20Release.md). O segundo reutiliza a sequência do [capítulo 23](23%20-%20Verifique%20o%20OpenAPI%20e%20o%20fluxo%20no%20Chromium.md). Nesse segundo roteiro, a comparação de OpenAPI acontece antes de subir a interface. Se o cliente gerado divergir, também paramos antes de executar o Playwright. Esse encadeamento permite investigar a primeira evidência que falhou, mesmo quando um erro de contrato também impediria uma etapa posterior.

Em `.github/workflows/mymeetings-ci.yml`, procure este trecho do job `web`.

```yaml
web:
  name: Contrato OpenAPI e Chromium
  needs: release
  runs-on: ubuntu-24.04
  timeout-minutes: 20
```

`needs` aponta para o identificador `release`, que fica sob `jobs`. O GitHub Actions só inicia `web` depois que `release` termina com sucesso. Se um teste de arquitetura falhar, o primeiro job falha e o segundo é pulado. Se o primeiro passar e o OpenAPI divergir, o segundo começa e sua etapa de contrato falha antes do navegador. [Dependências entre jobs no GitHub Actions](https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax#jobsjob_idneeds)

## 2. Prepare o ambiente a partir do código versionado

No GitHub, cada job usa seu próprio runner Ubuntu 24.04 e faz checkout da revisão que o evento selecionou. O workflow fixa `actions/checkout` em um commit da versão 7.0.1, concede `contents: read` e desativa a persistência das credenciais do checkout. A escolha do runner determina o ambiente que orquestra os comandos. As imagens declaradas nos Dockerfiles determinam as versões de .NET, Node e Chromium que executam o aplicativo e os testes. [Checkout v7.0.1](https://github.com/actions/checkout/releases/tag/v7.0.1) · [Imagem Ubuntu 24.04 dos runners](https://github.com/actions/runner-images/blob/main/images/ubuntu/Ubuntu2404-Readme.md)

Cada alvo cria um projeto Compose próprio, gera suas credenciais de laboratório e remove os volumes que criou ao terminar. O job `web` aplica as migrations outra vez em seu próprio banco. Assim ele verifica que o fluxo do navegador funciona a partir de um banco vazio e independe de registros deixados pelo job `release`. A etapa usa Mailpit para receber mensagens de cadastro e prepara uma conta de moderador temporária. O workflow precisa dos arquivos do laboratório e do acesso às dependências e imagens, e o runner fornece Docker Compose, Make, Bash, Python 3 e OpenSSL. Os comandos que executam as suítes usam `docker compose run -T` para evitar um terminal interativo e manter as saídas de teste nos logs da CI.

O workflow dispara em pull requests cujo destino é `main`, em pushes para `main` e por execução manual com `workflow_dispatch`. Os checks ficam disponíveis para revisão da mudança. Se a equipe quiser bloquear o merge por falhas de CI, deve exigir os dois checks nas regras da branch. Exigir apenas o job `web` deixa de fora o resultado de `release`, pois o GitHub aceita o status pulado como resultado de um check obrigatório. [Gatilhos de workflow](https://docs.github.com/en/actions/how-tos/write-workflows/choose-when-workflows-run/trigger-a-workflow) · [Checks exigidos em branches protegidas](https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-protected-branches/about-protected-branches#require-status-checks-before-merging)

## Exercício 1 · Aplique o anexo e rode a sequência local

Na raiz de `mymeetings-livro` do capítulo 23, baixe o [anexo incremental do capítulo 24](arquivos/mymeetings-capitulo-24-pipeline-ci.tar.gz) ao lado de `MyMeetings.slnx`.

```bash
tar -tzf mymeetings-capitulo-24-pipeline-ci.tar.gz
tar -xzf mymeetings-capitulo-24-pipeline-ci.tar.gz
make ci
```

O alvo `ci` chama `make test-release` e, se ele passar, `make test-web`. Procure no log os 50 testes de domínio, arquitetura e infraestrutura sem banco, os sete testes de integração com PostgreSQL e os três do Chromium. Localize também as comparações do OpenAPI e do cliente gerado e a execução do TypeScript. Os testes de corrida no job `release` cobrem as gravações concorrentes. A jornada em `web` cobre a tradução da recusa para a pessoa que está moderando.

## Exercício 2 · Execute o workflow real com um checkout limpo

Para executar o YAML do GitHub Actions na sua máquina, instale o [act](https://nektosact.com/installation/index.html). Na validação deste roteiro usamos o act 0.2.99 e o actionlint 1.7.12. O actionlint valida a definição. O act executa a ordem dos jobs e seus comandos, usando o seu Docker para rodar o laboratório. [Runners locais no act](https://nektosact.com/usage/runners.html)

Se a pasta do laboratório ainda estiver fora de um repositório Git, crie um repositório local nela. Se já estiver usando Git, faça um commit local da etapa no repositório do laboratório. A lista de arquivos abaixo tem os insumos que o runner precisa para reconstruir o projeto.

```bash
# Rode o git init apenas se a pasta ainda estiver fora de um repositório.
git init -b main
git add .github/workflows/mymeetings-ci.yml .dockerignore .gitignore .config \
  Dockerfile Dockerfile.web Makefile MyMeetings.slnx global.json \
  compose*.yaml apps/web contracts src tests scripts/*.py scripts/*.sh
git commit -m "Configure a CI do MyMeetings"
```

A partir da raiz do laboratório, faça um clone local em pasta temporária e execute o workflow. O act usa o checkout local para representar a etapa de checkout e executa os jobs no host. O programa, o banco e o navegador continuam nos containers definidos pelo projeto.

```bash
checkout="$(mktemp -d)"
git clone --local . "$checkout/mymeetings"
cd "$checkout/mymeetings"

act workflow_dispatch -W .github/workflows/mymeetings-ci.yml \
  -P ubuntu-24.04=-self-hosted --env COMPOSE_PROGRESS=plain
```

Se tiver o actionlint instalado, rode `actionlint .github/workflows/mymeetings-ci.yml` na mesma pasta. Na execução do act, confira que o log do job `release` termina com sucesso antes de começar o job `web`. O clone de trabalho é local e nasce apenas com arquivos versionados. Quando o laboratório estiver no GitHub, esses mesmos jobs aparecem na aba **Actions** em uma execução do workflow **MyMeetings CI**.

## Exercício 3 · Confira se o segundo job depende do primeiro

No clone do exercício anterior, abra `src/Modules/Payments/MyMeetings.Payments.Domain/MyMeetings.Payments.Domain.csproj` e insira provisoriamente o trecho do capítulo 22 dentro de `<Project>`.

```xml
<ItemGroup>
  <ProjectReference Include="../../Meetings/MyMeetings.Meetings.Domain/MyMeetings.Meetings.Domain.csproj" />
</ItemGroup>
```

Repita o comando do act. O teste de arquitetura aponta `MyMeetings.Payments.Domain → MyMeetings.Meetings.Domain`, o job `release` termina com falha e o job `web` fica sem execução. Remova o bloco temporário e repita o workflow. Compare a falha em Release com a divergência de contrato que provocamos no capítulo 23. Em qual delas faz sentido procurar um log do job `web`?

No [próximo capítulo](25%20-%20Acompanhe%20a%20proposta%20com%20OpenTelemetry.md), vamos usar OpenTelemetry para acompanhar a proposta até a aprovação e explorar os traces e as métricas no Grafana.
