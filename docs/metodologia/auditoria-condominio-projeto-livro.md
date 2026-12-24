# (27/34) Condomínio · Aplicações SaaS e Multi-tenancy com ASP.NET Core

Parti de `ad43488` para avaliar primeiro o [projeto de referência](../../books/csharp/condominio/project/README.md) e depois o [livro](../../books/csharp/condominio/pt-br/Sumário.md). A Ipê e a Maré têm a ficha 7. Mantive os exercícios de separar dados, recuperar uma oficina e atender a outra durante a troca.

## Projeto e contraprovas

Os três revisores técnicos da primeira fase convergiram num problema de recuperação. A conferência do banco chamava `Exportar` e gravava o engano sobre a cópia da manhã. Reproduzi o incidente em PostgreSQL 18.7. Ao encerrar o modo defeituoso da aula 14, a ficha estava ausente no banco e o arquivo tinha Engano e Polimento. Pintura só existia na memória do processo que acabava de terminar.

Separei `Coletar` de `Exportar`. A conferência agora consulta o banco sem escrever o arquivo. Após a interrupção a aplicação relê a cópia, compara todos os bytes e verifica as duas fichas e os recibos. No mesmo cenário de falha, encontrei Pintura e Polimento em disco. A execução correta continua restaurando as duas fichas mesmo que o chamador altere o vetor e um dos recibos durante a pausa.

Também simulei três problemas independentes em cópias descartáveis.

| Aula | Mudança de ensaio | Resultado observado após a correção |
| --- | --- | --- |
| 11 | Marcar uma vaga usada na assinatura suspensa, apesar da recusa | O caso antes aprovado acusou cobrança na suspensão |
| 12 | Alterar a versão da Ipê na tentativa de abrir Sol cedo demais | A divergência da vizinha deixou de contar como abertura prematura |
| 15 | Remover a cópia da Maré no desligamento incompleto da Ipê | A prova anterior parava no primeiro resíduo. A nova recusou o ensaio pelo estado das oficinas, com mensagem distinta da falha esperada |

Os controles agora distinguem os sintomas planejados nos capítulos, inclusive quando a leitura HTTP entrega a ficha errada e a persistência continua correta. Também conferi a exigência da sequência até a aula 16, a recusa de um destino já ocupado e a escolha de uma bancada independente.

Três novos revisores fizeram a segunda avaliação. Um apontou que uma cópia misturada já era rejeitada por conter duas fichas de número 7. Montei uma variação com o cabeçalho da Ipê, a 7 da Maré e a 8 da Ipê, ambas com recibo e marca coerentes. Ao omitir a comparação da empresa de cada item com o destino, a versão anterior ainda aprovava a aula 13. A nova interrompeu a prova por ficha de outra oficina. O revisor voltou à alteração e não encontrou outra pendência relevante.

## Primeira reconstrução

Entreguei a três agentes estudantes as páginas `2db2c5c86099`. Cada um seguiu o Sumário e reconstruiu os 28 arquivos com apoio de scripts, sem pacote. Todos perguntaram como compilar a assinatura incompleta de `Aula01`. Separei a previsão no papel da montagem executável e acrescentei a variação com as duas fichas invertidas. Os três rodaram em Docker uma prova isolada da primeira regra. A coordenação cuidou da integração com o servidor e o banco.

A1 identificou a orientação antiga de exportar novamente durante a recuperação e um problema ao trocar Lia por Rui no exercício. A nova sequência confere a recusa de Lia e a ficha inalterada antes de pedir a entrega a Rui. Assim o sucesso de Rui não pode esconder a escrita anterior. Na restauração apontei os lugares em que só coletamos os dados.

A2 pediu uma prova positiva de inclusão antes do erro 42501. Na mesma transação, com a mesma conta, inserimos a ficha 8 da Ipê e tentamos inserir a 8 da Maré. Encerramos com reversão. Também distingui o estado da assinatura do resultado da reserva e expliquei que a pausa de cadastro ocorre dentro de uma execução. Reiniciar o capítulo recria a tabela de estudo.

A3 encontrou lacunas na observação da versão exportada, na abertura de uma bancada com volumes novos e no acompanhamento das requisições durante a restauração. Passei a mostrar o serviço da ficha 7, o momento da leitura e os retornos HTTP. A conferência da recusa fica antes da entrega e do encerramento da bancada.

## Exercícios executados à parte

Usei cópias descartáveis do capítulo indicado e restaurei cada arquivo antes do próximo ensaio.

| Aula | Variação | Evidência |
| --- | --- | --- |
| 01 | Inverter as fichas com a busca apenas pelo número | A resposta duplicada passou a ser Revisão nas duas oficinas |
| 05 | Comparar a leitura com e sem a oficina definida | A sessão da aplicação viu Pintura e, sem contexto, nenhuma linha. A escrita autorizada precedeu a recusa 42501 |
| 06 | Reverter a primeira transação em vez de confirmá-la | A mesma sessão herdou zero fichas e a exceção distinguiu a ausência do defeito |
| 09 | Inverter gravações e depois ler antes da segunda | O arquivo único ficou com Pintura na inversão. Na ordem original, a leitura antecipada encontrou Pintura e o arquivo terminou com Revisão |
| 10 | Reduzir o canal para uma vaga | O produtor aguardou a vaga até o cancelamento. O texto manda restaurar as duas vagas antes de avançar |
| 12 | Retirar a condição de versão da retomada | A última chamada substituiu o plano contratado e a prova acusou “plano reescrito” |
| 13 | Ler com `ReadCommitted` | A cópia mostrou Outro enquanto ainda continha duas fichas. A prova detectou a troca de instante |
| 15 | Manter apenas a cópia da oficina que saiu | A execução comum acusou o resíduo. Conferi o arquivo presente e o recibo removido |

## Segunda reconstrução

A segunda turma montou os mesmos 28 arquivos pelas páginas `243438f9da61`.

- B1 encontrou a instrução de criação do arquivo 01 ao terminar a montagem. Pediu para esclarecer onde esperar com uma única vaga na fila. O exercício agora mostra que o consumidor retira o primeiro bilhete antes de aguardar a revogação. A aula 13 especifica que as alterações dos exemplos são feitas em memória. A 14 conta as fichas após a interrupção, sem presumir que a ausência da 7 prove a ausência da 8.
- B2 separou o recorte de compilação dos requisitos da bancada. Identificou que uma conta suspensa desde o início não exercitava a condição da assinatura na escrita. Acrescentei uma suspensão confirmada em outra conexão entre a leitura e a reserva. No servidor da última aula, o roteiro verifica a leitura de Rui na Maré, a recusa na Ipê e a discordância entre domínio e rota.
- B3 perguntou o que o sinal de recuperação demonstra sobre os dados. A montagem agora distingue a repetição da regra correta da conferência dos dados no intervalo da falha. Acrescentei a alteração isolada do cabeçalho da cópia e o caso de uma restauração que falha antes de sinalizar a pausa.

Repeti as mesmas mudanças isoladas na versão da segunda turma e na revista.

| Mudança no ensaio | Antes | Depois |
| --- | --- | --- |
| Ignorar o estado da assinatura somente no `UPDATE` | A disputa terminava aprovada | A segunda rodada revelou uma reserva na suspensão e uma vaga debitada |
| Desconsiderar a empresa do cabeçalho | A conferência ainda passava | A prova indicou cabeçalho de outra oficina |
| Confirmar a exclusão apenas da ficha 7 | A falha 42 parecia a esperada | O controle contou uma ficha restante e interrompeu o ensaio |
| Usar uma cópia de modelo antigo ao aguardar a pausa | Expiração do prazo | A tarefa da restauração propagou a causa “cópia inválida” |

## Terceira reconstrução e limites

Na terceira fase de montagem, C1 encontrou onde `montar` gera o `Program.cs`, C2 conferiu o significado de `RECUPERADA` e C3 identificou o ponto de retorno à aula 1 e o uso de outro terminal no exercício de encerramento. C3 também distinguiu a permanência de três resíduos no modo `erro` da falha ao omitir uma única remoção no modo `aula`. Nenhum dos três indicou outra lacuna relevante de montagem ou explicação.

Os nove estudantes reconstruíram os 28 arquivos por rodada, incluindo a permissão de execução, e ensaiaram a primeira regra em Docker sem dependências do banco. A coordenação comparou as montagens preservadas com o texto e o pacote. Cada uma das três passagens completas de `scripts/validar.sh` pelo material da rodada obteve 32 sucessos, 16 falhas de motivo conferido e 16 recuperações. Na última verifiquei também as respostas de leitura 200 e 403 para Rui e 403 para a divergência entre domínio e rota. A recusa sem sessão, a tentativa de Lia e a entrega de Rui produziram 401, 403 e 204.

A edição final tem 18 páginas `c1e93734bb44`. Usei os 12 primeiros caracteres do SHA-256 dos Markdown concatenados por nome para identificar cada rodada. Conferi 74 destinos locais, os 36 blocos de terminal e o inventário dos seis recursos. Os ensaios usaram empresas e identidades fictícias, um banco de laboratório, Kestrel local e uma fila em memória. As simulações de falha não representam queda de máquina ou restauração de um backup externo. Os agentes receberam o texto sem as figuras binárias e não houve teste com leitores humanos.

Em cada trio executei as aulas 14, 15 e 16 em bases distintas, uma por reconstrução. Consultei empresa, número, serviço e os bytes dos anexos. A restauração preservou Pintura, Polimento e Revisão. Após a saída restou só a ficha da Maré. No plantão a Ipê voltou a Pintura e a Maré conservou Entregue. Concluí a etapa C sem pendências relevantes identificadas. Sem envio ao GitHub ou à Railway.
