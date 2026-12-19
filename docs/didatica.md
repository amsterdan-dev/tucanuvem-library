# Como escrever e validar os livros da Margem

**Prioridade do autor para todos os livros, inclusive encomendas fora da coleção.** Didática envolvente e profundidade técnica. O estudante precisa conseguir explicar o mecanismo, tomar decisões, executar o que aprendeu e reconhecer quando a solução falha. Uma lista de assuntos, uma coleção de receitas e um projeto pronto deixam essa tarefa incompleta.

Ao definir o problema, consulte o [inventário e guia de títulos](titulos-e-capas.md). Registre o nome do projeto e a cena que melhor revela a decisão do estudante. Em C# e .NET, siga o [guia de capas](capas/README.md) e consulte o [registro de animais e fundos](capas/colecao.json). Escolha um animal e uma cor de fundo inéditos. Mostre uma ação reconhecível em miniatura. A capa contém só a ilustração. O título e o projeto continuam como texto acessível no cartão.

Antes de abrir um livro ao público, registre a autoria, identifique o material reutilizado e confira permissões e créditos em imagens, código e anexos. A biblioteca pública utiliza somente o acervo próprio.

## Planeje de trás para frente

Comece com a situação que o estudante deverá resolver sozinho. Escreva o que ele verá, o que poderá medir e qual erro plausível deve descobrir. Declare pré-requisitos, conhecimentos retomados de outros volumes e limites do laboratório. Use a [fila da coleção](colecao-dotnet.md) para evitar repetições. Em outras disciplinas, preserve a mesma exigência de demonstração e transferência.

Antes de escrever cada capítulo, registre uma linha no mapa de provas do guia do projeto. Exemplo de um problema de consistência.

| Estado inicial | Pergunta | Evidência | Falha deliberada | Transferência |
| --- | --- | --- | --- | --- |
| Uma venda confirmada, mapa na versão anterior | Quem pode vender o lugar agora? | Negar a segunda venda antes de atualizar a tela e verificar uma única reserva persistida | Decidir pela projeção desatualizada | Explicar o que acontece se dois guichês vendem lugares diferentes |

Escolha o número de capítulos pela progressão necessária. Um capítulo novo precisa mudar o que o leitor consegue fazer. Se houver muita coisa acontecendo ao mesmo tempo, ensine a peça menor antes de integrá-la.

## O percurso de cada capítulo

1. **Abra com uma situação concreta.** Apresente a pessoa afetada, o comportamento observável e a consequência. Convide o leitor a prever o resultado antes da resposta. Retome o incidente no final.
2. **Construa o modelo mental.** Defina os termos na primeira ocorrência. Mostre quem chama quem, os dados que atravessam a fronteira e a sequência de estados. Use uma tabela ou um desenho pequeno quando ajudar, com explicação em texto e um exemplo percorrido passo a passo.
3. **Explique por que a escolha existe.** Comece pela solução mais simples que resolve o caso anterior. Exponha onde ela deixa de servir. Compare alternativas reais sob o mesmo cenário, considerando custo, complexidade, segurança, manutenção e efeitos de falhas. Diga em quais condições escolheria outra opção. Em um padrão, explique também quando removê-lo.
4. **Implemente uma mudança verificável.** Nomeie arquivo e diretório, terminal e estado anterior. Identifique arquivo completo, substituição precisa, recorte ilustrativo e pseudocódigo. Explique a função dos trechos importantes e as opções novas dos comandos. Nada indispensável pode depender de adivinhação, de um clone privado ou de código omitido. Se houver anexo, explique as decisões que ele materializa.
5. **Faça a prova.** Dê comando, entradas, saída significativa, código de retorno e forma de observar o estado real. Em gravações, confira o efeito persistido e sua quantidade. Quando a história disser que o cliente repetiu um pedido, compare a intenção, o corpo e os identificadores nas duas chamadas. Faça cada contagem no instante que a tabela anuncia. Em concorrência, explicite como reproduzir a disputa. Em desempenho, use a mesma carga, indique hardware e variação. Mostre o limite da evidência.
6. **Investigue um erro de verdade.** Em cópia descartável, quebre uma garantia de propósito. Mostre sintoma, hipótese, como confirmá-la, correção e nova execução. Uma falha de compilação ou de infraestrutura não satisfaz uma prova que deveria falhar numa asserção específica.
7. **Retire a ajuda aos poucos.** Resolva um exemplo, proponha uma variação com pistas e depois outro problema sem entregar o algoritmo. Coloque respostas comentadas depois da tentativa, com raciocínio, evidências, erros frequentes e outras respostas defensáveis. Retome a ideia mais tarde em outro domínio. Peça uma decisão final por escrito com risco, alternativa, evidência e condição para reconsiderar.

Em um capítulo conceitual, substitua a implementação por um caso resolvido, um contraexemplo e uma decisão verificável. A prova pode ser uma simulação em papel ou uma revisão de modelo com critérios explícitos. Proteja o espaço de explicação entre blocos longos de código.

## Fontes, escrita e revisão

- Pesquise documentação oficial na versão efetivamente usada, especificações e trabalhos respeitados na comunidade. Vincule a fonte à decisão que ela sustenta. Diferencie comportamento documentado, opinião de um autor, nossa escolha e observação do laboratório. Registre versões, data e limites. Preserve licenças e créditos de código e figuras.
- Escreva em português brasileiro natural, com vocabulário técnico consistente. Conserve identificadores e termos usados nas ferramentas, com a explicação em português. Remova frases que só prometem ensinar. Revise transições, exemplos, legibilidade em tela pequena, descrições de figuras, links e navegação.
- Teste a aula a partir da pasta vazia ou da base herdada indicada, sem consultar a solução durante a montagem. Se faltar uma instrução, corrija o texto e repita a passagem. Quando houver leitura-piloto humana, registre onde houve dúvida e o que a pessoa resolveu sozinha. Diferencie essa revisão da conferência automatizada.

## Projetos executáveis

- Cada livro de programação tem projeto independente em `project/`. Construa e valide **capítulo por capítulo**, a partir do primeiro. Guarde uma forma de recuperar cada estado com os arquivos do livro. O projeto implementa o que o livro ensina e o leitor consegue acompanhá-lo pelos capítulos e anexos. Mantenha um mapa de objetivos, comandos, testes, defeitos, versões, resultados e limitações no guia.
- O aluno precisa de editor, terminal Bash e Docker com Compose. Ensine a criar o ambiente desde o primeiro capítulo. SDK, runtime, clientes de banco, geradores e ferramentas de teste rodam nos contêineres. Git é opcional para versionar. Mostre usuário sem privilégios, diretório de trabalho, cache, portas ocupadas, depuração, recarga, persistência, encerramento, retomada e descarte apenas dos ensaios. Nuvem, IDE, conta paga e infraestrutura externa são extensões opcionais.
- Identifique `# Máquina A`, `# Máquina B`, `# dev` e sessões de banco. Primeiro apresente e execute cada comando completo, explique seu efeito e suas opções e mostre o que observar. Depois construa o atalho executável `./m` com o estudante. Mantenha `./m help` atualizado, encaminhe argumentos intactos com `"$@"`, preserve entrada, saída e códigos de erro. Deixe a CLI livre por `./m dotnet` ou equivalente e por `./m shell`. Quando houver efeito persistente, indique que se escolhe uma das formas equivalentes.
- Separe estudo, integração e ensaio de publicação. Isole projetos Compose, volumes, portas e credenciais efêmeras. Não use dados reais, o socket Docker em contêineres do livro nem scripts extraídos do Markdown como orquestração da máquina. Valide falhas e recuperação em cópias temporárias. Disponibilize imagem de execução separada quando aplicável.
- Registre o livro na [validação dos projetos](validacao.md). Prove a execução manual e a reconstrução automatizada. Teste o que o estudante realmente lê, inclusive anexos, versões intermediárias e instruções de recuperação. Revise o diff e confirme paridade com a referência ou documente diferenças intencionais. Declare exatamente quais testes rodaram e o que falta. A aprovação da CI não avalia sozinha a qualidade didática.

## Critério de revisão

Leia cada conclusão e tente responder **por que funciona, como sei, em que caso falha, como recupero e quando eu escolheria outra solução**. Se a resposta exigir buscar fora do material um passo essencial, aprofunde a explicação e refaça a prova antes de dar o capítulo por concluído.
