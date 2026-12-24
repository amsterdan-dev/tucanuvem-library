# 3. O preço de abrir a lista

A oficina tem só uma pessoa na bancada. Bia pede para abrir outra. Se a espera está no forno que as duas vão compartilhar, quanto tempo ela vai ganhar? Primeiro precisamos de uma referência com dados, versão e ritmo conhecidos.

## Uma entrada, uma dupla, um banco

O código em `web/` renderiza a página no Node.js com TanStack Start e Solid. O código em `api/` mantém o monólito modular de tarefas. Um módulo coordena a criação e seus recibos, outro cuida da visita de estudo. Itens, categorias e anexo continuam no mesmo banco. São decisões relativas ao negócio. Copiar o executável para outro computador é uma decisão de implantação. Não precisamos inventar um serviço de categorias nem uma chamada remota para concluir um cadastro.

![A leitura passa pelo Node antes da API. O cadastro chega à API pela entrada e a confirmação volta a Bia.](imagens/desenho-03.png)

A função de servidor em `web/src/routes/index.tsx` usa `API_INTERNA` para ler os itens. O navegador faz a gravação relativa a `/api/itens` na mesma origem. O HAProxy do ensaio já conhece um segundo endereço, mas só ligaremos o primeiro. Há uma única réplica de aplicação ativa nessa referência.

## Construa em A

Após preparar a bancada do capítulo 1, abra o terminal na raiz do projeto. Mesmo se escolher os atalhos de construção e partida, defina estas duas variáveis aqui. `LAB` escolhe a bancada e `D` aponta para os arquivos dela.

```bash
export LAB=oficina
export D="$PWD/.estado/$LAB"
```

Cada chamada de `./m` trabalha em outro processo. Uma variável definida lá não volta para este terminal. Sem `D`, o comando completo do aquecimento procuraria `/versoes` na raiz do sistema. Se abrir outro terminal, repita as duas linhas antes de continuar. Escolha agora entre os comandos de construção abaixo e o atalho explicado logo depois.

```bash
# A, forma expandida da construção
for v in v1 v2 defeito; do
  docker build --build-arg REVISAO="$v" -t "travessa-$LAB-api:$v" api
done
docker build --build-arg REVISAO=v1 -t "travessa-$LAB-web:v1" web
docker build -t "travessa-$LAB-controle:v1" ansible
```

`-t` nomeia o produto e `--build-arg` marca a revisão observável. O SDK restaura o grafo de dependências fixado em lock. O estágio final da API usa o runtime e o usuário sem privilégios da imagem. A web instala com `npm ci`, gera `.output` e usa o usuário `node`. A ferramenta de controle fica para o capítulo 12. `bash ops/lab construir` agrupa as três variantes de API e os builds da web e do controlador e pode ser abreviado como `./m lab construir`. Basta uma das formas.

```bash
# A, forma expandida da primeira partida
docker compose -p "travessa-$LAB" --env-file "$D/versoes" -f compose.yaml up -d ilha db01 cliente controle
docker compose -p "travessa-$LAB" --env-file "$D/versoes" -f compose.yaml exec -T db01 \
  psql -X -U postgres -d tarefas -c 'SELECT count(*) FROM patio.itens'
```

Aguarde a inicialização. Repita a leitura se o servidor ainda estiver criando a base. Espere uma linha de tarefa. `-T` deixa o terminal livre de emulação interativa e `-X` impede personalização local. `db/inicio.sql` cria um usuário limitado e um papel de replicação. A primeira linha é “Pintar a travessa”, categoria “Esmalte”. Não aplique esse arquivo novamente em um banco usado.

```bash
# A, só após confirmar a base
docker compose -p "travessa-$LAB" --env-file "$D/versoes" -f compose.yaml up -d api01 web01 lb01
# Só avance quando aparecerem api app01 UP e web app01 UP. Repita esta leitura.
docker exec -i "travessa-$LAB-controle-1" node /lb/controle.mjs show stat
```

O comando de subida terminou, mas a aplicação pode estar abrindo a primeira conexão com o banco. Se o controle ainda não responder, aguarde um instante. Observe a terceira coluna das duas linhas de `app01`. Durante a partida, `DOWN` significa que o destino ainda não está liberado. `app02` fica desligado até o capítulo seguinte. Se `app01` continuar indisponível, confira os logs de `api01`, `web01` e `lb01` antes de seguir.

```bash
# A, com os dois destinos de app01 liberados
docker exec -i "travessa-$LAB-cliente-1" curl -fi --cacert /ca.crt \
  --resolve travessa.test:8443:127.0.0.1 https://travessa.test:8443/api/pronta
```

A sonda deve mostrar `app01`, `v1` e `https` depois das verificações de saúde. `bash ops/lab iniciar` ou `./m lab iniciar` executa a partida completa, espera e exige HTML com a tarefa. Se já usou as duas sequências manuais, prossiga direto para as leituras. `ops/base` retira do ambiente parâmetros que poderiam sobrepor o arquivo de versões. Em uma sessão manual use um shell sem `REDIS`, `V1`, `V2`, `DESTINO` e `OTEL_EXPORTER_OTLP_ENDPOINT` exportados.

A ilha é um contêiner sem rede externa que mantém um espaço de rede Linux. Os outros serviços entram nele. O loopback deles é o mesmo. A API escuta na 8081, Node na 3001, banco na 5432 e entrada na 8443. No capítulo seguinte entram 8082 e 3002. O navegador do host não alcança essas portas. A bancada usa clientes internos. Uma colisão aqui aparece nos logs do serviço que tentou abrir a porta. Não mate um processo do computador pessoal para corrigi-la.

## Prove a leitura e a gravação

```bash
# A
bash ops/lab http / -f | sed -E 's/<!--[^>]*-->//g' | grep -Fo '<strong>Pintar a travessa</strong>'
./m lab pagina
./m lab http /api/itens -i
./m lab http /api/itens -i -H 'Content-Type: application/json' \
  -d '{"nome":"Conferir a borda","categoria":"Esmalte"}'
bash ops/lab sql db01 -c 'SELECT i.id,i.nome,c.nome FROM patio.itens i JOIN patio.categorias c ON i.categoria=c.id ORDER BY i.id'
```

`ops/http` injeta a autoridade, o destino privado e o prazo. O cliente curl não executa JavaScript. O texto pode existir só nos dados de um script. Procure o nome dentro de `strong` na lista entregue pelo servidor, antes da execução de JavaScript. É a evidência de renderização no servidor, SSR, que buscamos nesta página. `./m lab pagina` também exige o título e imprime o rodapé com as versões e o nó. O 201 deve trazer um ID que reaparece no SQL. Anote `X-Pedido` para localizar a operação nos logs. O log da leitura dentro da renderização é outra requisição. No cadastro, campos vazios causam 400. Tente uma categoria de espaços e verifique que a contagem permanece a mesma.

## Cronometre a mesma sequência

```bash
# A, aquecimento com uma execução antes da amostra que vai guardar
docker compose -p "travessa-$LAB" --env-file "$D/versoes" -f compose.yaml \
  run --rm -T -e ROTA=api carga run --quiet /carga/ler.js
bash ops/lab carga api
./m lab carga web
./m lab carga web
./m lab sql db01 -c 'EXPLAIN (ANALYZE, BUFFERS) SELECT i.id,c.nome FROM patio.itens i JOIN patio.categorias c ON i.categoria=c.id ORDER BY i.id DESC LIMIT 100'
```

`carga/ler.js` oferece três iterações por segundo durante dez segundos. Cada uma faz uma requisição. O script aceita só três caminhos e não segue redirecionamentos. O k6 valida o certificado. A taxa de chegada é a demanda que tentamos iniciar. Um usuário virtual, VU, mantém um contexto de execução. Três VUs estão prontos e cinco são o limite. Se cada trabalho durar dois segundos, três novas chegadas por segundo precisariam de cerca de seis trabalhos simultâneos. Uma iteração descartada significa que o gerador deixou de oferecer parte da demanda. Não conte isso como sucesso do sistema. Os limites rejeitam descarte, erro HTTP e corpo inesperado.

Um 200 com a frase “Pintar a travessa” pode ser uma página de erro que cita o item. Por isso `carga/ler.js` confere a resposta de acordo com a rota. Para a API, lê JSON, identifica Tarefas, nó e versão, e encontra a tarefa 1 na categoria Esmalte. Na página, confere título, peça e rodapé. A rota lenta tem um contrato menor. Ela devolve JSON com o nome de um dos dois nós previstos. Procure os três casos em `util` e preveja qual falha primeiro se você trocar apenas a categoria da peça.

A vazão é o trabalho concluído por tempo. Registre também as respostas úteis. A mediana divide a amostra em duas metades. P95 e p99 aproximam a duração abaixo da qual ficaram 95% e 99% das observações. Em 30 leituras a cauda depende de uma ou duas observações. Uma iteração na fronteira do intervalo pode mudar a contagem. Não infira uma promessa de produção dessa precisão decimal.

Em outra janela, em H, use `vmstat 1 12` e `free -h`. Na bancada, em A, execute `docker stats --no-stream`. Em H com VMs use ainda `virsh -c qemu:///system domstats travessa-app01 --cpu-total --balloon --block`. Compare a diferença do tempo acumulado de CPU entre início e fim. Anote troca para disco, núcleos, memória disponível e outros trabalhos. Repita ao menos três vezes depois do aquecimento mantendo as mesmas linhas.

O plano SQL executa uma consulta representativa e mostra blocos acessados. O HTTP da API inclui proxy, serialização e espera por conexão. A página acrescenta Node, a leitura interna e produção de HTML. Subtrair os dois p95 não mede o custo de SSR de uma requisição específica. Percentis de amostras distintas não se combinam assim. Vamos seguir um pedido individual no capítulo 11.

### Quando dois segundos parecem ter duas causas

Suponha que o cliente tenha medido 110 ms para obter a lista diretamente pela entrada da API e 290 ms para receber a página inteira. A diferença de 180 ms é o tempo do Node? A página inclui outra conversa com a API, renderização, um corpo diferente e possivelmente outra conexão. As duas amostras ainda podem ter encontrado o banco em momentos distintos.

Escolha uma peça e registre a revisão, o caminho, a quantidade de itens, a hora e o status. Aqueça os dois caminhos. Meça em ordem API, página, página, API. Essa inversão ajuda a revelar se o segundo teste sempre melhora por encontrar dados em memória. Mantenha a mesma taxa e guarde também a quantidade de iterações iniciadas, abandonadas e concluídas.

Com três inícios por segundo durante dez segundos, há cerca de trinta oportunidades. Se 29 resultados levam 100 ms e um demora dois segundos, a pergunta de Bia pode cair justamente na observação que um percentil alto deixa fora. Se cinco pedidos nem começaram, o tempo dos 25 concluídos pode até parecer melhor. Guarde contagem, erros e pior resultado ao lado do percentil. Essa bancada estabelece uma comparação para o capítulo seguinte. Ela não dimensiona o plano de uma provedora.

## Monte o equivalente nas VMs

Reserve uma pasta de estado **separada**. A máquina H é o mesmo Linux de A. No terminal usado para preparar as imagens e arquivos dos convidados faça o seguinte. Os nomes de imagem do pacote dependem do nome de laboratório.

```bash
# H, na raiz do anexo, outro terminal
export LAB=maquinas
bash ops/lab preparar
bash ops/lab construir
bash vm/pacotes padrao
docker save travessa-maquinas-api:v1 travessa-maquinas-api:v2 travessa-maquinas-api:defeito \
  travessa-maquinas-web:v1 travessa-maquinas-controle:v1 | gzip > .estado/maquinas/imagens.tar.gz
```

Para duas máquinas escolha `compacto` no lugar de `padrao` antes de criar os pacotes. Os diretórios de `.estado/maquinas/pacotes` contêm arquivos **privados**, um por convidado. Envie a cada VM somente seu pacote e as imagens. Substitua o nome e IP juntos.

```bash
# H, exemplo app01
scp -i ~/.ssh/travessa -pr .estado/maquinas/pacotes/app01 .estado/maquinas/imagens.tar.gz \
  oficina@10.77.40.21:travessa/
```

```bash
# V, em cada nó, adapte NO ao inventário
NO=app01
chmod 700 "$NO"
sudo docker load -i imagens.tar.gz
# Na primeira instalação. Se fizer a prévia do capítulo 12, use a cópia indicada lá.
sudo cp -a "$NO/." /srv/travessa/
sudo chown -R root:root /srv/travessa
sudo -i
cd /srv/travessa
```

A geração e o envio dos pacotes não dependem de uma rota externa na VM. Se a placa NAT já foi retirada, use a mesma janela temporária do capítulo 2 apenas para obter as imagens, com os serviços da oficina ainda desligados. Durante a janela de instalação em R execute `docker compose pull banco cache` nos bancos, `docker compose pull porta` nas entradas, `docker pull node:26.14.0-alpine` nas entradas e `docker pull grafana/k6:2.4.0` onde gerar carga. Só depois retire a saída NAT. `docker compose config -q` deve passar. Não use `up` sem nomes de serviços. O arquivo contém funções para máquinas diferentes.

1. Em R de db01 use `docker compose up -d banco` e confira `docker compose exec -T banco psql -X -U postgres -d tarefas -c 'TABLE patio.itens'`. No compacto o banco fica em app02.
2. Em R de app01 prepare `install -d -m 700 -o 1654 -g 1654 anel` para o usuário da imagem. Confira antes com `docker run --rm --network none --entrypoint id travessa-maquinas-api:v1` e ajuste se necessário. Inicie `docker compose up -d api web`.
3. Em R de lb01, ou app01 no compacto, use `docker compose up -d porta`. A partir de H faça o teste com `--resolve` do capítulo 2. No compacto o IP de entrada termina em .21. Acesse `/` para conferir o HTML.

Para a carga no padrão, copie `carga/ler.js` para `~/travessa/ler.js` de lb01 por scp. Rode o seguinte **dentro de lb01**. O perfil VM desse script tem destino fixo .10. No compacto faça a comparação padronizada na bancada ou adapte a constante para o nó privado .21 e confira a rota primeiro.

```bash
# R, lb01 da rede isolada
docker run --rm --network host -e PERFIL=vm -e ROTA=api -e SSL_CERT_FILE=/ca.crt \
  -v /home/oficina/travessa/ler.js:/ler.js:ro -v "$PWD/ca.crt:/ca.crt:ro" \
  grafana/k6:2.4.0 run --quiet /ler.js
```

O gerador disputa CPU com a entrada. Esse detalhe faz parte do resultado. Acrescente `construir iniciar http sql pagina carga dc` à ajuda de `lab` no caderno. A implementação que repassa `"$@"` continua atendendo às opções novas.

## Versões e fontes

SDK .NET 10.0.405, ASP.NET Core 10.0.16, Npgsql 10.0.4, PostgreSQL 18.7, Node 26.14.0, Solid Start 1.170.1 e k6 2.4.0. A série da bancada está no capítulo 11. Consulta em 18/12/2026. [taxa de chegada](https://grafana.com/docs/k6/latest/using-k6/scenarios/executors/constant-arrival-rate/) · [limites](https://grafana.com/docs/k6/latest/using-k6/thresholds/) · [métricas do k6](https://grafana.com/docs/k6/latest/using-k6/metrics/reference/) · [funções de servidor](https://tanstack.com/start/latest/docs/framework/solid/guide/server-functions) · [plano de execução](https://www.postgresql.org/docs/18/sql-explain.html).

## Sua vez

Faça uma previsão do que muda quando o HTML devolve 200 sem o nome da tarefa. Compare a saída do curl, o teste de corpo do k6 e a consulta SQL.

### Depois da tentativa

Um 200 sem dados válidos deve reprovar a verificação de conteúdo. Confirme se a tarefa ainda está entre as 100 mais recentes. Se o banco estiver correto e a API mostrar a peça, investigue a URL interna, o identificador da aplicação e a renderização antes de aumentar CPU.

[Baixar todos os arquivos do Travessa](arquivos/travessa.tar.gz) · [Voltar ao sumário](Sum%C3%A1rio.md)
