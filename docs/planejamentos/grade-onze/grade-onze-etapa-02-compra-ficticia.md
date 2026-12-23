# Grade Onze · etapa 02 · compra fictícia persistida

22 de dezembro de 2026 · [v017](versoes/v017.md) · [v018](versoes/v018.md) · [v019](versoes/v019.md) · [Registro conferido no PR](https://github.com/caranguejo-mg/grade-onze/pull/23#issuecomment-7967772073)

## Compra fictícia verificada em duas lojas

Codex, 22/12/2026. O [PR #23](https://github.com/caranguejo-mg/grade-onze/pull/23) integrou a revisão `f874ea83286e06d4c07452271d3c15d88eec54b5` pelo squash [a43133e](https://github.com/caranguejo-mg/grade-onze/commit/a43133e06eb80f3d5d73720608aab63b840b71e3). A árvore integrada coincide com a do PR. Conferidos Scope, os nove checks e a ausência de conversas pendentes. A revisão ocorreu em modo individual. T8 depende de uma segunda pessoa habilitada.

A [jornada no navegador](https://github.com/caranguejo-mg/grade-onze/blob/a43133e06eb80f3d5d73720608aab63b840b71e3/web/e2e/demo-purchase.spec.ts) confirmou duas camisas M por R$ 299,80 na Aurora e uma G por R$ 159,90 na Maré. A perda da resposta antes ou depois da gravação permitiu recuperar um único pedido em cada loja. A [prova com PostgreSQL](https://github.com/caranguejo-mg/grade-onze/blob/a43133e06eb80f3d5d73720608aab63b840b71e3/api/tests/test_demo_purchases_postgres.py) verificou a repetição concorrente, a mesma chave em lojas distintas e o acesso privado. A recuperação preservou 13 compras, inclusive as que já não aparecem entre as dez mais recentes. O histórico permaneceu acessível após a retirada da oferta.

As duas execuções tiveram escopo completo na primeira tentativa. Em cada revisão passaram 121 testes rápidos da API, seis de frontend, 48 integrações e 28 jornadas distintas, dez visuais e 18 funcionais. Cobertura da suíte rápida da API de 59%. O Impeccable encontrou apenas o aviso sobre listras nos 14 estados analisados. A avaliação com leitor de tela real continua pendente.

| Verificação | Duração | Soma dos runners | Quality | UI | E2E |
| --- | ---: | ---: | ---: | ---: | ---: |
| [PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51168202918) | 150 s | 651 s | 67 s | 133 s | 114 s |
| [Main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51168989966) | 318 s | 835 s | 68 s | 97 s | 139 s |

Segundo `scripts/ci-timing.jq`, foram 468 s de duração combinada e 1486 s somados nos runners. A duração ficou 28,7% abaixo da referência inicial de 656 s dos PRs #13 a #16. Os trabalhos variam e a comparação exclui desenvolvimento, fila inicial, validação separada do título e intervalos entre execuções. O PR não gerou artefatos. A main registrou 123553778 bytes de transporte e 293642 bytes de relatório. Tempos e tamanhos não indicam a cobrança.

O [ensaio das imagens](https://github.com/caranguejo-mg/grade-onze/actions/runs/51168989966/job/158036807558) verificou a procedência, o contrato `0.11.0`, a revisão `0016_demo_purchases` e os quatro processos pelos IDs das imagens. O relatório da API registrou seis achados de severidade média, dois de severidade baixa e um insignificante. A varredura não apontou achados altos ou críticos em nenhuma das duas imagens.

| Evidência | Referência |
| --- | --- |
| Manifesto SHA-256 | `ed90e1d7b33733530de465124de15b4d596c60973531276368471201833fbd32` |
| API, trabalhador e migração | `ghcr.io/caranguejo-mg/grade-onze-api@sha256:c2edd177897453d3b45cf89539c78f04f5ee757d2f13edbaed60e880ebdc8ba6` |
| Web | `ghcr.io/caranguejo-mg/grade-onze-web@sha256:64ddfb0b98790b6d76f3c6cc0d3a0e82a91b15d74de200da0dabd85f44c922a0` |

[Como repetir a compra](https://github.com/caranguejo-mg/grade-onze/blob/a43133e06eb80f3d5d73720608aab63b840b71e3/docs/compra.md). A chave da tentativa pendente vive em memória. Após recarregar a página é preciso consultar o histórico. Nenhuma cobrança, movimentação de estoque, expedição ou promoção a produção.

## Implementação e conferência

A base foi a [moderação entre homônimas](grade-onze-etapa-02-moderacao.md). Os primeiros testes falharam pela ausência do contrato da oferta pública e da regra comercial. A [decisão 031](https://github.com/caranguejo-mg/grade-onze/blob/a43133e06eb80f3d5d73720608aab63b840b71e3/docs/decisoes.md#adr-031--compra-de-teste-por-loja-e-pessoa) descreve a separação entre autorização da loja e registro do pedido. Uma revogação invalida sessões anteriores. Se duas confirmações disputarem a gravação e a oferta sair da vitrine, a repetição pode recuperar o recibo confirmado.

A interrupção do primeiro ensaio removeu a cópia temporária de trabalho. Recuperei os fontes da API e da interface nas imagens locais dos testes. Reconstituí a conferência da restauração, as esperas pela ativação dos controles e os documentos. Reexportei o contrato, gerei o cliente e conferi as capturas antes de atualizar as referências. O teste da Aurora agora espera a ativação dos controles, inclusive na consulta após recarregar.

Em uma cópia isolada, `./dev contract-check` e Oasdiff passaram. Ruff, mypy, Vite+, os sete contratos de arquitetura, as contraprovas e a comparação do inventário passaram. Em `./dev restore-test`, a recuperação local levou três segundos e conferiu preços, referências, isolamento e privilégios. O ensaio completo de `./dev ui-check` passou com as 28 jornadas. A [revisão visual](https://github.com/caranguejo-mg/grade-onze/blob/a43133e06eb80f3d5d73720608aab63b840b71e3/docs/interface.md#compra-de-teste-em-duas-vitrines) inclui o preço, a quantidade e o total visíveis na [confirmação a 320 px](https://github.com/caranguejo-mg/grade-onze/blob/a43133e06eb80f3d5d73720608aab63b840b71e3/web/e2e/visual.spec.ts-snapshots/compra-revisao-320-linux.png).

A [validação do título](https://github.com/caranguejo-mg/grade-onze/actions/runs/51168202532) foi independente. O comentário de evidências não disparou nova execução. O transporte tem ID `17594495939` e o relatório `17593283784`. O SHA-256 do manifesto baixado coincide com o do ensaio. O arquivo de somas coincide com a referência do manifesto.

## Ambiente local

Atualizei o ambiente de desenvolvimento com `./dev up` após a validação da main e conferi a preservação do volume. Banco, API, web, trabalhador e Mailpit ficaram saudáveis. Confirmei a migração 0016, duas autorizações de compra e a ausência de leitura direta de pedidos pelo papel da aplicação. Os pedidos das provas ficaram em bancos de teste descartáveis.

| Vitrine | Preço no contrato local | HTML público | Histórico sem sessão |
| --- | ---: | ---: | ---: |
| [Aurora](http://aurora.localhost:5173/) | R$ 149,90 | 200 | 401 |
| [Maré](http://mare.localhost:5173/) | R$ 159,90 | 200 | 401 |

## Continuidade da etapa 02

A próxima jornada é a publicação do catálogo pelo painel. Conferir antes as permissões de quem publica, a separação entre rascunho e oferta pública, as revisões, a retirada da oferta e a manutenção das condições históricas das compras. Registrar o fechamento do PR #23 no diário do próximo PR da jornada, sem disparar uma contribuição só para atualizar o status.

A etapa 02 permanece em andamento. O carrinho completo e o pagamento pertencem à 03. O software ainda não passou pelo piloto ou pelo aceite.
