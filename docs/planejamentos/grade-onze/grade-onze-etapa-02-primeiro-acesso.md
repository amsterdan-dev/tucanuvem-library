# Grade Onze · etapa 02 · primeiro acesso

22 de dezembro de 2026 · [v017](versoes/v017.md) · [v018](versoes/v018.md#economia-de-minutos-no-github-actions) · [PR #14](https://github.com/caranguejo-mg/grade-onze/pull/14) · [Roteiro local](https://github.com/caranguejo-mg/grade-onze/blob/fe52e9cb5f33b3e30ae739ef83035dc3c7a8f443/docs/ativacao.md#primeiro-acesso)

## Entrega

02 · Duas lojas. A titular fictícia aceita o convite da loja, cria uma senha e entra no painel para consulta. A autenticação continua separada do aceite.

## Critérios

Confirmar a origem, o endereço da loja, o parecer, a identidade e a revisão do vínculo. Recusar o convite em outra loja e após expiração, revogação ou uso. Com dois aceites ao mesmo tempo, permitir apenas um e admitir apenas a credencial vencedora. Nenhum aceite inicia sessão ou autoriza a edição da loja. Nenhum segredo na URL, no HTML de prévia, nos caches do cliente ou nas referências visuais.

## Pré-requisitos

Base `b08801d` do [PR #13](https://github.com/caranguejo-mg/grade-onze/pull/13) com [migração 0008 e imagens verificadas](https://github.com/caranguejo-mg/grade-onze/actions/runs/51104007471/job/157811054613). Emissão e revogação conferidas no Mailpit local. Fluxo completo da 01.6, revisão v018. A revisão em equipe de T8 segue pendente.

## Resultados

Codex, 22/12/2026, clone isolado em Docker. O teste inicial não encontrou o caso de uso e o navegador aguardou a opção de convite que ainda faltava no painel. `./dev test api` passou com 55 testes rápidos. `./dev restore-test` passou com 36 integrações, sete lojas restauradas e seis leituras de I7 sem erro, máximo de 205,8 ms. O contrato 0.5.0 passou pela comparação com a base e o Orval reproduziu o cliente em `./dev contract-check`. Ruff, mypy e Vite+ passaram.

Na revisão visual, a primeira captura a 320 px mostrou faixas laterais no campo. Ajustamos o SVG. O Impeccable recusou a legenda redundante acima do título. O ícone passou a identificar o endereço da loja. A nova análise das sete telas não encontrou bloqueios e manteve o aviso de costura da vitrine. A jornada no Chromium verificou o convite sintético, a correção de preenchimento, o foco, o axe, a entrada apenas para leitura e a recusa de reutilização. O comando HTTP usa o cliente gerado diretamente para manter os segredos fora do cache de mutações.

## Documentos

ADR 023, diário, README, roteiro de ativação, guia do ambiente e inventário de interface. Nova ilustração original do estádio, tela de primeiro acesso e referências em 1360 e 320 px. Migração 0009.

## Riscos e retorno

Somente dados fictícios. A lista local de senhas previsíveis é limitada. Administração da equipe, autenticação reforçada, recuperação, limitação de tentativas e fontes de senhas comprometidas ainda precisam de validação antes de uso comercial. Em retorno, bloquear a rota e o POST do primeiro acesso, manter a revisão do banco, as credenciais e os convites consumidos. Não reativar provas antigas.

## Evidências após o squash

[CI do PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51110395507) com os nove checks obrigatórios e [CI da main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51111452920) concluídas. Revisão técnica em modo individual com um único mantenedor habilitado e zero aprovações independentes. A solicitação a outro responsável de T8 depende de uma equipe elegível. Nenhuma conversa pendente no squash.

| Item | Resultado |
| --- | --- |
| SHA incorporado | `fe52e9cb5f33b3e30ae739ef83035dc3c7a8f443` |
| Imagens e relatório | [Transporte 17570357076](https://github.com/caranguejo-mg/grade-onze/actions/runs/51111452920/job/157836546328) e [ensaio 17570212808](https://github.com/caranguejo-mg/grade-onze/actions/runs/51111452920/job/157837354084) |
| SHA-256 do manifesto | `3d2859fe838ab1ea1be9d8c186475c79df1651bf380f68557eb8f48a17fb849e` |
| API, trabalhador e migração | `ghcr.io/caranguejo-mg/grade-onze-api@sha256:dd7144696be1a7054278a6af1bfd388d02d2fecf8294df4a706f45873167c106` |
| Web | `ghcr.io/caranguejo-mg/grade-onze-web@sha256:e9f13c4596dd77c348bba80e4e41feafb96291e8ae1cc35371e075d74f970d99` |
| Contrato e Alembic | `0.5.0` e `0009_enrollment` |

Os quatro IDs em execução coincidiram com os IDs de configuração do manifesto das imagens atestadas. A verificação usou o ambiente isolado, sem promover produção.

A [integração da main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51111452920/job/157833945986) concluiu 36 testes. Seis leituras I7 sem erro, máximo de 182 ms. A restauração conferiu sete lojas, três recibos, as sessões revogadas e o histórico do convite consumido. Foram 55 testes rápidos da API, cinco do frontend e 18 jornadas de navegador, contadas uma só vez. `./dev quality` e `./dev ui-check` passaram no clone limpo. A varredura da web ficou sem achados. Na API permanecem seis médios, dois baixos e um desprezível.

O ambiente local preservou o banco existente. Os cinco serviços ficaram saudáveis em `0009_enrollment` e passaram as 18 leituras HTTP, inclusive a ausência do formulário privado no HTML inicial da rota de primeiro acesso. Entre os quatro papéis de execução, apenas `grade_app` pode consultar a elegibilidade e registrar o aceite pelas funções específicas. Nenhum deles lê a tabela de convites diretamente. Nenhum dado real ou implantação em produção.

## Interface

Na [versão para computador](https://github.com/caranguejo-mg/grade-onze/blob/fe52e9cb5f33b3e30ae739ef83035dc3c7a8f443/web/e2e/visual.spec.ts-snapshots/convite-linux.png) e na [versão a 320 px](https://github.com/caranguejo-mg/grade-onze/blob/fe52e9cb5f33b3e30ae739ef83035dc3c7a8f443/web/e2e/visual.spec.ts-snapshots/convite-320-linux.png), o ingresso destaca o endereço que deve coincidir com o da mensagem. O [inventário](https://github.com/caranguejo-mg/grade-onze/blob/fe52e9cb5f33b3e30ae739ef83035dc3c7a8f443/docs/interface.md#entrega-02--primeiro-acesso) registra o ajuste pedido pelo Impeccable. O [ADR 023](https://github.com/caranguejo-mg/grade-onze/blob/fe52e9cb5f33b3e30ae739ef83035dc3c7a8f443/docs/decisoes.md#adr-023--primeiro-acesso-da-titular) fixa os limites da autenticação no laboratório.

## Continuidade

A entrada da titular fica restrita à consulta. Os próximos critérios da etapa 02 envolvem convites de equipe, definição e revogação de papéis, recuperação da conta e autenticação reforçada antes da moderação de lojas homônimas. A compra fictícia deve ser comprovada antes da ampliação do catálogo. A ordem aprovada continua em vigor, com a economia de CI/CD da v018.
