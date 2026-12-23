# Grade Onze · etapa 06 · pós-venda

22 e 23 de dezembro de 2026 · [v017](versoes/v017.md) · [v018](versoes/v018.md) · [v019](versoes/v019.md) · [v020](versoes/v020.md) · [Evidências do PR](https://github.com/caranguejo-mg/grade-onze/pull/30#issuecomment-7977455175)

## Pós-venda verificado

Codex, 22 e 23/12/2026, horário de Brasília. O squash [4ee31c9](https://github.com/caranguejo-mg/grade-onze/commit/4ee31c90f12047344e3389f54056bfd5ff78f399) preservou a árvore revisada em `8679cf9dc24d1671f1bd40cca4532c5a6c1d0b72`. Os nove checks obrigatórios e a classificação de escopo passaram. A [ADR 034](https://github.com/caranguejo-mg/grade-onze/blob/4ee31c90f12047344e3389f54056bfd5ff78f399/docs/decisoes.md#adr-034--agrupamento-de-prs-por-etapa) explica por que adotamos um PR para a etapa toda, com 16 commits iniciais e o [17º commit](https://github.com/caranguejo-mg/grade-onze/commit/8679cf9dc24d1671f1bd40cca4532c5a6c1d0b72) para corrigir os dois casos de teclado.

**Etapa 06.** Na [central](https://github.com/caranguejo-mg/grade-onze/blob/4ee31c90f12047344e3389f54056bfd5ff78f399/api/tests/test_support_postgres.py), duas empresas homônimas receberam o pedido 42. Uma captura tardia repetida resultou em uma devolução. O pedido da outra loja continuou separado. Uma segunda conta não teve acesso. O [teste de expedição](https://github.com/caranguejo-mg/grade-onze/blob/4ee31c90f12047344e3389f54056bfd5ff78f399/web/e2e/fulfillment.spec.ts) distinguiu a entrega tardia da reposição de uma peça do kit. O [extrato](https://github.com/caranguejo-mg/grade-onze/blob/4ee31c90f12047344e3389f54056bfd5ff78f399/api/tests/test_settlements_postgres.py) preservou a revisão do repasse, aceitou duas leituras simultâneas e identificou o frete a devolver após o cancelamento integral.

**Ensaio local.** Na revisão integrada, `sh scripts/t10.sh` verificou A → B → A com Ruff 0.17.8 → 0.17.7 → 0.17.8, clsx 2.1.1 → 2.1.0 → 2.1.1 e OpenAPI 0.18.0 → 0.18.0-t10 → 0.18.0. A loja, sua revisão, o pedido pago e o estoque comprometido coincidiram nas três passagens. O recuo à API 0.17.0 e a volta à 0.18.0 mantiveram disponíveis as duas vitrines e a leitura do pedido com um ajuste pendente. Os históricos de atendimento, expedição e repasses coincidiram. Os testes detectaram as mutações nas regras de verificação por canal independente, revisão da remessa e liberação do saldo.

**Provas no GitHub.** Na [primeira execução](https://github.com/caranguejo-mg/grade-onze/actions/runs/51230748378), 60 das 62 jornadas funcionais passaram. A integração foi bloqueada. Duas provas disparavam Enter antes da liberação do comando. O teste da bancada revelou que uma segunda leitura apagava o aviso. A correção mantém os comandos bloqueados até conferir a revisão. Em repasses, a prova retém a resposta real e exige o bloqueio antes de liberar a próxima decisão. A tabela considera o ciclo do SHA aprovado e o do squash. Em cada um deles passaram 309 testes rápidos da API, 70 do frontend, 165 integrações, 34 testes visuais e 62 jornadas funcionais. Os rápidos da API mediram 62% de cobertura com ramos. O Impeccable examinou 33 estados, com zero antipadrões e um aviso de listras por estado. A recuperação conferiu peças, remessas, atendimento e repasses, com revogação dos acessos temporários.

| Verificação | Duração | Soma dos runners | Quality | UI | E2E |
| --- | ---: | ---: | ---: | ---: | ---: |
| [PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51232620475) | 206 s | 796 s | 72 s | 140 s | 188 s |
| [Main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51233263956) | 354 s | 1106 s | 126 s | 166 s | 213 s |

Pelas marcas de início e fim dos jobs, a tentativa que falhou acrescentou 270 s de duração e 908 s de trabalho de executores. Para o par aprovado, o relatório `scripts/ci-timing.jq` mediu 560 s combinados e 1902 s somados nos runners. Esse tempo inclui a validação após o squash. A economia em relação a separar as jornadas depende dos trabalhos que seriam repetidos.

O [registro de riscos da fundação](https://github.com/caranguejo-mg/grade-onze/blob/4ee31c90f12047344e3389f54056bfd5ff78f399/docs/entrega.md#registro-de-risco-da-fundação) permanece com o mantenedor de plataforma até 05/01/2027 ou antes de expor o serviço, o que ocorrer primeiro.

O [ensaio das imagens](https://github.com/caranguejo-mg/grade-onze/actions/runs/51233263956/job/158254226091) verificou a procedência, o contrato `0.18.0`, a revisão `0034_case_payments` e a identidade dos quatro processos. A varredura registrou os seguintes totais.

| Imagem | Críticos | Altos | Médios | Baixos | Insignificantes | Sem classe |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| api | 0 | 0 | 6 | 2 | 1 | 0 |
| web | 0 | 0 | 0 | 0 | 0 | 0 |

| Evidência | Referência |
| --- | --- |
| Manifesto SHA-256 | `6569e916eae0dc41306c5e589be917238f6c9af2a57daafe9082be82fbe57540` |
| API, trabalhador e migração | `ghcr.io/caranguejo-mg/grade-onze-api@sha256:8d6680dd5d4d7ef7ece3e428748af21b2209acb716b841bf6ca788f441a30579` |
| Web | `ghcr.io/caranguejo-mg/grade-onze-web@sha256:f665f46f2e089c7a203e9119c5349c6e1034314e84fa9ea5848e52821ce2a6bd` |

[Reprodução e retorno](https://github.com/caranguejo-mg/grade-onze/blob/4ee31c90f12047344e3389f54056bfd5ff78f399/docs/pos-venda.md#retorno-da-etapa-06). O ambiente de desenvolvimento preservou o volume e os preços por loja. Permanecem pendentes a participação humana em T8, a revisão com leitor de tela e impressora reais, o teste no Windows e a homologação com um provedor externo. Dados fictícios e chaves virtuais no ensaio, sem operação financeira real, produção ou piloto.

## Provas de revisão

| Situação | Resultado observado |
| --- | --- |
| [Suspensão comercial e incidente](https://github.com/caranguejo-mg/grade-onze/blob/4ee31c90f12047344e3389f54056bfd5ff78f399/api/tests/test_support_postgres.py) | O pedido 42 em duas empresas homônimas permaneceu separado. Repetir o aviso da compra suspensa manteve um único valor a estornar. A responsável abriu a primeira ocorrência do pedido 43 após confirmar a verificação independente. |
| [Entrega incompleta](https://github.com/caranguejo-mg/grade-onze/blob/4ee31c90f12047344e3389f54056bfd5ff78f399/web/e2e/fulfillment.spec.ts) | Uma unidade chegou depois pela mesma remessa. A outra gerou uma reposição identificada. |
| [Ajustes pelo atendimento](https://github.com/caranguejo-mg/grade-onze/blob/4ee31c90f12047344e3389f54056bfd5ff78f399/web/e2e/support.spec.ts) | A resposta perdida não criou outro abatimento. Uma segunda autorização de R$ 30 gerou uma obrigação diferente. |
| [Repasses](https://github.com/caranguejo-mg/grade-onze/blob/4ee31c90f12047344e3389f54056bfd5ff78f399/api/tests/test_settlements_postgres.py) | O extrato distinguiu saldo retido, frete pendente e reversão de um movimento confirmado. |
| [Restauro](https://github.com/caranguejo-mg/grade-onze/blob/4ee31c90f12047344e3389f54056bfd5ff78f399/scripts/restore.sh) | Uma rodada mediu 200,6 ms no pior caso e 9 s de restauro. A última mediu 191,6 ms. Após retomar o banco descartável interrompido na revisão 0003, o restauro levou 3 segundos e cobriu os históricos físicos e financeiros. A sessão de atendimento e as permissões temporárias foram invalidadas. |
| [Bancada após o cancelamento](https://github.com/caranguejo-mg/grade-onze/blob/4ee31c90f12047344e3389f54056bfd5ff78f399/web/e2e/factory.spec.ts) | A primeira CI impediu o avanço. Em três repetições o teste revelou o aviso apagado durante a atualização da campanha. A revisão do pedido participa do bloqueio até o fim da consulta. |

## Custo da integração

O PR exigiu uma correção. A primeira execução falhou após 270 s, com 908 s nos executores. O ciclo aprovado do PR e o da main somam 560 s. Com a tentativa inicial foram 830 s. A referência histórica dos quatro PRs de código de #13 a #16 era de 656 s por par. A variação do par aprovado em relação a essa referência foi de -14,6%. Em #26 o par de execuções durou 494 s. Em #27, 479 s. Em #28, 538 s. Em #29, 572 s. A carga de testes e o volume de trabalho variam. A comparação de um único PR não demonstra quanto teria custado dividir as mesmas alterações. O cálculo não soma espera de fila externa nem tempo de implementação.

O PR não publicou artefatos. Na main, os tamanhos abaixo representam armazenamento de artefatos de Actions, separado do registro das imagens. O custo financeiro depende da franquia e do uso da conta e não foi medido.

| Artefato | Bytes | Retenção configurada |
| --- | ---: | --- |
| `release-4ee31c90f12047344e3389f54056bfd5ff78f399-1` | 293.772 | 7 dias |
| `images-51233263956-1` | 123.905.371 | 1 dia |

## Revisão integrada

A [decisão sobre o agrupamento](versoes/v020.md) foi aplicada a 17 commits em um único PR. A consulta ao GitHub encontrou um mantenedor com permissão de escrita e nenhum pedido de revisão a outra pessoa. O código passou pelo fluxo protegido no modo individual. Conferimos o commit da contribuição, a soma do contrato OpenAPI, os quatro processos do conjunto de imagens e o volume existente do ambiente local. O registro de evidências no PR não alterou a descrição.

Em desenvolvimento, a vitrine da Aurora respondeu com R$ 149,90 e a da Maré com R$ 159,90. As rotas privadas consultadas sem sessão responderam com 401. A etapa 07 trata da operação e da recuperação conjunta das instalações.
