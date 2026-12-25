# Onde o trabalho parou

O [plano](plano.md) acompanha a metodologia. A [fila](../colecao-dotnet.md) ordena as propostas. A [tabela gerada](../titulos-e-capas.md) liga cada obra ao sumário, projeto, animal e fundo. Para o ponto de partida dos 20 títulos, consulte as [provas por obra](livros-2026-12-18.md) e o [registro de reconstruções](../validacao.md). Preserve o histórico. Acrescente aqui apenas mudanças de estado, com a prova ou o próximo teste.

## Ciclo atual

**Fluxo de engenharia · Etapas 2 e 3 verificadas em 25/12/2026.** Protótipo dos capítulos 01 a 03 do Balcão validado fora de `books/` (incluindo `docker compose up --build -d` com rede própria após remoção seletiva de 32 redes órfãs sem `prune` global). Consolidados o [guia de fluxo de engenharia](fluxo-de-engenharia.md), a skill [tucanuvem-engineering](../../.agents/skills/tucanuvem-engineering/SKILL.md), os cinco modelos em `docs/metodologia/engenharia/`, a integração nas skills editoriais e a conferência em `.github/editorial.mjs`. A prova hospedada (Etapa 3) foi concluída em [amsterdan-dev/tucanuvem-lab-balcao](https://github.com/amsterdan-dev/tucanuvem-lab-balcao) (ruleset `30492491`, perfil estudo individual): os 5 ensaios reais passaram (recusa `GH013` no push direto, falha exata e bloqueio no PR #2 `51770846450`, bloqueio por título inválido `51771053773` e liberação por `edited` `51771155060`, PR #3 docs-only `51771352709`, política `strict` e squash final `bfdc243` / tag `balcao-ed1-cap-03` com retomada em clone limpo). O perfil equipe (segunda conta revisora) segue não exercitado; as alterações no acervo `tucanuvem-library` permanecem locais, sem alterações em `books/` e sem push.

**Resma · END · revisão publicada em 24/12/2026.** O [livro](https://tucanuvem.up.railway.app/livros/ia-generativa-em-aplicacoes-asp-net-core-1-edicao-2026-12-24/pt-br/sumario) incorpora a [nova mesa](auditoria-resma-interface.md) e as correções das [11 rodadas de auditoria](auditoria-resma-ciclos.md). O envio por `git push origin main` reuniu [7cbf65e](https://github.com/amsterdan-dev/tucanuvem-library/commit/7cbf65ea5df7df1347db52f8132d6cb40ddf06e6) e [3138338](https://github.com/amsterdan-dev/tucanuvem-library/commit/3138338428d98b497740601e94409dfd289fe674). O [projeto de referência](../../books/csharp/resma/project/README.md) acompanha o livro no GitHub. O leitor permaneceu em `2503e5b`.

A [execução 51707699043](https://github.com/amsterdan-dev/tucanuvem-library/actions/runs/51707699043) selecionou apenas `csharp/resma`. Os 45 testes passaram sem omissões. A Railway recebeu 36 objetos em 474.439 bytes, gravou 38 e indexou 35 páginas alteradas. A versão ativa `7657117995c1c4a645ff3f14cf8c759cea3172ab17398c828e2d698c981116f5` coincidiu com a simulação. A prontidão respondeu 200. Conferimos os hashes das 41 páginas e duas imagens. Sem login, abrimos a estante, o sumário e os capítulos 22, 30, 34 e 38. Verificamos a capa, a captura da mesa e a recarga do [capítulo 30](https://tucanuvem.up.railway.app/livros/ia-generativa-em-aplicacoes-asp-net-core-1-edicao-2026-12-24/pt-br/30-o-atendimento-inteiro-pelo-teclado). A busca abriu o capítulo 40.

**Resma · C · auditoria local em 24/12/2026.** A [auditoria por rodadas](auditoria-resma-ciclos.md) registra 11 rodadas, 33 reconstruções e as correções no livro e no projeto. A última rodada encerrou sem novos achados relevantes. Na mesa, o modelo local não interpretou por completo nenhuma das três conversas do ensaio. Mantivemos o modo manual como padrão na implantação e a conferência pelo atendente. A revisão está local, sem envio nem ativação.

**Resma · C · revisão local da interface em 24/12/2026.** A [reconstrução da mesa de atendimento](auditoria-resma-interface.md) acompanha as duas rodadas, as provas de navegador e a conferência do acervo. A leitura da IA, a revisão e o histórico apresentam informações de atendimento. O capítulo 30 ensina a montar e testar a tela. Esta revisão ficou local. A publicação abaixo corresponde à versão anterior.

**Resma · C · entregue em 24/12/2026.** [IA generativa em aplicações ASP.NET Core](https://tucanuvem.up.railway.app/livros/ia-generativa-em-aplicacoes-asp-net-core-1-edicao-2026-12-24/pt-br/sumario) ocupa a posição 14 após Balcão. A página do [projeto de referência](../../books/csharp/resma/project/README.md) traz a partida manual em Docker. A implantação da aplicação de orçamentos foi um ensaio local. A publicação distribuiu a leitura e a capa na Tucanuvem.

O envio por `git push origin main` instalou primeiro o [leitor 2503e5b](https://github.com/amsterdan-dev/tucanuvem/commit/2503e5be401d2e05f8be55e1b53d047c68ed02de). Durante a transição, a primeira leitura do estado do catálogo retornou 502. A repetição confirmou a revisão e a prontidão 200 antes do envio do [acervo f3b6ee5](https://github.com/amsterdan-dev/tucanuvem-library/commit/f3b6ee5ff7a3f11ebe915a6a8654451329b76f8d). A [execução 51687695156](https://github.com/amsterdan-dev/tucanuvem-library/actions/runs/51687695156) validou apenas `csharp/resma`, passou em 32 testes sem omissões e concluiu a entrega. O operador recebeu 42 objetos, gravou 44 e indexou 41 páginas. A versão ativa `b137d01c97c81f8a784b984dfc216ee2f85eb45d88a41796a820beec516fee9d` coincide com a simulação. Conferidos sem login a estante, o SHA-256 da capa, o sumário de 40 capítulos, as páginas 01, 10, 26, 29 e 40, a recarga do 29 e a busca que abriu o 40. O [parecer](auditoria-resma-projeto-livro.md) identifica as nove reconstruções e suas limitações.

**Resma · B · produção autorizada em 24/12/2026.** O autor aprovou a construção do projeto e do livro em conjunto, capítulo por capítulo, incluindo a conclusão do ciclo sem novas confirmações. Ficha inicial em draft. Preservar o planejamento e conferir a reconstrução independente antes de liberar a entrega.

**Resma · A · planejamento local em 24/12/2026.** O autor aprovou o planejamento de [IA generativa em aplicações ASP.NET Core](../planejamentos/resma/README.md). O [roteiro](../planejamentos/resma/roteiro.md) prevê 40 capítulos em oito partes para construir do zero uma mesa de orçamentos. A [bancada](../planejamentos/resma/bancada.md) mantém a implementação e a entrega em contêineres. Os [ensaios preparatórios](../planejamentos/resma/provas.md) cobrem 40 mensagens, uma busca com EF Core e pgvector e a separação entre SDK e runtime. Bases limpas na abertura, acervo `6185b01` e leitor `37fe7e2`. Sem cadastro, redação ou publicação. Próximo passo, após autorização de escrita, montar o capítulo 01 em pasta vazia e registrar controle, falha e recuperação antes da continuação.

**(34/34) Rastro · C · revisão local.** O [parecer de Rastro](auditoria-rastro-projeto-livro.md) registra as correções, a reconstrução independente de *Sistemas intensivos em dados com ASP.NET Core* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(33/34) Doca · C · revisão local.** O [parecer de Doca](auditoria-doca-projeto-livro.md) registra as correções, a reconstrução independente de *Arquitetura de software com ASP.NET Core* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(32/34) Frota · C · revisão local.** O [parecer de Frota](auditoria-frota-projeto-livro.md) registra as correções, a reconstrução independente de *Kubernetes para aplicações .NET* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(31/34) Travessa · C · revisão local.** O [parecer de Travessa](auditoria-travessa-projeto-livro.md) registra as correções, a reconstrução independente de *Infraestrutura distribuída no meu Linux* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(30/34) Pátio · C · revisão local.** O [parecer de Pátio](auditoria-patio-projeto-livro.md) registra as correções, a reconstrução independente de *Minha primeira VPS em produção* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(29/34) Viagem · C · revisão local.** O [parecer de Viagem](auditoria-viagem-projeto-livro.md) registra as correções, a reconstrução independente de *Sistemas distribuídos e microsserviços com .NET* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(28/34) Legado · C · revisão local.** O [parecer de Legado](auditoria-legado-projeto-livro.md) registra as correções, a reconstrução independente de *Arquitetura evolutiva e modernização de sistemas legados* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(27/34) Condomínio · C · revisão local.** O [parecer de Condomínio](auditoria-condominio-projeto-livro.md) registra as correções, a reconstrução independente de *Aplicações SaaS e Multi-tenancy com ASP.NET Core* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(26/34) Acervo · C · revisão local.** O [parecer de Acervo](auditoria-acervo-projeto-livro.md) registra as correções, a reconstrução independente de *Busca e indexação com OpenSearch* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(25/34) Central · C · revisão local.** O [parecer de Central](auditoria-central-projeto-livro.md) registra as correções, a reconstrução independente de *Comunicação em tempo real com SignalR, WebSockets e SSE* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(24/34) Placar · C · revisão local.** O [parecer de Placar](auditoria-placar-projeto-livro.md) registra as correções, a reconstrução independente de *Redis avançado e sistemas de cache distribuído* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(23/34) Galeria · C · revisão local.** O [parecer de Galeria](auditoria-galeria-projeto-livro.md) registra as correções, a reconstrução independente de *GraphQL com ASP.NET Core* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(22/34) Conector · C · revisão local.** O [parecer de Conector](auditoria-conector-projeto-livro.md) registra as correções, a reconstrução independente de *Design avançado de APIs e integrações públicas* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(21/34) Encontros · C · revisão local.** O [parecer de Encontros](auditoria-mymeetings-projeto-livro.md) registra as correções, a reconstrução independente de *Monólito modular com DDD em C#* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(20/34) Razão · C · revisão local.** O [parecer de Razão](auditoria-razao-projeto-livro.md) registra as correções, a reconstrução independente de *Processamento financeiro e consistência de dados* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(19/34) Ingressos · C · revisão local.** O [parecer de Ingressos](auditoria-ingressos-projeto-livro.md) registra as correções, a reconstrução independente de *CQRS e Event Sourcing com C# e PostgreSQL* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(18/34) Virada · C · revisão local.** O [parecer de Virada](auditoria-virada-projeto-livro.md) registra as correções, a reconstrução independente de *Publicação, CI/CD e infraestrutura de APIs .NET* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(17/34) Vitrine · C · revisão local.** O [parecer de Vitrine](auditoria-vitrine-projeto-livro.md) registra as correções, a reconstrução independente de *Desempenho, observabilidade e operação de APIs* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(16/34) Avisos · C · revisão local.** O [parecer de Avisos](auditoria-avisos-projeto-livro.md) registra as correções, a reconstrução independente de *Integrações, filas e processamento assíncrono* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(15/34) Esteira · C · revisão local.** O [parecer de Esteira](auditoria-esteira-projeto-livro.md) registra as correções, a reconstrução independente de *Programação assíncrona, concorrência e internals do .NET* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(14/34) Oficina · C · revisão local.** O [parecer de Oficina](auditoria-oficina-projeto-livro.md) registra as correções, a reconstrução independente de *DDD aplicado com C#* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(13/34) Balcão · C · revisão local.** O [parecer de Balcão](auditoria-eshop-on-web-projeto-livro.md) registra as correções, a reconstrução independente de *Carrinho, estoque e pedidos com ASP.NET Core* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(12/34) Cofre · C · revisão local.** O [parecer de Cofre](auditoria-cofre-projeto-livro.md) registra as correções, a reconstrução independente de *Segurança de APIs com ASP.NET Core* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(11/34) Arquivo · C · revisão local.** O [parecer de Arquivo](auditoria-arquivo-projeto-livro.md) registra as correções, a reconstrução independente de *Identidade e autorização com ASP.NET Core* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(10/34) Escala · C · revisão local.** O [parecer de Escala](auditoria-escala-projeto-livro.md) registra as correções, a reconstrução independente de *Transações, ACID e concorrência com PostgreSQL e C#* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(9/34) Radar · C · revisão local.** O [parecer de Radar](auditoria-radar-projeto-livro.md) registra as correções, a reconstrução independente de *Processadores, concorrência e paralelismo com C#* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(8/34) Reembolsos · C · revisão local.** O [parecer de Reembolsos](auditoria-reembolsos-projeto-livro.md) registra as correções, a reconstrução independente de *Clean Architecture em ASP.NET Core* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(7/34) Cotador · C · revisão local.** O [parecer de Cotador](auditoria-cotador-projeto-livro.md) registra as correções, a reconstrução independente de *Padrões de projeto para backends em C#* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(6/34) Tarifa · C · revisão local.** O [parecer de Tarifa](auditoria-tarifa-projeto-livro.md) registra as correções, a reconstrução independente de *TDD e refatoração em C#* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(5/34) Expedição · C · revisão local.** O [parecer de Expedição](auditoria-expedicao-projeto-livro.md) registra as correções, a reconstrução independente de *Testes de APIs em .NET* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(4/34) Almoxarifado · C · revisão local.** O [parecer de Almoxarifado](auditoria-almoxarifado-projeto-livro.md) registra as correções, a reconstrução independente de *EF Core e PostgreSQL* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(3/34) Pauta · C · revisão local.** O [parecer de Pauta](auditoria-pauta-projeto-livro.md) registra as correções, a reconstrução independente de *APIs REST com ASP.NET Core* e os limites das provas. Sem envio ao GitHub ou à Railway.

**(2/34) Sonda · C · revisão local.** O [parecer de Sonda](auditoria-sonda-projeto-livro.md) registra as correções, a reconstrução independente de *Redes de computadores e HTTP para quem desenvolve APIs* e os limites das provas. Sem envio ao GitHub ou à Railway.

**Circula · C · auditoria local em 23/12/2026.** O [parecer do projeto e da reconstrução](auditoria-circula-projeto-livro.md) reúne as duas fases técnicas, a reconstrução inicial, a confirmação e a nova prova após ampliar o teste do relógio. A edição local `35ddbc1b6b45` de *C# para Backends* corrige a cronologia dos empréstimos e a importação, reforça os testes HTTP e organiza os exercícios de diagnóstico. O ciclo ficou restrito ao primeiro livro. Nenhum envio ao GitHub ou à Railway nesta auditoria.

**Circula, Sonda e Pátio · entrega autorizada em 23/12/2026.** O autor dispensou a apresentação prévia e autorizou o envio à produção. A [terceira revisão e as duas rodadas independentes](auditoria-circula-sonda-rodada-3.md#reconstrução-para-publicação) acompanham a consolidação de `3b53d2c` e a adoção do prefixo `tucanuvem-` nas 14 skills. O leitor de referência é `1ca9f5f`. A entrega automática confere o leitor, valida as pastas alteradas e registra a ativação no [histórico da Railway no Actions](https://github.com/amsterdan-dev/tucanuvem-library/actions/workflows/entregar.yml). Grade Onze permanece fora do catálogo.

**Circula e Sonda · C · revisão local em 23/12/2026.** O [parecer das duas rodadas](auditoria-circula-sonda.md) registra seis avaliações por projeto, os ajustes nas aulas e as contraprovas. Passaram as 20 etapas do Circula, os 16 testes e a integração com PostgreSQL. No Sonda, passaram os 15 capítulos, nove exercícios de falha e recuperação e a prova de HTTP/3. O leitor passou nos 49 testes da auditoria.

**Envio ao GitHub em 23/12/2026.** A [revisão dos dois títulos](https://github.com/caranguejo-mg/tucanuvem-library/commit/239453bd0e61f3da34bef9677b589b4f2a3ea77e) foi enviada à branch `codex/revisao-acervo`. O ensaio local com o [leitor atualizado](https://github.com/caranguejo-mg/tucanuvem/commit/8c256b63f4d98c3757fcfecb6446936dbf7acc99) passou nos 50 testes e carregou 34 livros. A Railway confirmou o leitor `8c256b6` e respondeu com HTTP 200 na página inicial, em `/health/live` e em `/health/ready`. Esse envio preservou a `main` do acervo e o catálogo anterior. A publicação das duas edições depende de integrar a revisão à `main` do acervo e conferir a execução de `entregar.yml`.

**Grade Onze · produção cancelada em 23/12/2026.** O autor encerrou a redação e decidiu trocar o backend em Python. Esta decisão substitui a instrução de avançar automaticamente até o capítulo 48. A escolha da nova tecnologia e a retomada dependem de novo pedido do autor. O [arquivo preservado no histórico do Git](https://github.com/amsterdan-dev/tucanuvem-library/tree/def128440e9d82a00ecda52ed0ed9d9f3f35dd84/docs/planejamentos/grade-onze) reúne a engenharia v023, a referência [f3c154e](https://github.com/caranguejo-mg/grade-onze/commit/f3c154eccfc90185f6447f68099c81029f7f4c8e), o planejamento editorial v004 e seus históricos. Os capítulos 01 a 12 e as páginas técnicas A a D continuam em rascunho local. O capítulo 13 teve ensaios parciais. O planejamento foi retirado da árvore atual a pedido do autor. A conferência das somas de verificação requer a pasta da revisão histórica. A aprovação da base de software não libera publicação da obra nem vendas reais.

**Grade Onze · B · primeira parte · 23/12/2026.** Os capítulos 01 a 09 ficaram em rascunho. Na revisão do exercício e depois do squash, os 130 arquivos da leitora formaram a mesma árvore. A validação no leitor fixado com a seleção ampliada para Arquitetura passou pelos 46 testes do leitor e pelo laboratório desde a pasta vazia. O registro técnico local (`project/LABORATORIO.md`) acompanha a montagem. Na retomada temos a Aurora na revisão 3 com dois recibos e a Maré na revisão 1. A próxima prova isola o consumo da fila. Manter o trabalho privado. A autorização de redação cobre os 48 capítulos.

**Grade Onze · B · redação contínua · 23/12/2026.** O autor pediu avançar até 48 sem aceite por capítulo. O sumário do rascunho local (`pt-br/Sumário.md`) e o manifesto local (`project/scripts/passos.json`) registram o estado alcançado. Antes de 03, a bancada de 02 passou a fixar Git e jq e a oferecer os dois comandos num caminho temporário. A repetição preservou a ficha em um arquivo binário idêntico ao do Git local. A oficina 03 chegou a 12 testes e distinguiu a proposta vencida de uma etiqueta da outra loja. O limite continua local, com revisão agrupada por parte, ensaios independentes quando as páginas estiverem completas e decisão final do autor antes da publicação.

**Grade Onze · A · planejamento aprovado e amostra local · 23/12/2026.** O autor aprovou a v004 sobre [f3c154e](https://github.com/caranguejo-mg/grade-onze/commit/f3c154eccfc90185f6447f68099c81029f7f4c8e). O sumário local (`pt-br/Sumário.md`) abre os capítulos 01 e 02 de 48, em rascunho. O laboratório local (`project/LABORATORIO.md`) recuperou os nove arquivos a partir de 14 blocos, detectou um limite incorreto na cópia da aula e passou nos sete testes após a correção. A retomada em Docker preservou os dois registros de estudo. A seleção agora contempla Arquitetura. O rascunho ficou fora do catálogo nas duas revisões do leitor ensaiadas. Próxima oficina, a disputa entre duas editoras no capítulo 03. Manter os capítulos 01 a 09 no mesmo conjunto de revisão da primeira parte. A aprovação da obra completa e a publicação permanecem pendentes.

**Grade Onze · A · auditoria local do planejamento · 23/12/2026.** A proposta atual é a v004 para [f3c154e](https://github.com/caranguejo-mg/grade-onze/commit/f3c154eccfc90185f6447f68099c81029f7f4c8e). Conferir `output/livro-grade-onze/auditoria-v004.md`, `planejamento.md`, `montagem.md`, `roteiro.md`, `inventario.md` e `rastreabilidade.md` na área local de planejamento. Três agentes revisaram a v001 e outros três a v003. A v004 incorpora as correções. Aplicar desde a primeira ficha um conjunto por parte compatível, com commits pequenos e verificações por oficina. A simulação de histórico Git e os testes locais dos classificadores de CI passaram. Não houve PR, redação, publicação ou ensaio das aulas. Aguardar a decisão do autor sobre o planejamento. As duas rodadas de reconstrução somente pelas páginas continuam necessárias quando a edição estiver completa.

**Grade Onze · A · plano local em revisão · 23/12/2026.** O autor aprovou [f3c154e](https://github.com/caranguejo-mg/grade-onze/commit/f3c154eccfc90185f6447f68099c81029f7f4c8e) como base do livro e pediu o planejamento. A v023 de engenharia registra a escolha. A proposta editorial v001, em `output/livro-grade-onze/planejamento.md` junto ao planejamento local de engenharia, contém o roteiro de 48 capítulos em oito partes e o mapa de provas. Acervo `ba6c601` e leitor `77e6885` inicialmente limpos. Aguardar a decisão do autor sobre o percurso e a redação. Antes de cadastrar o rascunho de Arquitetura, conferir a seleção e o executor hoje vinculados a `books/csharp` e o leitor fixado no workflow. Sem redação, publicação ou alteração do software nesta etapa.

**Auditoria de Doca e Rastro · 2 de 2 em produção · END.** Em 23/12/2026, conferimos as duas revisões na [Tucanuvem](https://tucanuvem.up.railway.app/). A carga inicial da Railway incluiu as correções do Rastro que ficaram bloqueadas no fluxo antigo. Veja as [provas e a correspondência entre commits](porto.md#conferência-na-railway). Não repita a publicação antiga.

**Manutenção das licenças.** A [revisão dos avisos](../direitos/README.md#endereços-das-licenças) conserva as mesmas 34 obras. Os links de leitura dos registros anteriores apontam para o endereço atual. Datas, serviços e hashes históricos identificam a entrega de cada época.

**Doca e Rastro · END.** Em 20/12/2026, conferimos os [dois estudos do porto](porto.md) no domínio público. O catálogo chegou a 34 edições, 623 páginas e 226 recursos. A busca por animal e por trecho abriu as duas obras. O ciclo autorizado está concluído.

**Montagem sem base pronta · END.** [Tentativas, pareceres e entrega](montagem.md#entrega-em-produção) dos 14 projetos que ainda partiam de um pacote montado. Em 20/12/2026, confirmamos na Tucanuvem a revisão `4d02de9959` com 26 novas páginas. O acervo contém 32 edições, 544 páginas e 204 recursos.

**Atualidade técnica dos 32 livros · END.** [Decisões e guia para 2027](modernidade/README.md) e [provas por obra](modernidade/entrega.md). Confirmamos a última revisão `f32930fb75`, as 518 páginas e os 204 recursos no domínio, com um trecho novo localizado em cada livro. A autorização do lote foi cumprida.

**Pátio e Travessa · revisão em 20/12/2026.** A [reavaliação de primeira VPS e infraestrutura distribuída](vps-2026-12-20.md) é posterior à auditoria dos 32. Os dois livros e os dois pacotes foram alterados. As provas usam laboratórios descartáveis em Docker. O autor autorizou a publicação dos dois livros na Tucanuvem. A revisão não envolve operação em VPS nem mudança de conta.

**Auditoria dos 32 livros e projetos · 32 de 32 · END.** Em 20/12/2026, confirmamos a última entrega no domínio. O [registro por livro](auditoria-32/README.md) contém os commits, as execuções e os pareceres das reconstruções independentes, de Circula a Travessa. A edição final deste lote é `ab86d03`, com o leitor `224f8b0`. A busca pública encontrou os 32 trechos novos. A autorização deste lote foi cumprida. As leituras-piloto humanas de Balcão e Encontros permanecem em aberto.

**Volumes 14 a 24 · 11 de 11 · END.** A autorização de 19/12/2026 foi cumprida. Os onze livros, de Esteira a Legado, estão em produção. As [edições e provas do lote](volumes-14-24.md) registram os commits do leitor e do acervo, as execuções e a conferência no domínio público. Os volumes 12 e 13 já estavam publicados. Aguarde nova definição de escopo do autor para continuar a coleção.

**Tucanuvem · entrega autorizada em 19/12/2026.** O responsável aprovou o endereço usado na Vercel à época, a identificação pública, o contato e as licenças do [inventário](../direitos/README.md). A assinatura editorial é Tucanuvem. Preserve avisos e créditos de terceiros. O registro de marca e a compra de domínio próprio ficam fora da entrega. A entrega da marca foi confirmada na [Vercel](https://github.com/caranguejo-mg/tucanuvem/actions/runs/50525895063) e no [R2](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50526011640).

## Ciclos anteriores

**19 ciclos concluídos em produção.** Veja o [registro dos 19 livros e projetos](ciclos-19.md). O pedido cobre a revisão e a publicação individual dessas obras, começando pelo Reembolsos. Balcão e Encontros já tinham sido entregues e ficaram fora deste lote.

## Como acompanhar cada ciclo

**START → A → B → C → END**. Ao retomar, mudar de etapa ou encerrar, mostre ao autor o nome do trabalho, o último passo comprovado, o próximo passo e se a entrega está local ou em produção. Atualize o bloco “Ciclo atual” e preserve o histórico abaixo. Conclua o ciclo antes de propor o próximo, salvo mudança de prioridade do autor.

Em uma sequência de livros, avise o autor na conversa assim que concluir cada obra. Informe a posição no lote, o nome, o resultado conferido, o link público quando houver e qual obra vem a seguir. Se a sequência já foi autorizada, continue sem aguardar resposta. Respeite os limites de publicação do pedido.

| Passo | Trabalho | Como reconhecer a conclusão |
| --- | --- | --- |
| START · Escopo | Definir a obra ou mudança, o resultado esperado e os limites do pedido | O autor pediu ou aprovou o trabalho e sabemos o que conferir no app |
| A · Diagnóstico ou plano | Em revisões, auditar primeiro o projeto e depois o livro. Em obras novas, planejar as aulas e as provas | Há um roteiro verificável com os problemas ou objetivos e critérios de aceite |
| B · Projeto | Construir ou corrigir a implementação e testar em Docker | Os testes demonstram o comportamento esperado e acusam os defeitos relevantes |
| C · Livro e validação local | Atualizar texto e exercícios, executar a [reconstrução independente](montagem.md#regra-permanente-de-reconstrução) e conferir a edição no leitor | Registrar o parecer das duas rodadas ou a dispensa fundamentada, a revisão pedagógica e os testes locais |
| END · Produção verificada | Fazer commit, enviar, acompanhar a execução do SHA e verificar o resultado no app público | A versão pedida está acessível na Tucanuvem e foi conferida sem login. Registrar commit, execução e link público |

Em livros novos, alterne construção e testes por capítulo. Reserve as duas rodadas independentes para a edição completa antes de fechar C. Em atualizações, verifique o impacto mesmo quando só o projeto mudou. Para mudanças no site, B cobre a implementação e C inclui a validação da interface. Se o pedido limitar o trabalho à auditoria ou à cópia local, indique onde parou e respeite esse limite. Enquanto a publicação ou a conferência pública estiver pendente, mantenha END em aberto. Siga o [ciclo de cada livro](../../AGENTS.md#ciclo-de-cada-livro) e a [conferência da entrega](../../AGENTS.md#7-entrega-e-evidências).

## Escrita e revisão da Tucanuvem

19/12/2026 · **Oito rodadas concluídas localmente.** O [guia de escrita](escrita.md) reúne as decisões para toda a biblioteca, com exemplos e critérios para conferir as passagens. O autor escolheu as sete primeiras e delegou a última. Use as preferências conforme a finalidade do trecho. As letras identificam as versões comparadas naquela rodada.

| Passagem | Escolha | O que preservar |
| --- | --- | --- |
| 1 · Conceito | A | Apresentar o objetivo, explicar a dificuldade e o mecanismo, dar nome ao princípio |
| 2 · Abertura de capítulo | A | Retomar uma conquista, explicar o problema e a decisão que o estudante aprenderá a tomar |
| 3 · Código | B + C | Explicar cada parte relevante e depois acompanhar a execução com dados e resultados |
| 4 · Arquitetura | B + C | Implementações, comparação sob a mesma mudança, consequência observável e condição para rever a escolha |
| 5 · Diagnóstico | B + C | Reprodução controlada, investigação por hipóteses, evidência, recuperação e limites |
| 6 · Exercícios | D | Progredir de ajuda guiada a requisitos com pistas opcionais e desafios autônomos |
| 7 · Analogias | D | Usar conforme a dificuldade, reconectar ao projeto e explicar os limites |
| 8 · Transição | D, escolhida pelo agente a pedido do autor | Fechar o aprendizado e combinar experimento e desenho quando esclarecerem o passo seguinte |

**Apresentação da obra.** O autor apontou que o [sumário de Reembolsos](../../books/csharp/reembolsos/pt-br/Sum%C3%A1rio.md) pressupunha a relação entre a corrida e a lista do financeiro e adiantava termos técnicos. A abertura foi reescrita localmente. [Apresente o projeto a quem acaba de conhecê-lo](escrita.md#como-apresentar-o-livro) e construa o vocabulário ao longo da obra. O autor também confirmou [Mermaid em todos os livros](../didatica.md#diagramas-em-mermaid). A revisão `947c33e` do leitor exibiu como código os 11 blocos de Pátio e os 12 de Travessa na conferência local de `renderMarkdown`.

**Prova local.** Com a base `d292c19`, o reconstrutor de Reembolsos conferiu 47 arquivos finais. Em Docker, os testes das versões dos capítulos 3 a 11 passaram. Em duas execuções do mesmo arquivo, a primeira linha voltou como `Registrado` no capítulo 6 e como `Repetido` no 7. O código de saída foi 3 em ambas as versões. Na cópia com a abertura revista, o leitor `947c33e` passou nos 17 testes. A revisão do texto pelos critérios do guia ainda não inclui uma leitura-piloto da nova abertura.

19/12/2026 · **Reembolsos auditado localmente.** O [parecer do projeto e das 13 aulas](reembolsos.md) distingue a abertura local da base `256f067`. Os 63 testes e as quatro provas adicionais passaram no original. As [contraprovas](reembolsos.md#quatro-defeitos-que-os-63-casos-aceitaram) isolaram quatro alterações incorretas que a suíte original aceitava. O argumento vazio no importador produziu uma exceção real. A próxima etapa proposta começa pela [correção do projeto](reembolsos.md#ordem-de-correção), depois o livro. A abertura preexistente foi preservada. Auditoria sem publicação.

## Estudos de caso

19/12/2026 · **Balcão revisado localmente.** O [registro das correções e das provas](balcao.md#correção-local) distingue o projeto da loja construída nas aulas. O sumário tem retomadas após os capítulos 8, 14 e 20. Para revisar as aulas, comece pelos arquivos públicos e preserve a sequência de cinco migrations do estudante. O projeto de referência conserva o histórico próprio.

19/12/2026 · **Balcão publicado.** A [entrega no acervo](../colecao-dotnet.md#estudos-de-caso) inclui a revisão das 25 aulas e o guia editorial de `8dfac42`. Continua pendente a [leitura-piloto](balcao.md#leitura-piloto-pendente) da abertura e das aulas 9, 14 e 19.

19/12/2026 · **Encontros auditado localmente.** O [parecer](encontros.md) separa referência e edição. Na referência, simular a perda da confirmação de uma aprovação já recebida bloqueou a próxima entrega. A versão do estudante completou as duas, mas os sete testes PostgreSQL aceitaram a remoção da proteção contra repetição. O parecer guarda a [contraprova](encontros.md#uma-solução-incorreta-que-ainda-passava), a revisão dos 26 capítulos e três amostras. Nenhuma correção foi aplicada ao projeto ou ao livro nessa rodada.

19/12/2026 · **Encontros em revisão local.** A [correção e as provas](encontros.md#correção-local) partem da auditoria `51d1576`. A referência e as aulas usam bancos diferentes. Para testar uma reentrega, mantenha o ID original e o primeiro recibo, confira o resultado da próxima operação e tente também uma colisão de dados. Não confunda uma decisão repetida com a entrega repetida da decisão.

19/12/2026 · **Encontros publicado.** [Entrega e conferência da revisão `74d0ed4`](../colecao-dotnet.md#estudos-de-caso). A reconstrução da edição em Docker e os testes da referência em Release e Chromium passaram no Actions.

**Próxima ação recomendada.** Fazer a [leitura-piloto do Encontros](encontros.md#leitura-piloto-pendente) com uma pessoa que ainda não conheça o projeto. A leitura-piloto do Balcão também permanece em aberto.

## Entrega de Cofre

18/12/2026 · **Publicação concluída e conferida** para a metodologia e para o volume 13, [Segurança de APIs com ASP.NET Core](../../books/csharp/cofre/pt-br/Sum%C3%A1rio.md). O [projeto](../../books/csharp/cofre/project/README.md) inclui dez etapas e nove oficinas adicionais. Consulte as [provas locais](ensaios.md#prévia-do-cofre). Consulte o [registro de entrega](../colecao-dotnet.md) e a [edição no site](https://tucanuvem.up.railway.app/livros/seguranca-de-apis-com-asp-net-core-1-edicao-2026-12-18/pt-br/sumario). O catálogo ativo `6d4ab80072c05b415012111856c68f82375f86f8b91e48d6c4d0277bb9a0b37d` coincidiu com o cálculo local no momento da publicação.

### Ficha técnica da retomada

- Foram usadas as bases `92e4535` do leitor e `9d3a5af` do acervo nos ensaios. A versão anterior do leitor fixada no acervo era `82fb87d`. O [leitor da entrega](https://github.com/caranguejo-mg/tucanuvem/commit/947c33e0aac03c1632dbc1d6a5761e08ee14ba4e) integra a cena e as verificações editoriais.
- Consulte a situação e o SHA de cada clone antes de alterar. Não reutilize esta autorização para outros volumes.

## Como escolher o procedimento

Comece pelo pedido. Abra os arquivos mesmo que a ferramenta não faça descoberta automática. Os três do site ficam em `books/.agents/skills/<nome>/SKILL.md`. Os demais ficam neste acervo.

| Trabalho | Procedimentos | Saída que outra sessão deve encontrar |
| --- | --- | --- |
| Entender um título em curso | [tucanuvem-book](../../.agents/skills/tucanuvem-book/SKILL.md) | Última prova, restrição vigente e decisão que falta |
| Propor ou planejar | [tucanuvem-plan](../../.agents/skills/tucanuvem-plan/SKILL.md) e [tucanuvem-naming](../../.agents/skills/tucanuvem-naming/SKILL.md) | Promessa, par título e projeto, cena e mapa |
| Planejar e verificar histórico de engenharia (Git, PR, ADR, glossário) | [tucanuvem-engineering](../../.agents/skills/tucanuvem-engineering/SKILL.md) e [guia de fluxo de engenharia](fluxo-de-engenharia.md) | Diff revisável, falha controlada, recuperação, retomada sem conta e limite remoto declarado |
| Transformar uma dúvida em aula | [tucanuvem-research](../../.agents/skills/tucanuvem-research/SKILL.md) e [tucanuvem-writing](../../.agents/skills/tucanuvem-writing/SKILL.md) | Afirmação sustentada, exemplo e variação independente |
| Criar ou atualizar uma obra ou seu projeto | [tucanuvem-audit](../../.agents/skills/tucanuvem-audit/SKILL.md) | [Parecer por obra](montagem.md#parecer-que-libera-a-entrega) com tentativas, comparação, correção e confirmação por novos agentes |
| Ensaiar e revisar | [tucanuvem-project](../../.agents/skills/tucanuvem-project/SKILL.md) e [tucanuvem-review](../../.agents/skills/tucanuvem-review/SKILL.md) | Comando, dados, erro específico e passagem recuperada |
| Criar a identidade | [tucanuvem-cover](../../.agents/skills/tucanuvem-cover/SKILL.md), `tucanuvem-design` e `tucanuvem-motion` | Registro, painel e gesto avaliados em repouso e em ação |
| Separar prévia de publicação | [tucanuvem-publish](../../.agents/skills/tucanuvem-publish/SKILL.md) e `tucanuvem-deploy` | Provas locais ou, se autorizado, SHA e verificação real no destino |

## Decisões que sobrevivem à sessão

| Escolha | Razão e alternativa | Consequência e ocasião para rever |
| --- | --- | --- |
| Assinar novos originais como Tucanuvem | A editora responde pelo conjunto. Nomes pessoais pedem autorização individual | Manter os créditos. Rever por obra em caso de coautoria. A assinatura editorial dos 21 livros foi atualizada em 19/12/2026 |
| Uma aprovação por título, com precedência do limite local | A fila organiza ideias enquanto a encomenda compromete trabalho | Transportar a restrição para a próxima sessão. Rever ao receber autorização específica |
| Estudar sem clone privado | Um leitor público precisa reconstruir o projeto com editor, Bash e Docker | Publicar só recursos revisados. Separar as exceções históricas. Reavaliar dependências a cada edição |
| Capas por espécie e fundo | Um título desenhado na imagem seria ilegível no cartão pequeno | Registrar cor medida e avaliar o conjunto. Revisar se duas silhuetas se confundirem |
| Procedimentos locais em cada repositório | Uma instalação global não acompanha a revisão do projeto | Usar os guias como fonte única e testar descoberta em sessão limpa ao mudar as pastas |
| Separar prévia de publicação | A autorização no catálogo inclui todas as edições e recursos | Validar a cópia. Rever os dois filtros quando formatos novos entrarem no Git |

Ao pausar anote data, edição, autorização, revisões e alterações preexistentes, última etapa comprovada, falha reproduzível, comando seguinte e responsável pela decisão. Ao publicar acrescente SHA, execução e destino conferido na fila. Não substitua provas datadas por expectativas.
