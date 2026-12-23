# Radar · guia do projeto

[Sumário](../pt-br/Sum%C3%A1rio.md) · [Padrão editorial](../../../../docs/didatica.md) · [Roteiro de provas](../../../../docs/validacao.md)

Os 15 capítulos formam três partes. A primeira separa espera, concorrência e custo de CPU. A segunda reproduz falhas de coordenação e protege recursos. A terceira mede o que chega ao painel sob carga e fecha com um parecer de plantão. O aluno parte de uma pasta vazia e constrói os arquivos a partir do texto. Esta pasta guarda a referência. Os roteiros em `scripts/` apoiam a conferência editorial e são dispensáveis para estudar.

## Repetir manualmente

Use uma cópia de trabalho em `project/` com Bash, editor e Docker com Compose para Linux. A imagem inclui todas as ferramentas de desenvolvimento. O motor precisa acessar o registro na primeira utilização. Dentro do contêiner só há loopback. Cliente e servidor da feira executam no mesmo processo, com portas efêmeras. Os capítulos 14 e 15 usam duas instâncias de Kestrel no mesmo processo, uma para a origem e outra para a API. Nenhuma porta é publicada. Cada chamada descarta o próprio contêiner e as lojas fictícias. O código e as saídas de compilação permanecem na pasta montada.

```bash
# Máquina A
export COMPOSE_PROJECT_NAME=radar-manual
export DEV_UID="$(id -u)" DEV_GID="$(id -g)"
docker compose config -q
docker compose run --rm -T dev dotnet --version
docker compose run --rm -T dev dotnet build Radar -c Release -warnaserror
docker compose run --rm -T dev dotnet run --project Radar -c Release -- ambiente
docker compose run --rm -T dev dotnet run --project Radar -c Release -- pacotes 2
docker compose run --rm -T dev dotnet run --project Radar -c Release -- fila
docker compose run --rm -T dev dotnet run --project Radar -c Release -- pausa pendente
docker compose run --rm -T dev dotnet run --project Radar -c Release -- pausa pronta
docker compose run --rm -T dev dotnet run --project Radar -c Release -- encontro juntas
docker compose run --rm -T dev dotnet run --project Radar -c Release -- paralelo 480 2
docker compose run --rm -T dev dotnet run --project Radar -c Release -- falhas todas
docker compose run --rm -T dev dotnet run --project Radar -c Release -- cancelar usuario
docker compose run --rm -T dev dotnet run --project Radar -c Release -- cancelar prazo
docker compose run --rm -T dev dotnet run --project Radar -c Release -- limite liberar
docker compose run --rm -T dev dotnet run --project Radar -c Release -- vaga trocar
docker compose run --rm -T dev dotnet run --project Radar -c Release -- caixas ordem
docker compose run --rm -T dev dotnet run --project Radar -c Release -- pool aguardar
docker compose run --rm -T dev dotnet run --project Radar -c Release -- canal esperar
docker compose run --rm -T dev dotnet run --project Radar -c Release -- painel limitar
docker compose run --rm -T dev dotnet run --project Radar -c Release -- plantao justo
docker compose down
```

Para experimentar a CLI, use `docker compose run --rm dev bash` e depois `exit`. O capítulo 1 inclui observação de arquivos e diagnóstico de argumentos. O aviso de que não há recursos para encerrar é esperado após os comandos descartáveis. Para uma instalação limitada, defina `export RADAR_CPUS=1` antes dos testes. Não defina `DOTNET_PROCESSOR_COUNT` para simular uma cota. Uma configuração do runtime e um limite imposto pelo motor têm efeitos diferentes.

### Comandos breves e falhas esperadas

Rode os casos negativos em um Bash interativo e confira `echo "$?"` imediatamente. `./m help` lista os modos, `./m dotnet` repassa argumentos ao SDK e `./m shell` abre um terminal. O comando `./m down` encerra o projeto. Os exercícios que alteram código devem ser feitos em cópias separadas.

| Capítulo | Comando | Critério |
| --- | --- | --- |
| 1 | `RADAR_CPUS=1 ./m ambiente 2`, depois `RADAR_CPUS=1 ./m ambiente 1` | 10 e 0 com a cota aplicada. Diagnóstico do processo e da thread, processadores visíveis e arquivo de cgroup quando disponível. |
| 2 | `./m pacotes 2` e `./m pacotes 480` | 0. Oito visitas, sete aceitas, soma 37800 na amostra. Perder a igualdade no teto retorna 11. Divergência de visitas no lote retorna 12. |
| 3 | `./m fila` | 0. Três visitas, pico 1, nenhuma pendente e Sul por 4000. A ordem incorreta devolve 13, escolher Norte devolve 14 e contadores divergentes devolvem 15. |
| 4 | `./m pausa pendente` e `./m pausa pronta` | 0. As ordens diferem e o desconto é 3900. Fingir o valor pronto no primeiro caso devolve 16. |
| 5 | `./m encontro fila`, depois `RADAR_CPUS=1 ./m encontro juntas` | 17 com uma chegada e HTTP 409. Depois 0 com três visitas em andamento e a mesma escolha do capítulo 3. |
| 6 | `./m paralelo 480 1` e `./m paralelo 480 2` | 0. Seis igualdades por grau com 110592000 visitas, 6312574 aceitas e soma 35031924984. Omitir a última fatia devolve 18, divergência no lote devolve 19. |
| 7 | `./m falhas primeira` e `./m falhas todas` | 20 e 0. Duas falhas agregadas, uma ou duas registradas. O parcial deve ser Sul por 4000. Alterar o frete em um centavo também devolve 20. A compra permanece suspensa. |
| 8 | `./m cancelar local`, `./m cancelar usuario` e `./m cancelar prazo` | 21, 0 e 0. Com cancelamento propagado a origem observa um cancelamento. Limpeza com zero ativos. 22 sinaliza resposta inesperada. |
| 9 | `./m limite reter` e `./m limite liberar` | 23 e 0. Um pedido cancelado na fila, outro executado. Ao adquirir a vaga, a portaria verifica de novo o token antes de começar o trabalho, já sob a proteção do `finally`. Restam uma e duas vagas, respectivamente. 24 aponta falha no roteiro. |
| 10 | `./m vaga ler` e `./m vaga trocar` | 25 e 0. Duas leituras da única vaga, duas vendas na versão defeituosa e uma com a troca atômica. |
| 11 | `./m caixas ciclo` e `./m caixas ordem` | 26 e 0. Duas esperas circulares ou dois atendimentos. As duas permissões voltam. 27 indica quebra da prova. |
| 12 | `./m pool bloquear` e `./m pool aguardar` | 28 e 0. No bloqueio, fila pendente e nenhum trabalhador livre. Nos dois casos o recibo chega até o fim. 29 exige rever a configuração ou a janela de observação. |
| 13 | `./m canal perder` e `./m canal esperar` | 30 e 0. O leitor termina nos dois casos, mas recebe dois ou três identificadores. 31 sinaliza premissa violada. |
| 14 | `./m painel exceder` e `./m painel limitar` | 32 e 0. Duas consultas em voo recebem o cancelamento. O painel completa nove consultas e executa três cálculos no modo exceder e dois no modo limitar. Um pedido recusado com 503 não pode calcular o lote. Enquanto o primeiro ocupa uma vaga, o segundo recebe 200 ou 503. A repetição recebe 200 com conteúdo íntegro. 33 indica desvio da bancada. |
| 15 | `./m plantao solto` e `./m plantao justo` | 34 e 0. Dois sucessos em cada rajada. B recebe 503 na primeira e 200 na segunda, quando A2 recebe 429. A prova inverte os papéis e exige os mesmos resultados para A e B2. A3 confirma a recuperação. 35 indica falha de controle. |

Argumentos inválidos devolvem 2. Evite transformar uma duração ou a ordem de chegada das requisições simultâneas em condição de aprovação.

## Reconstruir o livro

Na raiz de `tucanuvem-library`, o [executor](../../../../.github/validar-livro.sh) usa o serviço `dev` e monta os originais para leitura. A montagem temporária começa vazia. A prova em C# restringe os arquivos por etapa, recusa trechos ausentes ou repetidos, compila em Release e verifica estado, saída e retorno. Na última aula repete os dois lados das experiências dos capítulos 7 a 15 e compara byte a byte os arquivos do aluno com a referência. Também recusa fontes C# extras em `Radar/` fora de `bin/` e `obj/`. Não executa blocos de terminal extraídos do livro na máquina. O ensaio dos atalhos que chamam Docker é separado. Na etapa 14, uma cópia repete a prova em memória de `VitrinePausada` 32 vezes antes de seguir até a API. Exigimos duas chamadas em voo, dois avisos e só duas chamadas iniciadas em cada ciclo. Essa repetição aumenta a chance de encontrar a corrida. Não demonstra que todas as ordens de execução foram cobertas.

```bash
# Máquina A, raiz do acervo
bash .github/validar-livro.sh radar
```

O executor do acervo fixa `DOTNET_PROCESSOR_COUNT=2` no executor comum. A primeira prova usa o valor visível ao processo e força uma previsão incompatível. O exercício manual de cota real é feito fora dessa configuração. Para verificar a sensibilidade a um erro no texto, em cópia descartável substitua `OrderBy(o => o.Total)` por `OrderBy(o => o.Livro)` apenas no arquivo de aula 03. Mantenha a referência intacta. Exija que o processo pare no capítulo 03 com retorno 14 do Radar e `escolha=Norte entregue=4300`. Restaure a aula e execute a sequência inteira.

### Recuperar uma etapa isolada

Em `project/`, forneça um número de dois algarismos de `01` a `15`. A edição é montada para leitura e a cópia é gravada na subpasta `etapas/` ignorada pelo Git. A recuperação apenas monta os fontes até a etapa pedida. O comando anterior continua sendo a verificação integral.

```bash
# Máquina A
(
  set -eu
  export DEV_UID="$(id -u)" DEV_GID="$(id -g)"
  id=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
  export COMPOSE_PROJECT_NAME="radar-etapa05-${id:?}"
  docker compose run --rm -T -v ../pt-br:/pt-br:ro dev bash scripts/validar.sh 05
  cd etapas/05
  trap './m down' EXIT
  ./m help
  ./m encontro juntas
)
```

O roteiro recusa um destino existente. Se houver uma experiência a preservar, guarde-a em outra pasta antes de pedir uma nova cópia. Evite usar um projeto Compose de outra pessoa ou limpar globalmente imagens e volumes.

## Registro de 18 de dezembro de 2026

- Bancada Linux x64 com Intel Core i5-1235U, Docker Engine 29.10.2, Compose 5.8.1, SDK 10.0.405 e ASP.NET Core 10.0.16. O SDK avisou sobre a verificação de workloads opcionais. O build com avisos de compilação tratados como erros passou. O projeto não instala pacotes externos.
- Conferidos comandos extensos, atalhos, terminal e recompilação após edição e restauração no `dotnet watch`. Com cotas de 1, 1,5 e 2 CPUs, o processo indicou 1, 2 e 2 processadores. A cota de uma CPU não impediu o encontro das três chamadas.
- Recuperadas as 15 etapas, da primeira com seis arquivos à última com 24. Conferidos o atalho em cada etapa, o bloqueio de destino existente, o encontro da aula 05 e o plantão na cópia da aula 15. A execução integral confirmou os desvios e comparou os 24 arquivos finais byte a byte. A troca do critério de frete apenas no Markdown da aula 03, em cópia descartável, foi rejeitada com Norte e retorno 14.
- Nas aulas 07 a 15 foram verificados os comandos longos e os atalhos. Sem o token na espera da origem, o teste da aula 08 atingiu o prazo de segurança. O ciclo dos caixas foi reproduzido também em 12 repetições. O teste do pool usa teto artificial e processo descartável. O ensaio do canal inverteu a leitura e a espera pela escrita, observou o cancelamento e recuperou os três itens depois da restauração.
- Sob cotas de duas CPUs e uma CPU, o plantão preservou dois sucessos por rodada. A política por escola permitiu atender A e B. Nos dois casos a chamada posterior teve sucesso e as permissões voltaram. A prova controla a ordem de admissão. Não mede capacidade de produção nem assegura justiça sob uma sequência arbitrária de clientes.
- Leitor fixado em `e68a6a07b54abd9d4ecb593531bfae75e02f7d6f` com Node 26 no Docker e `TEST_R2` desativado. Os 14 testes locais passaram. Uma edição em português com sumário e 15 capítulos. No Chromium a 390 e 1366 pixels, conferidos a navegação, a largura, os 138 blocos e a cópia do primeiro bloco de cada capítulo. O projeto ficou fora do catálogo.
- No cálculo de 480 opções por categoria, seis rodadas por processo com ordem alternada. Sob cota dois e grau dois, as medianas de parede foram 114,65 ms no direto e 57,15 ms nas fatias em uma série. Sob cota um, foram 124,95 e 132,55 ms. A aula registra os intervalos e a repetição. São observações desta bancada sem isolamento de outros processos, insuficientes para prever capacidade ou latência de produção.
- O laboratório compartilha CPU entre cliente e servidor, simula a espera na origem e transporta os pedidos por HTTP no loopback. O encontro força a sobreposição. A experiência não mede uma rede externa nem executa uma API pública de produção. Não houve leitura-piloto humana.

## Mapa de decisões e provas

Use cada linha para conferir a previsão do estudante e exigir uma explicação do resultado antes de passar ao próximo capítulo.

| Etapa e ponto de partida | Pergunta | Evidência | Falha deliberada | Transferência |
| --- | --- | --- | --- | --- |
| 01 · máquina anunciada com 12 CPUs | O que o processo enxerga? | Cota e contagem vistas de dentro | Exigir duas sob cota de uma | Dimensionar uma réplica |
| 02 · três prateleiras | O que ocupou a CPU? | Tempo decorrido, CPU do processo e conferência à mão | Perder os pacotes no limite de preço | Investigar uma exportação |
| 03 · três lojas | Quantos pedidos ficaram pendentes juntos? | Diário da origem, total entregue e pico | Escolher pelo preço sem frete | Comparar rotas de entrega |
| 04 · tarefa pendente | O que acontece ao chegar a um await? | Ordem dos marcos com portão fechado e aberto | Presumir suspensão na tarefa concluída | Explicar um cache assíncrono |
| 05 · consultas independentes | Como provar a sobreposição? | Encontro de três chamadas no Kestrel | Aguardar a primeira antes de iniciar a segunda | Planejar a tela de matrícula |
| 06 · cálculo sequencial correto | Como dividir o trabalho? | Mesmas contagens e somas sob graus distintos | Omitir uma fatia | Dimensionar um lote com cotas |
| 07 · loja instável | Quais falhas observar? | Exceções por origem e resultado de WhenAll | Perder uma falha simultânea | Definir resposta parcial |
| 08 · cliente desistiu | Quem ainda trabalha? | Propagação de cancelamento, prazo e limpeza | Ignorar o token na origem | Interromper uma importação |
| 09 · muitas cotações | Quantas consultas podem estar ativas? | Duas vagas ocupadas e cancelamento na fila | Reter uma permissão | Proteger um fornecedor |
| 10 · contador compartilhado | Que resultado foi perdido? | Intercalação dirigida e invariantes | Ler e escrever em duas etapas | Proteger o estoque local |
| 11 · dois recursos | Quando a execução para de avançar? | Ordem de aquisição e detecção limitada | Inverter a ordem | Transferir reserva entre caixas |
| 12 · servidor lento | Onde faltam trabalhadores? | Métricas do ThreadPool, fila e resposta | Bloquear um trabalhador por chamada | Diagnosticar um endpoint |
| 13 · produtor rápido | Onde esperar quando enche? | Channel limitado e drenagem | Ignorar a escrita recusada | Separar telemetria e auditoria |
| 14 · integração | Como isolar I/O e CPU na API? | Orçamentos separados, admissão e liberação | Aceitar mais cálculos que o limite | Rever o contrato de sobrecarga |
| 15 · dia de feira | Que alteração defender? | Comparação sob carga fixa, justiça e recuperação | Excluir uma escola sem alterar o total de sucessos | Produzir um parecer de capacidade |

## Duas observações da origem

Compare [a desistência e a limpeza](diagramas/dois-instantes.mmd). Nas aulas 8 e 15, a prova exige na ordem as fontes, o motivo, a origem e a limpeza. Invertemos as duas últimas expectativas como controle. `local` e `usuario` têm o mesmo solicitante, mas só o segundo propaga o sinal ao transporte.

## Revisão de 20/12/2026

Aula 10. O modo `vaga trocar` inclui uma segunda simulação com [`System.Threading.Lock`](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/statements/lock) no .NET 10. A cópia com a escrita do nome após esgotar o saldo deve devolver 25. A restauração deve devolver zero. A prova confere a identidade do vencedor e não pressupõe ordem de aquisição.
