# Coleção de C# e .NET da Tucanuvem

**Decisão do autor em 17 de dezembro de 2026.** Os treze livros de 12 a 24 estão aprovados para a fila editorial, nesta ordem. Use este arquivo para retomar o planejamento. Os três livros de fundamentos formam uma trilha separada, sem ocupar esses números. A fila organiza as propostas. Siga o [ciclo de cada livro](../AGENTS.md#ciclo-de-cada-livro). Pergunte antes de iniciar cada título. Com a aprovação do autor, desenvolva e valide localmente, depois publique e confira a entrega, salvo orientação expressa para aguardar.

## IA aplicada

**Resma · 1ª edição de 24/12/2026.** [IA generativa em aplicações ASP.NET Core](planejamentos/resma/README.md) acompanha uma mesa de orçamentos da primeira mensagem à aprovação humana. O [roteiro de 40 capítulos](planejamentos/resma/roteiro.md) inclui desenvolvimento, modelos, testes e implantação em Docker. Proposta independente da numeração anterior. [Sumário](../books/csharp/resma/pt-br/Sum%C3%A1rio.md) e [projeto de referência](../books/csharp/resma/project/README.md).

## Estudos do porto

[Arquitetura de software com ASP.NET Core](../books/csharp/doca/pt-br/Sum%C3%A1rio.md) · Doca.

[Sistemas intensivos em dados com ASP.NET Core](../books/csharp/rastro/pt-br/Sum%C3%A1rio.md) · Rastro.

O [registro das provas](metodologia/porto.md) acompanha as duas obras complementares, fora da numeração das fases anteriores.

## Como retomar

1. Consulte o pedido mais recente, o [padrão editorial](didatica.md), o [inventário de títulos e projetos](titulos-e-capas.md), o [modelo de capas](capas/README.md) e o catálogo real. Confirme pasta, título, edição e projeto antes de criar algo. Atualize a situação aqui ao iniciar, concluir localmente ou publicar um livro. Registre o caminho e a evidência da entrega quando disponíveis.
2. **Volumes 1 a 11.** Em ordem de criação temos Pauta, Almoxarifado, Expedição, Arquivo, Tarifa, Cotador, Oficina, Reembolsos, Avisos, Vitrine e Ingressos. Circula é a introdução. Os volumes 12 a 24 também estão publicados. A segunda e a terceira fase abaixo preservam as propostas originais. Para os resultados, consulte os projetos e o [fechamento dos volumes 14 a 24](metodologia/volumes-14-24.md). Balcão (eShopOnWeb) e Encontros (MyMeetings) são estudos de caso à parte. A numeração organiza o trabalho editorial, sem determinar a ordenação do leitor.
3. Defina o conflito inicial, a sequência de decisões e a prova de cada capítulo antes de escrever. Construa e valide uma etapa de cada vez. Cada título tem aplicação independente. Reaproveite ideias das leituras anteriores, sem exigir que o estudante deixe outro projeto ligado. Adote o [roteiro de validação](validacao.md).
4. A referência da primeira série é .NET 10, ASP.NET Core 10 e PostgreSQL 18 quando necessário. Confira suporte, patches e mudanças de comportamento nas fontes oficiais a cada nova edição. Registre os ambientes efetivamente validados. A introdução de uma tecnologia exige uma justificativa e uma prova.

## Revisão dos volumes publicados

19/12/2026 · [Reembolsos](metodologia/reembolsos.md) · Auditoria local de Clean Architecture em ASP.NET Core, com [parecer por capítulo](metodologia/reembolsos.md#revisão-por-capítulo) e [provas adicionais em Docker](metodologia/reembolsos.md#quatro-defeitos-que-os-63-casos-aceitaram). O [acompanhamento dos 19 ciclos](metodologia/ciclos-19.md) registra a revisão e a prova em produção.

## Estudos de caso

19/12/2026 · [Balcão](https://tucanuvem.up.railway.app/livros/do-catalogo-ao-checkout-com-asp-net-core-1-edicao-2026-12-15/pt-br/sumario) · [Entrega `7ad1532`](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50481653488). Os 23 jobs passaram. O publicador ativou o catálogo `f1ee037fafef358c87ac9fa246b165de83864a261e796cf360fb88a2ee3d1868`, enviou 45 objetos e indexou 26 páginas. O hash coincidiu com o recálculo integral da revisão em Docker. No site sem sessão conferi a abertura, os links para os 25 capítulos, o diagrama do 14 e o exercício do 17. Os 21 anexos e três diagramas baixados coincidiram byte a byte com a revisão. [Provas do projeto e do livro](metodologia/balcao.md#correção-local).

19/12/2026 · [Encontros](https://tucanuvem.up.railway.app/livros/mymeetings-arquitetura-de-um-monolito-modular-com-ddd-1-edicao-2026-12-15/pt-br/sumario) · [Entrega `74d0ed4`](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50494160719) após a auditoria `51d1576`. Os 23 jobs passaram. O publicador ativou o catálogo `56442da18f5196c657a606d81f0b1c3cafbc068ae7647adae3158e15caa7e6f6`, enviou 50 objetos, indexou 27 páginas e reaproveitou 20 livros. O recálculo integral das 337 páginas em Docker produziu o mesmo identificador. Sem login, conferi a estante, a abertura e um título novo em cada página, além dos links para os 26 capítulos e as [três retomadas](../books/csharp/mymeetings/pt-br/Sum%C3%A1rio.md#volte-ao-estudo-sem-refazer-os-capítulos-anteriores). Os 16 pacotes alterados e os seis diagramas coincidiram byte a byte com o commit. [Provas do projeto e do livro](metodologia/encontros.md#correção-local).

## Infraestrutura em laboratório

Trilha independente, sem alterar a numeração de 12 a 24. O primeiro volume opera uma máquina inteira e dois projetos. O segundo acompanha o que muda para quem usa a aplicação e para quem precisa recuperar os dados quando uma máquina cai. Os dois funcionam de forma independente.

1. [Minha primeira VPS em produção](../books/csharp/patio/pt-br/Sum%C3%A1rio.md) · [Pátio](../books/csharp/patio/project/README.md). [Edição pública de 18 de dezembro de 2026](https://tucanuvem.up.railway.app/livros/minha-primeira-vps-em-producao-1-edicao-2026-12-18/pt-br/sumario) com dez capítulos e guia de operações. Veja [as provas e os limites](validacao.md).
2. [Infraestrutura distribuída no meu Linux](../books/csharp/travessa/pt-br/Sum%C3%A1rio.md) · [Travessa](../books/csharp/travessa/project/README.md). [Edição pública de 18 de dezembro de 2026](https://tucanuvem.up.railway.app/livros/infraestrutura-distribuida-no-meu-linux-1-edicao-2026-12-18/pt-br/sumario) com doze capítulos. A mesma lista de tarefas atravessa balanceamento, perda de sessão, atualização gradual e troca de primário no PostgreSQL. A bancada Docker e o roteiro de VMs com KVM e QEMU têm [provas e limites distintos](validacao.md).

## Fundamentos depois do Circula

A trilha usa uma feira de livros como cenário comum. Cada projeto funciona sozinho. A ordem acompanha o caminho de uma requisição, o processamento e a alteração do estado compartilhado.

1. **Sonda** · [Redes de computadores e HTTP para quem desenvolve APIs](../books/csharp/sonda/pt-br/Sum%C3%A1rio.md). Publicado em 18 de dezembro de 2026, commit `126e9dc`. [Execução verificada](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50243764021) · [Abrir no leitor](https://tucanuvem.up.railway.app/livros/redes-de-computadores-e-http-para-quem-desenvolve-apis-1-edicao-2026-12-17/pt-br/sumario). Os 15 capítulos acompanham uma requisição do navegador ao servidor e terminam com três incidentes de plantão. O [guia do projeto](../books/csharp/sonda/project/README.md) registra a reconstrução por capítulo, as provas em Docker e os limites de cada experimento.
2. **Radar** · [Processadores, concorrência e paralelismo com C#](../books/csharp/radar/pt-br/Sum%C3%A1rio.md). Publicado em 18 de dezembro de 2026 junto das 16 capas e dos novos títulos de Balcão e Encontros. O commit `d4c8578` foi incluído no [catálogo público `d27b96f`](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50254574359). [Abrir no leitor](https://tucanuvem.up.railway.app/livros/processadores-concorrencia-e-paralelismo-com-c-1-edicao-2026-12-18/pt-br/sumario). As 15 etapas vão da cota de CPU ao plantão de duas escolas. O aluno compara consultas e cálculo, reproduz falhas e impasses e testa filas e políticas de admissão por HTTP. O [guia do projeto](../books/csharp/radar/project/README.md) registra o mapa das 15 etapas, as provas e os limites das medições.
3. **Escala** · [Transações, ACID e concorrência com PostgreSQL e C#](../books/csharp/escala/pt-br/Sum%C3%A1rio.md). [Edição pública de 18 de dezembro de 2026](https://tucanuvem.up.railway.app/livros/transacoes-acid-e-concorrencia-com-postgresql-e-c-1-edicao-2026-12-18/pt-br/sumario). As 15 etapas vão do acesso ao PostgreSQL até duas instâncias de uma API que disputam a última saída da feira. O [guia do projeto](../books/csharp/escala/project/README.md) registra as decisões, os 28 arquivos recuperáveis, a reconstrução, a prova de reinício e a auditoria por HTTP e SQL. Capa com fundo `#17654A`. [Publicação conferida no Actions](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50270210681) no commit `54b2bfb`. As três edições da trilha estão disponíveis para leitura pública.

## Segunda fase · fila aprovada

Os volumes 12 a 17 estão em produção. Os requisitos a seguir documentam o planejamento. Os cadernos de engenharia registram os testes executados e os limites de cada laboratório. Veja a [memória](metodologia/memoria.md).

### 12. Virada — Publicação, CI/CD e infraestrutura de APIs .NET

[Edição pública de 18 de dezembro de 2026](https://tucanuvem.up.railway.app/livros/publicacao-ci-cd-e-infraestrutura-de-apis-net-1-edicao-2026-12-18/pt-br/sumario) · [Sumário e 15 capítulos](../books/csharp/virada/pt-br/Sum%C3%A1rio.md) · [Projeto e recuperação das etapas](../books/csharp/virada/project/README.md) · [Validação](validacao.md). A oficina de bicicletas usa uma API, duas versões atrás de um proxy HTTPS, PostgreSQL e um registro local. A decisão de recuar ou promover é exercitada com carga e conferência de recibos. Capa `#755067`.

**Escopo editorial original.** Uma API de agendamentos recebe solicitações durante uma atualização. Parta dos limites do recuo no Vitrine e do staging dos dois estudos de caso. Cubra Linux, redes, DNS, TLS, Kestrel, cabeçalhos encaminhados, proxy reverso, configuração, segredos, imagens em múltiplos estágios e verificação de dependências. Conduza o artefato por CI, registro, infraestrutura como código, balanceamento, migração compatível, blue-green, canário, feature flags e parada com requisições em andamento.

**Prova.** Entregue uma regressão a parte dos clientes sob carga contínua. Compare o canário com o controle, interrompa a promoção por critérios mensuráveis e reverta automaticamente. Confira no banco os agendamentos aceitos, inclusive os que atravessaram a troca. Ensine primeiro com Docker local. Nuvem e domínio externo são extensões opcionais.

### 13. Cofre — Segurança de APIs com ASP.NET Core

[Sumário](../books/csharp/cofre/pt-br/Sum%C3%A1rio.md) · [Guia e provas](../books/csharp/cofre/project/README.md) · [Edição pública de 18 de dezembro de 2026](https://tucanuvem.up.railway.app/livros/seguranca-de-apis-com-asp-net-core-1-edicao-2026-12-18/pt-br/sumario). Dez capítulos, dez montagens com contraprovas, oficinas e [prévia conferida](metodologia/ensaios.md#prévia-do-cofre). [Leitor `947c33e`](https://github.com/caranguejo-mg/tucanuvem/actions/runs/50426086225) e [acervo `cb06786`](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50426455950). As 23 tarefas passaram, incluindo os 21 projetos. O catálogo ativado recebeu 13 novos objetos. Sumário, capítulos, capa e pacote conferidos sem login no domínio público.

Um serviço de documentos com PostgreSQL e armazenamento de objetos compatível com S3 recebe um upload válido de alguém autenticado. Que riscos permanecem? Modele ameaças, dados e fronteiras de confiança. Use OWASP API Security e ASVS para selecionar verificações de autorização por objeto e campo, validação de entrada e saída, SQL parametrizado, tratamento de conteúdo, proteção contra SSRF, XSS e CSRF, CORS, limites, criptografia, hashing, Data Protection, rotação de segredos e auditoria.

**Prova.** Em ambiente isolado, valide o fluxo permitido e recusas de acesso entre pessoas, alterações de campos protegidos e consumo excessivo de recursos. Confira a ausência de efeitos indevidos em documentos, objetos e registros de auditoria.

### 14. Esteira — Programação assíncrona, concorrência e internals do .NET

[Sumário](../books/csharp/esteira/pt-br/Sum%C3%A1rio.md) · [Projeto e ensaios](../books/csharp/esteira/project/README.md) · [Progresso](metodologia/volumes-14-24.md)

Importe milhões de registros com memória limitada. Explique CLR, alocação e GC, threads, ThreadPool, Tasks, async/await, ValueTask, IAsyncEnumerable, cancelamento, paralelismo, exclusão mútua, SemaphoreSlim, coleções concorrentes, Channels, pressão de produtores e streaming. Investigue bloqueio, corrida e esgotamento de threads com dotnet-counters, dotnet-trace e dotnet-dump.

**Prova.** Reproduza uma degradação sob carga, diferencie espera por I/O, fila de threads e pressão de memória, corrija a causa e repita com os mesmos dados. Compare pico de memória, vazão, latência, cancelamento e integridade das linhas.

### 15. Conector — Design avançado de APIs e integrações públicas

[Sumário](../books/csharp/conector/pt-br/Sum%C3%A1rio.md) · [Projeto e ensaios](../books/csharp/conector/project/README.md) · [Progresso](metodologia/volumes-14-24.md)

Uma plataforma de relatórios atende parceiros que atualizam seus sistemas em épocas diferentes. Desenvolva o contrato primeiro, gere SDKs a partir de OpenAPI, planeje compatibilidade, versionamento, descontinuação, paginação, filtros e ordenação. Modele lotes, falhas parciais, operações longas, progresso, webhooks assinados, repetição, deduplicação, cotas e documentação executável em um portal.

**Prova.** Mantenha dois clientes em linguagens diferentes operacionais durante a mudança. Verifique o significado dos dados além da validade do esquema. Reenvie uma notificação após a perda da resposta e confira os efeitos.

### 16. Condomínio — Aplicações SaaS e Multi-tenancy com ASP.NET Core

[Sumário](../books/csharp/condominio/pt-br/Sum%C3%A1rio.md) · [Projeto e ensaios](../books/csharp/condominio/project/README.md) · [Progresso](metodologia/volumes-14-24.md)

Um SaaS de gestão de pequenas empresas precisa recuperar os dados de uma única organização. Resolva o contexto pela identidade, domínio e rota. Compare banco compartilhado e banco por cliente. Exercite filtros do EF Core, Row-Level Security do PostgreSQL, cache, arquivos, filas, tarefas, permissões, planos, assinaturas, cotas, provisionamento, migrações, exportação e exclusão.

**Prova.** Sob uso simultâneo, confira isolamento em cada camada e restaure uma organização. Compare os dados, acesso e disponibilidade das vizinhas antes e depois.

### 17. Viagem — Sistemas distribuídos e microsserviços com .NET

[Sumário](../books/csharp/viagem/pt-br/Sum%C3%A1rio.md) · [Projeto e ensaios](../books/csharp/viagem/project/README.md) · [Progresso](metodologia/volumes-14-24.md)

Uma viagem depende de hospedagem, transporte e pagamento simulado. Comece com um monólito modular e justifique a extração de fronteiras. Ensine propriedade de dados, HTTP, gRPC, mensageria, descoberta de serviços, gateway, resiliência, consistência eventual, sagas orquestradas e coreografadas, compensações, rastreamento e testes distribuídos. Explore .NET Aspire com um percurso reproduzível no Docker.

**Prova.** Indisponibilize um serviço após confirmação parcial. Recupere o processo após reinício, trate a falha de uma compensação e demonstre o estado de cada reserva e do pagamento.

## Terceira fase · fila aprovada

Os volumes 18 a 24 estão em produção. Cada linha liga o plano inicial ao sumário entregue e ao registro de testes da edição.

| Volume e título | Projeto próprio | Decisão e evidência esperada |
| --- | --- | --- |
| 18. Comunicação em tempo real com SignalR, WebSockets e SSE | **Central**, atendimento em tempo real | Escolher transporte por direção, custo e necessidade de retomada. Derrubar a conexão, reconectar em outra instância e recuperar mensagens autorizadas na ordem esperada. [Sumário](../books/csharp/central/pt-br/Sum%C3%A1rio.md) · [Projeto](../books/csharp/central/project/README.md) |
| 19. Redis avançado e sistemas de cache distribuído | **Placar**, classificações de competições | Modelar rankings, expiração, invalidação, concorrência e falhas. Reconstruir após perda do cache e comparar posições, empates e pontuações com a fonte. [Sumário](../books/csharp/placar/pt-br/Sum%C3%A1rio.md) · [Projeto](../books/csharp/placar/project/README.md) |
| 20. Busca e indexação com OpenSearch | **Acervo**, mecanismo de busca independente da Tucanuvem | Trabalhar relevância, análise linguística, atualização e reindexação. Trocar o índice sob consultas, medir qualidade com um corpus fictício e reverter sem perder alterações. [Sumário](../books/csharp/acervo/pt-br/Sum%C3%A1rio.md) · [Projeto](../books/csharp/acervo/project/README.md) |
| 21. GraphQL com ASP.NET Core | **Galeria**, catálogo de conteúdo | Evoluir o esquema com autorização, paginação, custos e carregamento em lote. Medir consultas SQL, limitar complexidade e manter um cliente anterior funcional. [Sumário](../books/csharp/galeria/pt-br/Sum%C3%A1rio.md) · [Projeto](../books/csharp/galeria/project/README.md) |
| 22. Kubernetes para aplicações .NET | **Frota**, operação de serviços | Configurar cluster local em Docker, recursos, sondas, configurações, escalonamento e entregas. Simular perda de réplica e atualização defeituosa com tráfego e recuperação observáveis. [Sumário](../books/csharp/frota/pt-br/Sum%C3%A1rio.md) · [Projeto](../books/csharp/frota/project/README.md) |
| 23. Processamento financeiro e consistência de dados | **Razão**, livro-razão de partidas dobradas | Modelar precisão, lançamentos, reversões, idempotência e conciliação com dados fictícios. Disputar débitos e repetir uma operação interrompida, comprovando o equilíbrio dos lançamentos. [Sumário](../books/csharp/razao/pt-br/Sum%C3%A1rio.md) · [Projeto](../books/csharp/razao/project/README.md) |
| 24. Arquitetura evolutiva e modernização de sistemas legados | **Legado**, recuperação de uma aplicação existente | Começar com uma versão herdada executável, mapear dependências, escrever testes de caracterização e migrar por etapas. Comparar comportamento e reverter uma troca sem perder dados. [Sumário](../books/csharp/legado/pt-br/Sum%C3%A1rio.md) · [Projeto](../books/csharp/legado/project/README.md) |

## Referências iniciais

Para Virada, confronte [entregas seguras da Microsoft](https://learn.microsoft.com/en-us/azure/well-architected/operational-excellence/safe-deployments) com [canários no Google SRE](https://sre.google/workbook/canarying-releases/). Para Cofre, combine [OWASP API Security](https://owasp.org/API-Security/) e [ASVS](https://owasp.org/www-project-application-security-verification-standard/). Para Esteira, use o [diagnóstico do ThreadPool](https://learn.microsoft.com/en-us/dotnet/core/diagnostics/debug-threadpool-starvation). Para Conector, Condomínio e Viagem, consulte [operações assíncronas](https://learn.microsoft.com/en-us/azure/architecture/patterns/asynchronous-request-reply), [isolamento de dados](https://learn.microsoft.com/en-us/azure/architecture/guide/multitenant/approaches/storage-data) e [sagas](https://learn.microsoft.com/en-us/azure/architecture/patterns/saga). Revise as fontes na preparação de cada volume.
