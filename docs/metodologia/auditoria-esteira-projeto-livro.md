# (15/34) Esteira · Programação assíncrona, concorrência e internals do .NET

Revisão local em português da base `94e69ef`, com agentes independentes. Primeiro foi examinado o [projeto](../../books/csharp/esteira/project/README.md). A reconstrução começa pelo [sumário](../../books/csharp/esteira/pt-br/Sumário.md) e abrange a montagem e as vinte aulas.

## Software de referência

Na primeira fase, a revisão dos dados encontrou uma divergência na aula 19. Com `bash montar 19 erro`, os 12.582.912 bytes já tinham sido lidos, mas a primeira confirmação indicava 16.384 linhas. O contador media a cópia em memória. Agora acompanha o leitor original. O ensaio com retenção contou 24.576 e acusou a leitura integral. O incremental marcou 16.384, o limite de quatro lotes de 4.096 posições. Um está no banco, dois cabem na fila e o produtor pode estar esperando com mais um.

A revisão de concorrência encontrou duas falhas que as provas deixavam passar. Em cópias com o SDK do curso, a troca do token da leitura por `CancellationToken.None` ainda interrompia o laço depois de três itens. Uma leitura suspensa ignorou a desistência. O novo teste da aula 8 sinaliza que a leitura começou, cancela nesse intervalo e exige a exceção com o token do pedido. Na aula 11, permitir que o terceiro trabalho prosseguisse apesar da falta de vaga também passava. A prova conta duas entradas antes de abrir o portão e três no fim. As duas variações foram detectadas e o código restaurado passou.

Na revisão do ambiente, a bancada de nome fixo podia compartilhar tabelas entre cópias. A receita do manual usa um identificador aleatório e remove apenas o ensaio ao sair. No roteiro antigo, a seleção das aulas numa cópia sem `20.cs` terminou na 19 com sucesso. O novo validador parou antes de compilar, identificando o arquivo ausente. No projeto íntegro, `bash validar 08 11 19` exibiu em cada caso o sucesso, a falha intencional com código 42 e a recuperação.

Na segunda fase técnica, três revisores reexaminaram o percurso dos dados, a concorrência com a persistência e o ambiente com seus testes. Nenhum novo problema relevante. Também rodei `bash diagnostico erro 18` e `bash diagnostico aula 18` em Docker. Nas duas passagens foram produzidos contadores, trace e retrato da memória da aplicação de treino. Com retenção o histórico tinha 128 cópias. Na volta ao modo normal tinha zero. Os arquivos de diagnóstico ficaram apenas no contêiner temporário.

## Livro e montagem

Atualizei a abertura da bancada, a instrução para verificar o conjunto completo e as aulas 8, 11 e 19. A montagem manual resultou em 33 arquivos. O pacote `arquivos/esteira.tar.gz` foi gerado com a lista positiva de `scripts/arquivos` em Docker sem rede. A conferência verificou os caminhos, o conteúdo, as permissões e o inventário de seis recursos. Foram encontrados os 90 destinos de links locais.

Com `bash .github/validar-livro.sh esteira` na cópia de ensaio, a passagem completa conferiu o pacote com a referência e os blocos das vinte aulas com as fontes. Para cada número, `bash validar` passou pelo modo correto, código 42 com a causa prevista no defeituoso e recuperação. Passaram ainda as oficinas 1, 3, 13 e 16. A API local respondeu 409 na disputa da aula 17 e 200 na repetição.

Em bancada separada, a montagem pelo texto executou `docker compose run --rm -T dev bash montar 20 aula escala`, limitada a 536.870.912 bytes de memória para o programa. Parou após 1.048.576 linhas, retomou e chegou à posição 10.000.000 com zero divergências. No intervalo do programa foram 74,09 segundos com pico residente de 75 MiB. Uma consulta independente com `psql` encontrou as dez milhões de posições entre 1 e 10.000.000, 10.030 recusas e soma dos saldos igual a 50.000.005. Essa observação não substitui as medições anteriores nem mede a disponibilidade da consulta de preços das lojas.

### Primeira turma

Os três agentes partiram só das páginas em português (`cbdb77528c7c`), com transcrição assistida por scripts e sem o pacote. Cada montagem preservada coincidiu com os 33 arquivos, inclusive a ausência de quebra no fim do JSON e a permissão do atalho. As provas próprias usaram cópias sem o driver para os trechos que dispensam acesso ao banco. Os ensaios da coordenação conservaram o driver e a trava originais.

- A1 e A2 precisaram interpretar a instalação do sumário como a preparação do laboratório. A1 testou as aulas 1 a 13 e provocou as falhas dos exercícios 12 e 13. A2 testou 2, 3 e 13 e observou a perda da causa pelas exceções do conjunto.
- A3 confirmou pelo Compose a dependência do banco mesmo nas aulas iniciais, conferiu as treze primeiras etapas e as variações 12 e 13. Comparou o estado da leitura com e sem a causa. A coordenação rodou `bash validar` nas montagens A1, A2 e A3 para os números 08, 11 e 19 respectivamente. Cada uma recuperou o resultado após a falha.
- Na oficina invertida da aula 13, os três mostraram que observar só a exceção externa e uma ficha entregue não basta. A fonte relança a mesma exceção com e sem a causa no canal. O novo exercício separa as duas tarefas. A prova em Docker confirmou uma ficha e envio em `Faulted` nos dois casos. A leitura mudou de `Faulted` para `RanToCompletion` ao omitir a causa e voltou a `Faulted` ao restaurá-la.

Esclareci também os pré-requisitos no sumário, com indicação da montagem, e o uso do arquivo `m` já disponível na aula 1. A segunda extração conferiu os mesmos arquivos e 91 destinos locais.

### Segunda turma

Na edição `ab9d0db4e4e9`, B1 confirmou o Compose, compilou até a aula 13 e viu a leitura mudar de estado ao trocar a conclusão do canal. Restaurou a prova original. B2 testou a variação da aula 10. Proteger somente a escrita preservou o erro com 790 centavos nessa passagem. Proteger a soma levou aos 1.040 esperados. B3 comprovou a recuperação na aula 13 e refez as contas finais. Na coordenação rodei separadamente `bash validar 13`, `bash validar 17` e `bash validar 20` sobre cópias dessas três montagens. As três recuperaram o resultado. Na última, a alteração de uma oferta conservou as 12.293 posições, mas a conferência de conteúdo indicou uma divergência até a restauração.

Antes de receber as regras de leitura, B3 consultou o estado do Git e o resumo da arquitetura do leitor, sem consultar uma solução do laboratório. Mantive sua prova como complemento e pedi outra reconstrução independente para a terceira leitura restrita às páginas.

B4 reconstruiu os 33 arquivos e provocou as duas falhas previstas no exercício da aula 12 com recuperação. Identificou que, no plantão da aula 18, a coleta podia encerrar o processo antes do registro do pulso. Na aula 19 a pergunta sobre os trabalhadores exigia uma medida ausente. B1 também teve de esperar o arquivo `Base.cs` para localizar o volume.

Na prova da coordenação, `bash validar 05` deu pulso verdadeiro, falso e verdadeiro. Nas duas coletas com `bash diagnostico` para a aula 5, o arquivo de estado não registrou o pulso. Vi duas ocorrências de `Task.SpinThenBlockingWait` nas pilhas com bloqueio e nenhuma na passagem assíncrona. A aula 18 separa esses ensaios. Com o atraso de destino a zero, `bash validar 19` preservou as contagens 16.384 e 24.576 na primeira confirmação, acusou a leitura integral e recuperou a leitura incremental. O exercício agora compara vazão, tempo, amostras e linhas. A montagem pede a localização do volume depois da criação do arquivo.

A edição `7376494a5662` foi conferida por B1, B2 e B4 nas três páginas ajustadas. Nenhum problema relevante permaneceu. Os blocos continuaram iguais aos da segunda turma. A conferência dos caminhos, bytes e permissões das três releituras coincidiu com a referência. São provas locais em ambientes descartáveis, sem execução por uma turma humana nem publicação.

A checagem editorial encontrou uma segunda entrada para a montagem no início do sumário. Mantive uma única entrada no fim e indiquei como chegar ao apêndice pela aula 1. B1, B2 e B4 confirmaram o percurso de ida e volta na edição final `fc18bd887739`, com as vinte aulas em ordem. São 90 destinos locais, sem mudanças nos arquivos ensinados.
