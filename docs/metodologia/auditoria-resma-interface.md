# Resma · a interface de atendimento

[Memória](memoria.md) · [Primeira entrega](auditoria-resma-projeto-livro.md) · [Projeto](../../books/csharp/resma/project/README.md) · [Capítulo 30](../../books/csharp/resma/pt-br/30%20-%20O%20atendimento%20inteiro%20pelo%20teclado.md)

**IA generativa em aplicações ASP.NET Core**, 1ª edição, pt-BR. Revisão local de 24/12/2026 sobre o acervo `3ae85a1` e o leitor `2503e5b`. O pedido inclui a aplicação de referência e o livro. A demonstração, os nomes das empresas e os dados são de estudo. A entrega publicada da primeira edição tem registro próprio.

## O que o atendimento precisa conseguir fazer

Clara lê “uma caixa com dez resmas”. A tela precisa distinguir a quantidade citada, a embalagem e o que ela escolheu cobrar. Na mesa antiga até uma resposta correta exigia interpretar a estrutura de um objeto. Na revisão visual, usamos as orientações de design da Tucanuvem e do Impeccable. A nova mesa separa o trecho, a proposta, as perguntas e a decisão. Uma discordância simples entre “caixa” e “resma” gera aviso se só uma delas estiver no trecho. A regra não resolve uma frase que contenha as duas unidades. O teste conserva o valor escolhido mesmo que a leitura seja incorreta ou chegue tarde.

A página Razor no servidor continua responsável pelo formulário, pela lista limitada à empresa e pela cotação salva. O JavaScript apresenta uma estimativa durante a edição. Os botões de assistência, histórico e aprovação fazem chamadas à API. Os contratos em JSON continuam disponíveis para os exercícios no console. A tela insere a informação variável como texto, inclusive quando uma sugestão se parece com uma marca HTML. Uma aprovação congela os dados que foram conferidos.

O sumário liga a evolução da mesa aos capítulos 14, 28 e 30. A revisão cobre os primeiros resultados em 04, 07 e 08, orientações de laboratório em 11 e 12, itens em 14, resposta HTTP em 26, recibo e histórico em 28 e 29, a mesa em 30, o atendimento em caso de demora em 31, os modos em 35 e os três arquivos estáticos em 36. O capítulo 30 traz a [captura da página](../../books/csharp/resma/pt-br/imagens/mesa-resma.png), as escolhas de apresentação, todos os arquivos e o exercício de diagnóstico. A interface usa os componentes nativos do navegador. Nenhuma dependência do projeto mudou.

## Duas rodadas de três leitores

Cada estudante recebeu separadamente as páginas de 01 a 40 e o sumário, uma pasta vazia e acesso ao Docker. A segunda turma também recebeu a captura da aula. Não havia acesso à referência, aos outros trabalhos, aos registros ou ao histórico na entrada. As bancadas usaram nomes exclusivos e não publicaram portas. As transcrições automatizadas aplicaram blocos de arquivos e trocas exatas em sequência. O SDK e o EF geraram os arquivos derivados. Reproduzir a solução do capítulo 40 com a resolução disponível não mede solução inédita sem consulta.

Para identificar as páginas, execute `sha256sum *.md | sha256sum` na pasta `pt-br`, com o sumário por último. O inventário de direitos registra o PNG separadamente.

| Momento | SHA-256 da lista |
| --- | --- |
| Diagnóstico | `ea0433eb9b6fd76186868c26373482e3e2ad3ab412a7db173f212b87c26a37d4` |
| Confirmação | `cb18c1069576ba14b5ce63ebd3e29a2bcb52b13069f0337112101c2335a2fdcf` |
| Conferência final | `0635d10f810a18db4eda04ad0e208527e610c0d3f9d22f5bc9c224babf1acf61` |

### Diagnóstico

| Agente | Primeira dúvida, escolha e evidência própria |
| --- | --- |
| `mesa_ordem` | No 11, onde fornecer o caminho do manifesto? Executou da raiz e manteve a busca do SDK. As 123 trocas tiveram uma única ocorrência. Compilou antes da inclusão das migrações, passou em 31 testes sem banco e mostrou a multiplicação indevida por dez no 02. No 40, substituir 3 por 8 quebrou a quantidade. Trocar o cliente quebrou o preço. Recuperou os controles. |
| `mesa_decisao` | Como distinguir a versão do servidor do arquivo editado sem expor a porta? Conferiu o HTTP por dentro do contêiner. Manteve a dúvida sobre a unidade no pedido ambíguo. Corrigiu duas travas com o SDK. Passou em 31 testes sem banco. A execução intermediária de 16 testes usou binários antigos e foi descartada como prova final. |
| `mesa_recuperacao` | Separou o diagnóstico da pasta errada do processo desatualizado. Gerou as migrações, compilou e passou nos 32 testes e no Chromium a 320 px. Conferiu um recibo de R$ 141,00 após envio duplo. As duas contraprovas do 40 falharam nos campos previstos antes da recuperação. |

Antes da confirmação, explicitamos o diretório no 11. No 30, o aluno primeiro prevê o erro de conteúdo e só tenta vê-lo quando a página que exibe o aviso existe. O método `Aceita` recusa a linha vazia antes de consultar o banco. O texto recorda a criação da pasta de trabalho no ensaio avulso. No 36, a escolha das etiquetas livres antecede o primeiro build e o comando verifica o módulo importado e o CSS.

### Confirmação

| Agente | Primeira dúvida, escolha e evidência própria |
| --- | --- |
| `nova_ordem` | No 01, aguardou a escuta dentro do SDK para conferir a diferença entre o código e o processo. Reproduziu em Node o efeito de juntar expressões no 12 e distinguiu o corpo do status no 26. Aplicou as 123 trocas, gerou as sete migrações e passou nos 32 testes com um único recibo de R$ 141,00. |
| `nova_decisao` | No 11, distinguiu o papel do migrador da conta de trabalho. Compilou as etapas 04, 10 e 39. Na cópia final passou nos 32 testes e no lote gravado. Viu a resolução do 40 antes de tentar uma frase própria com o pedido antes da vistoria. Cobrou três serviços de R$ 90,00. As duas trocas indevidas resultaram em R$ 720,00 por causas diferentes. |
| `nova_recuperacao` | No 01, usou a porta interna do contêiner. Corrigiu uma expressão de seu transcritor no 02. Viu a prontidão mudar de 503 para 200 após migrar. Sem serviço de IA, recebeu 503 na sugestão, revisou manualmente R$ 138,00 e recuperou uma única aprovação. A divergência provocada entre pacote e trava gerou NU1004. Após restaurar, 32 testes passaram. |

As seis entregas preservaram os 90 arquivos editados, os 20 gerados e os modos de execução. Os identificadores abreviados das cópias conferidas em ordem de leitura, decisão e recuperação são `b77882ce0addd806`, `c908a49e1cbc8b49` e `d4a53989664d8762` na primeira rodada, `12b9a0645a1e031c`, `de58f19d409ca70a` e `a114c7f84bdfb5db` na segunda. O conteúdo da migração foi conferido mesmo quando o horário de geração diferiu.

### O que mudou depois da confirmação

As duas notas de diagnóstico acrescentadas em 12 e 26 preservam os blocos, os comandos de montagem, os passos da aplicação e os resultados previstos. A transcrição local da última revisão chegou aos mesmos 90 arquivos. Para conferir o aviso do 12, a coordenação repetiu o exercício com Node em Docker sem rede e uma função de ensaio. Executar as três expressões juntas chamou GET e POST antes de tentar usar `status` como função. Uma consulta mostrou que a criação já tinha ocorrido. Em dados limpos, uma linha por vez retornou 404, 201 e Maré. No 26, o corpo da recusa contém a mensagem. O código 422 aparece na aba Rede. O ensaio de navegador usa a mesma recusa ao pedir revisão sem produtos conferidos.

## Como a coordenação testou

- Em cada entrega congelada, comparamos os caminhos, os bytes e as permissões de execução dos 90 arquivos ensinados. Conferimos separadamente os três arquivos de trava, a solução, o manifesto, sete pares de migrações e o retrato do modelo. Retiramos da comparação só o prefixo de tempo dos nomes de migração e o mesmo prefixo no atributo de identificação. A licença do código e o guia da referência são material editorial. Diretórios de trabalho e binários ficam fora da contagem.
- Cada execução das cópias usou `docker compose -f compose.editorial.yaml run --rm -T livro` com um arquivo de sobreposição para a cópia, a rede privada e o cache local de pacotes somente para leitura. Na primeira tentativa o cache do projeto de tela não incluía o xUnit. Repetimos com o conjunto completo das travas do projeto. O SDK 10.0.405 restaurou com `--locked-mode` e compilou em pasta temporária. Cada prova recebeu seu próprio PostgreSQL 18 com pgvector. O lote gravado repetiu 22, 31, 24 e 22 acertos estritos em 40 para regra, dicionário, leitura direta e exemplos. As respostas gravadas permitem repetição e a inferência ao vivo pode variar.
- À parte, a referência passou na prova de `.github/validar-livro.sh resma` e no serviço `browser` de `compose.test.yaml`. O ensaio em Chromium a 320 px inclui linha vazia, troca de cliente, preço por embalagem, inclusão e remoção de item, foco, aprovação, histórico, leitura sem edição e isolamento. O texto com uma marca HTML apareceu literalmente, sem criar uma imagem. A quantidade proposta pelo modelo simulado ficou fora do campo escolhido por Clara.
- No estado reconstruído do 30, aplicamos três defeitos separadamente. Sem a regra de `[hidden]` apareceram dez linhas no lugar de uma. Imprimir o objeto serializado conservou a pergunta e perdeu “Quantidade · 10”. Retirar a proteção após a leitura assíncrona fez uma análise antiga reaparecer após edição. Cada erro foi observado no teste correspondente. Ao restaurar, o percurso até o comprovante passou.
- A demonstração usou o modelo Qwen3 0.6B local para o orçamento 7. As duas consultas de análise e política responderam 200. A sugestão destacou a caixa de papel e isolou a pergunta sobre sexta-feira. A legenda da captura pede ao estudante que distinga uma pergunta de uma confirmação. O modelo não recebeu permissão para aprovar.
- A inspeção visual e a verificação automática com axe incluíram entrada, mesa em 320, 390, 1024, 1280 e 1440 px, temas claro e escuro e estados após consulta. Os casos inspecionados ficaram sem violações automáticas e sem rolagem lateral de página. No leitor, o link do sumário abriu o capítulo 30 em 360 e 1280 px. A imagem decodificou e a aula exibiu 20 blocos de código nas duas larguras.
- O [inventário](../direitos/inventario.json) recebeu as referências técnicas e a imagem, com o caminho exato da página Razor de origem. Em cópia isolada, o verificador recusou outra imagem, ausência da página e alteração dos bytes, e aceitou a restauração. A consulta `node .github/modernidade.mjs --consultar` confirmou a matriz no índice oficial do .NET. Mantivemos o alvo net10.0, o runtime 10.0.16 e as dependências da edição. O capítulo aponta para os contratos de elementos de diálogo, nós de texto e acessibilidade nos padrões do WHATWG e do W3C.

- Em `./m laboratorio` uma composição temporária construiu o Dockerfile de entrega. O contêiner final subiu sem rede com o usuário `app` e o runtime 10.0.16, sem SDK nem árvore de fontes. As verificações do capítulo 36 localizaram `mesa.js`, `leitura.js` e `mesa.css`. Na demonstração, os três arquivos servidos coincidiram byte a byte com a referência e a prontidão respondeu 200.

## Decisão e limites

O registro de `./m validar --livro resma` contém 81 testes do leitor, 32 testes do projeto sem omissões, os quatro placares esperados e a conclusão do laboratório após a remoção da rede temporária. O processo que acompanhava a execução foi interrompido antes do fim. A coordenação conferiu o registro até a última etapa e a prova do projeto em separado. A simulação local do catálogo com `./m publicar-livros --simular` incluiu a edição final, com 41 páginas e dois recursos de imagem. Nas seis cópias reconstruídas os 32 testes passaram sem omissões.

Revisão aceita para uso local. Os ensaios de navegador cobrem tarefas específicas. Continuam pendentes a leitura-piloto por uma pessoa e a sessão com tecnologia assistiva. A demonstração comprova uma leitura ao vivo em dados fictícios. A avaliação completa de modelos, a operação em HTTPS e a restauração de uma implantação não foram repetidas nesta revisão de interface. Sem envio ao GitHub ou à Railway.
