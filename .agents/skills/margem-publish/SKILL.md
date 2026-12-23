---
name: margem-publish
description: Ensaiar a prévia ou conduzir a publicação autorizada de conteúdo Tucanuvem e conferir o volume da Railway.
---

# Tucanuvem · publish

Parta do pedido atual, de [AGENTS](../../../AGENTS.md), do [manual](../../../EDITORIAL.md) e da [memória](../../../docs/metodologia/memoria.md). Confira os clones e os diffs antes de alterar. Consulte [README.md](../../../README.md) e [AGENTS.md](../../../AGENTS.md#4-validar-mesmo-com-apenas-este-repositório) e [AGENTS.md](../../../AGENTS.md#7-entrega-e-evidências).

1. Confira a autorização do ciclo, os direitos e todas as línguas e recursos. Inspecione diffs e commits locais nos dois clones. Nunca transporte permissão anterior.
2. Antes de liberar conteúdo, confira se o [parecer de reconstrução](../../../docs/metodologia/montagem.md#parecer-que-libera-a-entrega) cobre a versão selecionada ou justifica a dispensa. Se a prova necessária estiver pendente, mantenha as mudanças locais.
3. Compare a revisão fixa. Use `../tucanuvem/m publicar-livros --simular` e `../tucanuvem/m validar --livro pasta` nos clones vizinhos. Em prévia mude só a ficha copiada fora do Git. Confirme que a origem continua em draft. Com limite local registre provas e pare aqui.
4. Na entrega liberada siga o guia da seção 7 e gere o pacote com `../tucanuvem/m publicar-livros` após o push. A ativação com `../tucanuvem/m ativar-livros` é separada e exige autorização. Com `--console`, o comando só gera o arquivo e a instrução. Confira o envio e a ativação no Console antes de registrar a entrega. O Actions só valida. Confira a seleção, execução do SHA exato, etapa efetiva e leitura pública esperada. Registre restrições. Nunca manipule ponteiro ou segredos.
