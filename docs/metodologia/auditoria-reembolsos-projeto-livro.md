# (8/34) Reembolsos · Clean Architecture em ASP.NET Core

Partimos da revisão local `a989472`. Duas fases de três agentes técnicos examinaram o [projeto](../../books/csharp/reembolsos/project/README.md). Conferiram a regra da aplicação, os adaptadores dos dois canais, o armazenamento, os limites de dependências e a bancada. A coordenação montou os ensaios locais com lançamentos fictícios.

## O pagamento inexistente que parecia repetido

Em um banco novo, instalamos um gatilho `BEFORE INSERT` em `pagamentos` com `RAISE(IGNORE)` para a despesa 41. A inserção voltava sem erro, com zero linhas afetadas. O adaptador interpretava esse resultado como uma colisão. A API devolveu 409. O lote de Lia com 41 e 43 terminou com saída 3, imprimiu “1 41 Repetido” e ainda registrou a 43. Nenhum pagamento da 41 justificava a repetição.

A correção ficou na infraestrutura. Se a inclusão afetar zero linhas, `Registro` procura o código na própria transação. Um registro encontrado preserva o contrato de repetição mesmo com leituras antigas. A ausência gera `PagamentoAusenteException`. O importador converte essa exceção em falha de armazenamento e interrompe o lote com saída 5. A aplicação mantém o contrato de `IRegistro` e o domínio continua sem dependência do SQLite.

`SemPagamentoNaoHaRepeticao` cobre a falha nos dois canais, a ausência de pagamentos e de carimbos, o reparo e a repetição legítima após a retomada. A suíte passou nos 70 casos. Repetimos a classe `FalhaTests` três vezes. Retirar a verificação de existência fez o novo teste encontrar 409 em lugar de 500. Ao repor a condição os cinco casos voltaram a passar.

## Bancada e comandos

O manual agora detalha as alterações deliberadas, incluindo as duas contraprovas da auditoria, as contagens de cada capítulo e os três comprovantes da rede. Os ensaios recebem nomes exclusivos. Na segunda fase, o revisor da bancada notou que uma extração recusada ainda podia levar aos testes de uma cópia antiga. Simulamos uma extração com saída 1 e uma pasta existente. Antes, os três comandos seguintes rodavam e o bloco terminava com zero. A nova sequência termina com 1 antes de entrar na pasta. Com saída zero, faz a partida, o filtro de canais e o encerramento. O revisor conferiu a correção.

Na rede privada com os executáveis Release, a 41 entrou pelo celular e o importador reconheceu a repetição. A 43 entrou pelo arquivo e a API respondeu 409. O cliente conferiu as duas contas separadas, os valores de Lia e Rui, a ausência da via de Rui para Lia e o operador no banco.

Em outro ensaio iniciamos os executáveis de API e lote em processos distintos sobre o mesmo SQLite. Com a inserção ignorada, observamos HTTP 500, saída 5 e duas tabelas vazias. Retirado o gatilho, o lote devolveu zero, o celular encontrou 409 e a repetição do arquivo informou duas repetições com saída 3. O extrato de Lia preservou 4.280 e 870 centavos, ambos pelo arquivo.

## Primeira leitura · `fe5fda4c58bf`

Os três agentes receberam somente as páginas em Markdown, uma pasta vazia e Docker. As ilustrações ficaram fora da cópia de leitura. Cada um transcreveu os 13 capítulos por script, com 56 substituições sem ambiguidade. As três árvores congeladas coincidiram com os 47 arquivos finais ensinados, inclusive a permissão do atalho. O restante da referência inclui licença, guia, fontes de diagramas e dois verificadores editoriais.

- `ree_a1` percebeu que a tabela de saídas omitia o pagamento ausente. O ensaio da chave duplicada demonstrou a troca de decisão na linha seguinte e a recuperação da regra. A tabela distingue agora interrupções e recusas.
- `ree_a2` perguntou como processar um arquivo com duas pessoas. Cada execução tem um único operador. O capítulo 5 explicita quem pode solicitar as despesas de cada titular. A prova de quatro linhas em memória falhou na segunda versão com a duplicata admitida e voltou ao resultado esperado com a validação reposta.
- `ree_a3` observou que a primeira comparação interrompia o teste antes de mostrar a segunda linha. Ao recompor o capítulo 6 com um arquivo do 8, encontrou `CS0103` em `Canal`. Refez o ensaio preservando o arquivo do mesmo capítulo. O relatório alternou de inválida e registrada para registrada e repetida, depois voltou à sequência inicial. A saída foi 3 nas três execuções.

O capítulo 9 agora diferencia duas retomadas. Se a 43 sobreviveu, faltam 41 e 999. Se a 41 foi a primeira e falhou, a 43 ainda aguarda leitura. O teste da primeira situação também passou a exigir as duas linhas do relatório na ordem. Em uma cópia de `ree_a1`, retirar o aviso de armazenamento deixava passar os cinco testes. Com a comparação nova, falhou precisamente o caso do relatório interrompido. A segunda turma técnica reconferiu a alteração.

A inversão temporária da ordem de asserções no exercício 5 mostrou a segunda linha como repetida no lugar de registrada. Restaurados ordem e tratamento de duplicatas, onze casos passaram. No fechamento do turno, os estudantes previram duas falhas ao religar `Simples`. Reproduzimos `15500 centavos` no recibo de Rui em `BaixaSemPagarDeNovo` e `4280 centavos` no de Lia em `HostEscolheuNovoFormato`. Os testes diretos dos formatadores permaneceram verdes. Corrigida a ligação, os 70 testes da montagem com a prova de relatório atualizada passaram.

## Segunda turma · `d69341310a84`

Cada estudante reconstruiu os mesmos 47 arquivos e confirmou o percurso completo. Três observações levaram a ensaios adicionais.

- `ree_b1` reproduziu a falha e a recuperação das chaves duplicadas no lote do capítulo 6. No fechamento, procurar linhas individualmente aceitava saída invertida, uma linha excedente e um recibo de teste com o texto certo seguido de outra despesa. Reproduzimos as três aceitações indevidas. A comparação por quantidade, posição e conteúdo recusou as três amostras. O cliente corrigido passou novamente com as imagens Release. A divergência era no verificador. Não observamos dados de outro titular na resposta real do laboratório.
- `ree_b2` resolveu a dúvida sobre o dicionário ao comparar duas cópias da entidade e reproduziu o erro e a recuperação do JSON. No capítulo 9 a barreira permite que qualquer canal perca. O defeito hipotético passou a ignorar a derrota em ambos. No 8, a negativa agora verifica diretamente o estado da 42 e a ausência de carimbo. Inserir um pagamento sem auditoria na cópia de teste provocou a falha esperada em `NegativaNaoViraPagamento`. Os três casos voltaram a passar depois da restauração.
- `ree_b3` substituiu `|=` por `=` no acumulador de recusas. A amostra manteve o mesmo relatório nas três execuções. O código de saída mudou de 3 para 0 e voltou a 3. O exercício passou a propor essa comparação. O validador da etapa 06 exige saída 3 com a última linha registrada.

Os três revisores técnicos da segunda fase verificaram novamente os controles alterados.

## Etapas e retomada

A rotina `bash .github/validar-livro.sh reembolsos` conferiu as 13 etapas e detectou 19 alterações intencionais. Após o reforço do relatório repetimos a classe de falhas nas etapas correspondentes. Após o ajuste da negativa conferimos novamente as provas de auditoria e a amostra do 6. Comparações de arquivos separaram os trechos preservados das versões que exigiam repetição.

Extraímos os pacotes do sumário em pastas distintas. O do capítulo 6 preserva seus bytes, passa em 37 casos e registra 41 e 43 nas duas execuções. No do 10 o segundo processo encontrou as duas despesas já pagas e o SQLite guardou os canais de arquivo. Testamos também a extração da etapa 07, a recusa do destino ocupado com preservação de marcador e os três testes de canais.

Regeramos o pacote do capítulo 10 a partir do código da própria primeira edição de Amsterdan Vasconcelos, sob o [aviso MIT](../../books/csharp/reembolsos/project/LICENSE-CODE.txt). Mudaram `Registro.cs`, `Entrada.cs`, `FalhaTests.cs` e `AuditoriaTests.cs`. O empacotamento repetido com ordem e metadados estáveis produziu os mesmos bytes. Conferimos caminhos, conteúdo, modo de execução, licença e os 51 casos do pacote final. A comparação com `node .github/direitos.mjs --propor` confirmou os sete recursos da edição. Somente o hash do pacote do 10 mudou no inventário.

## Confirmação final · `08af3256cd8d`

Os blocos de testes e do cliente mudaram. Três novos agentes receberam somente a última versão das páginas. `ree_c1` e `ree_c2` resolveram a primeira dúvida sobre o segundo registro distinguindo a marca em uma instância da disputa entre duas cópias. Ambos reproduziram nos próprios ensaios a falha da chave duplicada e a recuperação. `ree_c3` distinguiu formato inválido de titular incorreto pelo número no relatório. Testou as alterações dos capítulos 5 e 6 e recuperou ambas.

As três novas transcrições encaixaram as 56 substituições. Os 47 arquivos coincidiram em caminhos, bytes e permissão de execução. Também comparamos os arquivos intermediários salvos por `ree_c3` com a extração das 13 etapas. Nenhuma diferença. O projeto final passou nos 70 casos. Não ficou dúvida relevante para a montagem. O parecer cobre agentes e dados simulados, sem leitura-piloto humana, operação financeira, envio ao GitHub ou publicação.
