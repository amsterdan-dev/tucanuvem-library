# Grade Onze · etapa 08 · decisão de aceite

23 de dezembro de 2026 · [PR e resultados](https://github.com/caranguejo-mg/grade-onze/pull/32#issuecomment-7980271740) · [Revisão integrada](https://github.com/caranguejo-mg/grade-onze/commit/805570d3fe62c04def7fb89c89b8b2684c5837ea) · [Planejamento v020](versoes/v020.md)

**A implementação de laboratório está disponível para avaliação do produto.** O parecer cobre as provas técnicas abaixo. Dependem de decisão humana o piloto, o aceite final e qualquer ativação comercial. A redação do livro ficará para depois da aprovação do software.

## Como avaliar agora

1. Abra [Coleções](http://central.localhost:5173/colecoes) no ambiente local. Se ele estiver desligado, execute `./dev up` na raiz do [Grade Onze](referencias/grade-onze/README.md). Use [a gravação de 13 segundos](referencias/grade-onze/docs/demonstracao/colecoes.webm) para comparar o resultado.
2. Busque `ORLA-27`. Confira R$ 149,90 na Aurora e R$ 159,90 na Maré. Abra a segunda loja, compare o guia de medidas e confira a estampa ANA 12. O [roteiro por perfil](https://github.com/caranguejo-mg/grade-onze/blob/805570d3fe62c04def7fb89c89b8b2684c5837ea/docs/piloto.md) mostra as tarefas da compradora, capitã, confecção, suporte e plataforma.
3. Execute `./dev acceptance` com Docker e histórico Git completo para repetir as duas provas em banco separado. O ambiente não exige instalar Node, Python ou PostgreSQL na máquina. Os comprovantes do simulador não representam pagamentos reais.

![As duas lojas na página de Coleções](referencias/grade-onze/web/e2e/visual.spec.ts-snapshots/colecoes-1440-linux.png)

## O que sustenta a decisão

| Etapa | Evidência |
| --- | --- |
| 01 · Fundação | [Docker, contrato e governança](grade-onze-etapa-01-6.md) |
| 02 · Duas lojas | [Perfis, vitrines e compra fictícia](grade-onze-etapa-02-compra-ficticia.md) |
| 03 · Venda direta | [Reserva e pagamento](grade-onze-etapa-03-venda-direta.md) |
| 04 · Campanhas | [Grade, número e mínimo](grade-onze-etapa-04-campanhas.md) |
| 05 · Fábrica | [Revisões de arte, materiais e peças](grade-onze-etapa-05-fabrica.md) |
| 06 · Pós-venda | [Expedição, atendimento e repasses](grade-onze-etapa-06-pos-venda.md) |
| 07 · Operação | [Carga, restauração e reversão](grade-onze-etapa-07-operacao.md) |
| 08 · Aceite técnico | [Matriz de critérios, decisões e recuperação](https://github.com/caranguejo-mg/grade-onze/blob/805570d3fe62c04def7fb89c89b8b2684c5837ea/docs/aceite.md) |

## Aceite técnico verificado

Codex, 23/12/2026, horário de Brasília. O squash [805570d](https://github.com/caranguejo-mg/grade-onze/commit/805570d3fe62c04def7fb89c89b8b2684c5837ea) preservou a árvore da revisão `aa2ac718661be262e87ff32cfbaa498dbdf91137`. Os nove checks obrigatórios e a classificação de escopo passaram. O PR reuniu 11 commits. O repositório está no modo individual, com um mantenedor com escrita e sem aprovação humana independente. A [ADR 034](https://github.com/caranguejo-mg/grade-onze/blob/805570d3fe62c04def7fb89c89b8b2684c5837ea/docs/decisoes.md#adr-034--agrupamento-de-prs-por-etapa) registra o motivo do agrupamento.

**Aceite em laboratório.** A [matriz](https://github.com/caranguejo-mg/grade-onze/blob/805570d3fe62c04def7fb89c89b8b2684c5837ea/docs/aceite.md) detalha os 39 itens e 17 cenários, as evidências anteriores e as pendências. A [gravação](https://github.com/caranguejo-mg/grade-onze/blob/805570d3fe62c04def7fb89c89b8b2684c5837ea/docs/demonstracao/colecoes.webm) mostra a comparação das duas lojas. Confirmamos a retirada de uma oferta e a suspensão da Maré sem interromper a Aurora. A compra avulsa de R$ 159,90 foi capturada uma vez. Os doze kits somaram R$ 2.400,00, com R$ 120,00 da plataforma e R$ 2.280,00 da loja. A troca de patrocinador exigiu nova prova. Depois de 33 peças entregues e de uma queda do cliente, o atendimento recuperou uma reposição e um único repasse simulado de R$ 190,00.

**Recuperação local.** Com 17 lojas e 54 faces de arte, o isolamento levou 20 s, a compra no banco recuperado foi confirmada aos 69 s e o reparo seletivo terminou aos 98 s. A perda simulada foi de 12 minutos no ponto íntegro. Com uma lacuna no WAL ou a arte em falta, o retorno recuou 22 minutos. Sem transporte confirmado, recuou 16 minutos. Ambos os intervalos excedem a meta. O ensaio preservou a venda da Maré durante a recuperação da proposta da Aurora.

**GitHub.** Em cada revisão aprovada passaram 336 testes rápidos da API, 73 do frontend, 173 integrações com PostgreSQL e duas provas de aceite. A cobertura da API foi de 63%, incluindo ramos. Foram 68 jornadas funcionais e 36 provas visuais. O Impeccable apontou zero antipadrões e 35 avisos sobre a costura decorativa. O contrato HTTP é 0.19.0 e a revisão de banco é `0037_refund_day`. Na primeira execução local, T2 encontrou “Loja indisponível” antes de confirmar a prova de arte. O mesmo teste passou três vezes numa instalação separada, sem mudar tempos de espera ou expectativas. A causa da indisponibilidade inicial ficou indeterminada. A repetição local das 68 jornadas funcionais também passou em 3,5 minutos.

| Verificação | Duração | Soma dos runners | Quality | UI | E2E |
| --- | ---: | ---: | ---: | ---: | ---: |
| [PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51250521423) | 244 s | 929 s | 102 s | 171 s | 227 s |
| [Main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51251265956) | 344 s | 1061 s | 101 s | 140 s | 204 s |

Os dois ciclos aprovados somaram 588 s de duração e 1990 s de trabalho dos executores. A medição inclui tarefas simultâneas e não determina o valor da fatura.

| Imagem | Críticos | Altos | Médios | Baixos | Insignificantes | Sem classe |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| api | 0 | 0 | 6 | 2 | 1 | 0 |
| web | 0 | 0 | 0 | 0 | 0 | 0 |

O [CD do squash](https://github.com/caranguejo-mg/grade-onze/actions/runs/51251265956/job/158313246250) conferiu o contrato, as atestações e os processos das duas imagens em ambiente efêmero. Os nove achados da API coincidem com os da etapa 06 em componente, versão instalada, identificador e gravidade. O registro do [risco residual](https://github.com/caranguejo-mg/grade-onze/blob/805570d3fe62c04def7fb89c89b8b2684c5837ea/docs/entrega.md#registro-de-risco-da-fundação) fica com o mantenedor de plataforma até 5 de janeiro de 2027 ou antes de qualquer exposição externa, o que ocorrer primeiro.

| Evidência | Referência |
| --- | --- |
| Manifesto SHA-256 | `2dedb326f2ed0693fa255e27f0c6a68bbd36be9379d2cbd238c3e3e699eae87c` |
| API, trabalhador e migração | `ghcr.io/caranguejo-mg/grade-onze-api@sha256:a20cab7896a5fd5e8d7d6bf0073cd425285fa85897efce0c0140723e42fe9dd2` |
| Web | `ghcr.io/caranguejo-mg/grade-onze-web@sha256:4b926159e13d421480cc0a8e126aa82c03a8ac8a2ee40b334fe2e17aa4effa4b` |
| OpenAPI SHA-256 | `1f5f4d37dbe25ebb6b88d1650e559a59c1abbda277da4d059bfc39586ca21842` |

**Depois do squash.** A [reversão](https://github.com/caranguejo-mg/grade-onze/blob/805570d3fe62c04def7fb89c89b8b2684c5837ea/docs/reversao.md) usou os digests assinados. O legado sem suporte à mensagem foi barrado. A correção passou em cópia independente. A versão anterior processou uma compra de R$ 149,90 sem duplicar a captura. T10 preservou o pedido, a loja e o estoque nas trocas A → B → A. O volume local foi preservado. A sonda da API e as duas vitrines responderam. A página Coleções exibiu as duas ofertas. Nove arquivos visuais, incluindo o kit e o ícone, tiveram o mesmo SHA-256 no Git e na imagem web assinada. O acesso anônimo às rotas privadas continuou recusado.

Os ensaios usaram dados e provedores fictícios. A guarda externa e o tempo de recuperação real, a revisão em equipe, o uso com leitor de tela e impressora, o piloto com pessoas e a decisão final do produto continuam pendentes. Nenhuma autorização de produção ou cobrança real foi concedida.

## Custo da integração

A duração dos dois ciclos aprovados do PR e da main somou 588 s. A referência histórica dos quatro PRs de código de #13 a #16 era de 656 s por par. A variação do par aprovado em relação a essa referência foi de -10,4%. Em #26 o par de execuções durou 494 s. Em #27, 479 s. Em #28, 538 s. Em #29, 572 s. No #30 foram 560 s no par aprovado, além de 270 s em uma execução anterior. No #31, o par durou 701 s. A carga de testes e o volume de trabalho variam. A comparação de um único PR não demonstra quanto teria custado dividir as mesmas alterações. O cálculo não soma espera de fila externa nem tempo de implementação.

O PR não publicou artefatos. Na main, os tamanhos abaixo representam armazenamento de artefatos de Actions, separado do registro das imagens. O custo financeiro depende da franquia e do uso da conta e não foi medido.

| Artefato | Bytes | Retenção configurada |
| --- | ---: | --- |
| `release-805570d3fe62c04def7fb89c89b8b2684c5837ea-1` | 304.347 | 7 dias |
| `images-51251265956-1` | 124.704.734 | 1 dia |

## Limites do parecer

- O teste de carga da etapa 07 confirmou 45.000 respostas em 1.800,3 s, com dez lojas, 100 sessões e dez mil SKUs. O p95 agregado ficou em 159,04 ms nas consultas de catálogo e 513,72 ms nos pedidos. Houve picos acima da meta. A página conjunta de Coleções entrou na etapa 08, depois da rodada de carga.
- A [simulação mensal](https://github.com/caranguejo-mg/grade-onze/blob/805570d3fe62c04def7fb89c89b8b2684c5837ea/docs/custos.md) usa 200 pedidos fictícios para a plataforma e cem para a Aurora. Os custos médios de R$ 6,80 e R$ 125,00 por pedido são hipóteses. Faltam valores reais de provedores, operação e atendimento.
- A [operação](https://github.com/caranguejo-mg/grade-onze/blob/805570d3fe62c04def7fb89c89b8b2684c5837ea/docs/operacao.md) exige responsável, guarda externa e autorização de retomada. O ensaio de tempo local não cobre a espera humana ou o restauro por uma rede remota. O registro das pendências das imagens está no PR.
- Antes de convidar pessoas, decidir a autorização, os responsáveis, o ambiente e o tratamento dos registros. O plano prevê duas confecções, duas pessoas que organizam times e dois atletas adultos. Para duas campanhas completas, negociar redução de 30% no tempo de conferência, quatro de cinco compradores concluindo sem ajuda no celular, zero divergências críticas e interesse de uma loja em continuar.
- Confirmar com pessoas o uso assistivo em aparelho real e a produção física, inclusive amostras, etiquetas e autorização das marcas. Reunir os resultados para a decisão de aceite. Nenhum contato externo foi feito.

## Ficha de decisão do produto

**Situação inicial em 23/12/2026** · aceite do produto pendente, piloto com pessoas sem autorização e produção desativada. Esta ficha serve para preparar a decisão. Uma autorização de piloto não autoriza cobrança ou publicação.

| A conferir | Responsável pela decisão | Situação |
| --- | --- | --- |
| Escolher o ambiente privado, o protocolo, os perfis adultos, a guarda e o descarte dos registros | Produto e operação | Pendente |
| Validar medidas, revisão da arte, impressão, etiqueta e uso de marca | Confecção | Pendente |
| Aplicar os prazos de revisão das imagens e conferir a restauração externa | Operação | Pendente |
| Confirmar tarifas, custos, suporte e conciliação com prestadores | Financeiro e suporte | Pendente |
| Observar uma pessoa da loja refazer a jornada sem ajuda do desenvolvimento | Produto e confecção | Pendente |
| Aprovar o software ou especificar o que corrigir | Responsável pelo produto | Pendente |

Se o piloto for autorizado, manter somente resultados agregados na cópia privada da ficha. Evitar nomes, imagens de sessão, pedidos, credenciais e contatos. Registrar as tarefas individuais no modelo restrito do roteiro.

| Medida | Campanha 1 | Campanha 2 |
| --- | --- | --- |
| Tempo anterior e atual de conferência em minutos | — | — |
| Redução percentual com tempo anterior positivo | — | — |
| Correções anteriores e atuais | — | — |
| Divergências críticas em aberto | — | — |
| Reposição de uma peça após interrupção feita sem ajuda | — | — |

No conjunto das duas campanhas, registrar quantas das cinco pessoas realizaram as três tarefas pelo celular sem ajuda e quantas confecções aceitaram continuar com as condições apresentadas. Se surgir risco de cobrança dupla, exposição de dados, saldo incorreto, produção indevida ou recuperação insegura, interromper a rodada. Registrar o caso, a função responsável e o resultado da nova prova.

A decisão final deve identificar data, versão, responsável pelo produto, responsável pela operação, restrições aceitas e providências pendentes.

## Imagem do uniforme

A imagem de apresentação foi criada com o gerador de imagens integrado da OpenAI, em modo de geração com referência. A [camisa original do projeto](referencias/grade-onze/web/public/images/aurora-720.webp) orientou o desenho. O [PNG original](referencias/estudo-original.png) ficou preservado. O [WebP de 1536 × 1024](referencias/grade-onze/web/public/images/shop/kit.webp) ilustra o kit e apresenta duas vistas da mesma camisa. [Inventário e validação do fornecedor](https://github.com/caranguejo-mg/grade-onze/blob/805570d3fe62c04def7fb89c89b8b2684c5837ea/docs/materiais.md).

### Instrução final de geração

Create an original wide 3:2 premium studio sports catalogue photograph for the fictional Brazilian football apparel collection Orla 2027. Use the attached close-up as the exact style reference for the cobalt blue shirt, tonal flowing waves woven into the cloth, ivory ribbed trim, coral rising-sun-over-water embroidered shield. Compose a new richly textured overhead flat lay on the same light blue-grey industrial concrete, side sunlight with realistic soft shadows. To the left show a complete blue short sleeve field player's shirt front with the same V neck and crest, casually laid out, entirely visible. Center show the back of a matching blue short sleeve jersey with an ivory athletic number 12, no name. In the right third show matching dark royal blue football shorts with ivory side piping, elastic waistband and small sunrise shield, and exactly one pair of matching ribbed high football socks with a single ivory band folded neatly below the shorts. Tidy football equipment editorial, physically plausible proportions, slight folds, textile detail and generous margins. No people, no watermarks, no lettering besides 12, no other branding, no price labels. Full bleed single professional photograph, no layout or graphics.
