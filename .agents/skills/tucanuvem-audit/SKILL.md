---
name: tucanuvem-audit
description: Coordenar a reconstrução independente em duas rodadas ao criar ou atualizar livros e projetos da Tucanuvem. Comparar as entregas feitas a partir das páginas e Docker.
---

# Auditoria independente da Tucanuvem

Confira o pedido, a [memória](../../../docs/metodologia/memoria.md), o [manual](../../../EDITORIAL.md) e a [receita do projeto](../../../docs/validacao.md). Separe a tentativa de estudante da validação editorial já existente.

A coordenação prepara uma [bancada descartável](../../../docs/validacao.md#manutenção-local) por tentativa com dados fictícios. Preserve a entrega do estudante fora dos volumes de teste e não exponha o projeto de referência. Confira a desmontagem ao final, inclusive em falha.

1. Aplique a [regra permanente](../../../docs/metodologia/montagem.md#regra-permanente-de-reconstrução) antes de fechar a edição. Quando aplicável, delegue a seis agentes independentes em duas rodadas de três. Prepare [entradas separadas e o pedido de estudante](../../../docs/metodologia/montagem.md#como-preparar-uma-entrada). Inicie cada agente sem histórico, com as páginas e Docker, sem acesso à referência, às tentativas anteriores e ao diagnóstico.
2. Refaça as etapas em ordem. Use Docker para compilar, testar e inspecionar. Leia os comandos antes de executá-los. Não automatize execução indiscriminada de Markdown, não use dados reais e não monte o socket. Se faltar um passo, registre a primeira dificuldade, a suposição necessária e o trecho afetado antes de improvisar. Guarde a tentativa antes de abrir a referência.
3. Compare arquivos ensinados, contratos, dependências, dados, efeitos e erros observáveis. Explique diferenças legítimas de artefatos gerados. Confira a referência em bancada separada. Procure uma solução incorreta que passaria nas verificações atuais e faça um teste que a recuse pelo motivo previsto.
4. Aplique o [parecer pedagógico](../../../docs/metodologia/escrita.md#como-revisar). Corrija o projeto, os testes, o texto e os recursos afetados. Peça a segunda rodada completa a três novos agentes, inclusive se a primeira tiver passado. Registre as tentativas no [parecer de reconstrução](../../../docs/metodologia/montagem.md#parecer-que-libera-a-entrega).
5. Conserve o registro por livro com ponto de partida, decisão, contraprova, recuperação, equivalência e limites. Nas obras que adotam o [fluxo de engenharia](../../../docs/metodologia/fluxo-de-engenharia.md), confira se o mapa de engenharia, o diff e a retomada funcionam sem acesso ao GitHub e se a evidência de servidor está identificada separadamente. Valide o leitor e os direitos. Só se houver autorização vigente siga a [entrega](../../../AGENTS.md#7-entrega-e-evidências) e registre o SHA, a execução e a leitura no domínio. Em lote, separe os commits e respeite a ordem e os avisos combinados.

## Como interpretar a prova

Separe transcrição, implementação própria, geração de arquivos e inferência. Teste também as instruções posteriores que podem pressupor a extração de um pacote. Registre em separado o percurso com anexos dos estudos históricos. A comparação automática e a leitura-piloto humana respondem a perguntas distintas.
