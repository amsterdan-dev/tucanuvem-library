# Grade Onze · etapa 02 · consulta protegida da equipe

22 de dezembro de 2026 · [v017](versoes/v017.md) · [v018](versoes/v018.md#economia-de-minutos-no-github-actions) · [v019](versoes/v019.md) · [PR #20](https://github.com/caranguejo-mg/grade-onze/pull/20) · [Roteiro local](https://github.com/caranguejo-mg/grade-onze/blob/141fa613a673fe07a04c87956e38da0c9ff253d5/docs/equipe.md#consultar-a-equipe)

## Entrega

02 · Duas lojas. Consultar a equipe pelo painel com senha atual e chave de acesso da titular. O cadastro da chave e a leitura da lista exigem confirmações distintas. A consulta não autoriza mudanças.

## Critérios

Isolamento por loja, sessão e titularidade vigente. Verificação do usuário exigida pelo autenticador. Resposta limitada à origem, com CSRF, expiração e consumo único. Contrato gerado, teclado, foco em 320 px, descarte dos dados, recuperação do banco e compatibilidade com a API anterior.

## Pré-requisitos

Base `15c9b0f` do [PR #19](https://github.com/caranguejo-mg/grade-onze/pull/19#issuecomment-7963197679), escopo documental conferido após a [prova completa do PR #18](https://github.com/caranguejo-mg/grade-onze/pull/18#issuecomment-7963105967). A revisão em equipe de T8 segue pendente.

## Resultados

Codex, 22/12/2026, dados fictícios em cópia isolada. O teste inicial falhou na ausência de `/api/team-access`. Com a implementação, `./dev unit` passou com 81 testes de API e seis de frontend, incluindo a comparação dos inventários. `./dev restore-test` passou com 39 integrações, I7, dez lojas, três recibos e revogação dos desafios sem perder o contador. A primeira execução local de restauração foi interrompida. O ensaio completo passou em um banco novo.

`./dev contract-check` e oasdiff passaram. O Vite+ conferiu a interface e o Impeccable examinou os 11 estados com avisos de textura. A primeira jornada isolada passou com o autenticador virtual. Após a revisão da aba oculta e da expiração, o comando local perdeu a conexão com o navegador durante a suíte. Conferir a versão final pelo inventário e pelas partições completas de UI e E2E. Exigir também Quality, ensaio das imagens e todos os demais checks protegidos.

## Documentos

README, diário em docs/plano.md, ADR 028, docs/equipe.md, docs/lojas.md, docs/interface.md, OpenAPI 0.8.0, cliente Orval e referência do formulário vazio.

## Riscos e retorno

Apenas desenvolvimento e teste com a central local. Uma chave por vínculo. Para uso real faltam confirmação inicial independente, controle de tentativas, avisos e substituição de fatores. O simulador permanece responsável pelas alterações de acesso. Para recuar, bloquear a consulta, retirar a tela e revogar sessões. Preservar a migração 0013, chaves, contadores e revogações.

- [x] Conferi outra loja, ausência de permissão e repetição.
- [x] Revisei OpenAPI, cliente gerado, cache e erros.
- [x] Conferi telas afetadas, teclado, foco, movimento e Impeccable.
- [x] Registrei limites e evidências com dados fictícios.

## Evidências após o squash

[CI do PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51145094808) com os nove checks obrigatórios e [CI da main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51145711484) concluídas. Revisão técnica em modo individual com um único mantenedor habilitado e zero aprovações independentes. A solicitação a outro responsável de T8 depende de uma equipe elegível. Nenhuma conversa pendente no squash.

| Item | Resultado |
| --- | --- |
| SHA incorporado | `141fa613a673fe07a04c87956e38da0c9ff253d5` |
| Imagens e relatório | [Transporte 17585121482](https://github.com/caranguejo-mg/grade-onze/actions/runs/51145711484/job/157955259572) e [ensaio 17585281320](https://github.com/caranguejo-mg/grade-onze/actions/runs/51145711484/job/157955938812) |
| SHA-256 do manifesto | `b6a8bcb2dd61c67e77f9eeb65d0ce62a502545dc2d35b2971d7424c53560306a` |
| API, trabalhador e migração | `ghcr.io/caranguejo-mg/grade-onze-api@sha256:7588153c64bdda15c23429d0729b37dac2adfbca47c78d56b023514bc62f5d70` |
| Web | `ghcr.io/caranguejo-mg/grade-onze-web@sha256:33b7b315e287546dd755784ebb98745134868e2a8e69a0c234d503b4ec58a293` |
| Contrato e Alembic | `0.8.0` e `0013_team_passkeys` |

Os quatro IDs em execução coincidiram com os IDs de configuração do manifesto das imagens atestadas. A verificação usou o ambiente isolado, sem promover produção.

## Verificação da entrega 02

O PR e a main passaram na primeira tentativa em escopo completo. A classificação Scope foi conferida nas duas execuções. A revisão local de qualidade passou com as contraprovas de ferramentas, limites arquiteturais, documentação e workflows. Após a interrupção local do navegador, o GitHub confirmou os 23 casos da revisão final nas duas execuções.

| Prova | PR | Main |
| --- | ---: | ---: |
| Testes rápidos de API | 81 | 81 |
| Testes de frontend, incluindo inventários | 6 | 6 |
| Integrações PostgreSQL | 39 | 39 |
| Jornadas visuais | 8 | 8 |
| Jornadas funcionais | 15 | 15 |
| Duração da verificação | 131 s | 313 s |
| Soma dos tempos de execução dos runners | 635 s | 862 s |

A lista completa é a união das duas partições sem interseção. A prova de contrato é independente. A restauração conferiu dez lojas, três recibos, a remoção do desafio com a sessão e a preservação do contador. Na main, o ensaio I7 fez seis consultas sem erros enquanto a migração completava em 2,23 s.

Medição por `scripts/ci-timing.jq`. Os 444 s combinados correspondem a 7 min 24 s, 32,3% abaixo da média de 10 min 56 s dos PRs #13 a #16. A última entrega de código, #18, registrou 442 s e 1436 s agregados. Nesta, os runners somaram 1497 s. A amostra tem escopos diferentes e exclui o desenvolvimento, o título, a fila inicial e a espera entre execuções. O PR não gerou artefatos. A main registrou 123514881 bytes de transporte e 293477 bytes de relatório. Esses números não representam um valor faturado.

Na API, seis achados médios, dois baixos e um insignificante. Sem achados altos ou críticos nas imagens. O laboratório habilita a consulta da equipe, sem habilitar alterações de papéis pelo painel ou acesso em produção.

## Continuidade

O [registro do PR](https://github.com/caranguejo-mg/grade-onze/pull/20#issuecomment-7964354044) foi conferido sem disparar outra execução. A [jornada no navegador](https://github.com/caranguejo-mg/grade-onze/blob/141fa613a673fe07a04c87956e38da0c9ff253d5/web/e2e/team-access.spec.ts) testa o cadastro da chave e a confirmação independente para ler os vínculos da loja. O acesso é restrito ao laboratório.

Na etapa 02, vincular a confirmação de cada alteração da equipe à loja, à pessoa, à ação e à versão mostradas. Testar recusa de prévias antigas e de outra loja, concorrência, perda do dispositivo, saída da equipe e revogação de sessões. Só depois prosseguir à moderação de lojas homônimas, F6 e T4. Manter as exigências de reconciliação dos fatores na entrega 07. As decisões seguem a v019.

### Próximas contraprovas

- Reusar a política de confirmação da 0011 na transação do desafio da 0013. Preservar a separação entre consulta, ação e poderes do simulador. Demonstrar a recusa da chamada direta do operador com o papel da API.
- Conferir a ordem de bloqueios. Evitar a promoção concorrente de um bloqueio compartilhado no host. Disputar duas decisões, uma suspensão e uma recuperação de acesso. Revogar as sessões da transferência sem perder o recibo.
- Usar outra loja fictícia no navegador e dois contextos de sessão. Promover e reverter a alteração. Verificar que a sessão revogada perde o acesso e a nova recebe a permissão atual.
- Preservar a prova original do banco e separar os registros adicionais por loja. Conferir a sessão pendente, os contadores, os papéis, a invalidação e as decisões auditáveis ao restaurar.
