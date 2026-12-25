---
name: tucanuvem-engineering
description: Planejar, produzir e verificar histórico didático com Git, PRs, ADRs, glossário e proteção da main em projetos da Tucanuvem.
---

# Tucanuvem · engineering

Parta do pedido atual, de [AGENTS](../../../AGENTS.md), do [manual](../../../EDITORIAL.md), da [memória](../../../docs/metodologia/memoria.md) e do [guia de fluxo de engenharia](../../../docs/metodologia/fluxo-de-engenharia.md). Confira os clones e os diffs antes de alterar. Use os modelos em [PR](../../../docs/metodologia/engenharia/pull-request-modelo.md), [ADR](../../../docs/metodologia/engenharia/adr-modelo.md), [glossário](../../../docs/metodologia/engenharia/glossario-modelo.md), [ruleset](../../../docs/metodologia/engenharia/ruleset-main.json) e [CI](../../../docs/metodologia/engenharia/ci-laboratorio.yml).

Use apenas ao criar ou revisar o percurso de engenharia de um livro com projeto de código. Não aplique a correções de capa, ilustrações, ajustes ortográficos isolados, mudanças de interface do leitor ou administração da entrega oficial.

1. Planeje branches curtas, limites coerentes de PR, glossário e ADRs no mapa de engenharia do projeto. Reserve ADR para decisões com alternativas e custos relevantes.
2. Construa e valide em cópia descartável e Docker, mantendo o percurso acessível sem conta no GitHub e sem `.git` aninhado em `books/`. Prove a falha controlada na branch, a correção, o diff revisável, a paridade após squash e a retomada por tag em clone limpo.
3. Separe falha induzida, revisão simulada, revisão de agente e aprovação humana. Sem ensaio em laboratório hospedado autorizado, registre **proteção remota não verificada**.
4. Pare antes de criar repositórios, alterar regras remotas no GitHub, mexer em credenciais ou publicar edições sem autorização explícita.
