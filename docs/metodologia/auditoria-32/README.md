# Auditoria independente dos 32 livros

Em 19/12/2026, o autor autorizou reconstruir e revisar os 32 livros e projetos, corrigir as falhas comprovadas, validar em Docker, fazer um commit por obra e publicar cada correção. O primeiro livro é Circula. Avisar o autor na conversa a cada entrega verificada. O pedido não inclui novas obras.

Partimos do acervo `bacbdbf` e do leitor `224f8b0`. Aplicar a [auditoria independente](../../../.agents/skills/margem-audit/SKILL.md) e o [ciclo de entrega](../memoria.md#como-acompanhar-cada-ciclo). Os 32 sumários e 486 páginas além dos sumários incluem capítulos subdivididos e apêndices.

- **START** delimita os materiais permitidos e a tarefa do estudante.
- **A** reconstrói sem a solução, compara e investiga causas técnicas e pedagógicas.
- **B** corrige o projeto e comprova o comportamento com uma falha discriminante.
- **C** corrige o livro, repete os passos, valida anexos e confere a prévia.
- **END** confirma a entrega do commit no domínio. O registro é atualizado após a confirmação. Se a versão publicada já estiver correta, registre o escopo das provas e o motivo de preservar o material.

| Ordem | Livro pelo projeto | Etapa | Parecer e entrega |
| --- | --- | --- | --- |
| 01 | [Circula](../../../books/csharp/circula/pt-br/Sum%C3%A1rio.md) | END · produção conferida | [Parecer](circula.md) · [85ed567](https://github.com/caranguejo-mg/margem-library/actions/runs/50560479600) · [Ler](https://tucanuvem.vercel.app/livros/c-para-backends-1-edicao-2026-12-14/pt-br/sumario) |
| 02 | [Pauta](../../../books/csharp/pauta/pt-br/Sum%C3%A1rio.md) | END · produção conferida | [Parecer](pauta.md) · [07440d7](https://github.com/caranguejo-mg/margem-library/actions/runs/50561795350) · [Ler](https://tucanuvem.vercel.app/livros/apis-rest-com-asp-net-core-1-edicao-2026-12-17/pt-br/sumario) |
| 03 | [Almoxarifado](../../../books/csharp/almoxarifado/pt-br/Sum%C3%A1rio.md) | END · produção conferida | [Parecer](almoxarifado.md) · [3ed1c49](https://github.com/caranguejo-mg/margem-library/actions/runs/50563803713) · [Ler](https://tucanuvem.vercel.app/livros/ef-core-e-postgresql-1-edicao-2026-12-17/pt-br/sumario) |
| 04 | [Expedição](../../../books/csharp/expedicao/pt-br/Sum%C3%A1rio.md) | END · produção conferida | [Parecer](expedicao.md) · [a95c0cb](https://github.com/caranguejo-mg/margem-library/actions/runs/50565552102) · [Ler](https://tucanuvem.vercel.app/livros/testes-de-apis-em-net-1-edicao-2026-12-17/pt-br/sumario) |
| 05 | [Arquivo](../../../books/csharp/arquivo/pt-br/Sum%C3%A1rio.md) | END · produção conferida | [Parecer](arquivo.md) · [ced13d7](https://github.com/caranguejo-mg/margem-library/actions/runs/50567161084) · [Ler](https://tucanuvem.vercel.app/livros/identidade-e-autorizacao-com-asp-net-core-1-edicao-2026-12-17/pt-br/sumario) |
| 06 | [Tarifa](../../../books/csharp/tarifa/pt-br/Sum%C3%A1rio.md) | END · produção conferida | [Parecer](tarifa.md) · [cef7596](https://github.com/caranguejo-mg/margem-library/actions/runs/50568200841) · [Ler](https://tucanuvem.vercel.app/livros/tdd-e-refatoracao-em-c-1-edicao-2026-12-17/pt-br/sumario) |
| 07 | [Cotador](../../../books/csharp/cotador/pt-br/Sum%C3%A1rio.md) | END · produção conferida | [Parecer](cotador.md) · [0185aae](https://github.com/caranguejo-mg/margem-library/actions/runs/50569053260) · [Ler](https://tucanuvem.vercel.app/livros/padroes-de-projeto-para-backends-em-c-1-edicao-2026-12-17/pt-br/sumario) |
| 08 | [Oficina](../../../books/csharp/oficina/pt-br/Sum%C3%A1rio.md) | END · produção conferida | [Parecer](oficina.md) · [d669bc6](https://github.com/caranguejo-mg/margem-library/actions/runs/50570098838) · [Ler](https://tucanuvem.vercel.app/livros/ddd-aplicado-com-c-1-edicao-2026-12-17/pt-br/sumario) |
| 09 | [Reembolsos](../../../books/csharp/reembolsos/pt-br/Sum%C3%A1rio.md) | END · produção conferida | [Parecer](reembolsos.md) · [469b02a](https://github.com/caranguejo-mg/margem-library/actions/runs/50571504462) · [Ler](https://tucanuvem.vercel.app/livros/clean-architecture-em-asp-net-core-1-edicao-2026-12-17/pt-br/sumario) |
| 10 | [Avisos](../../../books/csharp/avisos/pt-br/Sum%C3%A1rio.md) | END · produção conferida | [Parecer](avisos.md) · [79dcadd](https://github.com/caranguejo-mg/margem-library/actions/runs/50572660550) · [Ler](https://tucanuvem.vercel.app/livros/integracoes-filas-e-processamento-assincrono-1-edicao-2026-12-17/pt-br/sumario) |
| 11 | [Vitrine](../../../books/csharp/vitrine/pt-br/Sum%C3%A1rio.md) | END · produção conferida | [Parecer](vitrine.md) · [635780e](https://github.com/caranguejo-mg/margem-library/actions/runs/50573580968) · [Ler](https://tucanuvem.vercel.app/livros/desempenho-observabilidade-e-operacao-de-apis-1-edicao-2026-12-17/pt-br/sumario) |
| 12 | [Ingressos](../../../books/csharp/ingressos/pt-br/Sum%C3%A1rio.md) | END · produção conferida | [Parecer](ingressos.md) · [44c57bc](https://github.com/caranguejo-mg/margem-library/actions/runs/50574470236) · [Ler](https://tucanuvem.vercel.app/livros/cqrs-e-event-sourcing-com-c-e-postgresql-1-edicao-2026-12-17/pt-br/sumario) |
| 13 | [Sonda](../../../books/csharp/sonda/pt-br/Sum%C3%A1rio.md) | END · produção conferida | [Parecer](sonda.md) · [4b653d9](https://github.com/caranguejo-mg/margem-library/actions/runs/50576160431) · [Ler](https://tucanuvem.vercel.app/livros/redes-de-computadores-e-http-para-quem-desenvolve-apis-1-edicao-2026-12-17/pt-br/sumario) |
| 14 | [Radar](../../../books/csharp/radar/pt-br/Sum%C3%A1rio.md) | END · produção conferida | [Parecer](radar.md) · [e1c460c](https://github.com/caranguejo-mg/margem-library/actions/runs/50576828120) · [Ler](https://tucanuvem.vercel.app/livros/processadores-concorrencia-e-paralelismo-com-c-1-edicao-2026-12-18/pt-br/sumario) |
| 15 | [Escala](../../../books/csharp/escala/pt-br/Sum%C3%A1rio.md) | END · produção conferida | [Parecer](escala.md) · [c40b936](https://github.com/caranguejo-mg/margem-library/actions/runs/50577373014) · [Ler](https://tucanuvem.vercel.app/livros/transacoes-acid-e-concorrencia-com-postgresql-e-c-1-edicao-2026-12-18/pt-br/sumario) |
| 16 | [Virada](../../../books/csharp/virada/pt-br/Sum%C3%A1rio.md) | END · produção conferida | [Parecer](virada.md) · [0cfd7cc](https://github.com/caranguejo-mg/margem-library/actions/runs/50578167883) · [Ler](https://tucanuvem.vercel.app/livros/publicacao-ci-cd-e-infraestrutura-de-apis-net-1-edicao-2026-12-18/pt-br/sumario) |
| 17 | [Cofre](../../../books/csharp/cofre/pt-br/Sum%C3%A1rio.md) | END · produção conferida | [Parecer](cofre.md) · [4ff19c7](https://github.com/caranguejo-mg/margem-library/actions/runs/50578728489) · [Ler](https://tucanuvem.vercel.app/livros/seguranca-de-apis-com-asp-net-core-1-edicao-2026-12-18/pt-br/sumario) |
| 18 | [Esteira](../../../books/csharp/esteira/pt-br/Sum%C3%A1rio.md) | END · produção conferida | [Parecer](esteira.md) · [0092545](https://github.com/caranguejo-mg/margem-library/actions/runs/50579392084) · [Ler](https://tucanuvem.vercel.app/livros/programacao-assincrona-concorrencia-e-internals-do-net-1-edicao-2026-12-19/pt-br/sumario) |
| 19 | [Conector](../../../books/csharp/conector/pt-br/Sum%C3%A1rio.md) | END · produção conferida | [Parecer](conector.md) · [ec06839](https://github.com/caranguejo-mg/margem-library/actions/runs/50579967227) · [Ler](https://tucanuvem.vercel.app/livros/design-avancado-de-apis-e-integracoes-publicas-1-edicao-2026-12-19/pt-br/sumario) |
| 20 | [Condomínio](../../../books/csharp/condominio/pt-br/Sum%C3%A1rio.md) | END · produção conferida | [Parecer](condominio.md) · [f18435a](https://github.com/caranguejo-mg/margem-library/actions/runs/50580634991) · [Ler](https://tucanuvem.vercel.app/livros/aplicacoes-saas-e-multi-tenancy-com-asp-net-core-1-edicao-2026-12-19/pt-br/sumario) |
| 21 | [Viagem](../../../books/csharp/viagem/pt-br/Sum%C3%A1rio.md) | END · produção conferida | [Parecer](viagem.md) · [1b98e57](https://github.com/caranguejo-mg/margem-library/actions/runs/50581207848) · [Ler](https://tucanuvem.vercel.app/livros/sistemas-distribuidos-e-microsservicos-com-net-1-edicao-2026-12-19/pt-br/sumario) |
| 22 | [Central](../../../books/csharp/central/pt-br/Sum%C3%A1rio.md) | C · pronta para publicar | [Parecer](central.md) |
| 23 | [Placar](../../../books/csharp/placar/pt-br/Sum%C3%A1rio.md) | Aguardando | — |
| 24 | [Acervo](../../../books/csharp/acervo/pt-br/Sum%C3%A1rio.md) | Aguardando | — |
| 25 | [Galeria](../../../books/csharp/galeria/pt-br/Sum%C3%A1rio.md) | Aguardando | — |
| 26 | [Frota](../../../books/csharp/frota/pt-br/Sum%C3%A1rio.md) | Aguardando | — |
| 27 | [Razão](../../../books/csharp/razao/pt-br/Sum%C3%A1rio.md) | Aguardando | — |
| 28 | [Legado](../../../books/csharp/legado/pt-br/Sum%C3%A1rio.md) | Aguardando | — |
| 29 | [Balcão](../../../books/csharp/eshop-on-web/pt-br/Sum%C3%A1rio.md) | Aguardando | — |
| 30 | [Encontros](../../../books/csharp/mymeetings/pt-br/Sum%C3%A1rio.md) | Aguardando | — |
| 31 | [Pátio](../../../books/csharp/patio/pt-br/Sum%C3%A1rio.md) | Aguardando | — |
| 32 | [Travessa](../../../books/csharp/travessa/pt-br/Sum%C3%A1rio.md) | Aguardando | — |
