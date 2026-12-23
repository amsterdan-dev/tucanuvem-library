# Grade Onze · etapa 04 · campanhas de uniformes

22 de dezembro de 2026 · [v017](versoes/v017.md) · [v018](versoes/v018.md) · [v019](versoes/v019.md) · [v020](versoes/v020.md) · [Evidências do PR](https://github.com/caranguejo-mg/grade-onze/pull/28#issuecomment-7973965125)

## Campanhas verificadas

Codex, 22/12/2026. O squash [f883348](https://github.com/caranguejo-mg/grade-onze/commit/f88334848acf9710f47eabd40596a0f643f484ad) preservou a árvore revisada em `cec76920ce49bdadb6cea4f3d7a1c69527394927`. Os nove checks obrigatórios e a classificação de escopo passaram. A [ADR 034](https://github.com/caranguejo-mg/grade-onze/blob/f88334848acf9710f47eabd40596a0f643f484ad/docs/decisoes.md#adr-034--agrupamento-de-prs-por-etapa) explica por que adotamos um PR para a etapa toda, com 14 commits para orientar a revisão.

**Etapa 04.** O [elenco](https://github.com/caranguejo-mg/grade-onze/blob/f88334848acf9710f47eabd40596a0f643f484ad/web/e2e/roster.spec.ts) recuperou o conflito da 10 sem apagar a escolha posterior da 11. O [convite](https://github.com/caranguejo-mg/grade-onze/blob/f88334848acf9710f47eabd40596a0f643f484ad/web/e2e/team-access-campaign.spec.ts) confirmou três tamanhos do kit da goleira. A [compra](https://github.com/caranguejo-mg/grade-onze/blob/f88334848acf9710f47eabd40596a0f643f484ad/web/e2e/team-payment.spec.ts) recuperou o pagamento sem repetir a cobrança. Na [disputa de duas atendentes](https://github.com/caranguejo-mg/grade-onze/blob/f88334848acf9710f47eabd40596a0f643f484ad/api/tests/test_team_flow_postgres.py), a primeira cancelou a última branca. A segunda recebeu 409. A grade ficou com 15 azuis e 9 brancas.

**Ensaio local.** O recuo temporário de 0.16.0 para a API 0.15.0 manteve vitrine e pedidos acessíveis. O retorno com as mesmas migrações conservou duas peças, uma inscrição, a revisão da grade e uma captura simulada de R$ 200. Três mutações isoladas no mínimo, no prazo e no cancelamento produziram falhas nos testes correspondentes.

**Provas no GitHub.** Em cada execução passaram 256 testes rápidos da API, 38 do frontend, 130 integrações, 24 testes visuais e 40 jornadas funcionais. Os rápidos da API mediram 61% de cobertura com ramos. O Impeccable examinou 27 estados, com zero antipadrões e um aviso de listras por estado. A recuperação conferiu as campanhas, a numeração, os vínculos, os recebimentos e as devoluções por linha.

| Verificação | Duração | Soma dos runners | Quality | UI | E2E |
| --- | ---: | ---: | ---: | ---: | ---: |
| [PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51210070605) | 185 s | 828 s | 90 s | 165 s | 151 s |
| [Main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51210767722) | 353 s | 1027 s | 108 s | 144 s | 198 s |

O relatório `scripts/ci-timing.jq` mediu 538 s combinados e 1855 s somados nos runners. Esse tempo inclui a validação após o squash. A economia em relação a separar as jornadas depende dos trabalhos que seriam repetidos.

O [registro de riscos da fundação](https://github.com/caranguejo-mg/grade-onze/blob/f88334848acf9710f47eabd40596a0f643f484ad/docs/entrega.md#registro-de-risco-da-fundação) permanece com o mantenedor de plataforma até 05/01/2027 ou antes de expor o serviço, o que ocorrer primeiro.

O [ensaio das imagens](https://github.com/caranguejo-mg/grade-onze/actions/runs/51210767722/job/158179460836) verificou a procedência, o contrato `0.16.0`, a revisão `0026_team_sales` e a identidade dos quatro processos. A varredura registrou os seguintes totais.

| Imagem | Críticos | Altos | Médios | Baixos | Insignificantes | Sem classe |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| api | 0 | 0 | 6 | 2 | 1 | 0 |
| web | 0 | 0 | 0 | 0 | 0 | 0 |

| Evidência | Referência |
| --- | --- |
| Manifesto SHA-256 | `2cd255815f7982086264bc448feeda06bbf3c2458d824bba537df76b7bd804e6` |
| API, trabalhador e migração | `ghcr.io/caranguejo-mg/grade-onze-api@sha256:8f2a78cd9e40537edcd6b2c99b78b4a14295c231e9c29c6237615a589985a4bf` |
| Web | `ghcr.io/caranguejo-mg/grade-onze-web@sha256:a6365d58753acec9b2d69b64488ff9f315782589a56cc3aaad92f57d19c740f8` |

[Reprodução e retorno](https://github.com/caranguejo-mg/grade-onze/blob/f88334848acf9710f47eabd40596a0f643f484ad/docs/campanhas.md#retorno-da-etapa-04). O ambiente de desenvolvimento preservou o volume e os preços por loja. Permanecem pendentes a participação humana em T8, a revisão com leitor de tela real, o teste no Windows e a homologação com um provedor externo. Dados fictícios e chaves virtuais no ensaio, sem operação financeira real, produção ou piloto.

## Provas de revisão

| Situação | Resultado observado |
| --- | --- |
| [Inscrição](https://github.com/caranguejo-mg/grade-onze/blob/f88334848acf9710f47eabd40596a0f643f484ad/api/tests/test_roster_postgres.py) | Duas conexões disputaram a 10. Uma ganhou e a reserva da outra cor manteve uma única inscrição. O recuo da primeira transação permitiu a segunda. |
| [Revisões simultâneas](https://github.com/caranguejo-mg/grade-onze/blob/f88334848acf9710f47eabd40596a0f643f484ad/api/tests/test_campaigns_postgres.py) | Uma resposta combinava escolhas antigas e números novos. A leitura consistente após o commit evitou a falha. O prazo bloqueou novas adesões no instante exato. |
| [Expiração](https://github.com/caranguejo-mg/grade-onze/blob/f88334848acf9710f47eabd40596a0f643f484ad/api/tests/test_campaign_expiration_postgres.py) | A expiração de uma cobrança sem recebimento liberou a 10 na própria transação. A editora não pôde liberar um número com devolução pendente. |
| [Recebimento](https://github.com/caranguejo-mg/grade-onze/blob/f88334848acf9710f47eabd40596a0f643f484ad/api/tests/test_team_sales_postgres.py) | A confirmação pelo conciliador e a repetição pelo navegador produziram uma única revisão. Uma disputa de trava recusou a primeira tentativa sem gravar a captura. |
| [Interface](https://github.com/caranguejo-mg/grade-onze/blob/f88334848acf9710f47eabd40596a0f643f484ad/docs/interface.md#entrega-04--meu-time) | Oito apontamentos iniciais. Ajuste de contraste e remoção da identificação repetida. A leitura móvel ganhou um atalho para escolher o uniforme. |

## Custo da integração

Nesta rodada houve um ciclo do PR e um ciclo da main. Foram 538 s nos dois. A referência histórica dos quatro PRs de código de #13 a #16 era de 656 s por par. A variação desta amostra foi de -18,0%. Em #26 o par de execuções durou 494 s. Em #27, 479 s. A carga de testes e o volume de trabalho variam. A comparação de um único PR não demonstra quanto teria custado dividir as mesmas alterações. O cálculo não soma espera de fila externa nem tempo de implementação.

O PR não publicou artefatos. Na main, os tamanhos abaixo representam armazenamento de artefatos de Actions, separado do registro das imagens. O custo financeiro depende da franquia e do uso da conta e não foi medido.

| Artefato | Bytes | Retenção configurada |
| --- | ---: | --- |
| `images-51210767722-1` | 123.760.906 | 1 dia |
| `release-f88334848acf9710f47eabd40596a0f643f484ad-1` | 293.423 | 7 dias |

## Revisão integrada

A [decisão sobre o agrupamento](versoes/v020.md) foi aplicada a 14 commits em um único PR. A consulta ao GitHub encontrou um mantenedor com permissão de escrita e nenhum pedido de revisão a outra pessoa. O código passou pelo fluxo protegido no modo individual. Conferimos o commit da contribuição, a soma do contrato OpenAPI, os quatro processos do conjunto de imagens e o volume existente do ambiente local. O registro de evidências no PR não alterou a descrição.

Em desenvolvimento, a vitrine da Aurora respondeu com R$ 149,90 e a da Maré com R$ 159,90. As rotas privadas consultadas sem sessão responderam com 401. A próxima entrega é a conferência de arte e capacidade da fábrica.
