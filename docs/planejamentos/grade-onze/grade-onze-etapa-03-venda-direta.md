# Grade Onze · etapa 03 · venda direta em duas lojas

22 de dezembro de 2026 · [v017](versoes/v017.md) · [v018](versoes/v018.md) · [v019](versoes/v019.md) · [v020](versoes/v020.md) · [Evidências do PR](https://github.com/caranguejo-mg/grade-onze/pull/27#issuecomment-7972651319)

## Venda direta verificada

Codex, 22/12/2026. O squash [18b89d1](https://github.com/caranguejo-mg/grade-onze/commit/18b89d1aebd2ece72cbeedf92c8c2373e9c3a772) preservou a árvore revisada em `8a441901c79fff521db7a9a7399de1ce20b2dee2`. Os nove checks obrigatórios e a classificação de escopo passaram. A [ADR 034](https://github.com/caranguejo-mg/grade-onze/blob/18b89d1aebd2ece72cbeedf92c8c2373e9c3a772/docs/decisoes.md#adr-034--agrupamento-de-prs-por-etapa) explica por que adotamos um PR para a etapa toda, com doze commits para orientar a revisão.

**Etapa 03.** A [prova de navegador](https://github.com/caranguejo-mg/grade-onze/blob/18b89d1aebd2ece72cbeedf92c8c2373e9c3a772/web/e2e/orders.spec.ts) recuperou um pedido da Aurora com duas estampas e confirmou uma compra da Maré em duas abas. A [integração](https://github.com/caranguejo-mg/grade-onze/blob/18b89d1aebd2ece72cbeedf92c8c2373e9c3a772/api/tests/test_direct_orders_postgres.py) manteve uma confirmação por intenção, o cancelamento restrito à unidade da linha escolhida e leituras consistentes de reserva e pagamento. A [conferência financeira](https://github.com/caranguejo-mg/grade-onze/blob/18b89d1aebd2ece72cbeedf92c8c2373e9c3a772/api/tests/test_payments_postgres.py) distinguiu envio, perda de resposta, captura tardia e excedente.

**Ensaio local.** A troca de branches mudou Ruff 0.17.8 → 0.17.7 → 0.17.8, clsx 2.1.1 → 2.1.0 → 2.1.1 e a versão do contrato de cada branch. A revisão, o pedido pago no simulador e o estoque comprometido permaneceram iguais. O fechamento da Aurora conferiu R$ 149,90 sem pendências. No recuo isolado de 0023 para o código da API 0.14.0, o perfil e a vitrine continuaram acessíveis. A API antiga não interpreta as novas vendas. A retomada em 0.15.0 preservou uma única tarefa e registrou uma única captura.

**Provas no GitHub.** Em cada execução passaram 214 testes rápidos da API, 19 do frontend, 99 integrações, 22 testes de interface e 34 jornadas funcionais. A suíte rápida da API registrou 62% de cobertura. O Impeccable examinou 25 estados. A recuperação conferiu os carrinhos, pedidos, cancelamentos, reservas e movimentos, inclusive um estorno sem resposta conclusiva.

| Verificação | Duração | Soma dos runners | Quality | UI | E2E |
| --- | ---: | ---: | ---: | ---: | ---: |
| [PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51201562258) | 189 s | 796 s | 145 s | 137 s | 170 s |
| [Main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51202337112) | 290 s | 890 s | 67 s | 125 s | 165 s |

O relatório `scripts/ci-timing.jq` mediu 479 s combinados e 1686 s somados nos runners. Esse tempo inclui a validação após o squash. A economia em relação a separar as jornadas depende dos trabalhos que seriam repetidos.

O [registro de riscos da fundação](https://github.com/caranguejo-mg/grade-onze/blob/18b89d1aebd2ece72cbeedf92c8c2373e9c3a772/docs/entrega.md#registro-de-risco-da-fundação) permanece com o mantenedor de plataforma até 05/01/2027 ou antes de expor o serviço, o que ocorrer primeiro.

O [ensaio das imagens](https://github.com/caranguejo-mg/grade-onze/actions/runs/51202337112/job/158150530709) verificou a procedência, o contrato `0.15.0`, a revisão `0023_stock` e a identidade dos quatro processos. A varredura registrou os seguintes totais.

| Imagem | Críticos | Altos | Médios | Baixos | Insignificantes | Sem classe |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| api | 0 | 0 | 6 | 2 | 1 | 0 |
| web | 0 | 0 | 0 | 0 | 0 | 0 |

| Evidência | Referência |
| --- | --- |
| Manifesto SHA-256 | `a9eb1cf6622a99b3765b55967fea3eaec85ab7a0502388a0b0d463b1d5d43b0d` |
| API, trabalhador e migração | `ghcr.io/caranguejo-mg/grade-onze-api@sha256:bf828696ed2f80c8cf33f3fe68452cf65fc08c4f9663d22bf323011c26c999ba` |
| Web | `ghcr.io/caranguejo-mg/grade-onze-web@sha256:e67295a5c61ab2b2acf7758a64a4dc446569d996d14f3fb46557e2b85d07b281` |

[Reprodução e retorno](https://github.com/caranguejo-mg/grade-onze/blob/18b89d1aebd2ece72cbeedf92c8c2373e9c3a772/docs/pedidos.md#provas-e-recuperação). O ambiente de desenvolvimento preservou o volume e os preços por loja. Permanecem pendentes a participação humana em T8, a revisão com leitor de tela real, o teste no Windows e a homologação com um provedor externo. Dados fictícios e chaves virtuais no ensaio, sem operação financeira real, produção ou piloto.

## Casos conferidos em 22 de dezembro de 2026

Codex conduziu o ensaio com dados fictícios. A [saída da etapa 02](grade-onze-etapa-02-moderacao-de-catalogo.md) foi o pré-requisito. Cada linha identifica o risco inicial, o resultado exigido e o caminho de reprodução.

| Critério | Situação inicial | Resultado esperado e observado | Evidência |
| --- | --- | --- | --- |
| F4 e D6 | A foto chega fora de ordem ou duas linhas têm o mesmo SKU | Legenda, cor e código coincidem. Editar a segunda estampa preserva ANA 10 na primeira. A Maré impede combinações de estampas incompatíveis | [Navegador](https://github.com/caranguejo-mg/grade-onze/blob/18b89d1aebd2ece72cbeedf92c8c2373e9c3a772/web/e2e/shop.spec.ts) |
| T1 | Cupom vence entre a revisão e o fechamento | O valor maior requer nova confirmação sem gerar uma dívida pelo total divergente | [Limites](https://github.com/caranguejo-mg/grade-onze/blob/18b89d1aebd2ece72cbeedf92c8c2373e9c3a772/api/tests/test_checkout_limits_postgres.py) |
| F2 e T5 | A resposta com o número se perde e a outra aba ainda tem uma consulta vazia | O histórico encontra o vencedor e a resposta antiga não libera uma nova compra | [Duas abas](https://github.com/caranguejo-mg/grade-onze/blob/18b89d1aebd2ece72cbeedf92c8c2373e9c3a772/web/e2e/orders.spec.ts) |
| B1 e D2 | A tentativa pode vencer, ser suspensa ou receber resposta atrasada | Uma tentativa por saldo, um segundo movimento gera excedente. Fila expirada sem envio não aceita captura. A tentativa enviada conserva a obrigação de tratar o recebimento tardio | [Tentativas](https://github.com/caranguejo-mg/grade-onze/blob/18b89d1aebd2ece72cbeedf92c8c2373e9c3a772/api/tests/test_payments_postgres.py) |
| B2 e D1 | Duas operações disputam a mesma peça | O servidor aceita uma vez, preserva a outra linha e diferencia abatimento e cancelamento | [Pedido](https://github.com/caranguejo-mg/grade-onze/blob/18b89d1aebd2ece72cbeedf92c8c2373e9c3a772/api/tests/test_direct_orders_postgres.py) |
| D4 e T6 | Perda da resposta, recusa ou retorno da rede | A operação retoma o ajuste original, sem nova escrita na reconexão e sem recolocar a peça cancelada | [Extrato](https://github.com/caranguejo-mg/grade-onze/blob/18b89d1aebd2ece72cbeedf92c8c2373e9c3a772/web/e2e/orders.spec.ts) |
| Disponibilidade | Duas sessões pedem o último lote simultaneamente | Apenas uma recebe a reserva. A captura respeita a data após esperar pelo bloqueio | [Estoque](https://github.com/caranguejo-mg/grade-onze/blob/18b89d1aebd2ece72cbeedf92c8c2373e9c3a772/api/tests/test_stock_postgres.py) |
| Consistência | Uma captura ocorre entre a leitura da reserva e a do pagamento | A consulta anterior exibe os dois estados anteriores. A consulta seguinte confirma ambos | [Leitura interrompida](https://github.com/caranguejo-mg/grade-onze/blob/18b89d1aebd2ece72cbeedf92c8c2373e9c3a772/api/tests/test_direct_orders_postgres.py) |
| T10 | Lockfiles e contrato mudam com a branch | A → B → A conserva a revisão da loja, o pedido pago, a quantidade comprometida e o valor do extrato | [Troca de branches](https://github.com/caranguejo-mg/grade-onze/blob/18b89d1aebd2ece72cbeedf92c8c2373e9c3a772/scripts/t10.sh) |

## Custo da integração

Nesta rodada houve um ciclo do PR e um ciclo da main. Foram 479 s nos dois. A referência histórica dos quatro PRs de código de #13 a #16 era de 656 s por par. A variação desta amostra foi de -27,0%. Em #26 o par de execuções durou 494 s. A carga de testes e o volume de trabalho variam. A comparação de um único PR não demonstra quanto teria custado dividir as mesmas alterações. O cálculo não soma espera de fila externa nem tempo de implementação.

O PR não publicou artefatos. Na main, os tamanhos abaixo representam armazenamento de artefatos de Actions, separado do registro das imagens. O custo financeiro depende da franquia e do uso da conta e não foi medido.

| Artefato | Bytes | Retenção configurada |
| --- | ---: | --- |
| `images-51202337112-1` | 123.686.787 | 1 dia |
| `release-18b89d1aebd2ece72cbeedf92c8c2373e9c3a772-1` | 293.500 | 7 dias |

## Revisão integrada

A [decisão sobre o agrupamento](versoes/v020.md) foi aplicada a doze commits em um único PR. A consulta ao GitHub encontrou um mantenedor com permissão de escrita e nenhum pedido de revisão a outra pessoa. O código passou pelo fluxo protegido no modo individual. Conferimos o commit da contribuição, a soma do contrato OpenAPI, os quatro processos do conjunto de imagens e o volume existente do ambiente local. O registro de evidências no PR não alterou a descrição.

Em desenvolvimento, a vitrine da Aurora respondeu com R$ 149,90 e a da Maré com R$ 159,90. As rotas privadas consultadas sem sessão responderam com 401. A próxima entrega é a organização de campanhas para times.
