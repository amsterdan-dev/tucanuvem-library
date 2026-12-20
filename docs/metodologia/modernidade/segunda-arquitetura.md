# Segunda leitura dos projetos de arquitetura e infraestrutura

Parti das apresentações em português e segui os trechos de montagem, os comandos e as provas dos capítulos revistos. Reconstituí em papel os estados esperados e procurei uma mudança que mantivesse parte dos sinais verdes. Usei apenas o material do estudante. Esta passagem não incluiu execução, consulta ao projeto privado, pareceres anteriores ou leitura-piloto humana.

## Reembolsos

Na aula 13, tracei Lia e Rui no mesmo endereço. A conta de 4.280 mais 870 centavos confere com os dois recibos. Uma cópia guardada por endereço poderia mostrar o recibo a Rui ou esconder a via de Lia depois do 404. O teste distingue esses riscos exigindo `no-store` em duas respostas 200 e na 404. A troca por `private` preserva os três códigos. A orientação de restaurar a configuração antes de compilar dá um caminho de volta. A prova alcança o cabeçalho da API. A experiência de alguém voltando à página em um navegador compartilhado exigiria outra bancada.

## Avisos

Na aula 10, comparei o histórico sem `ComChave`, o que apresenta valores contraditórios e o que traz `false` explícito. Nos dois primeiros o operador recebe `revisar` e o banco deve conservar `incerto`. A terceira resposta pode encerrar o caso com um efeito. Na aula 13, reconstituí por que, depois do aceite sem chave, uma única tentativa e um efeito são suficientes. A aula 11 usa outro leitor de JSON para a fila. Suas entradas de triagem cobrem corpo inválido, campo ausente e versão desconhecida. Seria útil repetir o campo contraditório nesse leitor também e procurar o corpo intacto na fila de erros.

## Vitrine

Na aula 03, retirei mentalmente `SetStatus`. O histograma e a etiqueta ainda marcariam erro, mas o estado do intervalo continuaria `Unset`. A prova descrita diferencia os casos e tem instrução de recuperação. A explicação menciona ainda uma interrupção da dependência sem desistência do chamador. Os três casos escritos usam sucesso, `IOException` e um token já cancelado. Uma quarta entrada com `OperationCanceledException` e token do chamador ativo distinguiria um filtro correto de um que trate toda interrupção como desistência.

## Ingressos

Na aula 13, mantive a sessão e o identificador da operação ao trocar o pedido com duas cadeiras pelo pedido da cadeira 2. A primeira tentativa deve devolver 400 e deixar o histórico vazio. A segunda ganha um único fato na versão 1. Um mapa ainda vazio sozinho aprovaria uma gravação indevida. O texto distingue o controle de leitura do corpo do ensaio com os dois servidores e da restauração dos três eventos. A restauração no mesmo servidor preserva papéis. Num destino separado essa preparação precisaria ser conferida de novo.

## Sonda

Na aula 09, mantive o livro 42 e o pedido exclusivo de XML. A rota mínima devolve JSON e o controlador da gráfica deve recusar com 406. Oferecendo JSON como segunda escolha, o controlador volta a 200. Na entrada, comparei objeto vazio, dois campos `id` e o número válido 43. A recusa dos dois primeiros antes da busca distingue o 400 da ausência real de ficha, 404. A substituição e a reconstrução têm orientação no texto. O cliente de ensaio monta cabeçalhos explícitos. O comportamento de navegação de cada navegador continua fora desse teste.

## Radar

Na aula 10, avancei a primeira leitura até o portão e deixei o segundo caixa observar a mesma vaga. Comparei os dois aceites da versão solta com o único aceite da troca atômica. No segundo ensaio, sobrescrever o titular no ramo da recusa mantém uma venda e saldo zero. O erro aparece quando o programa confronta o nome com o recibo. O retorno 25 e a restauração estão descritos. A proteção vale para os participantes que compartilham a mesma trava e não determina quem vence.

## Escala

Na aula 03, acompanhei a rejeição do motivo em dois limites de transação e a execução válida. O resultado 14 na forma solta distingue uma baixa sem recibo do par preservado na forma atômica. Trocar a atribuição por `ativa = ativa` continua encontrando Lia, mas devolve verdadeiro e verdadeiro. A saída 15 localiza a falha antes do recibo. A consulta externa inclui Rui sem recibo e mostra quem permaneceu. O recurso de observar os valores anterior e posterior está explicitamente ligado ao PostgreSQL 18.

## Virada

Na aula 07, comparei a mesma conexão local diante de duas listas de confiança. Manter a rede de loopback faria os dois caminhos indicarem HTTPS. A aula permite identificar isso pelo retorno 28 antes do cenário de agenda. Na aula 15, retirei uma resposta 503 e depois imaginei a troca apenas do identificador. Uma deixa uma tentativa pendente e a outra produz uma resposta sem tentativa correspondente. Ambas devem sair com 27. O texto explica por que a trilha íntegra pode passar com zero enquanto a operação recua para azul. O exercício depende de conservar as duas pastas de evidências e o identificador de cada rodada.

## Recuperação pelo material público

Os sumários de Reembolsos, Avisos, Vitrine e Ingressos mencionam um guia em `project/`. O leitor público não recebe essa pasta. A montagem descrita nos capítulos é utilizável sem o guia. Para reduzir dúvidas na retomada, convém indicar que o estudante pode guardar uma cópia local após uma etapa aprovada. Reembolsos também oferece dois pacotes próprios com instruções de retomada.
