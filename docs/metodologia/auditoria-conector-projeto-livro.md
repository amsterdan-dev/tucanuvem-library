# (22/34) Conector · Design avançado de APIs e integrações públicas

Parti da base local `f8996db`. Três agentes em cada fase examinaram o [projeto de referência](../../books/csharp/conector/project/README.md). Os estudantes começaram separadamente pelo [Sumário](../../books/csharp/conector/pt-br/Sumário.md). Todos os exemplos envolvem lojas fictícias e bancos de estudo.

## Primeira fase do projeto

O programa anterior recuperava as 16 etapas previstas. Duas provas complementares expuseram divergências.

1. **O recibo sem desfecho.** O caixa 9 recebia 202, conseguia uma concessão e permanecia em 0%, com instrução de repetir em dois segundos. O trabalhador só constrói o diário 7. Preservei o aceite que a aula 9 ensina. A consulta de estado agora informa `caixa_indisponivel`, sem instrução de repetição. Verifiquei também que o trabalho indisponível fica sem concessão e sem arquivo. A edição distingue essa resposta final de uma espera pelo caixa 7.
2. **A rota de outra versão.** Apontei a consulta da v1 para a v2 em uma cópia. A antiga prova aceitava a resposta, pois procurava “790” no texto. A prova nova a recusou. Agora confere o status, o tipo do conteúdo, o ID e os formatos distintos. Também fixei na prova do capítulo 7 as datas de depreciação e retirada, a referência ao guia e a separação dos avisos.
3. **Montagem incompleta.** O validador percorria os arquivos encontrados. Retirei a aula 16 em cópia. A verificação passou a indicar qual arquivo faltava antes de iniciar o percurso completo. O ensaio editorial também exige os 16 arquivos numerados.
4. **Entrega.** A leitura da pendência termina e devolve a conexão antes da chamada HTTP. A confirmação posterior usa outra conexão. Depois da interrupção, a loja já deve ter aplicado o efeito e o pedido precisa continuar pendente de confirmação.

## Segunda fase do projeto

- A v2 aceita dígitos com zeros à esquerda. A primeira correção seria restritiva demais com `"0790"`. Formatei o total com quatro posições numa cópia. A prova do portal e o cliente TypeScript mantiveram os 790 centavos. A v1 continua exigindo um número inteiro.
- A perda de precisão da aula 6 precisa mostrar que o cliente terminou normalmente e leu exatamente um centavo a menos. Fiz a resposta do caso grande mudar para 404 numa cópia. O validador recusou a execução como falha inesperada. No ensaio de arredondamento, distinguiu 9.007.199.254.740.992 de 9.007.199.254.740.993.
- O nome fixo do projeto Compose podia juntar os bancos de duas cópias. A preparação usa um identificador por bancada e ensina a guardar o nome para a retomada. Corrigi também a descrição da duplicação de um alerta no mapa do projeto.

## Provas locais

Conferi o portal em Chromium com teclado, 360 pixels no tema escuro e 1.150 no claro. Nas duas versões e nos dois tamanhos, o caixa 7 respondeu 200 com o valor correto e o 8 respondeu 404. Não observei transbordamento horizontal. Usei a rede do próprio contêiner do portal sem publicar a porta na máquina.

## Primeira leitura do livro

Três agentes em papel de estudante montaram de forma independente os 34 arquivos a partir de 18 páginas, sem consultar o projeto ou o pacote. O conteúdo e os modos dos três conjuntos coincidiram com a montagem pelas páginas. Cada estudante compilou em separado uma regra, da aula 1, 2 ou 5, viu o código 42 e recuperou o comportamento. A integração das cópias congeladas ocorreu em bancos separados. Conferi por SQL a conclusão e o caixa indisponível na 10, a geração e a ausência de concessão na 11, o recebimento e o alerta do pedido na 16.

Os 16 ciclos do validador passavam nessa versão. A turma identificou condições que escapavam às provas e pontos em que o leitor poderia tomar uma decisão errada.

- **Cliente e contrato.** A resposta do caixa precisa conter o número pedido. No caso de renomeação, a recusa do cliente Go precisa mencionar a ausência de `totalCentavos`. Um novo campo da loja deve ter adesão explícita, pois o cliente instalado é estrito. O guia da v2 ensina a passar do inteiro para dígitos em texto preservando os centavos. O teste do portal procura o `href` e o texto reserva a prova do JavaScript para o navegador.
- **Limite de página.** A sequência 1, 3, 4 também caberia em uma única resposta incorreta. O percurso agora observa as duas páginas do próprio laço. Uma cópia com o limite excedido foi recusada, assim como outra com o número do caixa trocado.
- **Identidade do pedido.** Comparei os números dos corpos com o endereço dos recibos. Num ensaio acrescentei uma operação sem alterar o recibo devolvido. A verificação final recusou esse pedido excedente.
- **Reenvio após uma mudança de versão.** A mesma atualização grava o CSV e o corpo do aviso. Cada tentativa lê esses bytes. Numa cópia troquei a ordem dos campos na gravação, mantive o emissor e conferi a igualdade com o corpo recebido e o alerta único. A consulta final também confere parceiro, chave e caixa.
- **Uso do laboratório.** Distingui as formas equivalentes do comando, a saída do terminal interno, a identificação da bancada antes da escrita e a consulta SQL entre tentativas. Expliquei as três requisições e as duas visitas aceitas na aula 13. O encerramento inclui a verificação completa sem número de aula.

Outros três revisores técnicos examinaram as alterações no projeto antes da segunda leitura. Não indicaram nova pendência substancial.

## Segunda leitura e nova conferência

A segunda turma partiu de pastas vazias. Os três conjuntos de 34 arquivos coincidiram com a edição recebida. Os estudantes testaram as regras das aulas 1, 2 e 5 em recortes temporários sem banco. As três montagens tiveram integração com os clientes e o banco coordenada separadamente. A primeira solução terminou a operação com os bytes do aviso, a segunda barrou o trabalhador anterior e a terceira reconciliou o pedido com a entrada e o único alerta.

A revisão dessa turma trouxe novos casos concretos.

1. **Contrato que o navegador não consegue usar.** Mudei `get` para `post` só no documento. A verificação anterior passou. Agora o portal e o ensaio procuram a operação documentada. Os revisores técnicos também encontraram uma rota com 7 fixo que enganaria o exemplo de sucesso. Exigi o marcador `{id}` antes de fazer a chamada e acrescentei o pedido do caixa 8, que deve devolver 404. Os modelos sem GET e com caixa fixo foram recusados nas cópias de teste.
2. **Recusa confundida com JSON inválido.** Repeti a chave de encerramento trocando o caixa 7 pelo 9. Antes o leitor do corpo vazio levantava `JsonException`. Agora o erro identifica a repetição e o HTTP 409. Os clientes conferem o estado antes do recibo. A prova do envio recusa tentativas no início e em 50%.
3. **Explicação do erro.** Um limite de 50 no endereço seguinte ainda devolvia a venda 4. A prova passou a conferir limite e filtro e detectou essa mudança. Enviei um número onde o painel esperava dígitos em texto. O processo falhou e o diagnóstico mostrou `extrato inválido`. A aula 6 diferencia a recusa de uma leitura imprecisa que termina com sucesso.
4. **Exercícios e retomada.** Esclareci os blocos repetidos da montagem, a recuperação da soma de 790, a hora de seguir o endereço do recibo e a ordem das consultas. Corrigi a referência a `AvisoPendente` e os títulos sobre o empate das vendas e as duas recusas no lote. Preservei os nomes de arquivo e os destinos dos links.

Os três estudantes refizeram as partes alteradas em cópias independentes, com seis arquivos de código e suporte diferentes dos originais. Conferi os 34 arquivos de cada revisão. Em três bancos, comparei o recibo com o pedido após cada passagem na aula 8 (uma linha em ambos os casos, conflito com 202 no defeito e 409 na recuperação), dois parceiros distintos com a chave `manha` na 10 e a igualdade do corpo do aviso na 16. Na releitura também antecipei a conferência do estado da consulta do caixa 9 e tratei o documento JSON nulo no portal.

## Reconstruções em português do Brasil

Cada agente recebeu só as páginas da sua edição e o espaço para a própria tentativa. Os códigos na tabela identificam os agentes. Cada linha representa três tentativas distintas, da pasta vazia à aula 16. Identifiquei as edições pelos doze primeiros dígitos do SHA-256 das páginas concatenadas em ordem de nome.

| Edição | Primeiras decisões dos estudantes |
| --- | --- |
| `2761e480d697` | A1 concluiu a infraestrutura antes da primeira aula. A2 conferiu os blocos repetidos e investigou o número do caixa. A3 distinguiu o mínimo do parâmetro da regra de identidade do relatório na resposta. |
| `225ab809a5ed` | B1 retomou desde o cálculo de `sufixo`. B2 e B3 compararam os arquivos repetidos antes de avançar. Os três reaplicaram em separado as mudanças da edição `06c170487af8`. |
| `a1267f839fbe` | C1 retomou sem sobrescrever o contrato nem o atalho. C2 separou a venda de 300 centavos e explicou a diferença entre 790 e 1.090. C3 distinguiu o 404 prometido do corpo adicional da v1. |

A transcrição assistida por scripts copiou da Montagem A os 18 arquivos nomeados e dos capítulos as 16 aulas. Os estudantes escolheram a ordem e compararam os blocos repetidos. SDKs gerados, binários e adaptações para as provas individuais ficaram fora das tentativas. Comparei caminhos, bytes e permissões de execução de cada conjunto com a edição correspondente. As três reconstruções finais coincidiram integralmente e não apontaram outra lacuna relevante.

Os agentes C1, C2 e C3 novamente executaram recortes independentes em Docker, respectivamente sobre unidade, ausência e paginação, com o ciclo de códigos 0, 42 e 0. A conferência do portal final em Chromium incluiu cinco variantes de documento em cada largura. A página explicou o verbo ausente, o contrato nulo, o caixa fixo, o HTTP 503 e o JSON ilegível. O botão voltou a aceitar comandos depois de cada caso.

## Decisão

A edição `a1267f839fbe` fecha o ciclo local. Na bancada descartável, `bash .github/validar-livro.sh conector` executou `scripts/validar.sh` em Docker. Comparei os 34 arquivos do pacote com a transcrição, os blocos obrigatórios com a referência, o inventário dos seis recursos e os 74 destinos de links locais. Conferi a sintaxe dos 34 blocos de terminal. A execução com os clientes Go e TypeScript e PostgreSQL apresentou 32 sucessos, 16 falhas deliberadas com saída 42 e motivo idêntico ao de `criterios` e 16 recuperações, também nas três versões de leitura anteriores.

Nas montagens C1, C2 e C3 executei respectivamente `bash validar 10`, `bash validar 11` e `bash validar 16` em serviços de desenvolvimento com um banco por cópia. As três passaram pelo ciclo de falha e recuperação. Conferi os resultados com SQL, inclusive o corpo persistido e o pedido único. Executei o percurso completo sobre o pacote equivalente. A equipe foi composta de agentes. A prova cobre a oficina local com dados fictícios e um navegador, sem exercício de produção, indisponibilidade externa prolongada ou pesquisa com turma humana. Sem envio ao GitHub ou à Railway.
