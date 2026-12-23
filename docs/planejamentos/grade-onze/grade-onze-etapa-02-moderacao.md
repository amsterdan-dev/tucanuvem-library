# Grade Onze · etapa 02 · suspensão de uma loja entre homônimas

22 de dezembro de 2026 · [v017](versoes/v017.md) · [v018](versoes/v018.md#economia-de-minutos-no-github-actions) · [v019](versoes/v019.md) · [PR #22](https://github.com/caranguejo-mg/grade-onze/pull/22) · [Roteiro local](https://github.com/caranguejo-mg/grade-onze/blob/42e3a316ca5e1a6a0549e938a7a5d729bbae91c6/docs/suspensao.md#moderação-na-central)

## Entrega

02 · Duas lojas. A operadora abre a central com uma identidade própria, distingue duas confecções com o mesmo nome e suspende apenas a loja que confirmou. A decisão grava recibo e revoga as sessões daquela loja na mesma transação.

## Critérios

F6 e T4. Conferir teclado, foco, descrição acessível, cancelamento a 320 px e confirmação a 1280 px com zoom de 400%. Reordenar a fila enquanto o diálogo está aberto. Conferir cada sessão, vitrine e endereço. Rejeitar alteração de escopo ou de loja, troca do motivo, chave errada, confirmação vencida, revisão antiga e reabertura entre consulta e decisão.

## Pré-requisitos

Base `6023861` do [PR #21](https://github.com/caranguejo-mg/grade-onze/pull/21#issuecomment-7965494594), [ensaio das imagens](https://github.com/caranguejo-mg/grade-onze/actions/runs/51153478375/job/157982982445). A revisão em equipe de T8 segue pendente.

## Resultados

Codex, 22/12/2026 em clone descartável e Docker. O primeiro teste de contrato falhou pela ausência da sessão de moderação. Depois da implementação, 104 testes rápidos da API, seis testes web e a comparação do inventário passaram. Oasdiff sem quebra. Orval regenerado e comparado. Ruff, mypy, Vite+, fronteiras de dependência e contraprovas de entrega aprovados.

`./dev restore-test` passou com 44 integrações. Duas decisões concorrentes produziram um único recibo. A revisão identificou o intervalo entre a consulta e a emissão da prova. O servidor agora confere também as revisões exibidas na consulta assinada. A recuperação preservou 13 lojas, os três recibos de edição e a suspensão, descartando a intenção da outra loja.

`./dev ui-check` com 26 jornadas. O primeiro ensaio de ampliação mostrou a necessidade de manter o dispositivo no mesmo contexto e comparar a representação fracionária do zoom. A prova exige 320 px CSS e fator 4 no Chromium. O Impeccable apontou o fundo sem margem interna. Cada seção passou a ter a própria superfície com recuo. A segunda análise manteve apenas 13 avisos sobre as listras da textura. O endereço acompanha a rolagem em janelas baixas. A espera pode ser interrompida sem alegar que a operação foi desfeita. Conferência humana com leitor de tela pendente.

## Documentos

README, diário, suspensão, inventário de interface e ADR 030. Contrato 0.10.0 e cliente gerado.

## Riscos e retorno

Operadora e lojas fictícias só no laboratório. Primeiro cadastro depende da senha local. Abertura para uso real depende de controles de identidade, abuso e recuperação. Se necessário, fechar a central, revogar as permissões e sessões, recuar API e web preservando os recibos e a migração 0015.

- [x] Conferi outra loja, ausência de permissão e repetição das ações aplicáveis.
- [x] Revisei OpenAPI, cliente gerado, cache e erros.
- [x] Conferi teclado, foco, movimento reduzido e Impeccable.
- [x] Registrei limitações, dados fictícios e evidências sem segredos.

## Evidências após o squash

[CI do PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51159809477) com os nove checks obrigatórios e [CI da main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51160544371) concluídas. Revisão técnica em modo individual com um único mantenedor habilitado e zero aprovações independentes. A solicitação a outro responsável de T8 depende de uma equipe elegível. Nenhuma conversa pendente no squash.

| Item | Resultado |
| --- | --- |
| SHA incorporado | `42e3a316ca5e1a6a0549e938a7a5d729bbae91c6` |
| Imagens e relatório | [Transporte 17590382423](https://github.com/caranguejo-mg/grade-onze/actions/runs/51160544371/job/158006691620) e [ensaio 17589963375](https://github.com/caranguejo-mg/grade-onze/actions/runs/51160544371/job/158007514878) |
| SHA-256 do manifesto | `1207852e01f209812c57f47331e2cfb1f549576b46f174a123102d4e1e05e1b4` |
| API, trabalhador e migração | `ghcr.io/caranguejo-mg/grade-onze-api@sha256:68a90983a9f084d913031aa457f084c1f406e5c4666bc05099ffbadce5139e2e` |
| Web | `ghcr.io/caranguejo-mg/grade-onze-web@sha256:7fc5144c5855f33a773d95ca4fcd7d54a02d80cc665fd984bd1009efb21a5e16` |
| Contrato e Alembic | `0.10.0` e `0015_moderation` |

Os quatro IDs em execução coincidiram com os IDs de configuração do manifesto das imagens atestadas. A verificação usou o ambiente isolado, sem promover produção.

## Moderação de lojas homônimas

No PR e na main, Scope classificou a mudança para validação completa, na primeira tentativa. Foram 104 testes rápidos de API, seis de frontend e 44 integrações aprovados em cada revisão. As nove jornadas visuais e as 17 funcionais cobrem o inventário de 26 sem duplicação, com prova de contrato também em separado.

O Chromium confirmou a operadora com autenticador de teste, abriu o diálogo pelo teclado a 320 px, cancelou e repetiu a operação com zoom de 400% sobre uma janela de 1280 px. Mesmo após reordenar a fila, a loja indicada foi suspensa, a sessão dela foi revogada e a homônima permaneceu ativa. A disputa em PostgreSQL gerou um único recibo. Nos dois ensaios de restauração, a suspensão e o recibo sobreviveram à recuperação de 13 lojas com três recibos de edição. O desafio pendente e as sessões da central foram invalidados.

| Execução | Duração | Soma dos tempos dos runners | Quality | UI | E2E |
| --- | ---: | ---: | ---: | ---: | ---: |
| PR | 161 s | 712 s | 104 s | 116 s | 137 s |
| Main | 310 s | 884 s | 102 s | 105 s | 111 s |

Pelo `scripts/ci-timing.jq`, o conjunto somou 471 s de duração e 1596 s agregados nos runners. A duração foi 28,2% menor que a média inicial de 656 s dos PRs #13 a #16. Os escopos variam. A comparação exclui desenvolvimento, validação separada do título, filas iniciais e intervalos entre execuções.

O PR não gerou artefatos. A main registrou 123541670 bytes de transporte e 293534 bytes de relatório. As medidas não indicam cobrança. A varredura da API apontou seis achados médios, dois baixos e um insignificante. Não houve achados altos ou críticos nas imagens verificadas. A central de moderação segue limitada ao laboratório.

## Continuidade

O [registro do PR](https://github.com/caranguejo-mg/grade-onze/pull/22#issuecomment-7966525877) foi conferido sem nova execução no SHA da contribuição. A [jornada F6 e T4](https://github.com/caranguejo-mg/grade-onze/blob/42e3a316ca5e1a6a0549e938a7a5d729bbae91c6/web/e2e/moderation.spec.ts) distingue duas lojas Campo FC. O [diálogo a 320 px](https://github.com/caranguejo-mg/grade-onze/blob/42e3a316ca5e1a6a0549e938a7a5d729bbae91c6/web/e2e/visual.spec.ts-snapshots/moderacao-suspensao-320-linux.png) identifica a loja pelo subdomínio. O teste mede a largura nativa de 1280 px, aplica 400% com [zoom de aba](https://developer.chrome.com/docs/extensions/reference/api/tabs#method-setZoom) e exige 320 px CSS após a ampliação. A referência de [refluxo](https://www.w3.org/WAI/WCAG22/Understanding/reflow.html) orienta a verificação. O zoom foi aplicado por uma [extensão temporária](https://playwright.dev/docs/chrome-extensions) confinada ao perfil do ensaio. O teste não usa imagens reais de clientes. A leitura assistiva por uma pessoa ainda está pendente.

O [teste no banco](https://github.com/caranguejo-mg/grade-onze/blob/42e3a316ca5e1a6a0549e938a7a5d729bbae91c6/api/src/marketplace/modules/platform/tests/test_moderation_postgres.py) cobre a decisão obsoleta ao reabrir a loja, a retirada de escopo e a disputa. A conta da operadora não é a do simulador. A [migração](https://github.com/caranguejo-mg/grade-onze/blob/42e3a316ca5e1a6a0549e938a7a5d729bbae91c6/api/migrations/versions/0015_moderation.py) exige a revisão exibida pela consulta assinada e preserva a revogação de sessões da 0003. A [revisão visual](https://github.com/caranguejo-mg/grade-onze/blob/42e3a316ca5e1a6a0549e938a7a5d729bbae91c6/docs/interface.md#moderação-de-lojas-homônimas) registra o tratamento da espera incerta, do endereço com pouca altura disponível e dos recuos internos.

## Verificação local após a integração

Atualização local em `42e3a31`, com migração `0015_moderation` e preservação do mesmo banco de desenvolvimento. Banco, API, web, trabalhador e Mailpit ficaram saudáveis. As quatro vitrines responderam e os caminhos privados retornaram 401 sem uma sessão. A emissão do desafio foi recusada com 401 na central sem sessão e 404 no host de loja. A operadora possui dois vínculos. A API não recebeu leitura direta de contas ou recibos. A conferência local não suspendeu as duas Campo FC do ambiente de desenvolvimento.

[Central de moderação](http://central.localhost:5173/moderacao) · [Roteiro de teste](https://github.com/caranguejo-mg/grade-onze/blob/42e3a316ca5e1a6a0549e938a7a5d729bbae91c6/docs/suspensao.md#moderação-na-central). Os perfis de teste e as decisões da jornada automática usaram bancos descartáveis.

## Próximos critérios da 02

A próxima prova é confirmar uma compra fictícia mínima nas duas lojas antes de ampliar o catálogo. O pedido deve chegar ao PostgreSQL. Conferir a identidade da compradora, o cálculo a partir dos dados da loja, o isolamento entre endereços, a suspensão, a recuperação e o reenvio sem duplicação. Reservar para a 03 o carrinho completo e a cobrança.

O software continua em desenvolvimento. Sem piloto com pessoas, promoção a produção ou aceite do projeto.
