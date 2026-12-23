# (9/34) Radar · Processadores, concorrência e paralelismo com C#

A partir de `51f8584`, duas fases de três agentes técnicos examinaram o [projeto](../../books/csharp/radar/project/README.md). Dividimos a inspeção entre resultados, concorrência, limpeza dos pedidos e bancada. A coordenação fez os ensaios em cópias descartáveis com o SDK 10.0.405, sem acesso externo.

## A corrida depois do cancelamento

A segunda fase levantou uma hipótese sobre as quatro consultas em espera atrás das duas em voo. Repetimos somente `VitrinePausada.Medir()` em um laço no processo de teste. Com uma CPU, o segundo ciclo registrou duas em voo, dois avisos e **seis** iniciadas. Com duas CPUs, o terceiro registrou **quatro** iniciadas. O cancelamento tinha sido sinalizado antes da abertura do portão.

Quando uma espera termina com uma vaga já adquirida, `Portaria.Usar` agora verifica o token de novo antes de chamar o trabalho. A verificação fica dentro do `try`, pois uma interrupção ali também precisa devolver a vaga. O mesmo ensaio passou em 3.000 ciclos com uma CPU e 3.000 com duas. A prova editorial repete 32 ciclos na aula 14 e confere a contagem em cada um. A repetição amplia a cobertura. Não garante todas as intercalações possíveis nem elimina a necessidade de observar o sinal após iniciar o trabalho.

## Outras contraprovas

- **Preço parcial.** Alterar só o frete do Sul de 200 para 201 mantinha o retorno zero de `falhas todas` mesmo com 4.001 centavos. Em uma primeira repetição, a substituição textual atingiu também a expectativa. Isolamos a troca na resposta do simulador e mantivemos a previsão independente em 4.000. A divergência levou a 20, com recuperação em zero.
- **Trabalho antes da admissão.** O cálculo antecipado executava três vezes e o painel ainda aceitava 200, 503, 200. Agora observamos as execuções do lote. A antecipação deu 33. Reposta a chamada no lugar correto, o modo limitado fez dois cálculos e retornou zero. O modo excedente fez três e retornou 32.
- **Boletim inválido.** Forçamos 4.001 no boletim e marcamos a conclusão das respostas em cópia. Antes, a falha do segundo pedido do painel e a da escola vizinha podiam encerrar a prova sem observar a primeira resposta. Com os portões abertos na recuperação, as duas respostas do painel e as três do plantão chegaram ao cliente antes da saída. A falha adicional foi registrada e o erro original preservado. Restauramos os boletins e confirmamos as respostas tanto na política livre quanto na limitada.
- **Fonte fora da aula.** Um segundo ponto de entrada sob `Radar/subpasta` pode provocar CS8802 enquanto a montagem isolada continua correta. A prova agora acusa a fonte adicional e indica o caminho. Confirmamos a recusa, a recuperação do capítulo 5 em destino vazio, a recusa de sobrescrita e a retomada do 15. As duas cópias coincidiram com as transcrições. Rodamos `./m encontro juntas` e `./m plantao justo` nelas.
- **Cota.** Com uma CPU, `./m ambiente 2` saiu com 10 e `./m ambiente 1` passou. O roteiro de recuperação agora interrompe a sequência na primeira falha e isola o projeto Compose por tentativa.

## Montagem a partir do texto

Atualizamos os capítulos 7, 9, 14 e 15 com a nova referência. A prova em Docker percorreu os 15 capítulos. Conferiu seis comparações do lote completo com cada grau de paralelismo, os desvios intencionais, o cancelamento e as duas escolas do plantão. Comparamos 24 arquivos finais, inclusive a permissão de execução do atalho. O critério é o resultado de cada divisão, sem exigir ganho fixo de velocidade.

A primeira turma de agentes recebeu só as páginas em português (`ea181b8fdb78`, prefixo de SHA-256 do Markdown concatenado por nome). Cada estudante partiu do [sumário](../../books/csharp/radar/pt-br/Sum%C3%A1rio.md) e entregou a mesma árvore de 24 arquivos antes da comparação.

- `rad_a1` perdeu uma fatia do lote, obteve 18 e recuperou as seis comparações. A dúvida sobre o local da medição do pico é respondida no capítulo 3.
- `rad_a2` errou o titular e recuperou o estado correto (25 e 0). O exercício do capítulo 10 agora mostra que uma troca bem-sucedida seguida de outra que falha deixa uma reserva parcial.
- `rad_a3` antecipou o cálculo e recuperou o painel (33 e 0). A1 e A3 perceberam a troca de unidade no capítulo 14. Passamos a separar seis pedidos das escolas, dezoito consultas cobradas e as sondas gratuitas. A figura do capítulo 8 estava fora do material isolado. Conferimos sua presença na edição.

As duas correções dos exercícios preservaram o código. Reextraímos os 15 estados e comparamos com os já executados, sem diferenças.

## Confirmação e nova leitura

A segunda turma começou sem o histórico da primeira, com as páginas `8f37b42fd9e1`. As três entregas reproduziram os 24 arquivos. Duas contraprovas adicionais mudaram a explicação.

- `rad_b1` recuperou a fatia perdida e contrariou a previsão sobre dar duas permissões a B no modo justo. A conferência do saldo já falha na primeira rodada. Para mostrar a finalidade da segunda, mudamos apenas a recusa por cota de B para 503. A recebeu 429 normalmente. Com B à frente a prova devolveu 35 apesar das duas vagas livres. Restauramos a recusa 429 e obtivemos zero. O capítulo 15 agora usa esse exemplo.
- `rad_b2` perdeu o terceiro pedido no modo imediato do canal (30) e conferiu os três com espera (0), sem identificar lacuna relevante.
- `rad_b3` conferiu as duas falhas com um e dois registros (20 e 0). Com um redirecionamento local contou quatro GETs no servidor para três entradas no cliente. Ao desfazer o desvio, voltou a três. O capítulo 7 distingue entradas em `Ler` de requisições recebidas.

Os três agentes da segunda turma releram as duas páginas e repetiram a montagem em pastas separadas. Na edição `ee915b87280c`, os 24 arquivos voltaram a coincidir e os 31 destinos locais do texto existem. A extração dos quinze estados permaneceu idêntica à do ensaio em Docker. Nenhuma pendência relevante foi apontada na releitura.

São ensaios locais de agentes, sem avaliação humana, carga de produção ou medição em hardware físico dedicado. As execuções dos estudantes foram focadas em falhas e recuperação. A coordenação conferiu o percurso integrado. Nenhuma publicação fez parte da revisão.
