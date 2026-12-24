# 24. Leve as verificações para a CI

Dois colegas dizem que a verificação parou antes de testar a tela. Um deles escreveu o nome errado de uma etapa. O outro ligou dois módulos que deveriam ficar separados. Onde cada um deve procurar a primeira pista?

## Mapa do capítulo

- Ler o desenho de integração contínua do MyMeetings original e reconhecer as decisões que usamos nesta edição.
- Encadear os testes do backend, a verificação de contrato e a jornada no navegador.
- Relacionar os scripts de teste da máquina aos comandos dos jobs do GitHub Actions.
- Validar a definição do workflow e reproduzir a sequência de provas em uma cópia limpa.
- Introduzir uma dependência proibida e conferir por que a etapa de interface fica bloqueada.

## Que evidência deve acompanhar uma mudança?

Lia quer adicionar um campo à proposta de grupo. Em sua máquina, a interface abre, o banco já tem o schema e a sessão de moderação ainda está ativa. Uma pessoa que acabou de clonar o projeto precisa conseguir partir das migrations, criar sua própria sessão e passar pelo mesmo fluxo. Na integração contínua, cada mudança precisa produzir evidências a partir do código enviado. Os comandos que aprendemos nos capítulos anteriores já conseguem produzir essas evidências. Agora vamos dar a eles uma ordem de execução.

![Pipeline histórico do MyMeetings, com testes de build, domínio e arquitetura antes do job de integração, que prepara o banco e aplica migrations.](imagens/ci-original.jpg)

*Figura 1. Pipeline histórico do MyMeetings, de Kamil Grzybek, licença MIT. A figura mostra a época em que o projeto usava SQL Server e a branch se chamava master.*

Siga a seta entre os jobs da figura. O segundo dependia do resultado do primeiro. Dentro dele, o banco precisava aceitar conexões e receber as migrations antes dos testes. O autor também descreve uma implementação com NUKE que expressa as etapas como alvos de build. Nesta edição, o Bash executa os scripts de laboratório, o Docker Compose prepara os serviços e o GitHub Actions liga os jobs. [Integração contínua no MyMeetings original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/README.md#317-continuous-integration)

## 1. Dê a cada job uma responsabilidade

| Job | Comando | Evidência que produz |
| --- | --- | --- |
| `release` | `bash scripts/test-release.sh` | A solução compila em Release, as regras de domínio e as fronteiras passam e os adaptadores gravam corretamente em um PostgreSQL recém-migrado, inclusive sob concorrência. |
| `web` | `bash scripts/test-web.sh` | O OpenAPI publicado e o cliente regenerado batem com os arquivos versionados. O TypeScript passa na checagem e o Chromium cobre cadastro, proposta, aprovação, nova tentativa por uma aba desatualizada e publicação do grupo. |

O primeiro job usa o laboratório do [capítulo 22](22%20-%20Teste%20as%20fronteiras%20com%20PostgreSQL%20em%20Release.md). O segundo reutiliza a sequência do [capítulo 23](23%20-%20Verifique%20o%20OpenAPI%20e%20o%20fluxo%20no%20Chromium.md). Nesse segundo roteiro, a comparação de OpenAPI acontece antes de subir a interface. Se o cliente gerado divergir, também paramos antes de executar o Playwright. Esse encadeamento permite investigar a primeira evidência que falhou, mesmo quando um erro de contrato também impediria uma etapa posterior.

Leia o trecho do job `web` abaixo. Depois de extrair o anexo no exercício 1, localize-o em `.github/workflows/mymeetings-ci.yml`.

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

Cada script cria um projeto Compose próprio, gera suas credenciais de laboratório e remove os volumes que criou ao terminar. O job `web` aplica as migrations outra vez em seu próprio banco. Assim ele verifica que o fluxo do navegador funciona a partir de um banco vazio e independe de registros deixados pelo job `release`. A etapa usa Mailpit para receber mensagens de cadastro e prepara uma conta de moderador temporária. O workflow precisa dos arquivos do laboratório e do acesso às dependências e imagens, e o runner fornece Docker Compose, Make, Bash, Python 3 e OpenSSL. Os comandos que executam as suítes usam `docker compose run -T` para evitar um terminal interativo e manter as saídas de teste nos logs da CI.

O workflow dispara em pull requests cujo destino é `main`, em pushes para `main` e por execução manual com `workflow_dispatch`. Os checks ficam disponíveis para revisão da mudança. Se a equipe quiser bloquear o merge por falhas de CI, deve exigir os dois checks nas regras da branch. Exigir apenas o job `web` deixa de fora o resultado de `release`, pois o GitHub aceita o status pulado como resultado de um check obrigatório. [Gatilhos de workflow](https://docs.github.com/en/actions/how-tos/write-workflows/choose-when-workflows-run/trigger-a-workflow) · [Checks exigidos em branches protegidas](https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-protected-branches/about-protected-branches#require-status-checks-before-merging)

## Separe um plano inválido de uma execução que falhou

Primeiro preveja o resultado. Depois da extração e da primeira análise com o comando do exercício 2, troque numa cópia o valor de `needs` por um nome de job inexistente e repita a análise. Guarde a indicação do analisador do workflow. A falha está em montar a sequência. Ainda não existe resultado para um teste de domínio.

Restaure o nome. Faça a mudança de dependência do capítulo 22 e rode o script de Release. Desta vez localize o nome do teste de arquitetura e a referência recusada. O programa de testes precisou iniciar para produzir essa pista. As duas falhas podem impedir o navegador de abrir. Só uma chegou a executar código da aplicação.

Guarde lado a lado a mensagem, a etapa e a revisão usada. Uma execução no seu Docker informa o que funcionou na sua cópia. Para dizer que o GitHub executou os mesmos passos, confira o commit da execução hospedada e abra os dois jobs.

## Exercício 1 · Aplique o anexo e rode a sequência local

Na raiz de `mymeetings-livro` do capítulo 23, baixe o [anexo incremental do capítulo 24](arquivos/mymeetings-capitulo-24-pipeline-ci.tar.gz) ao lado de `MyMeetings.slnx`.

```bash
./m tar -tzf mymeetings-capitulo-24-pipeline-ci.tar.gz
./m tar -xzf mymeetings-capitulo-24-pipeline-ci.tar.gz
bash scripts/test-release.sh && bash scripts/test-web.sh
```

O operador `&&` só inicia a segunda prova quando a primeira devolve zero. Procure no log os 50 testes de domínio, arquitetura e infraestrutura sem banco, os dez testes de integração com PostgreSQL e os três do Chromium. Localize também as comparações do OpenAPI e do cliente gerado e a execução do TypeScript. Os testes de corrida no job `release` cobrem as gravações concorrentes. A jornada em `web` cobre a tradução da recusa para a pessoa que está moderando.

## Exercício 2 · Confira o workflow em uma cópia limpa

Antes de confiar no resultado, imagine um erro que só aparece em outra máquina. Se um arquivo necessário existe apenas na sua pasta de trabalho, o que o executor recebe? Primeiro confira a definição do workflow. Na raiz do projeto, execute o analisador dentro do Docker.

```bash
docker run --rm --network none -v "$PWD:/repo:ro" -w /repo \
  rhysd/actionlint:1.7.9 .github/workflows/mymeetings-ci.yml
```

O volume dá acesso de leitura à árvore. `-w` define a raiz do repositório no contêiner. A análise local dispensa rede depois do download da imagem. O sucesso é silencioso. Em uma cópia, troque `needs: release` por `needs: releases` e confira o identificador inexistente. Desfaça a alteração e confirme a saída zero. [O que o actionlint verifica](https://github.com/rhysd/actionlint)

Reconstrua uma cópia descartável com os arquivos dos capítulos e seus anexos. Se você já usa Git, pode obter uma cópia só dos arquivos da revisão com `git clone --local . ../mymeetings-prova`. Edite somente a cópia no exercício seguinte. Antes da mudança, rode os dois scripts na ordem do exercício 1 para confirmar a linha de base.

O analisador verifica referências entre jobs e expressões. Os scripts experimentam os comandos do laboratório em sequência. Somente uma execução do Actions permite confirmar o checkout da revisão publicada, as permissões e os eventos que disparam os jobs. O exercício local dispensa conta, envio de código e instalação de um simulador.

## Exercício 3 · Confira se o segundo job depende do primeiro

Na cópia do exercício anterior, abra `src/Modules/Payments/MyMeetings.Payments.Domain/MyMeetings.Payments.Domain.csproj` e insira provisoriamente o trecho do capítulo 22 dentro de `<Project>`.

```xml
<ItemGroup>
  <ProjectReference Include="../../Meetings/MyMeetings.Meetings.Domain/MyMeetings.Meetings.Domain.csproj" />
</ItemGroup>
```

Repita `bash scripts/test-release.sh && bash scripts/test-web.sh`. Procure a falha de arquitetura `MyMeetings.Payments.Domain → MyMeetings.Meetings.Domain`. O segundo comando ficou de fora por causa do `&&`. No workflow, `needs` cumpre a mesma função para os jobs. Remova a referência do exercício, execute a sequência outra vez e confirme a passagem pelas duas provas.

No [próximo capítulo](25%20-%20Acompanhe%20a%20proposta%20com%20OpenTelemetry.md), vamos usar OpenTelemetry para acompanhar a proposta até a aprovação e explorar os traces e as métricas no Grafana.
