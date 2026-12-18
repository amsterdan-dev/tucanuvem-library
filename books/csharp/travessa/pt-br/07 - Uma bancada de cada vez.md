# 7. Uma bancada de cada vez

Uma pessoa está anexando o desenho do prato. Outra aprovou uma alteração da API. É seguro instalar a nova versão no nó que ainda recebe o desenho? O número de réplicas responde quantos caminhos existem. Não informa se algum deles está ocupado, se a versão nova é compatível ou se o outro caminho suporta o trabalho todo.

## Estabeleça condições para avançar

Uma publicação gradual, *rolling deployment*, substitui uma réplica por vez. A vantagem aqui é reutilizar duas máquinas. A desvantagem é operar temporariamente com metade da capacidade e permitir versões diferentes ao mesmo tempo. Antes de começar, rode a carga de leitura com os dois nós. Drene app02, repita e restaure. Compare erros e prazo aceito pela oficina. Se uma réplica não sustenta a demanda esperada, adie ou acrescente capacidade.

```bash
# A, duas aplicações v1 saudáveis
./m lab estado
./m lab carga api
./m lab rota app02 drain
./m lab carga api
./m lab rota app02 ready
./m lab estado
```

Mesmo sem erro sob três chegadas por segundo, o ensaio só autoriza concluir algo sobre esse intervalo de carga. Coloque no registro a imagem anterior, o nó que vai mudar e qual evidência impede passar ao segundo. Escolhemos duas barreiras, uma sonda direta com a revisão esperada e um HTML que realmente contém a tarefa.

```mermaid
flowchart LR
  A[v1 e v1] --> E[Expandir esquema]
  E --> D[Drenar app01]
  D --> T[Testar candidata]
  T -->|falha| R[Repor v1 em app01]
  T -->|passou| M[v2 e v1]
  M --> V[Validar clientes]
  V --> B[Drenar e trocar app02]
  B --> F[v2 e v2]
```

Uma falha em app01 não autoriza experimentar a mesma versão em app02. Guarde o processo saudável como controle para descartar uma mudança na entrada ou no banco compartilhado.

## Prepare o banco para os dois programas

`db/expandir.sql` abre uma transação, limita a espera pela trava a dois segundos e adiciona uma coluna `origem` com valor padrão. A v1 especifica as colunas que usa. Ao inserir sem o campo recebe o padrão. O JSON continua reconhecível pela web anterior. Aqui v2 muda a identificação da revisão e preserva o contrato. Isso isola o efeito da troca. A candidata `defeito` consegue iniciar e responde à vivacidade, mas devolve 503 em `/api/pronta`.

```bash
# A, inspecione a versão anterior
./m lab sql db01 -c "SELECT column_name FROM information_schema.columns WHERE table_schema='patio' AND table_name='itens'"
docker inspect -f '{{.Id}} {{.Config.Image}}' travessa-oficina-api02-1
```

Expandir o esquema antes de depender dele permite voltar ao executável anterior. Se fosse necessário renomear, adicionaríamos o novo campo, manteríamos os dois durante a transição, migraríamos os valores e só retiraríamos o antigo quando ninguém ainda dependesse dele. Uma remoção precoce torna o rollback da imagem insuficiente. Uma migração que expirou esperando trava exige diagnóstico antes de tentar de novo.

## Retire o nó, observe o trabalho e faça o recuo

Leia `ops/rodada` até a chamada `trocar 1 defeito`. Ele seleciona web e API em conjunto, consulta a interface de administração e exige duas linhas com o total de sessões correntes igual a zero. Se faltar uma linha, não interprete ausência como zero. Uma conexão longa pode impedir a drenagem. Há um limite de espera e uma saída com erro. A escolha conservadora é interromper a publicação, decidir sobre os clientes em andamento e manter o nó drenado para investigação.

A versão desejada fica em `.estado/oficina/versoes`. O comando `docker compose up -d --no-deps api01` sob o projeto da bancada recria apenas o serviço cuja imagem mudou. A web permanece na versão inicial. Durante a drenagem, uma leitura pela entrada pode cair no vizinho e nos enganar. Por isso o script pergunta à porta interna correta e confere a revisão que respondeu.

```bash
# A, use outra janela para acompanhar o HAProxy
bash ops/rodada
./m lab sql db01 -c 'SELECT origem,count(*) FROM patio.itens GROUP BY origem'
./m lab estado
for i in {1..6}; do ./m lab http /api/pronta -f; echo; done
```

O roteiro exige que a candidata falhe especificamente com 503 e que a identidade de api02 permaneça intacta. Recua a primeira para v1, valida, instala a v2 boa em app01, faz uma leitura no período misto e, agora sim, atualiza app02. A prova de publicação completa termina com as duas APIs em v2. Uma mensagem de candidata recusada no meio é parte do teste. Uma interrupção antes de chegar à segunda bancada não é sucesso.

Se algo diferente acontecer, em A use `./m lab dc ps -a`, `./m lab dc logs --tail 30 api01` e `./m lab estado`. Com a réplica removida da rotação, edite no Zed apenas `V1=v1` no arquivo de versões. Em seguida:

```bash
# A, recuperação de app01 apenas se foi interrompida
./m lab dc up -d --no-deps api01
docker exec -i travessa-oficina-cliente-1 curl -fi http://127.0.0.1:8081/api/pronta
docker exec -i travessa-oficina-cliente-1 curl -fsS http://127.0.0.1:3001/ | grep -o 'Pintar a travessa'
./m lab rota app01 ready
./m lab estado
```

Aguarde a inicialização antes das consultas e só recoloque quando os resultados corresponderem à versão escolhida. Em seguida repita pela entrada. Se um cliente já gravou dados que a versão anterior interpreta de outro modo, determine primeiro a compatibilidade. No caderno adicione `rodada) exec bash ops/rodada "$@" ;;` e anuncie `rodada`.

## Repita nas máquinas

Em R de db01 execute `docker compose exec -T banco psql -X -U postgres -d tarefas -v ON_ERROR_STOP=1 < expandir.sql`. No lb01 retire primeiro web/app01 e depois api/app01 pelo controle do capítulo 4. Guarde o número de sessões antes de prosseguir. Em R de app01 edite `REVISAO=defeito` em `.env` e aplique `docker compose up -d --no-deps api`. Em R de lb01 consulte `curl -i http://10.77.40.21:8080/api/pronta` e compare com `/api/viva`. Volte a `REVISAO=v1`, recrie e valide. Reproduza a passagem boa com `v2`, espere UP e acompanhe o nó vizinho. Nunca inicie o segundo passo se restar uma dúvida sobre o primeiro.

*Blue-green* mantém dois conjuntos completos e troca o destino de entrada. Facilita o recuo do tráfego e custa capacidade simultânea. Um canário começa com uma parcela limitada dos usuários, mede erros e latência por versão e compara com o controle. Duas réplicas de peso igual enviariam aproximadamente metade da carga para a candidata. Isso pode ser exposição demais. Nenhuma dessas estratégias resolve automaticamente compatibilidade dos dados compartilhados.

## Versões e fontes

Compose v5.8.1, HAProxy 3.2.29 e PostgreSQL 18.7. A bancada executou a candidata defeituosa, o recuo e a troca em série. Consulta em 18/12/2026. [controle dos destinos](https://www.haproxy.com/documentation/haproxy-runtime-api/reference/set-server/) · [canário](https://sre.google/workbook/canarying-releases/) · [alteração de tabelas](https://www.postgresql.org/docs/18/ddl-alter.html).

## Sua vez

Uma revisão passa na prontidão, mas web01 mostra a tarefa errada. A outra web continua boa. Escreva o próximo comando de leitura e o critério de parada.

### Depois da tentativa

Consulte o HTML e o JSON a partir da rede de web01, compare o endereço interno e a revisão. Mantenha app02 servindo, retire app01 e recue o componente quebrado. Um controle de publicação útil verifica a tarefa esperada e a integridade do contrato, além de contar processos.

[Baixar todos os arquivos do Travessa](arquivos/travessa.tar.gz) · [Voltar ao sumário](Sum%C3%A1rio.md)
