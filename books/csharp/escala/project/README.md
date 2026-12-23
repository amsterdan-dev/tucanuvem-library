# Escala · guia do projeto

[Sumário](../pt-br/Sum%C3%A1rio.md) · [Didática](../../../../docs/didatica.md) · [Validação](../../../../docs/validacao.md)

**Estado em 18/12/2026.** Os 15 capítulos estão concluídos e o projeto foi construído etapa por etapa usando Docker.  O [livro no leitor](https://tucanuvem.up.railway.app/livros/transacoes-acid-e-concorrencia-com-postgresql-e-c-1-edicao-2026-12-18/pt-br/sumario) contém o código necessário para reconstruir o projeto. O código de referência fica neste repositório público.

## Como reproduzir o incidente

O estudante começa em uma pasta vazia pelo [primeiro capítulo](../pt-br/01%20-%20Quem%20abre%20o%20port%C3%A3o%20da%20feira.md). Este diretório é a referência ao fim da etapa 15. Bash, editor e Docker com Compose para Linux bastam. Os downloads iniciais usam os registros de imagens e o NuGet. O servidor fica na rede interna. Use uma cópia sem dados pessoais e um nome de projeto exclusivo. Repita o `export` em cada terminal que abrir.

```bash
# Máquina A, nesta pasta
export COMPOSE_PROJECT_NAME=escala-estudo
./m help
./m init
./m up
./m acesso plantao
./m inscricao nova
./m repetir gravacao
echo "$?"
./m repetir decisao
echo "$?"
./m sql -c "SELECT p.pessoa, p.ativa, r.motivo FROM presenca p LEFT JOIN recibo r USING (turno,pessoa) WHERE turno='entrada' ORDER BY pessoa;"
```

Use `./m init` uma vez por cópia nova. Ele só abre o arquivo depois de obter a chave e recusa a substituição. Se uma tentativa com a versão antiga falhou, confira com `test -f .env && test ! -s .env && echo vazio`. Só se aparecer `vazio` em uma cópia nova sem dados, mova esse arquivo com `mv -n .env .env.interrompido` e tente de novo. Preserve qualquer chave já usada com o volume. Guarde `.env` localmente e nunca o imprima. O SDK usa o UID e o GID do usuário local. A aplicação usa a conta `plantao` sem superusuário. O volume de dados pertence ao projeto Compose. `./m down` encerra os serviços e preserva os dados. Retome com o mesmo nome, a mesma chave e `./m up`. Reserve `docker compose down --volumes` para o descarte intencional de um banco de ensaio depois de verificar o nome com `docker compose ps`.

O resultado da primeira disputa deve ser 18 com zero presentes e dois recibos. Na segunda, espere 0 com Rui presente e só Lia com recibo. Cada cenário repõe seus próprios turnos. Não dispare dois cenários simultâneos na mesma bancada. O programa intercala duas conexões por conta própria.

## Mapa de decisões

| Situação inicial | Pergunta | Evidência | Falha deliberada | Transferência |
| --- | --- | --- | --- | --- |
| 01 · a equipe recebeu um acesso | Qual identidade chega ao servidor? | Banco e papel medidos por C# e SQL | Exigir o administrador | Diagnosticar a segunda bancada |
| 02 · dois turnos e um nome repetido | Qual fato só pode ocorrer uma vez? | Chave composta, referência e contagem | Duplicar a presença | Escolher a chave de um credenciamento |
| 03 · saída sem recibo | Onde termina a unidade de trabalho? | Um conflito real na segunda escrita | Confirmar a primeira mudança sozinha | Delimitar o envio de um aviso |
| 04 · duas janelas no balcão | Quando uma escrita se torna visível? | Dois processos do banco e três leituras | Supor que a segunda conexão já vê a saída | Entender um relatório inconsistente |
| 05 · duas dispensas concorrentes | Uma transação basta para proteger a cobertura? | Duas decisões antes de qualquer commit | Remover as duas pessoas | Prever o caso de três voluntários |
| 06 · corrigir a decisão | O que repetir depois de 40001? | Releitura e recusa depois de um conflito serializável | Reaplicar só a gravação | Definir uma política de repetição |
| 07 · inscrição em um turno encerrado | Onde impor cada garantia? | Testar chaves e restrições | Confiar só na API | Migrar uma regra |
| 08 · relatório em duas partes | Qual retrato usar? | Comparar Read Committed e Repeatable Read | Misturar instantes | Gerar um extrato |
| 09 · duas edições da mesma linha | Como evitar perder uma atualização? | Contagem afetada e versão | Sobrescrever valor lido | Editar disponibilidade |
| 10 · fila no portão | Quando bloquear o turno pai? | Observar bloqueador e tempo limite | Trancar a linha errada | Delimitar contenção |
| 11 · troca entre dois turnos | Como recuperar um impasse? | Ordem estável e SQLSTATE | Inverter a ordem | Transferir cobertura |
| 12 · tarefa opcional | O que um savepoint protege? | Desfazer um subpasso | Prosseguir em transação abortada | Importar uma lista |
| 13 · recibo sem resposta | O servidor confirmou? | Identidade da operação e leitura posterior | Inventar outra chave | Retomar após queda |
| 14 · reinício da feira | O que durou? | WAL, confirmação e reinício sob condições declaradas | Confundir persistência e backup | Definir um teste de recuperação |
| 15 · plantão de encerramento | Que política colocar na API? | Duas instâncias, recusas e auditoria | Induzir espera e repetir a chave com outra pessoa | Entregar um parecer |

## Evidência por capítulo

Todos os comandos partem de `project/`, após `./m up`. Do capítulo 3 em diante, um banco novo precisa de `./m inscricao nova` para instalar as tabelas. Para os turnos dos capítulos 8 a 15 execute também `./m turno aberto` depois da instalação das tabelas se pulou o capítulo 7. Siga a ordem dos comandos em cada linha. Os códigos diferentes de zero são controles previstos. Rode as alternativas de forma interativa, sem `set -e`.

| Etapa | Execute em sequência | Saída observada e interpretação |
| --- | --- | --- |
| 01 | `./m acesso postgres` e `./m acesso plantao` | 10 e 0. O SQL retorna `feira`, `plantao`, `escala`, `180007` e `super=False`. |
| 02 | `./m inscricao repetir` e `./m inscricao nova` | 12 com `23505` e dois em cada turno. Depois 0 com três pela manhã e dois à tarde. Ignorar silenciosamente a duplicidade produz 13. |
| 03 | `./m saida solta`, `./m saida atomica` e `./m saida valida` | 14, 0 e 0. Diante de `23514`, sobra uma ou duas pessoas conforme a transação. O caso válido deixa uma presença ativa e um recibo. Um `23514` fora de `recibo.recibo_motivo_check` produz 15. |
| 04 | `./m janelas prever`, `./m janelas confirmar` e `./m janelas desfazer` | 16, 0 e 0. Sessões distintas. B só vê a baixa depois da confirmação. O 16 pressupõe que a baixa e o recibo foram confirmados. Uma reversão indevida em `prever` devolve 17. |
| 05 | `./m cobertura juntas` e `./m cobertura fila` | 18 e 0. As leituras de Rui passam de duas para uma. A ordem controlada explica a anomalia. |
| 06 | `./m repetir gravacao` e `./m repetir decisao` | 18 e 0. Ambos provocam `40001`. A releitura recusa uma saída que deixaria o portão vazio. |
| 07 | `./m turno ausente`, `./m turno fechado` e `./m turno aberto` | 21 com `23503` e `turno_ausente`, 22 com `23514` e `turno_aberto` e 0 no turno aberto. Código SQL e regra precisam coincidir. Trocado só o SQLSTATE de ausência para 23514, a saída é 23. Bia permanece inscrita depois do fechamento. Um `INSERT` de Joana Lima via SQL falha. |
| 08 | `./m relatorio movel` e `./m relatorio fixo` | 24 e 0. Ambos contam duas presenças. Somente o retrato fixo ainda lista Lia e Rui. Após o bloco, ambos veem Rui. |
| 09 | `./m editar cega` e `./m editar versao` | 26 e 0. A segunda atualização afeta uma linha ou zero. Os horários finais são 16 e 17. |
| 10 | `./m fila errada` e `./m fila turno` | 28 e 0. Uma sessão fiscal identifica A bloqueando B. O limite de espera produz `55P03` e uma nova leitura encontra uma presença. |
| 11 | `./m troca inversa` e `./m troca ordenada` | 30 com um `40P01` recuperado, depois 0 sem impasse. Nos dois casos, Ivo e Rui ficam ao norte, Bia e Lia ao sul. |
| 12 | `./m lote ignorar` e `./m lote ponto` | 32 com `23505` seguido por `25P02` e 0 após voltar ao ponto. O convite opcional inteiro fica de fora, Ana e Zeca entram. |
| 13 | `./m retorno nova`, `./m retorno troca` e `./m retorno mesma` | 34, 35 e 0. Só a última tentativa recupera a decisão original com um pedido e um recibo. |
| 14 | `./m memoria marcar`, `./m memoria conferir`, `./m reiniciar` e `./m memoria conferir` | 0, 37, 0 e 0. O servidor precisa mudar o instante de início e a decisão precisa sobreviver sem duplicação. |
| 15 | `./m prova local`, `./m balcoes` e `./m prova rede` | 0 nos dois modos. Duas esperas observadas, HTTP 200 e 409, duas repetições cruzadas e uma única pessoa ativa. Nenhuma porta de host publicada. |

## Plantão com duas instâncias

Depois de iniciar a bancada como acima, instale os turnos uma vez e rode as duas provas. O cliente na rede executa em `dev` e se comunica com duas imagens de execução ASP.NET Core distintas. Use somente o banco de estudo. A prova apaga os pedidos do turno `final` e repõe as presenças antes da disputa.

```bash
# Máquina A, em project/
./m turno aberto
./m prova local
./m balcoes
./m prova rede
./m sql -c "SELECT d.chave,p.pessoa,p.ativa,d.resultado,r.motivo FROM presenca p JOIN pedido d USING (turno,pessoa) LEFT JOIN recibo r USING (turno,pessoa) WHERE p.turno='final' ORDER BY p.pessoa;"
./m down
```

Cada balcão recebe `POST /turnos/final/saidas` com JSON como `{"pessoa":"Lia","chave":"pedido-1"}`. A chave se refere a uma intenção dentro do turno. Reenvie a mesma pessoa com a mesma chave ao recuperar uma resposta. A API é didática, sem autenticação, em rede interna. `GET /pronto` informa a instância. Em desenvolvimento, `./m balcoes` recompila os serviços. Para o exercício de reinício do banco, prefira uma bancada sem outras conexões de estudo.

### Diagnóstico das falhas intencionais

O retorno 37 significa que a marca ainda pertence ao processo atual. O 38 pede a conferência da configuração, da presença de Rui, do recibo e do único pedido de Lia. Tanto antes quanto depois da repetição deve existir só `m1` em `memoria`, com o recibo da mesma pessoa no mesmo turno. Se a rede de dois balcões falhar, confira os serviços com `docker compose ps`. Os códigos 39 a 44 separam identificação, validação e espera, disputa, repetição e auditoria. O 45 ocorre antes da disputa. Verifique se os dois balcões rejeitam U+0000 e se o único recibo pertence à presença inativa de Eva e à liberação `nova-eva`. Confira se as chamadas de Eva produzem `U+0000=400,400 Eva=404,404 nova=200 inativa=409`. Confira os pedidos de Eva gravados até a falha e o titular do recibo. Mesmo a última recusa deve gravar `depois-eva` com o resultado `inativa`. Na disputa posterior, compare as decisões de Lia e Rui com as presenças e os recibos antes de repetir. A chave `pedido-1` deve continuar com Lia e `pedido-2` com Rui, inclusive após a troca recusada. O observador da fila depende do SQL de `Fila.Travar`, de um banco exclusivo e de uma janela de 1,5 segundo dentro do limite de 2 segundos. Uma máquina saturada pode perder essa janela. Preserve o sinal de erro, confira a carga e repita com a bancada ociosa.

Para experimentar fora do roteiro use `./m dotnet build Escala -c Release -warnaserror` ou `./m shell` e `exit`. O primeiro capítulo explica o comando completo, o atalho, a recarga e como manter uma segunda bancada.

## Reconstrução e recuperação

Na raiz de `tucanuvem-library`, execute o verificador em uma cópia revisada. Ele cria um projeto Compose exclusivo, monta os fontes e os capítulos para leitura e descarta os volumes do próprio ensaio. A chave efêmera é compartilhada apenas entre os dois serviços dessa execução.

```bash
# Máquina A, raiz do acervo
bash .github/validar-livro.sh escala
```

`scripts/Prova.cs` só admite os nomes de arquivo previstos para cada etapa. Monta os blocos **Arquivo** e as trocas exatas **Em / Por** em diretório temporário. Rejeita trecho ausente ou ambíguo. A cada capítulo, verifica o Bash, compila com avisos tratados como erros, exercita o programa contra PostgreSQL e repete as provas anteriores. Ao final, compara os bytes dos 28 arquivos com a referência. Os blocos livres de terminal nunca viram um script executado na máquina. O ensaio de leitura manual inclui o Compose de desenvolvimento, os atalhos, SQL, o terminal e `dotnet watch`.

Para recuperar só uma etapa, entre nesta pasta de referência já iniciada, com sua chave e o mesmo nome de projeto. O comando a seguir grava os arquivos de estudo em `etapas/05`. Ajuste apenas a variável `etapa` para escolher de `01` a `15`. Uma pasta existente interrompe a operação. A recuperação não copia chaves, dados ou o verificador.

```bash
# Máquina A, em project/
(
  set -eu
  etapa=05
  export DEV_UID="$(id -u)" DEV_GID="$(id -g)"
  docker compose run --rm -T -v ../pt-br:/pt-br:ro dev bash scripts/validar.sh "$etapa"
  cd "etapas/$etapa"
  chmod +x m
  id=$(docker run --rm --network none postgres:18.7-alpine cat /proc/sys/kernel/random/uuid)
  export COMPOSE_PROJECT_NAME="escala-revisao$etapa-${id:?}"
  echo "$COMPOSE_PROJECT_NAME"
  ./m init
  trap './m down' EXIT
  ./m up
  if [[ $etapa = 01 ]]; then
    ./m acesso plantao
  else
    ./m inscricao nova
    if (( 10#$etapa >= 5 )); then
      codigo=0
      ./m cobertura juntas || codigo=$?
      echo "$codigo"
      test "$codigo" = 18
      ./m cobertura fila
    fi
  fi
)
```

Use `bash scripts/validar.sh --todas` em vez de `bash scripts/validar.sh 05` no mesmo comando Docker para recuperar todos os estados em um destino vazio. Uma cópia recuperada recebe apenas o material do aluno. Use `chmod +x m` nessa cópia antes de iniciar. O exemplo testa o acesso na etapa 01, a inscrição de 02 a 04 e também a cobertura de 05 em diante. O encerramento automático preserva o volume. As operações disponíveis em cada ponto aparecem em `./m help`. Os parênteses mantêm a pasta e o nome originais ao voltar à referência. Guarde o nome da cópia antes de sair se quiser retomar o volume.

## Prova complementar de infraestrutura

A conferência do Markdown roda em um serviço sem acesso ao Docker da máquina. Por isso o capítulo 14 verifica a marca e a recusa de uma conferência precoce, e o 15 abre dois servidores em portas locais aleatórias. Faça também a prova abaixo para testar o reinício físico do serviço e as duas instâncias em processos separados.

```bash
# Máquina A, em project/
bash scripts/ensaio.sh
```

O script extrai os 15 estados em uma pasta criada com `mktemp`. Usa a etapa 15 extraída para iniciar um novo Compose com chave, nome e volume exclusivos. Confere a recusa antes do reinício, reinicia apenas esse banco e verifica a decisão guardada. Depois constrói as duas APIs e executa `prova rede`. O encerramento remove o projeto de ensaio, seus volumes, imagens locais e arquivos temporários. O socket Docker não é montado nos serviços.

Se o Docker esgotar as faixas automáticas, verifique com o responsável pela máquina qual sub-rede privada está livre. Para este ensaio é possível fornecer `ESCALA_REDE` com uma faixa de `10.0.0.0/8` e prefixo entre 24 e 28. Por exemplo, **só se esta faixa estiver livre na sua máquina e nas redes que usa**, execute `ESCALA_REDE=10.253.246.224/28 bash scripts/ensaio.sh`. Isso cria um arquivo de sobreposição apenas na cópia descartável. O padrão usa a seleção automática. Não remova redes de outros projetos.

## O que foi medido

- Em 18/12/2026, SDK .NET 10.0.405, Npgsql 10.0.4 e PostgreSQL 18.7 Alpine em Docker. O SDK emitiu um aviso de verificação de workloads opcionais. A compilação do projeto concluiu com zero erros e zero avisos. Foram usados o comando completo de cada cenário e o atalho correspondente.
- Recuperação de 01 a 15 em diretórios vazios. Os estados contêm 6, 8, 9, 10, 11, 12, 14, 15, 17, 18, 19, 20, 23, 24 e 28 arquivos. A verificação final compara todos os 28 com a referência. No primeiro ciclo também se verificou a recusa de gravar por cima da etapa 05 e a retomada de 05 e 06 com bancos vazios.
- Em cópia descartável, trocar Lia por Ana na inscrição repetida fez o teste parar no capítulo 2. Naquela medição recebeu 0 e três presenças quando esperava 12 e duas. Hoje a mesma alteração em `inscricao repetir` devolve 13, pois o comando distingue a duplicidade de uma inscrição aceita. No capítulo 15, retornar HTTP 200 no lugar de 409 no código da aula gerou duas respostas 200 com decisões diferentes. A prova da etapa extraída devolveu 41. O original preserva a distinção e passa. Com a verificação posterior de Eva, trocar o 409 geral por 200 interrompe o exercício antes da disputa, com 45. Para reproduzir 41 agora, devolva 200 só em `sem-cobertura` numa cópia.
- Os dois modos do capítulo 14 foram exercitados antes e depois de reinícios efetivos com volume preservado. A confirmação sem reinício retornou 37. Em seguida o início do processo mudou, o pedido de Lia reapareceu como repetição e Rui continuou ativo.
- No capítulo 15, a prova funcionou tanto com dois servidores no mesmo processo quanto com duas instâncias distintas do runtime ASP.NET Core 10.0.16 executadas como UID 1654. As duas chamadas simultâneas geraram dois pedidos, um recibo e uma presença ativa. Uma consulta SQL externa conferiu as identidades. Um cliente adicional conferiu o 404 de uma pessoa ausente, a repetição do 404 pelo segundo balcão e o 409 de uma nova solicitação para uma pessoa já inativa.
- O ensaio da etapa 15 recuperada reproduziu o reinício e a disputa em dois processos com volume novo. Como o Docker local havia esgotado as faixas automáticas, foi usada a opção `ESCALA_REDE` no ensaio isolado. Nenhuma alteração global foi necessária.
- Na prévia descartável do leitor, o Chromium abriu os 15 capítulos em 390 e 1366 pixels. Os 160 blocos foram comparados com o Markdown nas duas larguras e o botão de cópia foi exercitado em cada aula. O autor ainda pode realizar uma leitura-piloto com estudantes.
- O experimento torna uma disputa observável, sem medir sua frequência sob carga. A resposta perdida é simulada depois do commit. O reinício é ordenado e preserva o volume. Perda de disco, restauração de backup e quebra do protocolo por um escritor externo não foram ensaiadas. A API existe para este laboratório e não deve ser exposta à internet.

## Referências técnicas

[Transações no Npgsql](https://www.npgsql.org/doc/basic-usage.html#transactions) · [Restrições](https://www.postgresql.org/docs/18/ddl-constraints.html) · [Níveis de isolamento](https://www.postgresql.org/docs/18/transaction-iso.html) · [Tratamento de falhas de serialização](https://www.postgresql.org/docs/18/mvcc-serialization-failure-handling.html) · [Travas](https://www.postgresql.org/docs/18/explicit-locking.html) · [Pontos de recuperação](https://www.postgresql.org/docs/18/sql-savepoint.html) · [WAL](https://www.postgresql.org/docs/18/wal-intro.html) · [Respostas de Minimal APIs](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/responses?view=aspnetcore-10.0)

## Decisões sob disputa

Em `./m fila turno` uma conexão cria um turno fechado sem confirmar e trava a linha de `manha`. Outra tenta inserir Eva nos dois turnos em uma única instrução. A primeira linha já deve produzir `criação=23503 regra=turno_ausente`. O gatilho recusa o turno ainda invisível. Se ele deixasse a inscrição prosseguir, a segunda linha poderia esperar pela manhã e a chave estrangeira encontrar o turno novo depois da confirmação. No ensaio com as duas transações abertas, essa espera terminaria em `55P03` e a prova devolveria 29. Desfazemos as duas transações. A chave estrangeira `fk_turno` continua garantindo a referência.

`./m fila turno` também acompanha a inscrição de Eva enquanto outra conexão decide se confirma o fechamento. Compare a confirmação com a reversão. Nos dois ensaios, a sessão fiscal precisa observar a espera antes da decisão.

Em `./m retorno mesma`, a primeira chamada interna usa chave vazia para falhar apenas na tabela de pedidos. A leitura seguinte exige Lia e Rui ativos, nenhum recibo e nenhum pedido. A prova exige `pedido_chave_check`. Uma chave preenchida com resultado inválido também gera 23514, mas em `pedido_resultado_check`, e o ensaio devolve 36. Na API a chave vazia é recusada antes de chamar o serviço.

Com os dois balcões, procure `U+0000=400,400 Eva=404,404 nova=200 inativa=409`. Uma recusa anterior continua valendo para aquela chave, mesmo depois que Eva se inscreve. A bancada reabre o turno com os dados de Lia e Rui antes de testar os pedidos simultâneos.

## Confira as duas garantias

Reproduza [as duas ordens de leitura](diagramas/portao.mmd). Na etapa 5 o verificador ainda troca o nome do comprovante numa cópia do emissor. A saída serial deve denunciar dois pares incorretos mesmo com uma presença e um recibo. Recompilamos o emissor original antes de seguir.

## Revisão de 20/12/2026

Aula 3, PostgreSQL 18.7 e .NET 10. [Valores anteriores e novos em RETURNING](https://www.postgresql.org/docs/18/dml-returning.html) distinguem uma baixa real de um UPDATE sem alteração. A cópia de prova conserva a situação de Lia e deve terminar em 15, com duas pessoas e zero recibos. A recuperação exige 0, uma pessoa e um recibo. Conferir a transição isolada não resolve a disputa pela cobertura do turno.
