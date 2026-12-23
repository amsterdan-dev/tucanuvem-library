# Grade Onze · etapa 02 · alterações de acesso no painel

22 de dezembro de 2026 · [v017](versoes/v017.md) · [v018](versoes/v018.md#economia-de-minutos-no-github-actions) · [v019](versoes/v019.md) · [PR #21](https://github.com/caranguejo-mg/grade-onze/pull/21) · [Roteiro local](https://github.com/caranguejo-mg/grade-onze/blob/6023861f0628ecb9f60cc5b3cedda0f62cbee557/docs/equipe.md#decidir-pelo-painel)

## Entrega

02 · Duas lojas. Gerenciar o acesso da equipe pelo painel. A titular pode conceder e retirar a edição, remover uma pessoa ou transferir a responsabilidade pela loja. O recibo registra uma única decisão e o efeito sobre as sessões é imediato no servidor.

## Critérios

A confirmação vincula ação, endereço da loja, pessoa, sessão, geração e revisões da titular e da integrante. Exigir senha atual e prova WebAuthn específica. Recusar a prova de leitura, troca de alvo, prévia vencida, operação repetida ou revogada. Disputar duas confirmações e confirmar a recusa de uma remoção antiga. Proteger dados privados e o fluxo de transferência.

## Pré-requisitos

Base `141fa61` do [PR #20](https://github.com/caranguejo-mg/grade-onze/pull/20#issuecomment-7964354044), [imagens verificadas](https://github.com/caranguejo-mg/grade-onze/actions/runs/51145711484/job/157955938812). A revisão em equipe de T8 segue pendente.

## Resultados

Codex, 22/12/2026 em cópia isolada. Primeiro falharam os testes pela ausência da rota e da prévia, e a nova intenção não existia. A API passou nos 91 testes rápidos. Vite+, seis testes de frontend, comparação do inventário e cliente regenerado passaram. Oasdiff não encontrou quebra. O Chromium validou dois perfis com verificação pelo autenticador virtual. O Impeccable indicou dois problemas de espaçamento na lista. Após o ajuste, a análise dos sete estados ficou só com avisos de textura. `./dev ui-check` passou com as 24 jornadas, incluindo teclado e árvore de acessibilidade de 320 a 1440 px. Leitor de tela real permanece para a revisão humana.

`./dev restore-test` passou com 41 integrações. A revisão conjunta reforçou o caso da remoção obsoleta, a prova sem autorização e a comparação das duas chaves por loja. Onze lojas e três recibos de edição foram recuperados. Uma transferência pendente foi descartada e as duas remoções ficaram vigentes. As contraprovas de entrega passaram.

## Documentos

README, docs/plano.md, docs/equipe.md, docs/interface.md, docs/lojas.md, ADR 029, contrato 0.9.0 e cliente Orval.

## Riscos e retorno

Dados fictícios e permissões restritas ao laboratório. A migração 0014 restringe as funções anteriores. Para recuar, suspender a gestão e a consulta, revogar sessões e reverter web e API em conjunto, preservando a migração e o histórico. Permanecem os limites de recuperação de fatores e proteção contra abuso do primeiro cadastro.

- [x] Conferi outra loja, falta de permissão e repetição.
- [x] Conferi contrato, cliente, cache e tratamento de erro.
- [x] Revisei foco, tela estreita, movimento reduzido, axe e Impeccable.
- [x] Registrei provas e limites sem dados reais.

## Evidências após o squash

[CI do PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51152807706) com os nove checks obrigatórios e [CI da main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51153478375) concluídas. Revisão técnica em modo individual com um único mantenedor habilitado e zero aprovações independentes. A solicitação a outro responsável de T8 depende de uma equipe elegível. Nenhuma conversa pendente no squash.

| Item | Resultado |
| --- | --- |
| SHA incorporado | `6023861f0628ecb9f60cc5b3cedda0f62cbee557` |
| Imagens e relatório | [Transporte 17587526531](https://github.com/caranguejo-mg/grade-onze/actions/runs/51153478375/job/157981943507) e [ensaio 17586389329](https://github.com/caranguejo-mg/grade-onze/actions/runs/51153478375/job/157982982445) |
| SHA-256 do manifesto | `276c7c78e80970daaa0f85ca12405be72e370ec9328e36ebe8c74cc0c98b2cea` |
| API, trabalhador e migração | `ghcr.io/caranguejo-mg/grade-onze-api@sha256:66293907da53d8bf5c335ed8acea5572cccc619c5e8bac2986657b7d7f460b29` |
| Web | `ghcr.io/caranguejo-mg/grade-onze-web@sha256:0129366afab6c3c982e0dd8806ae0425d0cd0a4ff8a6e0fa2d04f498abe56ecc` |
| Contrato e Alembic | `0.9.0` e `0014_panel_changes` |

Os quatro IDs em execução coincidiram com os IDs de configuração do manifesto das imagens atestadas. A verificação usou o ambiente isolado, sem promover produção.

## Verificação da administração da equipe

No PR corrigido e na main, o classificador Scope indicou o fluxo completo. Os testes passaram nas duas revisões. Foram 91 casos rápidos da API, seis do frontend e 41 integrações. As oito jornadas visuais e 16 funcionais cobrem as 24 entradas do inventário sem duplicação. O contrato tem prova independente. Os ensaios de restauração preservaram as duas remoções e a permissão de edição. Onze lojas foram recuperadas com três recibos de edição, sem reativar a transferência pendente.

| Execução | Duração | Soma dos tempos dos runners |
| --- | ---: | ---: |
| [Primeiro SHA recusado](https://github.com/caranguejo-mg/grade-onze/actions/runs/51152067948) | 173 s | 656 s |
| PR corrigido | 149 s | 631 s |
| Main | 316 s | 878 s |

O primeiro Quality encontrou duas importações de tipos gerados nos componentes. A correção manteve os tipos na fronteira do adaptador. `./dev arch` passou localmente, incluindo a rejeição das dependências proibidas. A nova validação ocorreu no SHA corrigido.

`scripts/ci-timing.jq` mediu os dois fluxos válidos. O validador recusa a execução malsucedida, por isso contamos essa linha pelos horários dos jobs que rodaram. PR válido e main somaram 465 s. Com a tentativa recusada foram 638 s e 2165 s agregados nos runners. A média inicial dos PRs #13 a #16 era 656 s de verificação combinada. Os escopos variam. A medição exclui desenvolvimento, validação separada do título, filas iniciais e intervalos entre as execuções.

A contribuição não gerou artefatos. A main registrou 123525147 bytes no transporte e 293488 bytes no relatório. Esses valores não indicam cobrança. Na API, seis achados médios, dois baixos e um insignificante. Nenhum achado alto ou crítico nas imagens verificadas. A gestão permanece restrita ao laboratório.

## Continuidade

O [registro do PR](https://github.com/caranguejo-mg/grade-onze/pull/21#issuecomment-7965494594) foi conferido sem nova execução no SHA da contribuição. A [prova por dois perfis](https://github.com/caranguejo-mg/grade-onze/blob/6023861f0628ecb9f60cc5b3cedda0f62cbee557/web/e2e/team-changes.spec.ts) percorre o cancelamento da remoção, a edição de fato, sua revogação, a escrita recusada e a transferência com encerramento das sessões. A [prova no banco](https://github.com/caranguejo-mg/grade-onze/blob/6023861f0628ecb9f60cc5b3cedda0f62cbee557/api/src/marketplace/modules/platform/tests/test_panel_changes_postgres.py) remove uma segunda integrante, confere os privilégios e a revisão na confirmação, disputa a edição e deixa uma transferência pendente para a restauração. A aprovação humana independente T8 depende de outra pessoa elegível. A navegação com leitor de tela real permanece para a revisão humana.

## Tempo e revisão

A verificação local de tipos e de lint sozinha deixou passar dois imports diretos de tipos gerados. A análise de dependências do primeiro Quality os recusou. Nas próximas mudanças da interface, rodar os limites de dependências localmente antes de enviar a branch. O detector do Impeccable encontrou duas bordas sem recuo reconhecido e aprovou os sete estados depois do ajuste. Permaneceram os avisos sobre a textura de camisa. A revisão com leitor de tela real segue pendente. A verificação por agentes complementa os testes e não conta como aprovação independente.

## Próximos critérios da 02

1. Preparar a moderação no host da plataforma com autoridade independente dos vínculos das lojas. Exigir autenticação reforçada e conferir a separação da conta do simulador. Usar duas homônimas de teste exclusivas da moderação. As lojas dos fluxos de entrada e de vitrine aparecem em outras jornadas. Manter credenciais do operador fora da API e separar sessão, CSRF e identificador WebAuthn da central. Ao suspender, preservar a ordem de bloqueio do host da 0014 e a revogação de sessões da 0003.
2. F6 e T4 exigem duas lojas homônimas. Identificar nome e endereço nos controles, no diálogo e na árvore de acessibilidade. Abrir pelo teclado a 320 px, repetir a 1280 px com ampliação de 400%, cancelar sem gravar, reordenar a fila e confirmar apenas a loja escolhida. Vincular a decisão a um identificador permanente e à revisão, sem inferir o alvo pela posição.
3. Aplicar as regras já definidas de suspensão, confirmar os estados das duas vitrines e a revogação das sessões da loja afetada. Manter a compra fictícia persistida antes da ampliação do catálogo.

Para o ensaio de F6, conferir [refluxo na WCAG 2.2](https://www.w3.org/WAI/WCAG22/Understanding/reflow.html). A referência de 320 px CSS corresponde a ampliar uma janela inicial de 1280 px em 400%. Avaliar o [contexto persistente temporário do Chromium no Playwright](https://playwright.dev/docs/chrome-extensions) e a [função de zoom de aba](https://developer.chrome.com/docs/extensions/reference/api/tabs#method-setZoom). Conferir o fator aplicado e a largura real na página. Essa é uma possibilidade técnica para o teste seguinte, ainda sem execução.

O software continua em desenvolvimento. Sem piloto com pessoas, promoção a produção ou aceite do projeto.
