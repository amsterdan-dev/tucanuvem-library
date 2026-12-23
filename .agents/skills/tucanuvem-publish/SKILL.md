---
name: tucanuvem-publish
description: Ensaiar a prévia ou conduzir a publicação autorizada de conteúdo Tucanuvem e conferir o volume da Railway.
---

# Tucanuvem · publish

Parta do pedido atual, de [AGENTS](../../../AGENTS.md), do [manual](../../../EDITORIAL.md) e da [memória](../../../docs/metodologia/memoria.md). Confira os clones e os diffs antes de alterar. Consulte [README.md](../../../README.md) e [AGENTS.md](../../../AGENTS.md#4-validar-mesmo-com-apenas-este-repositório) e [AGENTS.md](../../../AGENTS.md#7-entrega-e-evidências).

1. Confira a autorização do ciclo, os direitos e todas as línguas e recursos. Inspecione diffs e commits locais nos dois clones. Nunca transporte permissão anterior.
2. Antes de liberar conteúdo, confira se o [parecer de reconstrução](../../../docs/metodologia/montagem.md#parecer-que-libera-a-entrega) cobre a versão selecionada ou justifica a dispensa. Se a prova necessária estiver pendente, mantenha as mudanças locais.
3. Confira o SHA da main com `node .github/revisao-leitor.mjs`. A entrega compara esse SHA com a revisão implantada. Use `../tucanuvem/m publicar-livros --simular` e `../tucanuvem/m validar --livro pasta` nos clones vizinhos. Em prévia mude só a ficha copiada fora do Git. Confirme que a origem continua em draft. Com limite local registre provas e pare aqui.
4. Na entrega liberada, o push em books/ na main inicia a [entrega incremental](../../../.github/workflows/entregar.yml). Confira o SHA, a seleção, os testes, os objetos recebidos e a página em produção. Reserve o Console para instalação ou recuperação. O Git do acervo é público. Rascunhos e pacotes operacionais ficam fora dele.
