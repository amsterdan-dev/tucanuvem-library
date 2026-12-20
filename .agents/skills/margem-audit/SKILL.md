---
name: margem-audit
description: Auditar se um estudante consegue reconstruir um livro da Tucanuvem sem consultar a solução, comparar os resultados e repetir as etapas corrigidas.
---

# Auditoria independente da Tucanuvem

Confira o pedido, a [memória](../../../docs/metodologia/memoria.md), o [manual](../../../EDITORIAL.md) e a [receita do projeto](../../../docs/validacao.md). Separe a tentativa de estudante da validação editorial já existente.

1. Fixe uma edição e registre a promessa. Se a tarefa autoriza agentes independentes, forneça a um contexto novo somente o material do estudante, sem conclusões prévias. Isole os arquivos e os volumes de cada tentativa. Para obras que partem de uma aplicação, separe o estado inicial documentado. Registre o que foi fornecido. Nunca use um pacote resolvido como prova de construção a partir do texto.
2. Refaça as etapas em ordem. Use Docker para compilar, testar e inspecionar. Leia os comandos antes de executá-los. Não automatize execução indiscriminada de Markdown, não use dados reais e não monte o socket. Se faltar um passo, registre a primeira dificuldade, a suposição necessária e o trecho afetado antes de improvisar. Guarde a tentativa antes de abrir a referência.
3. Compare arquivos ensinados, contratos, dependências, dados, efeitos e erros observáveis. Explique diferenças legítimas de artefatos gerados. Confira a referência em bancada separada. Procure uma solução incorreta que passaria nas verificações atuais e faça um teste que a recuse pelo motivo previsto.
4. Aplique o [parecer](../../../docs/metodologia/escrita.md#como-revisar). Corrija as causas demonstradas, incluindo comandos, texto, projeto, testes e anexos afetados. Repita a passagem com a edição corrigida e partida limpa, sem dar o diagnóstico ao estudante. Identifique quais etapas foram repetidas e quais dependeram de ajuda. Uma revisão com IA não substitui a leitura-piloto humana.
5. Conserve o registro por livro com ponto de partida, decisão, contraprova, recuperação, equivalência e limites. Valide o leitor e os direitos. Só se houver autorização vigente siga a [entrega](../../../AGENTS.md#7-entrega-e-evidências) e registre o SHA, a execução e a leitura no domínio. Em lote, separe os commits e respeite a ordem e os avisos combinados.

## Quando a promessa é começar do zero

Use a [prova de montagem pelo texto](../../../docs/metodologia/montagem.md). Entregue só as páginas Markdown e o Docker. Registre separadamente código escrito a partir de instruções, blocos transcritos, dependências geradas e escolhas inferidas. Se houver lacuna, preserve a tentativa e repita com outro leitor sem acesso à solução. Inclua também o caminho manual na revisão de comandos dos capítulos seguintes. Uma instrução que volta a pressupor o pacote pode quebrar uma montagem correta.
