# Grade Onze · etapa 02 · B3

22 de dezembro de 2026 · [v017](versoes/v017.md) · [PR #5](https://github.com/caranguejo-mg/grade-onze/pull/5) · [Operação da fila](https://github.com/caranguejo-mg/grade-onze/blob/f48f790fd4f6cca688c0c3f3504a02795e9f3165/docs/tarefas.md)

## Entrega

02 · Duas lojas, primeiro consumidor multilojas do módulo de plataforma. Fecha a contraprova de I5 com os dois conjuntos da fundação. A entrega 02 continua em andamento.

## Critérios

B3, I6, I5 e fluxo 01.6. Separar o despacho da execução, negar leitura sem posse, revalidar uma delegação, reter origem incerta e manter a obrigação independente de outra loja. A fila não pode parar quando uma tarefa vencida está bloqueada.

## Pré-requisitos

[PR #4](https://github.com/caranguejo-mg/grade-onze/pull/4) integrado em `b3b4368` e [ensaio das imagens](https://github.com/caranguejo-mg/grade-onze/actions/runs/51062750472) concluído. Uma pessoa com escrita na base. Ao sair do rascunho, não havia responsável independente elegível para T8.

## Resultados

Codex, 22/12/2026, em clone isolado. O primeiro teste expôs a ausência da regra. A primeira integração recusou liberar a posse por política de linha. Os casos seguintes reproduziram a leitura de uma tarefa vencida e o timeout de cinco segundos na retenção. Corrigidas a rotina de conclusão, a política de linha e a seleção com `SKIP LOCKED`.

`./dev restore-test` passou com 13 testes no PostgreSQL, partindo de `0001_platform` com dados. A troca Aurora → Maré → Aurora na mesma conexão, com rollback, não misturou dados. A permissão revogada impediu a exportação. A conciliação da outra loja foi **simulada**. Recuperadas três lojas e três recibos, com sessões revogadas. `./dev smoke` confirmou interrupção da migração, duas limpezas reagendadas, SSR, processos e encerramento.

## Documentos

[Diário da execução](https://github.com/caranguejo-mg/grade-onze/blob/f48f790fd4f6cca688c0c3f3504a02795e9f3165/docs/plano.md), ADR 014, desenvolvimento e `docs/tarefas.md`, com diagrama, papéis e recuperação. Sem alteração de OpenAPI ou interface.

## Riscos e retorno

`0002_tasks` é aditiva e não modifica a estrutura das tabelas existentes. Os dois papéis da fila devem existir antes de migrar. A API não recebe as suas credenciais. Em caso de falha, interromper o consumidor novo, preservar o banco, retornar ao conjunto anterior validado e conferir as posses antes de retomar. I7 na primeira alteração de tabela existente. Sem provedor financeiro, rota de exportação ou promoção em produção.

## Evidências após o squash

[CI do PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51066574473) com os nove checks obrigatórios e [CI da main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51067146595) concluídas. Revisão técnica em modo individual com um único mantenedor habilitado e zero aprovações independentes. A solicitação a outro responsável de T8 depende de uma equipe elegível. Nenhuma conversa pendente no squash.

| Item | Resultado |
| --- | --- |
| SHA incorporado | `f48f790fd4f6cca688c0c3f3504a02795e9f3165` |
| Imagens e relatório | [Transporte 17549828448](https://github.com/caranguejo-mg/grade-onze/actions/runs/51067146595/job/157679870430) e [ensaio 17549758112](https://github.com/caranguejo-mg/grade-onze/actions/runs/51067146595/job/157680531930) |
| SHA-256 do manifesto | `15d88d20c8e79bb9bf5261bbc07d972edd54f163f2967fa09a064d63f8c4270d` |
| API, trabalhador e migração | `ghcr.io/caranguejo-mg/grade-onze-api@sha256:bb99e9c5319916ceda2e4dee49a2f46745c00b817725a38ff15c4cd5435597b1` |
| Web | `ghcr.io/caranguejo-mg/grade-onze-web@sha256:9495257398c21b654e5949c5321ba3dbc1604460aea08c1c0628efaef031dbfc` |
| Contrato e Alembic | `0.1.0` e `0002_tasks` |

Os quatro IDs em execução coincidiram com os IDs de configuração do manifesto das imagens atestadas. A verificação usou o ambiente isolado, sem promover produção.

O clone isolado passou em `./dev quality` e `./dev unit`, com 25 testes rápidos da API e quatro do frontend. `./dev up` e `./dev down` foram conferidos na porta 5187. Após o squash, `./dev up` manteve o contêiner local do PostgreSQL, aplicou `0002_tasks` e deixou API, web, banco e trabalhador saudáveis, com duas limpezas já executadas. A execução no GitHub terminou na primeira tentativa.

A varredura da API registrou seis achados médios, dois baixos e um desprezível. Nenhum alto ou crítico. A web ficou sem achados. A lista de revisores solicitados foi conferida ao sair do rascunho e estava vazia. O autor era a única pessoa com acesso de escrita.

## Continuidade

A etapa 02 segue em andamento. A próxima decisão trata da suspensão comercial e de segurança e do destino das cobranças pendentes (B4 e D2). A v017 permanece inalterada.
