# Grade Onze · etapa 02 · moderação do catálogo e duas lojas

22 de dezembro de 2026 · [v017](versoes/v017.md) · [v018](versoes/v018.md) · [v019](versoes/v019.md) · [v020](versoes/v020.md) · [Evidências do PR](https://github.com/caranguejo-mg/grade-onze/pull/26#issuecomment-7970758312)

## Moderação de ofertas verificada

Codex, 22/12/2026. A integração protegida reuniu a revisão `43bf7ce1a872429fea1441375fa4e4895ffe718d` no [squash aa980bd](https://github.com/caranguejo-mg/grade-onze/commit/aa980bdeb38b71b7b0dea9b002c59239958b7b3b). A árvore resultante coincide com a revisão conferida. Os nove checks obrigatórios e a classificação de escopo passaram.

**Etapa 02.** A [jornada da operadora e da editora](https://github.com/caranguejo-mg/grade-onze/blob/aa980bdeb38b71b7b0dea9b002c59239958b7b3b/web/e2e/listings.ts) reteve a oferta da Aurora sem afetar a Maré. Uma resposta perdida exigiu nova consulta, sem repetir a decisão. A liberação manteve o produto fora da vitrine até a publicação pela editora. A [prova de isolamento](https://github.com/caranguejo-mg/grade-onze/blob/aa980bdeb38b71b7b0dea9b002c59239958b7b3b/api/tests/test_listings_postgres.py) manteve o rascunho privado e o recibo da compra anterior, recusou uma compra com a revisão antiga e deu uma única decisão à disputa concorrente.

**Ensaio de retorno em PostgreSQL descartável.** A API 0.13.0 salvou um rascunho na revisão 0018. A 0.14.0 migrou para 0019 e reteve a oferta com prova de identidade simulada. O rascunho sobreviveu. De volta à API 0.13.0, a tentativa de publicar a mesma oferta recebeu 409 e a vitrine continuou sem a peça. Após repetir o provisionamento, conferimos uma retenção ativa e um único recibo.

**Agrupamento da v020.** Um PR para o restante da etapa, incluindo testes, contrato, telas, recuperação e a [ADR 034](https://github.com/caranguejo-mg/grade-onze/blob/aa980bdeb38b71b7b0dea9b002c59239958b7b3b/docs/decisoes.md#adr-034--agrupamento-de-prs-por-etapa). A revisão maior exige mais cuidado. A decisão reduz as esperas repetidas pela CI e mantém as provas da main.

Ambas as execuções passaram na primeira tentativa. Em cada uma foram 169 testes rápidos da API, 11 do frontend, 59 integrações e 40 casos de navegador, 18 na partição visual e 22 funcionais. Cobertura da suíte rápida da API de 61%. O Impeccable registrou o aviso das listras em cada um dos 21 estados, sem antipadrões. O ensaio de recuperação conferiu 16 compras fictícias, 53 decisões comerciais e três decisões de moderação, sem reaproveitar a liberação pendente.

| Verificação | Duração | Soma dos runners | Quality | UI | E2E |
| --- | ---: | ---: | ---: | ---: | ---: |
| [PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51188644788) | 181 s | 755 s | 111 s | 128 s | 161 s |
| [Main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51189392319) | 313 s | 965 s | 112 s | 131 s | 152 s |

O relatório `scripts/ci-timing.jq` mediu 494 s combinados e 1720 s somados nos runners. Esse tempo inclui a validação após o squash. A economia em relação a separar as jornadas depende dos trabalhos que seriam repetidos.

O [acompanhamento dos nove achados](https://github.com/caranguejo-mg/grade-onze/blob/aa980bdeb38b71b7b0dea9b002c59239958b7b3b/docs/entrega.md#registro-de-risco-da-fundação) permanece com o mantenedor de plataforma até 05/01/2027 ou antes de expor o serviço, o que ocorrer primeiro.

O [ensaio das imagens](https://github.com/caranguejo-mg/grade-onze/actions/runs/51189392319/job/158106916726) verificou a procedência, o contrato `0.14.0`, a revisão `0019_listings` e a identidade dos quatro processos. A varredura registrou os seguintes totais.

| Imagem | Críticos | Altos | Médios | Baixos | Insignificantes | Sem classe |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| api | 0 | 0 | 6 | 2 | 1 | 0 |
| web | 0 | 0 | 0 | 0 | 0 | 0 |

| Evidência | Referência |
| --- | --- |
| Manifesto SHA-256 | `cb0c5df7f78187ad6674eca59ab4ba73ca99b7af7cc32f9c10f26f73e8fe58b7` |
| API, trabalhador e migração | `ghcr.io/caranguejo-mg/grade-onze-api@sha256:82378720f14d498d49bec6f4f7ee0ae1c8416e42447ed3bbad96d1f040e3de4d` |
| Web | `ghcr.io/caranguejo-mg/grade-onze-web@sha256:c95dc74df88819e67c23599ee23e7806826632846b9c2befa70ac0bc6657266e` |

[Reprodução e retorno](https://github.com/caranguejo-mg/grade-onze/blob/aa980bdeb38b71b7b0dea9b002c59239958b7b3b/docs/catalogo.md#como-conferir-a-retenção). O ambiente de desenvolvimento preservou o volume e os preços por loja. Permanecem pendentes a participação humana em T8 e a revisão com leitor de tela real. Dados fictícios e chaves virtuais no ensaio, sem operação financeira real, produção ou piloto.

## O que ficou comprovado na etapa 02

As referências abaixo apontam para os registros anteriores ao agrupamento da v020. Cada relatório permite recuperar a revisão e distinguir os componentes reais do laboratório das simulações.

| Critério | Evidência | Situação observada |
| --- | --- | --- |
| B3 | [Trabalho por loja](grade-onze-etapa-02-b3.md) | A tarefa usa o contexto da loja e recusa a troca indevida |
| B4, D2 e I7 | [Suspensão e migração](grade-onze-etapa-02-b4-d2-i7.md) | A loja suspensa sai da vitrine. A decisão sobre cobrança pendente tem prova de regra. A migração concorrente preserva a revisão anterior no bloqueio |
| Sessão e acesso | [Papéis nas duas lojas](grade-onze-etapa-02-vinculos.md) | Lia edita na Aurora e tem somente leitura na Maré. A navegação por endereço não transporta o rascunho privado |
| Entrada de vendedores | [Pedido](grade-onze-etapa-02-vendedores.md), [contato](grade-onze-etapa-02-contato.md) e [ativação](grade-onze-etapa-02-ativacao.md) | A solicitação fictícia passa por uma caixa de teste, análise local e abertura da vitrine |
| Equipe | [Primeiro acesso](grade-onze-etapa-02-primeiro-acesso.md), [convites](grade-onze-etapa-02-convites-de-equipe.md), [perfis](grade-onze-etapa-02-papeis-da-equipe.md) e [recuperação](grade-onze-etapa-02-recuperacao-de-acesso.md) | O convite e a recuperação pertencem à loja. A credencial de uso único perde a validade após o consumo |
| Gestão | [Chave da titular](grade-onze-etapa-02-chave-da-titular.md) e [painel](grade-onze-etapa-02-gestao-da-equipe.md) | As decisões da titular exigem prova de identidade e preservam o histórico |
| F6 e T4 | [Operadora da plataforma](grade-onze-etapa-02-moderacao.md) | A pessoa confirma o endereço certo entre duas lojas homônimas, mesmo a 320 px e com mudança na ordem |
| Compra anterior à expansão | [Compra fictícia](grade-onze-etapa-02-compra-ficticia.md) | Cada loja registra o próprio preço para o mesmo SKU. A perda da confirmação não duplica a compra |
| Catálogo | [Primeira oferta](grade-onze-etapa-02-publicacao-da-oferta.md) e [outros modelos](grade-onze-etapa-02-camisas-e-tamanhos.md) | A editora mantém o rascunho em privado, publica outro modelo com grade própria e preserva as compras anteriores |
| Moderação de ofertas | Registro de integração desta página | A retenção afeta uma loja e uma camisa. A editora pode corrigir o rascunho durante o bloqueio. A liberação exige nova publicação |

## Limites

As contas, compras e lojas do ensaio são fictícias. Os subdomínios pertencem ao ambiente local. A prova de identidade no navegador usa uma chave virtual. As provas comerciais da etapa 02 não liquidam dinheiro. A operação de venda direta e a conciliação pertencem à etapa 03. A revisão humana com leitor de tela, a participação de outro colaborador em T8, o piloto e o aceite têm comprovações próprias que ainda faltam.

## Custo da integração

Nesta rodada houve um ciclo do PR e um ciclo da main. Foram 494 s nos dois. A referência histórica dos quatro PRs de código de #13 a #16 era de 656 s por par. A variação desta amostra foi de -24,7%. Em #25 o par de execuções durou 459 s. A carga de testes e o volume de trabalho variam. A comparação de um único PR não demonstra quanto teria custado dividir as mesmas alterações. O cálculo não soma espera de fila externa nem tempo de implementação.

O PR não publicou artefatos. Na main, os tamanhos abaixo representam armazenamento de artefatos de Actions, separado do registro das imagens. O custo financeiro depende da franquia e do uso da conta e não foi medido.

| Artefato | Bytes | Retenção configurada |
| --- | ---: | --- |
| `images-51189392319-1` | 123.608.608 | 1 dia |
| `release-aa980bdeb38b71b7b0dea9b002c59239958b7b3b-1` | 293.555 | 7 dias |

## Revisão integrada

A [decisão sobre o agrupamento](versoes/v020.md) foi aplicada a sete commits em um único PR. A consulta ao GitHub encontrou um mantenedor com permissão de escrita e nenhum pedido de revisão a outra pessoa. O código passou pelo fluxo protegido no modo individual. Conferimos o commit da contribuição, a soma do contrato OpenAPI, os quatro processos do conjunto de imagens e o volume existente do ambiente local. O registro de evidências no PR não alterou a descrição.

Em desenvolvimento, a vitrine da Aurora respondeu com R$ 149,90 e a da Maré com R$ 159,90. As rotas privadas consultadas sem sessão responderam com 401. A próxima entrega é a venda direta com conciliação por vendedor.
