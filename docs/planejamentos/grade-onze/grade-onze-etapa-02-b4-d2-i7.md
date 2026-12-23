# Grade Onze · etapa 02 · B4, D2 e I7

22 de dezembro de 2026 · [v017](versoes/v017.md) · [PR #6](https://github.com/caranguejo-mg/grade-onze/pull/6) · [Suspensão por loja](https://github.com/caranguejo-mg/grade-onze/blob/6b89c826d9f28a065f096037d8dd10cabb44d538/docs/suspensao.md)

## Entrega

02 · Duas lojas. Definir a política de suspensão e proteger o acesso pela loja. Primeira alteração da estrutura de uma tabela já usada pela versão anterior.

## Critérios

B4, D2 e I7. Uma suspensão comercial ou de segurança deve encerrar as sessões da loja certa, impedir uma nova entrada e manter a outra loja em funcionamento. A reabertura não pode revalidar um acesso antigo. Reter novas cobranças, continuar conciliando obrigações e distinguir o atendimento durante incidentes.

## Pré-requisitos

[PR #5](https://github.com/caranguejo-mg/grade-onze/pull/5) e [ensaio B3](https://github.com/caranguejo-mg/grade-onze/actions/runs/51067146595) de `f48f790` concluídos. O ensaio I7 reconstrói a API desse commit e usa um volume de teste sem publicar portas. O job de integração precisa do histórico Git para isso.

## Resultados

Codex, 22/12/2026, clone isolado. Os testes novos falharam primeiro pela ausência da política e da coluna. O ensaio inicial encontrou uma permissão indevida exigida pela definição da função de revogação. A função passou a conservar e restaurar o contexto da transação sem ampliar privilégios.

`./dev restore-test` confirmou disputa real em `store_hosts`. Seis consultas na API anterior, zero erros e 187,8 ms de máximo para limite local de 400 ms. A tentativa bloqueada saiu com 75, preservou `0002_tasks` e não iniciou a candidata. Após liberação, `0003_suspension` avançou uma vez, a repetição não mudou a revisão e a API anterior continuou atendendo. Passaram 18 testes de integração e a recuperação com WAL. `./dev unit` passou com 28 testes rápidos da API e quatro do frontend. `./dev smoke` conferiu interrupção, migração efetiva, limpezas, as duas vitrines e encerramento.

## Documentos

ADR 016, `docs/suspensao.md`, domínio, diário da execução e procedimento I7 em `docs/entrega.md`. Sem mudança de contrato HTTP ou visual.

## Riscos e retorno

Na disputa, manter a aplicação anterior, verificar a revisão e repetir após liberação. Preservar os motivos e as revogações ao reverter a aplicação. Os limites são de ensaio local. Repetir em escala na 07. A alteração de estado usa a credencial de montagem somente no teste. A interface de moderação com identidade privilegiada e a retirada do catálogo ainda pertencem à 02. Cobrança e atendimento são decisões de domínio, com execução nas entregas 03 e 06. Não há pagamento real nem promoção para produção.

## Evidências após o squash

[CI do PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51069818102) com os nove checks obrigatórios e [CI da main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51070395270) concluídas. Revisão técnica em modo individual com um único mantenedor habilitado e zero aprovações independentes. A solicitação a outro responsável de T8 depende de uma equipe elegível. Nenhuma conversa pendente no squash.

| Item | Resultado |
| --- | --- |
| SHA incorporado | `6b89c826d9f28a065f096037d8dd10cabb44d538` |
| Imagens e relatório | [Transporte 17551913426](https://github.com/caranguejo-mg/grade-onze/actions/runs/51070395270/job/157691417334) e [ensaio 17550604675](https://github.com/caranguejo-mg/grade-onze/actions/runs/51070395270/job/157692866868) |
| SHA-256 do manifesto | `117590d1d97359c13e4838a9b527db38331f4003f6cbc7ffd72e6186166ec2a4` |
| API, trabalhador e migração | `ghcr.io/caranguejo-mg/grade-onze-api@sha256:06633c53f56edd76dc951588722507c918ee7f6248329e9d5c12c3d6fa75a675` |
| Web | `ghcr.io/caranguejo-mg/grade-onze-web@sha256:5af323372b7b1c22317480c4c331c680cde349e332010d06799e038f57bea04c` |
| Contrato e Alembic | `0.1.0` e `0003_suspension` |

Os quatro IDs em execução coincidiram com os IDs de configuração do manifesto das imagens atestadas. A verificação usou o ambiente isolado, sem promover produção.

Em 22/12/2026, a [integração do PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51069818102/job/157687264579) e a [integração da main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51070395270/job/157689198557) mediram seis consultas com zero erro e 184,4 ms de máximo em cada execução de I7. O comando `./dev integration` também passou com 18 testes em um banco vazio. A execução de `./dev quality` confirmou as sete fronteiras Python e as verificações do Vite+.

A atualização local preservou a instância PostgreSQL e ativou `0003_suspension`. Os quatro serviços ficaram saudáveis. Nas duas lojas, a vitrine e a entrada do painel responderam 200 e a consulta privada sem autenticação retornou 401. A varredura da API manteve seis achados médios, dois baixos e um desprezível. Nenhum alto ou crítico. A web ficou sem achados. A solicitação de revisão de equipe ficou vazia com o autor como único mantenedor habilitado.

## Continuidade

A etapa 02 segue em andamento. A identidade do operador, a conferência da loja entre homônimas e a troca de loja ainda serão comprovadas. A compra fictícia chegará ao banco antes da ampliação do catálogo. A v017 permanece inalterada.
