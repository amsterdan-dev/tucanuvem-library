# Almoxarifado · EF Core e PostgreSQL

**Provas de conservação.** Nas aulas 7 e 12, compare quantidade solicitada, comprovante e saldo. Na primeira prova, os pedidos de duas, duas e uma unidade têm chaves independentes. Na segunda, a última unidade pode sair antes de chegar uma repetição do primeiro pedido. A consulta deve recuperar o primeiro recibo. No laboratório da aula 16, com as escritas suspensas, rode também `docker compose exec -T db sh -s < scripts/restaurar.sh`. A conferência na cópia exige saldo zero, prateleira pendente e o movimento esperado antes de desfazer as escritas. A comparação posterior sozinha não detectaria um débito omitido.

Projeto do [livro em português](../pt-br/Sum%C3%A1rio.md), com as etapas 01 a 16. A aplicação mantém dois caminhos para baixar estoque. Um exige que a versão lida pelo EF ainda corresponda à linha. O outro compara a quantidade disponível e debita diretamente no PostgreSQL. A rota de pedidos usa o segundo caminho para entregar novamente um comprovante já aceito. A prova inclui o histórico, a evolução do esquema e a restauração de uma cópia.

## Comece com a referência

Na máquina use editor, Bash e Docker com Compose para containers Linux. Execute os comandos nesta pasta. O primeiro build baixa imagens, pacotes e a ferramenta local. Não instale o SDK, o PostgreSQL nem o EF na máquina. Para começar com uma pasta vazia, use o [capítulo 1](../pt-br/01%20-%20Uma%20pe%C3%A7a%20para%20dois%20balc%C3%B5es.md) e siga os capítulos em ordem.

```bash
# Máquina, em project/
./m help
./m up
./m dotnet tool restore
./m dotnet restore src/Estoque
./m build -warnaserror
./m ef migrations list
./m ef database update
./m run
```

O projeto pronto já contém as migrations. Na referência, aplique-as sem repetir `migrations add`. Na primeira partida, `./m up` cria `.env` com um valor aleatório para o banco e os IDs do usuário. Preserve esse arquivo enquanto mantiver o volume. Não compartilhe a configuração resolvida do Compose. Se o editor não conservou a permissão, use `chmod +x m` ou `sh m help`.

Em outro terminal da máquina, na mesma pasta, execute `./m shell`.

```bash
# dev B
base=http://127.0.0.1:5096
curl -fsS "$base/pronto" | jq .
curl -fsS "$base/pecas?limit=2" | jq .
```

A primeira resposta identifica o banco `estoque`. A segunda pode ser uma lista vazia. Pare o servidor com Ctrl+C. Saia de B com `exit`. Com a bancada ainda ligada, execute os experimentos.

```bash
# Máquina
./m race
./m count
./m plan
./m load
./m isolate
./m recover
./m sql -c 'SELECT id,code,balance,shelf,xmin FROM parts ORDER BY id DESC LIMIT 5;'
./m down
```

A disputa deixa duas peças `LAB-` e os respectivos movimentos na base de estudo para inspeção. A contagem e o estudo de relações usam amostras revertidas. O estudo dos planos cria tabelas temporárias e o de isolamento deixa duas peças `ISO-`. Pare outros escritores antes de `./m recover`. O ensaio cria e depois remove uma base temporária e o dump no próprio serviço `db`. A sequência de IDs pode avançar. Evite outros escritores durante a medição. `down` conserva os volumes `dados` e `perfil`. Para retomar use `./m up` e `./m run`. Para uma segunda pasta, separe `COMPOSE_PROJECT_NAME` e `ALMOX_PORT` no ambiente ou em `.env`. A porta interna permanece 5096.

## Use o SDK livremente

| Comando na máquina | O que acontece |
| --- | --- |
| `./m shell` | Abre `docker compose exec dev bash` |
| `./m dotnet new console --dry-run -o 'pasta de teste'` | Encaminha argumentos ao SDK, inclusive espaços |
| `./m ef migrations list` | Executa `docker compose exec dev dotnet ef migrations list --project src/Estoque` |
| `./m sql -c 'SELECT 1;'` | Executa o cliente no serviço `db` e sinaliza falhas de SQL |
| `./m watch` | Acompanha os arquivos montados e inicia a API no lugar de `./m run` |
| `./m race` e `./m count` | Executam modos de laboratório disponíveis em Development |
| `./m plan` | Entrega `scripts/plano.sql` ao cliente do banco para comparar duas formas de acesso |
| `./m load` | Conta leituras e compara uma coleção filtrada com e sem rastreamento |
| `./m isolate` | Provoca uma falha de serialização entre dois balcões e repete a transação |
| `./m fill` | Preenche locais nulos de toda a bancada em lotes. É útil na transição dos capítulos 14 e 15 |
| `./m coexist` | Exige a versão 12 em `.anterior` e testa o cadastro, a prateleira e o mesmo pedido nas duas versões |
| `./m recover` | Restaura uma cópia em outro banco, compara os dados e exercita uma escrita |
| `./m test` | Cria um PostgreSQL descartável, aplica o esquema, roda as provas e testa a imagem Release via HTTP |

Dentro de `dev` use `dotnet` diretamente. O script `m` roda no computador. As formas completas de cada atalho aparecem no livro antes da alteração no script.

## Valide uma instalação nova

```bash
# Máquina
./m test
echo $?
```

A prova não depende de `./m up`. O projeto Compose temporário recebe outra senha e outros volumes. Os fontes são montados para leitura e copiados para uma pasta temporária antes da compilação. O servidor de teste usa a imagem de runtime, sem SDK, dentro da rede do ensaio. O script descarta os volumes temporários na saída. Espere código zero, duas linhas `Aceitas=1 saldo=0 retiradas=1 total=1`, custos de leitura `2/1` e `101/1` e confirmação HTTP nas duas rotas. A prova completa inclui os planos, as relações, o isolamento, o preenchimento, as páginas do histórico, os pedidos, a localização e a restauração. A convivência exige os binários da etapa 12 e faz parte da reconstrução abaixo. Veja os [comandos completos do capítulo 7](../pt-br/07%20-%20Uma%20prova%20em%20banco%20vazio.md).

## Reconstrua as etapas do livro

Mantenha `../pt-br` ao lado do projeto. A conferência usa o conteúdo dos blocos identificados como arquivos e substituições. Não executa os exemplos de terminal do Markdown. Revise os fontes antes de rodar. Escolha um nome livre e descartável para o ensaio. `down --volumes` apaga os dados desse projeto temporário.

```bash
# Máquina, em project/
(
  set -eu
  ALMOX_PASSWORD=$(docker run --rm --entrypoint cat postgres:18.7-alpine /proc/sys/kernel/random/uuid)
  export ALMOX_PASSWORD
  trial_id=$(docker run --rm --entrypoint cat postgres:18.7-alpine /proc/sys/kernel/random/uuid)
  export COMPOSE_PROJECT_NAME="almox-editorial-${trial_id:?}"
  trap 'docker compose down --volumes --rmi local' EXIT
  docker compose run --build --rm -T -v .:/work:ro -v ../pt-br:/pt-br:ro dev bash scripts/validar.sh
)
```

`scripts/etapas.py` verifica a lista de arquivos, rejeita uma troca ambígua e confere o resultado com o projeto. `scripts/validar.sh` monta os estados em uma pasta nova. Na etapa 02 insere ANEL-42, nas seguintes exige que o cadastro sobreviva à atualização. O EF gera migrations novas. Ao final, o teste compara os arquivos C# gerados e o snapshot com a referência, normalizando apenas os prefixos de data e hora.

Na etapa 12, `scripts/Bancada.cs` segura a linha da última unidade até observar os dois débitos esperando no banco exclusivo da prova. Depois de liberar a linha, exige duas respostas 200 para a mesma operação e uma única saída. Repete a disputa com três unidades, a mesma chave e quantidades distintas. Só a intenção confirmada pode alterar o saldo. O cliente HTTP também exige 409 para uma chave nova sem saldo. Na etapa 14, a bancada confere no banco a conversão de ANEL-42 e a preservação de C-14 antes da mudança para campo obrigatório. O arquivo é um instrumento da reconstrução editorial, fora da aplicação e da montagem do aluno.

| Etapa | Pergunta | O que falharia |
| --- | --- | --- |
| 01 | O servidor fala com a base certa? | A consulta via HTTP não identifica `estoque` |
| 02 | Quem recusa o segundo código? | A criação duplicada passa ou a leitura muda |
| 03 | O saldo zero basta? | A experiência deve reproduzir exatamente duas confirmações indevidas |
| 04 | A versão original protege a escrita? | Retirar `xmin` faz o teste exigir uma única saída e observar duas |
| 05 | A regra depende da versão ou só do saldo? | Algum caminho aceita a segunda baixa da mesma unidade |
| 06 | A listagem acrescenta uma consulta por linha? | A projeção ultrapassa um comando ou muda os dados |
| 07 | A entrega funciona em outra base? | Uma migration pendente ou uma inconsistência de saldo interrompe `./m test` |
| 08 | Um comando pode varrer a tabela cem vezes? | Em `./m plan`, a alteração de acesso muda as linhas ou o total de 2 mil unidades |
| 09 | O cursor pula o próximo movimento? | Três saídas deixam de aparecer em ordem em duas páginas |
| 10 | O contexto lembra outra consulta? | As leituras deixam de ser 2, 1 e 2 ou o filtro não reproduz os conjuntos de 3 e 2 elementos |
| 11 | Podemos continuar depois de `40001`? | A visão, o número de tentativas ou os dois comprovantes divergem |
| 12 | Quantas saídas há para três respostas? | A repetição duplica a retirada ou aceita outra intenção sob a mesma chave |
| 13 | O cadastro anterior sobrevive? | A leitura do local falha ou a atribuição não normaliza a etiqueta |
| 14 | A versão nova entende uma saída da antiga? | Muda o recibo, o saldo ou a prateleira. Uma segunda passagem do lote altera dados |
| 15 | O esquema obrigatório ainda aceita a versão 12? | O cadastro antigo omite o local e falha ou o programa novo perde a etiqueta |
| 16 | É possível usar a cópia? | Em `./m recover`, divergem peças, saídas ou migrations, ou a escrita na cópia falha |

A reconstrução recompila cada etapa em `dev`, usa o PostgreSQL real, aplica cada migration sobre a anterior e verifica os experimentos e as rotas conforme ficam disponíveis. No capítulo 6 o teste HTTP é o cliente introduzido no capítulo 7. As provas que precisam dos clientes de banco e da imagem Release são executadas por `./m test` na máquina. Rode as duas verificações.

### Recupere uma única etapa

A partir da pasta da referência e de uma bancada já inicializada, escolha `01` a `16`. O gerador refaz as migrations até a etapa solicitada e não aplica nada à base de estudo. O destino precisa ser novo. Use nome e porta livres para iniciar a cópia.

```bash
# Máquina
(
  set -eu
  ./m up
  docker compose run --rm --no-deps -T -v ../pt-br:/pt-br:ro dev bash scripts/validar.sh 04
  (
    cd etapas/04
    export COMPOSE_PROJECT_NAME=almox-quatro
    export ALMOX_PORT=5098
    ./m up
    ./m dotnet tool restore
    ./m dotnet restore src/Estoque
    ./m ef database update
    ./m race
    ./m down
  )
  ./m down
)
```

A etapa 01 dispensa a ferramenta e a atualização de esquema. As etapas 01 e 02 ainda não têm `race`. Na etapa 03 duas saídas reproduzem a falha deliberada. A partir da etapa 04 o teste exige uma. A segunda estratégia entra na etapa 05. Não compartilhe o volume de uma etapa com outra reconstrução que tenha identificadores de migration regenerados.

Ao recuperar as etapas 13 a 16, o gerador inclui a versão 12 compilada em `.anterior/`. No projeto final limpo, para testar a convivência sem remontar os capítulos manualmente, deixe o banco atualizado com `./m ef database update`. Use uma cópia sem `etapas/12` e sem `.anterior`. O segundo comando prepara apenas a árvore de fontes separada. O terceiro publica a versão antiga localmente.

```bash
# Máquina, em project/
./m up
docker compose run --rm --no-deps -T -v ../pt-br:/pt-br:ro dev bash scripts/validar.sh 12
./m dotnet publish etapas/12/src/Estoque -c Release -o /work/.anterior
./m coexist
./m recover
./m down
```

Os binários e os fontes reconstruídos ficam em pastas ignoradas pelo Git. Preserve a versão 12 até terminar a experiência. A referência usa os identificadores de migration que já vieram no projeto. A cópia antiga deste ensaio só usa a API, sem aplicar migrations.

## Limites

A API de estudo não autentica operadores e usa um usuário de banco privilegiado. O contrato de `/pedidos` reconhece operações já confirmadas pela chave global. A repetição de uma recusa, o escopo por cliente e efeitos externos exigiriam outros contratos. O contador mede comandos assíncronos de leitura. Os planos usam uma amostra sintética, sem metas de latência. A restauração é local na mesma instância. O ensaio não conserva um backup, não simula a perda do servidor e não mede o tempo de recuperação de produção.

## Evidências locais de 17 de dezembro de 2026

Bancada em Linux com Docker Engine 29.10.2 e Compose 5.8.1. O SDK 10.0.405, o EF Core e a CLI 10.0.16, o provedor Npgsql 10.0.4 e o PostgreSQL 18.7 rodaram em containers.

### Primeira rodada das etapas 01 a 07

- A reconstrução dos capítulos 01 a 07 confirmou os 21 arquivos ensinados, as três migrations e o snapshot. A linha ANEL-42 sobreviveu às mudanças de esquema. Uma cópia recuperada na etapa 04 conseguiu aplicar o esquema em um banco independente e repetir a prova da última peça.
- A etapa 03 registrou duas saídas para a mesma unidade. As duas estratégias da referência terminaram com uma confirmação, saldo zero e um único comprovante. Retirar o mapeamento de `xmin` em uma cópia fez a asserção falhar pelo motivo esperado.
- Nas rotas originais de baixa e retirada, a repetição do mesmo pedido com saldo suficiente resultou em `409` sem novo débito. Depois de consumir duas unidades adicionais, a consulta ao banco mostrou saldo zero, dois comprovantes e três unidades retiradas.
- Para uma e cem peças, o laço emitiu dois e 101 comandos, respectivamente. A projeção emitiu um em cada caso. Reintroduzir o laço na consulta medida fez a prova falhar. Os dados da amostra foram revertidos.
- A imagem Release passou nos testes HTTP das duas rotas. Adicionar uma propriedade sem migration em uma cópia interrompeu a prova na verificação do modelo. A execução com o modelo original passou.
- Comandos por extenso e atalhos preservaram caminhos com espaços, redirecionamento e o código de erro em projeto inexistente. A recarga observou a mudança do texto e sua restauração. A bancada conservou os dados após parar e retomar.
- O leitor local abriu o sumário e os sete capítulos com sessão. Em Chromium com largura de 360 px, os 100 blocos de código coincidiram com os originais. A cópia foi exercitada em cada capítulo e as quatro tabelas permaneceram dentro da página.

A restauração dos pacotes e os builds passaram. O SDK mostrou um aviso ao verificar workloads opcionais. A ferramenta local foi mantida na mesma versão do EF Core usado pela aplicação.

### Conclusão das etapas 08 a 16

- O ensaio de 01 a 16 recompilou as etapas, preservou ANEL-42 e comparou os 30 arquivos ensinados, as seis migrations e o snapshot. Uma segunda extração do Markdown completo produziu exatamente os mesmos estados. A comparação do C# gerado desconsiderou somente os horários nos identificadores de migration.
- O primeiro plano mediu 100 varreduras de 100 mil saídas. O segundo usou o índice, com as mesmas cem linhas e 2 mil unidades. Um índice somente pela peça também manteve o resultado da soma. O cliente percorreu o histórico com um cursor em duas páginas.
- O filtro trouxe três retiradas no contexto preenchido e duas sem rastreamento. Na cópia em que limpamos o contexto antes do filtro trouxe duas e duas, interrompendo a prova como previsto.
- O PostgreSQL retornou `40001` na primeira tentativa em Repeatable Read. A repetição leu um e um. Ao final havia duas saídas e saldo zero. Dois pedidos concorrentes e uma repetição posterior produziram três comprovantes iguais e uma saída.
- A conversão fez 26 alterações e depois zero na bancada evolutiva. Na etapa 14 recuperada em outra pasta, uma linha bloqueada deixou uma pendência entre doze. A nova execução alterou uma e a próxima, zero. As duas versões conservaram a prateleira B-09 e o saldo um. O esquema obrigatório preencheu ATRASADA, aceitou a coluna omitida e rejeitou nulo explícito.
- A recuperação conferiu as linhas, o histórico das migrations e a escrita no destino, sem deixar o banco temporário. Depois de uma falha ao usar uma pasta já compilada, restringimos o Dockerfile do capítulo 7 aos fontes e às migrations. A imagem Release passou a funcionar também com artefatos de desenvolvimento presentes.
- Em outra execução, mudamos somente uma etiqueta na cópia restaurada, sem alterar a contagem nem o total. A comparação acusou a divergência, a limpeza descartou a cópia e o banco de origem conservou o valor original. O ensaio sem essa alteração passou.
- `./m test` passou em uma segunda pasta sem `.env`, `bin` ou `obj`. O leitor da revisão fixada pelo acervo passou nos 14 testes com Node 26.14.0 em Docker. O Chromium abriu o sumário e os 16 capítulos com sessão, conferiu os links e comparou os 209 blocos de código com o Markdown. Em 360 px, as nove tabelas ficaram dentro da página e a cópia funcionou em cada capítulo.
- Na referência final iniciada em outra pasta, a recuperação isolada da etapa 12 e a publicação em `.anterior` permitiram executar `./m coexist` com a etapa 16. A peça ficou com saldo um e etiqueta B-09. A restauração seguinte passou e a consulta de limpeza encontrou zero bancos temporários.

## De quem é a retirada?

A partir do capítulo 5, `./m race` exige que a operação persistida pertença ao balcão que recebeu sucesso. Para verificar a sensibilidade do ensaio, troque as duas alternativas da expressão que atribui `winner` e repita. Desfaça a troca. No [capítulo 9](../pt-br/09%20-%20O%20extrato%20que%20cabe%20em%20uma%20p%C3%A1gina.md) o cliente confere a identidade das três operações e a ausência de continuação quando o limite coincide com o número de linhas restantes. [Fonte da figura](diagramas/pagina.mmd).

### Revisão de 20/12/2026 · EF Core 10 e PostgreSQL 18

O cliente da etapa 12 exige a recusa de identificador vazio e quantidade zero com saldo e histórico intactos. Na 16, `./m recover` exige também que o segundo lançamento do mesmo UUID na cópia falhe por `ux_operation`. Verifique a [exceção do PostgreSQL](https://www.postgresql.org/docs/18/plpgsql-control-structures.html#PLPGSQL-ERROR-TRAPPING) antes de conferir o saldo. Alterar o UUID da segunda inserção deve interromper o roteiro. O ensaio de restauração é distinto da reconstrução de capítulos.
