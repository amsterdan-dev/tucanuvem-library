# 7. Uma bancada de cada vez

Bia está enviando o desenho da travessa. A equipe quer instalar uma versão nova do programa. É seguro desligar a máquina que ainda está recebendo o desenho? Vamos chamar de **nó** cada participante que pode atender o pedido. O número de réplicas responde quantos caminhos existem. Não informa se algum deles está ocupado, se a versão nova é compatível ou se o outro caminho suporta o trabalho todo.

## Estabeleça condições para avançar

Uma publicação gradual, *rolling deployment*, substitui uma réplica por vez. A vantagem aqui é reutilizar duas máquinas. A desvantagem é operar temporariamente com metade da capacidade e permitir versões diferentes ao mesmo tempo. Antes de começar, rode a carga de leitura com os dois nós. Drene app02, repita e restaure. Compare erros e prazo aceito pela oficina. Se uma réplica não sustenta a demanda esperada, adie ou acrescente capacidade.

```bash
(
  set -euo pipefail
  : "${LAB:?defina a bancada principal}"
  # A, duas aplicações v1 saudáveis
  ./m lab estado
  ./m lab carga api
  trap './m lab rota app02 ready' EXIT
  ./m lab rota app02 drain
  ./m lab carga api
  ./m lab rota app02 ready
  trap - EXIT
  ./m lab estado
)
```

Mesmo sem erro sob três chegadas por segundo, o ensaio só autoriza concluir algo sobre esse intervalo de carga. Coloque no registro a imagem anterior, o nó que vai mudar e qual evidência impede passar ao segundo. Escolhemos duas barreiras, uma sonda direta com a revisão esperada e um HTML que realmente contém a tarefa.

![Expandir o esquema e drenar app01. Se falhar, repor a versão anterior. Validar as duas versões antes de trocar app02.](imagens/desenho-07.png)

Uma falha em app01 não autoriza experimentar a mesma versão em app02. Guarde o processo saudável como controle para descartar uma mudança na entrada ou no banco compartilhado.

### Cem por cento de tráfego em cinquenta por cento das máquinas

Com as duas réplicas disponíveis cada uma atende, em média, 18 pedidos por segundo. Uma medição separada com a mesma mistura de pedidos mostrou que uma instância mantém a latência combinada só até 25 por segundo. Parece haver folga de sete. Ao drenar uma delas, as 36 chegadas disputam o outro processo. Se ele conseguir terminar apenas 25 por segundo, acumulam-se 11 por segundo. Em meio minuto seriam 330 esperando, se ninguém desistisse e houvesse espaço na fila. A versão nova nem precisou ter defeito.

Meça a capacidade de uma réplica sozinha no laboratório, incluindo banco, HTML, verificação de saúde e anexo. Uma média de CPU abaixo de 100% não basta para continuar. Antes de retirar a outra, estabeleça o erro máximo, a duração de fila tolerável e o sinal que fará abortar. Diante do cenário acima, espere uma janela menor, reduza trabalho dispensável ou providencie capacidade temporária. Não tente consertar uma fila crescente ampliando indefinidamente o prazo dos clientes.

A troca gradual economiza infraestrutura. Com dois ambientes completos, chamados de azul e verde, é possível validar o novo antes de mudar a entrada, pagando pela sobreposição. Se ambos usam o mesmo banco, a migração continua exigindo compatibilidade. Uma liberação canário recebe uma fração deliberada do tráfego para comparação. Com dois destinos de mesmo peso, pôr uma versão em cada um já pode expor metade das requisições. Não trate essa divisão como uma experiência de 1%.

## Prepare o banco para os dois programas

`db/expandir.sql` abre uma transação, limita a espera pela trava a dois segundos e adiciona uma coluna `origem` com valor padrão. A v1 especifica as colunas que usa. Ao inserir sem o campo recebe o padrão. O JSON continua reconhecível pela web anterior. Aqui v2 muda a identificação da revisão e preserva o contrato. Isso isola o efeito da troca. A candidata `defeito` consegue iniciar e responde à vivacidade, mas devolve 503 em `/api/pronta`. Se `origem` já existir, `IF NOT EXISTS` sozinho aceita até uma coluna que permite nulos. Dentro da transação confira em `information_schema.columns` as três exigências da oficina, texto, `NOT NULL` e o padrão literal `ateliê`. A rodada para se alguma delas falhar.

```bash
# A, inspecione a versão anterior
./m lab sql db01 -c "SELECT column_name FROM information_schema.columns WHERE table_schema='patio' AND table_name='itens'"
docker inspect -f '{{.Id}} {{.Config.Image}}' "travessa-${LAB:?defina a bancada principal}-api02-1"
```

Expandir o esquema antes de depender dele permite voltar ao executável anterior. Se fosse necessário renomear, adicionaríamos o novo campo, manteríamos os dois durante a transição, migraríamos os valores e só retiraríamos o antigo quando ninguém ainda dependesse dele. Uma remoção precoce torna o rollback da imagem insuficiente. Uma migração que expirou esperando trava exige diagnóstico antes de tentar de novo.

## Retire o nó, observe o trabalho e faça o recuo

Leia `ops/rodada` até a chamada `trocar 1 defeito`. Ele retira a web e a API da distribuição de novos pedidos. Para retirar uma bancada saudável, exige uma linha de cada serviço em `DRAIN` e zero sessões correntes nas duas. O script também alimenta o teste com linhas enganosas antes de iniciar a troca. Duas cópias do zero da API não dizem nada sobre a web. Se faltar uma linha, não interprete ausência como zero. Uma conexão longa pode impedir a drenagem. Há um limite de espera e uma saída com erro. A escolha conservadora é interromper a publicação, decidir sobre os clientes em andamento e manter o nó drenado para investigação.

### Como flagrar uma transferência em andamento

Use a bancada descartável do capítulo 6, sem outras visitas. Se você anexou a cor à peça 1 com a receita antiga do capítulo 5, preserve o anexo. A guarda agora interrompe o roteiro antes da migração. Para repetir em outra bancada, escolha outro `LAB`, refaça a preparação, construção, início e duplicação dos capítulos 2 a 4 e use uma tarefa própria para a cor. O ensaio exige a tarefa inicial de número 1 e recusa sobrescrever um anexo existente. Para repetir desde o início em outra bancada, use um nome `LAB` novo e o roteiro até a etapa 07.

1. Por um instante, retiramos api02 da distribuição para que o envio comece na outra bancada. Enviamos 65.536 bytes de teste pela entrada com a velocidade limitada. O tamanho é o máximo aceito pela API. O arquivo simula o desenho.
2. Procuramos uma sessão ativa em api01. O limite de velocidade aumenta a oportunidade de observá-la. A evidência é a contagem positiva. Sem ela, a execução para. Devolvemos api02 à distribuição antes de retirar app01.
3. Esperamos web e API esvaziarem. Antes de substituir o processo, exigimos a conclusão do cliente com código HTTP 204 e comparamos cada byte recuperado pelas duas APIs. Os aplicativos consultam o mesmo banco. Ainda não testamos replicação.
4. Repetimos a comparação no intervalo com versões diferentes e no encerramento. Se uma falhar, preserve as evidências e interrompa a troca. Uma resposta da outra máquina poderia esconder o defeito.

### E quando a candidata já falhou?

No primeiro ensaio de revisão exigimos `DRAIN` também para voltar à v1. A troca parou logo depois que a candidata devolveu 503. A condição para fazer o recuo dependia de uma candidata saudável. Tínhamos criado um impasse no próprio roteiro.

Em [`drain`, o HAProxy continua verificando a saúde do destino](https://www.haproxy.com/documentation/haproxy-runtime-api/reference/set-server/). A sonda pode marcar a API como indisponível. Para repor a v1 após a recusa, mantemos a bancada fora do atendimento e pedimos `maint`, que também suspende essas verificações. Exigimos as **duas** linhas em `MAINT` e o zero de cada uma. Apenas ver `DOWN` não comprova que a bancada foi retirada pelo operador.

Confira a ordem no terminal. Primeiro `app01 DRAIN sem sessões`, depois a candidata recusada. Antes de recriar a versão anterior, procure `app01 MAINT sem sessões`. Quem confirma que a v1 voltou enquanto o balanceador não faz a verificação? O próprio roteiro, consultando a API e o HTML diretamente. Só depois pede `ready` e espera as duas linhas em `UP`.

Suponha que a porta da primeira API mostre v2 e web01 consulte a segunda, ainda em v1. A tarefa existe nas duas. Só procurar o nome da peça não denuncia a ligação trocada. Antes de devolver a bancada à rotação, `ops/rodada` também exige o rodapé da web com a versão esperada da API e o nome da bancada. No primeiro avanço procure `Web v1 · API v2 · app01`.

A versão desejada fica em `.estado/oficina/versoes`. O comando `docker compose up -d --no-deps api01` sob o projeto da bancada recria apenas o serviço cuja imagem mudou. A web permanece na versão inicial. Durante a drenagem, uma leitura pela entrada pode cair no vizinho e nos enganar. Por isso o script pergunta à porta interna correta e confere a revisão que respondeu.

```bash
(
  set -euo pipefail
  : "${LAB:?defina a bancada principal}"
  # A, use outra janela para acompanhar o HAProxy
  bash ops/rodada
  ./m lab sql db01 -c 'SELECT origem,count(*) FROM patio.itens GROUP BY origem'
  ./m lab estado
  for i in {1..6}; do ./m lab http /api/pronta -f; echo; done
)
```

Procure `Envio observado em app01`, a confirmação 204 e três linhas `Anexo idêntico nas duas APIs`. O roteiro exige que a candidata falhe especificamente com 503 e que a identidade de api02 permaneça intacta. Recua a primeira para v1, valida, instala a v2 boa em app01, faz uma leitura no período misto e, agora sim, atualiza app02. A prova de publicação completa termina com as duas APIs em v2. Uma mensagem de candidata recusada no meio é parte do teste. Uma interrupção antes de chegar à segunda bancada não é sucesso.

Se algo diferente acontecer, em A use `./m lab dc ps -a`, `./m lab dc logs --tail 30 api01` e `./m lab estado`. A candidata de teste deve falhar. Mesmo que ela responda 200, o roteiro interrompe a troca antes de liberá-la. Se a falha ocorrer ao devolver outra versão à rotação, o roteiro tenta drenar de novo as duas rotas. Confira as duas linhas de app01. Para o recuo, use o controle do capítulo 4 com `state maint` em web/app01 e api/app01 e aguarde MAINT com zero sessões nas duas linhas. Se não conseguir confirmar, pare. Com a réplica removida da rotação, edite no Zed apenas `V1=v1` no arquivo de versões. A seguir, confirme a resposta da bancada antes de reabrir a rota. Aguarde a inicialização. A primeira consulta deve devolver 200, `app01` e `v1`. Se não devolver, mantenha o nó retirado. Só execute o segundo bloco se o primeiro terminar com sucesso.

```bash
# A, recuperação de app01 apenas se foi interrompida
(
  set -euo pipefail
  : "${LAB:?defina a bancada principal}"
  cliente="travessa-${LAB:?defina a bancada principal}-cliente-1"
  ./m lab dc up -d --no-deps api01
  pronta=$(docker exec -i "$cliente" curl --retry 8 --retry-delay 1 --retry-connrefused \
    --max-time 3 -fsS -w '\n%{http_code}' http://127.0.0.1:8081/api/pronta)
  grep -Fx '200' <<< "$pronta"
  grep -Fo '"no":"app01"' <<< "$pronta"
  grep -Fo '"revisao":"v1"' <<< "$pronta"
  pagina=$(docker exec -i "$cliente" curl --max-time 4 -fsS http://127.0.0.1:3001/)
  limpa=$(sed -E 's/<!--[^>]*-->//g' <<< "$pagina")
  grep -Fo '<h1>Tarefas</h1>' <<< "$limpa"
  grep -Fo '<strong>Pintar a travessa</strong>' <<< "$limpa"
  grep -Fo '<footer>Web v1 · API v1 · app01</footer>' <<< "$limpa"
)
```

Confira o código, o nó, a revisão, o título, a tarefa e o rodapé da v1. Se algum faltar ou o bloco terminar com erro, pare. Depois de confirmar a causa, repita a conferência com a bancada ainda em manutenção.

```bash
./m lab rota app01 ready && ./m lab estado
```

Espere as duas linhas de app01 em UP, repita `./m lab estado` até confirmar e só então repita a leitura pela entrada com `./m lab pagina`. Se uma das rotas falhar, drene ambas, confira a retirada e investigue antes de prosseguir. Se um cliente já gravou dados que a versão anterior interpreta de outro modo, determine primeiro a compatibilidade. No caderno adicione `rodada) exec bash ops/rodada "$@" ;;` e anuncie `rodada`.

## Repita nas máquinas

Em R de db01 execute `docker compose exec -T banco psql -X -U postgres -d tarefas -v ON_ERROR_STOP=1 < expandir.sql`. No lb01 retire primeiro web/app01 e depois api/app01 pelo controle do capítulo 4. Em `show stat`, exija as duas linhas de app01 em DRAIN e zero sessões correntes. Se o estado ou a contagem não corresponder, pare. Em R de app01 edite `REVISAO=defeito` em `.env` e aplique `docker compose up -d --no-deps api`. Em R de lb01 consulte `curl -i http://10.77.40.21:8080/api/pronta` e compare com `/api/viva`. Confirme 503 na prontidão e 200 na vivacidade. Em lb01 passe os dois destinos de app01 para `maint` e confirme MAINT sem sessões. Em app01 volte a `REVISAO=v1` e recrie a API. Em lb01 confirme diretamente a prontidão e a página de `10.77.40.21:3000` com a tarefa e o rodapé da v1. Devolva `api/app01` e `web/app01` a `ready`, espere UP nas duas linhas e leia pela entrada. Drene novamente para v2. Repita a verificação com `Web v1 · API v2 · app01` e aguarde os dois UP após `ready` antes de passar ao vizinho. Nunca inicie o segundo passo se restar uma dúvida sobre o primeiro.

*Blue-green* mantém dois conjuntos completos e troca o destino de entrada. Facilita o recuo do tráfego e custa capacidade simultânea. Um canário começa com uma parcela limitada dos usuários, mede erros e latência por versão e compara com o controle. Duas réplicas de peso igual enviariam aproximadamente metade da carga para a candidata. Isso pode ser exposição demais. Nenhuma dessas estratégias resolve automaticamente compatibilidade dos dados compartilhados.

## Versões e fontes

Compose v5.8.1, HAProxy 3.2.29 e PostgreSQL 18.7. A bancada executou a candidata defeituosa, o recuo e a troca em série. Consulta em 18/12/2026. [controle dos destinos](https://www.haproxy.com/documentation/haproxy-runtime-api/reference/set-server/) · [canário](https://sre.google/workbook/canarying-releases/) · [alteração de tabelas](https://www.postgresql.org/docs/18/ddl-alter.html).

## A foto parece certa em um dos balcões

A entrada devolveu o anexo. A consulta direta a api01 também. Falta algum teste para trocar api02?

**Resposta comentada.** Descubra quem respondeu pela entrada. Os dois pedidos podem ter passado pela mesma versão. Consulte api02 diretamente e compare os bytes. Ainda falta saber se há um cliente enviando outro arquivo. A leitura e a contagem de sessões protegem momentos diferentes do trabalho.

## Sua vez

Uma revisão passa na prontidão, mas web01 mostra a tarefa errada. A outra web continua boa. Escreva o próximo comando de leitura e o critério de parada.

### Depois da tentativa

Consulte o HTML e o JSON a partir da rede de web01, compare o endereço interno e a revisão. Mantenha app02 servindo, retire app01 e recue o componente quebrado. Um controle de publicação útil verifica a tarefa esperada e a integridade do contrato, além de contar processos.

[Baixar todos os arquivos do Travessa](arquivos/travessa.tar.gz) · [Voltar ao sumário](Sum%C3%A1rio.md)
