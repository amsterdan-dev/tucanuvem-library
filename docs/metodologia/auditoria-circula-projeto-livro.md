# Circula · auditoria do projeto e reconstrução do livro

**Base local** de 23/12/2026. Acervo `934eccb`, leitor `c4a1143`, livro [C# para Backends](../../books/csharp/circula/pt-br/Sumário.md) e [projeto de referência](../../books/csharp/circula/project/README.md). A avaliação abrange apenas o Circula. O leitor e a edição publicada ficaram fora da alteração.

## Critério e método

Três revisores examinaram a referência pelas perspectivas de regras e persistência, interfaces e uso da bancada. Outros três examinaram a candidata sem receber os diagnósticos. A coordenação reproduziu as falhas em cópias descartáveis e pediu a reconferência das mudanças. O critério para reabrir uma decisão foi a existência de um caso reproduzível que alterasse um contrato ensinado, ocultasse uma falha ou impedisse a montagem pelo estudante. Sugestões apenas de estilo não reabrem o ciclo.

A prova original já passava em 7 testes de domínio, 10 de aplicação e duas rodadas HTTP. Esses resultados serviram de controle. O ambiente usa o SDK .NET 10.0.405 e PostgreSQL 18.7 em Docker. A hora dos testes vem de dados sintéticos. Nenhuma mudança no relógio da máquina é necessária.

## Projeto

| Caso | Antes | Ajuste e critério de recuperação |
| --- | --- | --- |
| Dois recibos do mesmo exemplar | Depois de devolver às 12h10, a retirada de 12h05 era aceita e a de 12h10 era bloqueada, tanto no banco quanto em memória. | O catálogo em memória mantém a trava durante a comparação. No banco a consulta ocorre depois da inserção, antes do commit. Uma devolução posterior requer rollback e descarte da entidade rastreada. A prova lê de volta o recibo gravado na fronteira e confirma que a recusa não deixou uma linha. |
| Importação | Um pipe em `/dev/stdin` terminava em exceção sem tratamento. Após imprimir a contagem de 100 mil itens, a CLI ignorava o sinal de interrupção e terminava com código 0. | Recusar uma entrada sem reposicionamento com 2 e sem imprimir o lote. Observar o cancelamento também entre títulos e devolver 130. As linhas já impressas permanecem. |
| Prontidão e índice | Remover a classe de prontidão dispensava a prova. O snapshot do modelo não provava a criação do índice físico. | Exigir a rota nas duas instâncias a partir da etapa 16. Consultar o índice válido e a chave real da segunda migration. |
| Etapa 9B | A nova pasta não herda o arquivo local de UID e GID. | O README explicita a exportação dos identificadores na nova sessão Linux. |
| Propagação de erro | Uma falha 37 no ensaio seguida de 11 na limpeza terminava em 11. | A primeira falha tem precedência. A falha isolada na limpeza continua visível. Prova com substituto do Docker em `scripts/testar-m.sh`. |
| Paginação, permissões e recibos | Juntar as duas páginas aceitava dois itens na primeira e nenhum na segunda. Só consultar OpenAPI autenticado deixava passar uma rota pública. A contagem final sozinha não preservava o horário. | Comparar cada página, exigir 401 sem credencial nas duas instâncias e comparar a hora gravada no primeiro recibo com a hora lida no PostgreSQL antes e depois das demais devoluções. |

O esquema gerado de erro 400 não tornava obrigatório o campo `errors`. Uma consulta com `offset=x` falhou antes do handler e `offset=-1` produziu a mensagem de paginação. Preservamos essa distinção.

A prova de horários executa operações sequenciais com instantes controlados. A disputa simultânea usa duas instâncias da API. O escalonamento dessas requisições não garante que uma transação tenha ficado bloqueada pela outra. O exercício de duas sessões do capítulo 13 trata dessa diferença. A regra de cronologia é aplicada pelos adaptadores, sem prometer proteção para SQL manual que os contorne.

## Contraprovas da coordenação

Em uma cópia do [ensaio de integração](../../books/csharp/circula/project/scripts/integracao.sh), troquei a hora enviada ao verificador por uma data fixa e, em outra tentativa, mandei o verificador procurar um índice inexistente. O primeiro teste falhou na conferência do estado dos recibos. O segundo apontou o índice de `loans(borrowed_at)`. Com as verificações originais restauradas, as duas disputas HTTP e as consultas dos recibos voltaram a passar.

Também mantive uma devolução sem commit na conexão A e iniciei uma retirada na conexão B, em banco temporário. Uma terceira conexão observou o bloqueio de B com `pg_blocking_pids`. Após o commit de A, o adaptador de B rejeitou a retirada das 12h05, aceitou 12h10 e deixou dois recibos. Essa contraprova de concorrência foi uma execução local separada. A prova permanente [Relogio.cs](../../books/csharp/circula/project/scripts/Relogio.cs) independe do escalonamento das conexões.

## Reconstrução pelo livro

Cada estudante recebeu somente as 21 páginas Markdown e uma pasta vazia. A seleção excluiu anexos, a referência e as outras entregas. O material de cada tentativa ficou separado. O isolamento de leitura seguiu as instruções dadas aos agentes em um ambiente compartilhado. Cada um pôde automatizar a transcrição dos blocos completos e acréscimos indicados. A comparação ocorreu só depois das entregas. Não houve leitura-piloto humana.

A comparação verifica os 38 arquivos ensinados, a permissão de execução de `m`, as dependências e referências dos sete projetos e os arquivos das duas migrations. Nos arquivos gerados pelo EF, o prefixo numérico de criação foi normalizado antes da comparação do código. Também foram conferidos o SDK do `global.json` e a versão da ferramenta no manifesto. Portas geradas pela ferramenta, dados locais do usuário e diferenças de formatação nos projetos não são prometidos como idênticos. O ensaio separado de `scripts/validar-etapas.sh` reconstrói e compila as 20 etapas usando os artefatos gerados da referência.

### Primeira turma

| Tentativa | O que o estudante comprovou | Decisão editorial |
| --- | --- | --- |
| A1 | Compilação, 17 testes e modelo do EF. Um erro de sintaxe em C# foi corrigido. Os scripts em CRLF falharam na análise do Bash e voltaram a passar em LF. | Distinguir servidor parado de permissão negada no capítulo 1, explicar a interpolação antes do primeiro uso no 2A e verificar os dois scripts no 15. |
| A2 | Gerou ambas as migrations e reproduziu a disputa em memória com respostas 201 e 409. O fechamento da sessão B deixou comandos posteriores sem indicação de como reabri-la. | Indicar em 11 e 16 onde executar `docker compose exec dev bash`. Preservar A para o servidor. |
| A3 | Compilou e passou os 17 testes. Sem o banco, observou liveness 200 e readiness 503. Ao isolar a inicialização, o erro de configuração aparecia em primeiro plano e sumia na limpeza do ensaio. | Acrescentar ao capítulo 15 o procedimento de diagnóstico no serviço de teste, sem publicar logs ou credenciais. |

As três tentativas reproduziram os 38 arquivos byte a byte. A coordenação executou o teste dos atalhos e compilou a CLI em cópias sem rede. Um lote de dois títulos passou. Um caractere nulo na segunda linha produziu código 2 sem imprimir a primeira linha.

Na cópia A2, executei também a integração de ponta a ponta. Limitei a dois os processadores visíveis pelo SDK. As migrations da tentativa foram aplicadas no PostgreSQL descartável. Passaram os 17 testes, a validação do modelo, as duas disputas e as verificações em memória e no banco. Uma resposta inicial 503 na prontidão se recuperou dentro do intervalo previsto.

Testei a receita de diagnóstico do capítulo 15 com o SDK em Docker. Sem a configuração de conexão, a saída em primeiro plano identificou a configuração ausente. Após informá-la, o host chegou a `Now listening on`. Essa última observação confirma a inicialização, sem implicar prontidão do banco.

A conferência do emissor local com `bash .github/oidc.sh` terminou com código 4 sem documento válido na primeira execução, durante compilações simultâneas. A repetição isolada retornou `true` e código zero. O ensaio conferiu o emissor e o endereço das chaves via TLS. Não foi possível atribuir uma causa definitiva à primeira falha.

### Segunda turma

A edição de diagnóstico A e a primeira confirmação B usaram, respectivamente, as entradas `1e9cbd8b1818` e `5b2069c1d9a0`. Estes identificadores são os 12 primeiros dígitos do SHA-256 das páginas em português do Brasil, concatenadas em ordem de nome, do primeiro capítulo ao sumário. As revisões de A para B mantiveram os 38 arquivos ensinados. As três reconstruções B repetiram a correspondência exata desses arquivos, dos sete conjuntos de dependências e das migrations normalizadas. A coordenação repetiu as verificações de CLI e atalhos nas três cópias isoladas.

| Tentativa | Prova e primeira dificuldade | Decisão |
| --- | --- | --- |
| B1 | No SDK indicado, um lote com codificação inválida falhou. Após corrigir a entrada, os dois títulos apareceram. Compilação, 17 testes e modelo passaram. | Nenhum passo indispensável ausente. Na releitura, B1 constatou que dois erros intencionais podiam ser introduzidos na mesma execução e que o primeiro esconderia o segundo. |
| B2 | Gerou as duas migrations, passou nos 17 testes e reproduziu tanto o ciclo de referências quanto a resposta a uma devolução antecipada. Alterar o HTTP de 409 para 400 ainda deixava os testes unitários verdes. | Corrigir a explicação de 13 e ampliar o ensaio de 15. B2 releu ambas as correções. |
| B3 | A retirada da guarda de devolução trocou 13h por 14h. A restauração recuperou o teste. Confirmou as duas migrations e os 17 casos. Interpretou a indicação de máquina no capítulo 12 como retorno ao shell do computador. | O local da execução está indicado. Na releitura, B3 conferiu o contrato de 9B e a montagem de 15 e 16. |

Em uma cópia de A1, a inclusão de uma referência de Application para Infrastructure apareceu na listagem mesmo sem uso nas classes. O comando `dotnet restore` falhou com `MSB4006`. Ao remover só a nova referência, recuperei a lista original e a restauração. O [capítulo 13](../../books/csharp/circula/pt-br/13%20-%20Transacoes%20e%20concorrencia.md) explicita a direção das dependências e como desfazer a experiência.

A nova prova em [Relogio.cs](../../books/csharp/circula/project/scripts/Relogio.cs) usa o dia seguinte em UTC para que a hora real da API anteceda os recibos sintéticos. Com 400 no lugar de 409 em `GiveBack`, os 17 testes passaram e a integração parou no primeiro PUT antecipado com o diagnóstico esperado. Restaurei o código original e repeti com banco vazio. O PUT recebeu 409 e o recibo permaneceu aberto. A devolução no instante da retirada fechou o recibo. Sua repetição recebeu 204 sem alterar a hora. O POST antecipado recebeu 409.

O [capítulo 15](../../books/csharp/circula/pt-br/15%20-%20Integracao%20de%20ponta%20a%20ponta.md) agora reúne as quatro falhas provocadas no fim do percurso, depois de uma execução com código zero. Cada experiência exige recuperar o resultado antes da próxima. Como a confirmação B motivou uma mudança em um dos arquivos que o aluno deve produzir, outra turma recebeu as páginas finais desde o início.

### Confirmação da edição final

A turma F recebeu as 21 páginas da edição `35ddbc1b6b45`. As entregas A e B permaneceram congeladas, com a versão anterior de `scripts/Relogio.cs`.

| Tentativa | Experiência | Resultado |
| --- | --- | --- |
| F1 | Removeu a guarda que preserva a primeira devolução. Repetiu também a importação com UTF-16 truncado. | Encontrou 14h em vez de 13h e recuperou o resultado com a guarda. O arquivo truncado produziu código 2 e a entrada completa produziu o título esperado. |
| F2 | Provocou separadamente três regressões no capítulo 7. Conferiu as quatro experiências de integração por leitura e o retorno de `m` com substituto de shell. | Os testes detectaram a perda da primeira hora, a validação prematura da data em uma repetição e a diferença no deslocamento UTC. Recuperou cada caso separadamente. |
| F3 | Conferiu as trocas de arquivos entre capítulos, o limite de tamanho na importação, a troca do ramo `test` e os pontos de inserção de prontidão. | A entrada de 201 caracteres falhou e a de 200 passou. Identificou os mesmos recibos do domínio ao roteiro de integração. |

A criação do diretório de usuário e a definição de `DOTNET_CLI_HOME` foram necessárias para os estudantes que usaram a imagem básica do SDK diretamente. Esses passos já estão no Dockerfile de desenvolvimento da obra. F1 sugeriu antecipar a inspeção do índice e a leitura da sintaxe de cada script. Mantivemos a sequência porque o capítulo 11 já separa as duas gerações de migrations e pede a inspeção de `Up` e `Down`, e o 15 confere os dois scripts antes da primeira execução. Nenhuma tentativa teve de inventar um arquivo ou dependência para prosseguir.

F1, F2 e F3 geraram `InitialCreate` e `IndexLoansByBorrowedAt`, compilaram sem avisos ou erros e passaram nos 17 testes. A coordenação comparou cada entrega congelada com a referência final. As três continham os 38 arquivos ensinados idênticos byte a byte, `m` executável e a mesma solução de sete projetos, com dependências equivalentes. As migrations e o snapshot coincidiram após a normalização dos identificadores gerados. Repetimos em cada cópia, sem rede, os testes de repasse e limpeza do atalho, a compilação da CLI e a importação com e sem a linha inválida. As integrações com banco foram centralizadas nas cópias indicadas no parecer.

## Como repetir as verificações locais

Na raiz do leitor, com os dois clones vizinhos, Docker e a bancada local instalada, use estes comandos. Cada laboratório cria seus próprios recursos. Com as faixas automáticas do Docker esgotadas, selecione uma sub-rede livre para cada execução com `TUCANUVEM_REDE_ENSAIO`. O ensaio local usou essa opção após uma falha na criação da rede. A falha ocorreu antes de iniciar o banco. Nenhuma rede de outro projeto precisou ser removida.

```bash
obra=../tucanuvem-library/books/csharp/circula
python3 -B "$obra/project/scripts/etapas.py"
./m laboratorio "$obra/project/compose.editorial.yaml" livro
./m laboratorio "$obra/project/compose.test.yaml" testes env DOTNET_PROCESSOR_COUNT=2 bash /fonte/scripts/integracao.sh
./m validar
```

A primeira linha de comando após a atribuição confronta o texto com a referência. A segunda monta e compila as 20 etapas com avisos tratados como erros, executa os exemplos e verifica os atalhos. A terceira cria dois processos HTTP sobre um PostgreSQL temporário, aplica as migrations e executa as contraprovas do relógio. A última confere o acervo e o leitor sem publicar. A prova de descoberta do emissor é independente e usa `bash .github/oidc.sh` na raiz do acervo.

A comparação por etapa entre A, B e F encontrou uma única diferença no código ensinado. A partir do capítulo 15, F traz a prova adicional em `scripts/Relogio.cs`. Trata-se de um programa de arquivo único executado pela integração. A solução compilada nas 20 etapas permanece igual. As integrações exercitam o programa separadamente. Em banco vazio, a consulta inicial do EF à tabela de histórico precedeu sua criação. Conferimos em seguida a aplicação das duas migrations, a ausência de alterações pendentes no modelo e a presença do índice físico.

A validação geral da turma F aprovou os 51 testes do leitor e conferiu 34 edições, 623 páginas, 2.732 links internos e 226 recursos. Os laboratórios de software nesta auditoria ficaram restritos ao Circula. A prova com o emissor verificou a descoberta de configuração. As requisições de integração usaram tokens locais de teste.

A referência final tem identificador `810039917265`, prefixo do SHA-256 dos arquivos de `project/` por caminho relativo ordenado, com um byte nulo após o nome e outro após o conteúdo de cada arquivo. O cálculo exclui saídas de compilação e configurações pessoais. A cópia usada nas provas coincidiu com o acervo local.

Também exportei o estado anterior ao capítulo 16 com `python3 -B scripts/etapas.py 15 DIRETORIO_NOVO` na raiz do projeto e executei o serviço `testes` da cópia. Tanto essa etapa quanto a referência completa passaram nos 17 testes, em duas disputas HTTP e na sequência 409, 204, 409. A etapa 15 ainda não exige prontidão. Na referência final as duas instâncias precisam responder 200 em `/health/ready`.

## Decisão

**Etapa C concluída localmente para o Circula.** As nove tentativas de reconstrução ficaram separadas em três turmas de três agentes. A última reproduziu a edição `35ddbc1b6b45` de ponta a ponta nos arquivos ensinados. As provas complementares cobriram a execução com o banco e o efeito das falhas provocadas. Não restou divergência relevante reproduzível no percurso examinado. Esta conclusão se limita aos cenários testados. O ciclo não incluiu publicação, mudança de infraestrutura ou leitura-piloto com alunos humanos.
