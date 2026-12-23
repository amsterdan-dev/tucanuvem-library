---
name: tucanuvem-project
description: Construir, reconstruir ou testar em Docker um projeto didático e seus anexos na Tucanuvem.
---

# Tucanuvem · project

Parta do pedido atual, de [AGENTS](../../../AGENTS.md), do [manual](../../../EDITORIAL.md) e da [memória](../../../docs/metodologia/memoria.md). Confira os clones e os diffs antes de alterar. Consulte [didatica.md](../../../docs/didatica.md) e [validacao.md](../../../docs/validacao.md) e [validar-livro.sh](../../../.github/validar-livro.sh).

1. Parta de pasta vazia ou estado herdado documentado. Confira composição isolada, usuário, cache e volumes. Exiba comando completo explicado antes de ./m e preserve shell e CLI livres.
2. Faça a prova de cada etapa com os recursos públicos, defeito controlado, asserção esperada e recuperação. Não execute texto de capítulos no host. Compare com a referência privada.
3. Ao criar ou atualizar o projeto, mesmo sem editar as páginas, acione [tucanuvem-audit](../tucanuvem-audit/SKILL.md) para conferir o percurso completo em duas rodadas. Teste em Docker cópias das entregas preservadas.
4. Registre versões, mapa e limites. Execute o validador do livro em bancada descartável e examine sobras. Separe testes manuais, CI e integrações opcionais.
