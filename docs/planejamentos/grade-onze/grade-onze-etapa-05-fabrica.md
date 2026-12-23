# Grade Onze · etapa 05 · fábrica de uniformes

22 de dezembro de 2026 · [v017](versoes/v017.md) · [v018](versoes/v018.md) · [v019](versoes/v019.md) · [v020](versoes/v020.md) · [Evidências do PR](https://github.com/caranguejo-mg/grade-onze/pull/29#issuecomment-7975555620)

## Fábrica verificada

Codex, 22/12/2026. O squash [3ac4d8c](https://github.com/caranguejo-mg/grade-onze/commit/3ac4d8cc73a314edbf1ddcbb0617f400468c5a55) preservou a árvore revisada em `2f96db6119c83b93d6009e8aad00b55df980bd01`. Os nove checks obrigatórios e a classificação de escopo passaram. A [ADR 034](https://github.com/caranguejo-mg/grade-onze/blob/3ac4d8cc73a314edbf1ddcbb0617f400468c5a55/docs/decisoes.md#adr-034--agrupamento-de-prs-por-etapa) explica por que adotamos um PR para a etapa toda, com 15 commits para orientar a revisão.

**Etapa 05.** A [aprovação](https://github.com/caranguejo-mg/grade-onze/blob/3ac4d8cc73a314edbf1ddcbb0617f400468c5a55/web/e2e/artwork.spec.ts) distinguiu duas cores na revisão 3 e rejeitou a prova anterior. A [agenda](https://github.com/caranguejo-mg/grade-onze/blob/3ac4d8cc73a314edbf1ddcbb0617f400468c5a55/api/tests/test_capacity_postgres.py) admitiu dez peças por hora e recusou a sobreposição com doze. A [bancada](https://github.com/caranguejo-mg/grade-onze/blob/3ac4d8cc73a314edbf1ddcbb0617f400468c5a55/web/e2e/factory.spec.ts) preservou a peça selecionada diante de uma operação concorrente. Na [compensação](https://github.com/caranguejo-mg/grade-onze/blob/3ac4d8cc73a314edbf1ddcbb0617f400468c5a55/api/tests/test_factory_compensation_postgres.py), a equipe aprovou novamente 14 azuis e 10 brancas. No cenário com 15 azuis e 9 brancas a devolução conjunta preservou o primeiro reembolso.

**Ensaio local.** Na volta à API 0.16.0 a vitrine seguiu disponível com a área do time fechada. A volta à 0.17.0 preservou a reserva, as aprovações, uma ordem com duas peças e um início de corte. Os testes detectaram as mutações da identidade da prova, da capacidade horária e da seleção para corte.

**Provas no GitHub.** Em cada execução passaram 284 testes rápidos da API, 52 do frontend, 149 integrações, 28 testes visuais e 53 jornadas funcionais. Os rápidos da API mediram 61% de cobertura com ramos. O Impeccable examinou 29 estados, com zero antipadrões e um aviso de listras por estado. A recuperação conferiu as artes, os aceites, a bancada, os recebimentos e as devoluções por linha.

| Verificação | Duração | Soma dos runners | Quality | UI | E2E |
| --- | ---: | ---: | ---: | ---: | ---: |
| [PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51220590876) | 210 s | 801 s | 133 s | 122 s | 189 s |
| [Main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51221331202) | 362 s | 1030 s | 141 s | 129 s | 221 s |

O relatório `scripts/ci-timing.jq` mediu 572 s combinados e 1831 s somados nos runners. Esse tempo inclui a validação após o squash. A economia em relação a separar as jornadas depende dos trabalhos que seriam repetidos.

O [registro de riscos da fundação](https://github.com/caranguejo-mg/grade-onze/blob/3ac4d8cc73a314edbf1ddcbb0617f400468c5a55/docs/entrega.md#registro-de-risco-da-fundação) permanece com o mantenedor de plataforma até 05/01/2027 ou antes de expor o serviço, o que ocorrer primeiro.

O [ensaio das imagens](https://github.com/caranguejo-mg/grade-onze/actions/runs/51221331202/job/158214491664) verificou a procedência, o contrato `0.17.0`, a revisão `0030_after_release` e a identidade dos quatro processos. A varredura registrou os seguintes totais.

| Imagem | Críticos | Altos | Médios | Baixos | Insignificantes | Sem classe |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| api | 0 | 0 | 6 | 2 | 1 | 0 |
| web | 0 | 0 | 0 | 0 | 0 | 0 |

| Evidência | Referência |
| --- | --- |
| Manifesto SHA-256 | `2f8aea00346e4a6d7e459579b5cc912c672a92861a28b578e2f9b9a41c52e2c5` |
| API, trabalhador e migração | `ghcr.io/caranguejo-mg/grade-onze-api@sha256:f18b9a2e50e63d67d6ae9937d3c5ed369d0245da6a709f7b35e41a08f015635e` |
| Web | `ghcr.io/caranguejo-mg/grade-onze-web@sha256:03f5d984d90c937a6151f0946ed2dc9019168260ddf55882234cf7ca2135095b` |

[Reprodução e retorno](https://github.com/caranguejo-mg/grade-onze/blob/3ac4d8cc73a314edbf1ddcbb0617f400468c5a55/docs/fabrica.md#retorno-da-etapa-05). O ambiente de desenvolvimento preservou o volume e os preços por loja. Permanecem pendentes a participação humana em T8, a revisão com leitor de tela e impressora reais, o teste no Windows e a homologação com um provedor externo. Dados fictícios e chaves virtuais no ensaio, sem operação financeira real, produção ou piloto.

## Provas de revisão

| Situação | Resultado observado |
| --- | --- |
| [Agenda](https://github.com/caranguejo-mg/grade-onze/blob/3ac4d8cc73a314edbf1ddcbb0617f400468c5a55/api/tests/test_capacity_postgres.py) | Duas reservas sobrepostas disputaram a mesma capacidade. A soma de seis e quatro coube no limite de dez. As reservas adjacentes não competiram. |
| [Arte](https://github.com/caranguejo-mg/grade-onze/blob/3ac4d8cc73a314edbf1ddcbb0617f400468c5a55/web/e2e/artwork.spec.ts) | A prova atrasada da revisão 2 não confirmou a 3. Duas cores com a mesma revisão exigiram conferência própria antes do aceite conjunto. |
| [Ordem](https://github.com/caranguejo-mg/grade-onze/blob/3ac4d8cc73a314edbf1ddcbb0617f400468c5a55/api/tests/test_factory_postgres.py) | Uma publicação preparada antes de emitir a ordem recebeu 412. Uma alteração de patrocinador exigiu confirmar de novo o aproveitamento da camisa. |
| [Compensação](https://github.com/caranguejo-mg/grade-onze/blob/3ac4d8cc73a314edbf1ddcbb0617f400468c5a55/api/tests/test_factory_compensation_postgres.py) | A grade com 14 azuis e 10 brancas voltou à bancada depois do aceite. A grade com 15 azuis e 9 brancas preservou a primeira devolução ao compensar o restante. |
| [Bancada](https://github.com/caranguejo-mg/grade-onze/blob/3ac4d8cc73a314edbf1ddcbb0617f400468c5a55/web/e2e/factory.spec.ts) | A retirada da peça por outra estação não transferiu a confirmação à próxima da fila. |
| [Interface](https://github.com/caranguejo-mg/grade-onze/blob/3ac4d8cc73a314edbf1ddcbb0617f400468c5a55/docs/interface.md#entrega-05--ateliê-e-bancada) | Cinco apontamentos iniciais de espaçamento. Revisamos a ficha da arte, a fila e o histórico, preservando a leitura na largura de 320 px. |

## Custo da integração

Nesta rodada houve um ciclo do PR e um ciclo da main. Foram 572 s nos dois. A referência histórica dos quatro PRs de código de #13 a #16 era de 656 s por par. A variação desta amostra foi de -12,8%. Em #26 o par de execuções durou 494 s. Em #27, 479 s. Em #28, 538 s. A carga de testes e o volume de trabalho variam. A comparação de um único PR não demonstra quanto teria custado dividir as mesmas alterações. O cálculo não soma espera de fila externa nem tempo de implementação.

O PR não publicou artefatos. Na main, os tamanhos abaixo representam armazenamento de artefatos de Actions, separado do registro das imagens. O custo financeiro depende da franquia e do uso da conta e não foi medido.

| Artefato | Bytes | Retenção configurada |
| --- | ---: | --- |
| `release-3ac4d8cc73a314edbf1ddcbb0617f400468c5a55-1` | 293.497 | 7 dias |
| `images-51221331202-1` | 123.810.190 | 1 dia |

## Revisão integrada

A [decisão sobre o agrupamento](versoes/v020.md) foi aplicada a 15 commits em um único PR. A consulta ao GitHub encontrou um mantenedor com permissão de escrita e nenhum pedido de revisão a outra pessoa. O código passou pelo fluxo protegido no modo individual. Conferimos o commit da contribuição, a soma do contrato OpenAPI, os quatro processos do conjunto de imagens e o volume existente do ambiente local. O registro de evidências no PR não alterou a descrição.

Em desenvolvimento, a vitrine da Aurora respondeu com R$ 149,90 e a da Maré com R$ 159,90. As rotas privadas consultadas sem sessão responderam com 401. A próxima entrega é o pós-venda, com expedição, devoluções e conciliação dos saldos.
