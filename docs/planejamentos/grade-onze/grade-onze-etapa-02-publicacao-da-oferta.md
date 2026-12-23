# Grade Onze · etapa 02 · publicação da oferta

22 de dezembro de 2026 · [v017](versoes/v017.md) · [v018](versoes/v018.md) · [v019](versoes/v019.md) · [Evidências públicas do PR](https://github.com/caranguejo-mg/grade-onze/pull/24#issuecomment-7968770638)

## Publicação da oferta verificada

Codex, 22/12/2026. O [PR #24](https://github.com/caranguejo-mg/grade-onze/pull/24) integrou a revisão `cc1e958a2cdb92e4716330748a4f97abf272b362` pelo squash [23f14d5](https://github.com/caranguejo-mg/grade-onze/commit/23f14d57dc02202df45b267f1cf22b9cca820376). A árvore da main corresponde aos três commits revisados. Scope confirmou o escopo completo. Os nove checks obrigatórios passaram e não havia conversa pendente. Revisão técnica em modo individual. A prova de T8 exige uma segunda pessoa habilitada.

Na [edição pelo painel](https://github.com/caranguejo-mg/grade-onze/blob/23f14d57dc02202df45b267f1cf22b9cca820376/web/e2e/catalog.spec.ts), a alteração de preço só chegou à vitrine da Aurora depois da confirmação. A publicação com resposta perdida foi recuperada com a mesma chave, sem reenvio automático ao reconectar. A Maré manteve sua própria oferta. A saída em outra aba removeu o rascunho da tela, inclusive com perda da confirmação.

No [PostgreSQL](https://github.com/caranguejo-mg/grade-onze/blob/23f14d57dc02202df45b267f1cf22b9cca820376/api/tests/test_catalog_postgres.py), a disputa de dois rascunhos sobre a mesma revisão teve uma vencedora. A revogação impediu a consulta do recibo anterior. O ensaio recuperou 14 compras, oito decisões do catálogo, duas ofertas, um rascunho privado e as permissões.

As duas verificações passaram na primeira tentativa. Em cada uma foram 139 testes rápidos da API, oito do frontend, 52 integrações e 32 jornadas distintas, 11 visuais e 21 funcionais. Cobertura da suíte rápida da API de 60%. A revisão humana com leitor de tela continua pendente.

| Verificação | Duração | Soma dos runners | Quality | UI | E2E |
| --- | ---: | ---: | ---: | ---: | ---: |
| [PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51174910691) | 153 s | 696 s | 132 s | 117 s | 129 s |
| [Main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51175670705) | 369 s | 950 s | 71 s | 113 s | 140 s |

Segundo `scripts/ci-timing.jq`, foram 522 s de duração combinada e 1646 s somados nos runners. A duração ficou 20,4% abaixo da referência inicial de 656 s dos PRs #13 a #16. Os trabalhos variam e a comparação exclui desenvolvimento, fila inicial, validação separada do título e intervalos entre execuções. O PR não gerou artefatos. A main registrou 123578626 bytes de transporte e 293465 bytes de relatório. Tempos e tamanhos não indicam a cobrança.

O [ensaio das imagens](https://github.com/caranguejo-mg/grade-onze/actions/runs/51175670705/job/158060309123) verificou a procedência, o contrato `0.12.0`, a revisão `0017_catalog` e os quatro processos pelos IDs das imagens. O relatório da API registrou seis achados de severidade média, dois de severidade baixa e um insignificante. A varredura não apontou achados altos ou críticos em nenhuma das duas imagens.

| Evidência | Referência |
| --- | --- |
| Manifesto SHA-256 | `d1c9dd5eaff033e7db12294f222ed8ba362c35fdfa1140e12a179ad764b5103f` |
| API, trabalhador e migração | `ghcr.io/caranguejo-mg/grade-onze-api@sha256:c8d38b0912d7b72ef7af5b42babb51f37264862f6519d357f15b3aadff50ff28` |
| Web | `ghcr.io/caranguejo-mg/grade-onze-web@sha256:4a026e242da55cb6dfab2238a19408a28c4c96e339795f933b746146ffc7e3fe` |

[Como publicar a oferta da loja](https://github.com/caranguejo-mg/grade-onze/blob/23f14d57dc02202df45b267f1cf22b9cca820376/docs/catalogo.md). O laboratório cobre um modelo existente por loja e não opera vendas ou expedições reais. Sem promoção a produção.

## Escopo da jornada

A base foi a [compra fictícia verificada](grade-onze-etapa-02-compra-ficticia.md). Na Aurora, Lia pode revisar a publicação. Na Maré, Lia só consulta o painel e Rita publica. O [vínculo comercial](https://github.com/caranguejo-mg/grade-onze/blob/23f14d57dc02202df45b267f1cf22b9cca820376/api/migrations/versions/0017_catalog.py) é independente da edição do nome da loja. O [roteiro](https://github.com/caranguejo-mg/grade-onze/blob/23f14d57dc02202df45b267f1cf22b9cca820376/docs/catalogo.md) cobre a alteração, a disputa, a consulta após uma confirmação incerta e o retorno ao preço inicial. A [decisão 032](https://github.com/caranguejo-mg/grade-onze/blob/23f14d57dc02202df45b267f1cf22b9cca820376/docs/decisoes.md#adr-032--rascunho-e-publicação-por-loja) justifica as revisões privada e pública.

## Descobertas dos testes

- As primeiras provas falharam pela ausência de `/api/catalog` e do caso de uso. O teste do contrato detectou também uma colisão com o tipo de ação da equipe. O OpenAPI mantém a enumeração de publicação dentro do comando do catálogo. Oasdiff e a reprodução do cliente gerado passaram.
- Um teste do frontend aceitou um separador invisível. O formulário confere o nome em Unicode e trata o preço como centavos inteiros. Vite+, Ruff, mypy, as sete regras de arquitetura da API e as verificações de dependência do frontend passaram.
- A prova de encerramento entre abas mostrou que uma edição privada continuava visível após a sessão terminar. O painel agora distingue as chaves dos componentes de equipe e catálogo e avisa as abas mesmo sem receber a confirmação da saída. A consulta privada não parte de uma montagem descartada.
- Na [comparação do catálogo](https://github.com/caranguejo-mg/grade-onze/blob/23f14d57dc02202df45b267f1cf22b9cca820376/docs/interface.md#publicação-da-oferta), o detector do Impeccable interpretou o recuo vertical como ausente. A declaração explícita das duas margens internas preservou as imagens aprovadas. Nos 16 estados sobrou o aviso conhecido das listras. A [revisão a 320 px](https://github.com/caranguejo-mg/grade-onze/blob/23f14d57dc02202df45b267f1cf22b9cca820376/web/e2e/visual.spec.ts-snapshots/publicar-320-linux.png) mostra as condições antes e depois de publicar.
- A execução final de `./dev restore-test` incluiu a contraprova da repetição de chave com outro preço diretamente no banco. A recuperação local levou cinco segundos. Em `./dev ui-check`, as 32 jornadas passaram sem divisão da lista.

## Conferência da entrega

A [convenção do título](https://github.com/caranguejo-mg/grade-onze/actions/runs/51174910422) passou em separado. A conferência do registro técnico no PR não iniciou outra execução. O manifesto baixado e o arquivo de somas corresponderam aos valores verificados. Os artefatos de transporte e relatório têm IDs `17596719443` e `17595649571`.

A atualização local por `./dev up` preservou o volume do banco. Os cinco serviços ficaram saudáveis. A revisão 0017 tem duas autorizações comerciais. O papel da API não pode consultar a tabela de decisões diretamente. O catálogo, o histórico de compras e a sessão recusaram a consulta anônima nas duas lojas. Conferimos as duas vitrines sem criar compras ou publicações no banco de desenvolvimento.

[Painel da Aurora](http://aurora.localhost:5173/painel) · [Painel da Maré](http://mare.localhost:5173/painel)

## Continuidade da etapa 02

Segue a expansão para produtos e variantes. A próxima jornada deve permitir cadastrar outra peça sem remover a primeira, manter a identidade de cada oferta por loja e conferir a exibição pública e privada da variação correta. Preservar a compatibilidade da compra e do histórico. A moderação de catálogo também permanece na 02. Registrar o fechamento do PR #24 no diário do próximo PR coerente. Sem piloto, produção ou aceite do software.

### Casos preparados para o próximo teste

A inspeção da [migração 0016](https://github.com/caranguejo-mg/grade-onze/blob/23f14d57dc02202df45b267f1cf22b9cca820376/api/migrations/versions/0016_demo_purchases.py) mostrou que `one_demo_offer` admite uma única oferta ativa por loja. A [0017](https://github.com/caranguejo-mg/grade-onze/blob/23f14d57dc02202df45b267f1cf22b9cca820376/api/migrations/versions/0017_catalog.py) dá a `catalog_items` uma chave primária só por loja, e registra revisões únicas por loja em `catalog_changes`. Os comandos atuais de alteração localizam o rascunho por loja e `lock_catalog` precisa devolver exatamente uma linha. A remoção isolada do índice deixaria leituras e escritas ambíguas.

| Situação a preparar | Evidência a exigir |
| --- | --- |
| Duas peças na Aurora, mesmo SKU também na Maré | Selecionar uma peça, editar o preço e retirar a outra. Conferir separadamente todas as revisões e a Maré. |
| Painel antigo e painel novo abertos | A operação antiga só pode atingir a oferta original. A confirmação de uma peça nunca pode publicar outra, mesmo com números de revisão iguais. |
| Mesmo comando repetido em outra peça | Recusar o uso da mesma chave com outra seleção e manter o recibo inicial. |
| Compra com tamanho não oferecido ou preço desatualizado | Recusar o novo pedido. Permitir consultar o pedido anterior pela seleção original. |
| Restauração com duas peças e duas revisões iguais | Conferir ofertas, variantes, permissões e decisões por identificador. A [comparação da recuperação](https://github.com/caranguejo-mg/grade-onze/blob/23f14d57dc02202df45b267f1cf22b9cca820376/scripts/restore.sh) precisa de ordenação estável até nos empates. |

Estes são casos propostos para a próxima jornada. Não entram nas contagens do PR #24.
