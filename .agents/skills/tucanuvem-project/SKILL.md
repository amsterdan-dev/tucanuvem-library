---
name: tucanuvem-project
description: Construir, reconstruir ou testar em Docker um projeto didático e seus anexos na Tucanuvem.
---

# Tucanuvem · project

Parta do pedido atual, de [AGENTS](../../../AGENTS.md), do [manual](../../../EDITORIAL.md) e da [memória](../../../docs/metodologia/memoria.md). Confira os clones e os diffs antes de alterar. Consulte [didatica.md](../../../docs/didatica.md) e [validacao.md](../../../docs/validacao.md) e [validar-livro.sh](../../../.github/validar-livro.sh).

Use a [manutenção local](../../../docs/validacao.md#manutenção-local) para laboratórios descartáveis em cópias de trabalho. Prefira o validador do livro. Para testes avulsos use a bancada do leitor. Nunca limpe globalmente nem reutilize os dados do aluno na prova.

1. Parta de pasta vazia ou estado herdado documentado. Confira composição isolada, usuário, cache e volumes. Exiba comando completo explicado antes de ./m e preserve shell e CLI livres.
2. Faça a prova de cada etapa com os recursos públicos, defeito controlado, asserção esperada e recuperação. Não execute texto de capítulos no host. Compare com a referência privada. Nas obras que adotam [tucanuvem-engineering](../tucanuvem-engineering/SKILL.md), recupere estados por tag ou etapa, confira diffs, compare o código com os testes e reproduza os checks em Docker sem exigir conta no GitHub.
3. Ao criar ou atualizar o projeto, mesmo sem editar as páginas, acione [tucanuvem-audit](../tucanuvem-audit/SKILL.md) para conferir o percurso completo em duas rodadas. Teste em Docker cópias das entregas preservadas.
4. Registre versões, mapa e limites. Execute o validador do livro em bancada descartável e examine sobras. Separe testes manuais, CI e integrações opcionais.
