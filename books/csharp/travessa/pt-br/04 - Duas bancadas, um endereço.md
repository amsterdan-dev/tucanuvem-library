# 4. Duas bancadas, um endereço

Bia abre três abas e encontra sempre a mesma tarefa. Isso é bom para os dados, mas prova que há duas bancadas funcionando? Um processo sozinho produziria a mesma tela. Vamos precisar de evidência que identifique o caminho, além do resultado.

## Abra a segunda bancada

```bash
# A, na raiz da mesma bancada do capítulo 3
export LAB=oficina
export D="$PWD/.estado/$LAB"
docker compose -p "travessa-$LAB" --env-file "$D/versoes" -f compose.yaml up -d api02 web02
docker exec -i "travessa-$LAB-controle-1" node /lb/controle.mjs show stat
```

`bash ops/lab duplicar` ou `./m lab duplicar` reúne a ativação e a espera pelos dois destinos de app02. A espera pede uma linha para a API e outra para a web, ambas em `UP`. Se contássemos apenas dois sinais verdes, a mesma linha da API repetida duas vezes poderia esconder a ausência da web. `./m lab estado` repete a leitura. Procure quatro linhas em `UP`. As duas últimas colunas indicam sessões correntes e sessões acumuladas. Acumulado pode reiniciar ao recriar a entrada. No perfil padrão das VMs, siga a instalação de app01 em app02, com as mesmas versões e o próprio IP. `BANCO` continua apontando para db01, em .31.

No perfil compacto o banco já está em app02 (.22) e a entrada em app01 (.21). Preserve os pacotes e o banco existentes. Em app02, prepare `anel` conforme o capítulo 3 e inicie apenas `api web`. Confira nos dois nós que `BANCO` aponta para .22. Para os exercícios que pedem máquinas independentes, como a réplica e a promoção, siga a trilha Docker ou use o perfil padrão em uma instalação separada.

![Uma entrada distribui pedidos entre duas versões da página e da API que compartilham o banco de tarefas.](imagens/desenho-04.png)

Os dois nós têm o mesmo código. Na rede privada de VMs a dupla usa os mesmos números de porta em IPs diferentes. No loopback compartilhado, cada um tem sua porta. A correspondência está nos parâmetros `API1`, `API2`, `WEB1` e `WEB2`. A página produzida em web01 lê diretamente de api01. Uma escrita do navegador pode cair em api02. Como o banco é comum, a próxima leitura deve encontrar o mesmo registro.

## O que a entrada conhece?

DNS fornece um ou mais endereços, com caches distribuídos. Uma mudança de registro não transfere uma conexão TCP existente nem verifica uma tabela SQL. Um proxy reverso recebe a requisição em nome do servidor final. Ao escolher entre vários destinos por política e saúde, exerce também o papel de balanceador. Aqui o HAProxy concentra as duas funções e o TLS.

Abra `lb/haproxy.cfg`. Um `frontend` descreve a escuta. Os blocos `backend` agrupam destinos. A regra abaixo é o recorte que decide o caminho.

```text
use_backend api if { path /api } or { path_beg /api/ }
default_backend web
```

O prefixo segue íntegro. `/api/itens` chega ao ASP.NET Core. `/apicultura` segue para Node. A terminação TLS permite ler o caminho HTTP. O custo é tornar a entrada responsável pela chave privada e pelo salto interno. O HAProxy substitui os valores de `X-Forwarded-For` e `X-Forwarded-Proto`. A API confia em um salto a partir dos IPs definidos em `PROXY`. Confira `esquema=https`. Uma requisição de dentro do Node chega por HTTP privado e não tem o mesmo histórico.

Na bancada, `X-Replica` é o nome escolhido pelo balanceador, `X-No` é a identidade da API que de fato recebeu o pedido e `X-Pedido` é o identificador usado no log. Esses dados facilitam a aula. Evite expor detalhes da topologia em um serviço público.

```bash
# A
for i in {1..6}; do
  ./m lab http /api/pronta -i | grep -Ei 'x-replica|x-no|x-pedido'
done
./m lab http / -i | grep -Ei 'x-replica'
./m lab dc logs --tail 16 lb01
```

Compare com o nome do servidor no log e o rodapé da página. Não espere que a sexta chamada HTTP corresponda necessariamente à sexta nova conexão. Uma conexão persistente pode transportar vários pedidos. HTTP/2 pode multiplexar vários fluxos sobre ela. O balanceamento em modo HTTP pode escolher um destino por requisição. Reuso de conexões para o servidor, concorrência, afinidade, pesos e disponibilidade também influenciam a sequência. Em um proxy TCP, a escolha costuma durar a conexão inteira.

## Por que trocar de ferramenta depois do Pátio?

No Pátio o nome separava tarefas de catálogo e o Caddy assumia a renovação pública. A dificuldade aqui é retirar **apenas a entrada da API de app02**, ainda observar a web de app02 e depois recolocar a API sem reinstalar o servidor. Usamos HAProxy porque a interface de administração permite mudar e consultar o estado de cada destino em execução. Caddy e NGINX também encaminham para vários servidores. A escolha deste exercício é conseguir manipular uma variável de cada vez e conferir a decisão do balanceador.

A configuração fica em `lb/haproxy.cfg`. Na linha `bind :8443 ssl crt /tls/site.pem`, `bind` abre a escuta e o certificado do laboratório identifica a frente. Os grupos `web` e `api` têm listas diferentes. Portanto `api/app02` e `web/app02` são **duas decisões**. `stats socket 127.0.0.1:9999 level admin` oferece controle administrativo. Quem alcança esse canal pode retirar um destino saudável. O loopback da ilha de A é compartilhado entre os participantes. Não publique 9999, não entregue essa rede a processos de terceiros e não copie essa conveniência para a internet.

### Faça a página sobreviver a uma API indisponível pela entrada

Em A, depois de duplicar, com ambas as duplas ainda em v1 e antes de trocar algoritmo ou sessão, preencha a última coluna no papel.

| Mudança só no grupo da API | Quem responde a uma chamada externa da API? | A página pode mostrar a tarefa por app02? |
| --- | --- | --- |
| Ambos aptos | app01 ou app02 | ? |
| Apenas app02 drenado | app01 | ? |
| Ambos drenados | Nenhum destino novo elegível | ? |

```bash
# A, LAB da bancada deste capítulo, sem outro exercício em andamento
bash ops/caminhos
```

Leia `ops/caminhos`. O roteiro começa exigindo que os dois destinos apareçam em seis tentativas. Em cada resposta confronta o servidor escolhido pela frente, o cabeçalho que a API escreveu e a identidade no corpo. Depois usa `rota api app02 drain`. A função em `ops/base` entrega `set server api/app02 state drain` à interface de controle. Nesse cenário sem afinidade, os seis novos pedidos da API vão a app01. Uma página vinda de app02 continua a mostrar a tarefa. A última etapa drena a outra API por alguns instantes. Como distinguir as APIs quando ambas dizem v1? Antes de renderizar, a web compara o campo `no` devolvido pela API interna com o próprio `NO`. Se web02 consultar a API de app01, você verá `Lista indisponível`. A revisão sozinha deixaria o engano passar.

```text
Seis respostas públicas da API em app01
A página ainda leu a tarefa pela dupla de app02
Entrada da API em 503, duas prontidões internas e HTML preservados
As duas APIs voltaram à rotação
```

A resposta da terceira coluna é **sim nas três linhas**. Volte à figura do início do capítulo e cubra apenas as duas setas que ligam a entrada às APIs. Ainda há um caminho do navegador até a lista, passando pela web. O cliente de fora usa a lista de destinos da frente. O Node de app02 conhece a própria API internamente. Para provar essa diferença o ensaio exige o 503 na entrada de `/api/pronta`, testa diretamente 8081 e 8082 dentro da ilha e confere a tarefa no HTML. Uma tela que já veio pronta pode abrir mesmo quando o próximo clique depende da rota que acabou de sair do ar.

O roteiro registra uma tentativa de reposição ao sair e confirma que os dois destinos voltaram no fim normal. Se for interrompido abruptamente, confira `./m lab estado`. Nesta bancada, quando for seguro devolver **ambos** os grupos, use `./m lab rota app01 ready` e `./m lab rota app02 ready`, aguarde a saúde e confira novamente. Esse atalho altera também a web. Seria a ferramenta errada no meio da experiência.

Acrescente `caminhos) exec bash ops/caminhos "$@" ;;` ao despacho e `caminhos` à ajuda de `caderno/m`. O atalho pronto é `./m caminhos`. Nenhuma dessas mudanças edita permanentemente o arquivo de configuração. Após recriar o balanceador, confira o estado de novo.

## O significado de estar apto

`/api/viva` responde se o processo consegue trabalhar. `/api/pronta` tenta consultar a tabela e pode recusar uma revisão defeituosa. O HAProxy verifica ativamente a segunda rota e exige status 200. O destino web é consultado em `/`, o que inclui renderização e uma leitura interna. Isso detecta mais falhas, mas cria tráfego SQL mesmo sem clientes. Com duas páginas e duas APIs sondadas a cada segundo, a carga de fundo importa num laboratório pequeno.

Durante uma partida a frio, o controle chegou a mostrar `UP` e a primeira pessoa recebeu 503. Como isso é possível? O balanceador pode assumir que um destino está disponível antes de ter concluído a primeira sondagem. O estado inicial é uma escolha. Se começarmos oferecendo tráfego, a primeira visita pode acabar testando o servidor por nós.

Em `lb/haproxy.cfg`, `init-state fully-down` começa com cada destino fora da distribuição. Com `rise 2` precisamos de duas verificações bem-sucedidas para admiti-lo. Em troca, há alguns instantes sem destino na partida do balanceador, mesmo se as aplicações já estiverem prontas. Por isso esperamos as duas linhas antes de testar pelo endereço público da bancada. Compare os [estados iniciais do HAProxy 3.2](https://docs.haproxy.org/3.2/configuration.html#5.2-init-state) e pense no que ocorreria com um servidor que só responde na segunda tentativa.

`inter 1s` define a cadência desejada, `fall 2` exige falhas sucessivas para retirar o destino e `rise 2` exige sucessos para o retorno. O instante da falha dentro do intervalo, o prazo da sonda e a disputa de CPU mudam o tempo observado. O prazo de conexão é 500 ms. O prazo da verificação é 900 ms. Cliente e servidor têm limites de inatividade de oito e cinco segundos. Eles não se somam em um prazo global garantido. Uma aplicação que avança aos poucos pode manter uma conexão viva por mais tempo.

Se db01 parar, as duas prontidões tendem a cair. Reiniciar automaticamente toda API que anuncia falta de banco amplificaria o incidente. Mantenha processos vivos disponíveis para recuperar conexões quando a dependência voltar. Uma sonda de escrita a cada segundo também teria efeito nos dados. Escolhemos leitura e verificaremos a escrita separadamente.

### Quanto tempo um destino ruim ainda pode ser escolhido?

Um teste acabou de passar. Logo depois, a API trava. Com `inter 1s` e `fall 2`, a primeira falha isolada não a retira. Se a falha for uma recusa imediata, a segunda observação chega em outra rodada. Se a conexão ficar esperando, entram os limites de conexão e de sonda. `rise 2` também pede duas boas observações para a volta. A conta “dois testes, exatamente dois segundos” ignora a posição da falha no ciclo, as esperas e o agendamento.

Leia os demais relógios separadamente. `timeout connect 500ms` limita a abertura da conexão ao destino. `timeout check 900ms` participa do prazo da verificação após a conexão. `timeout server 5s` e `timeout client 8s` tratam inatividade em lados diferentes. Somá-los não produz um prazo total para uma compra. `retries 0` evita uma nova tentativa de conexão nessa camada. O cliente ainda pode repetir o pedido. A [referência do HAProxy 3.2](https://docs.haproxy.org/3.2/configuration.html) detalha cada diretiva. Guarde sua previsão e confronte-a com as tentativas cronometradas do capítulo 6.

## Distribuir por turno ou por ocupação

*Round-robin* distribui turnos entre destinos disponíveis. *Least connections* prefere aquele com menos conexões em uso, considerando os pesos. Em pedidos curtos e parecidos a contagem muda rápido. Em operações longas, uma bancada pode reter trabalho e a outra atender pedidos livres. Nenhuma dessas políticas observa diretamente o tamanho da fila SQL.

```bash
# A, meça as duas políticas com o mesmo perfil de trabalho
./m lab estado
./m lab carga lenta
./m lab estado
bash ops/lab algoritmo leastconn
./m lab estado
./m lab carga lenta
./m lab estado
./m lab algoritmo roundrobin
```

`/api/espera` adiciona 350 ms de espera SQL controlada. Espere as quatro linhas em UP. Compare a diferença dos contadores antes e depois de cada amostra. Recomece a contagem ao mudar de política, pois a entrada será recriada. O comando de troca materializa uma cópia da configuração e recria **só** lb01. Clientes podem observar uma pausa. No teste com leastconn houve 16 e 15 atendimentos nas APIs. Como a duração de trabalho era quase uniforme, esse equilíbrio não identifica por si só qual política estava em uso. Confira também o arquivo em `.estado/oficina/haproxy.cfg`.

## Aprenda a retirar sem matar

```bash
# A, retire web e API do mesmo nó
docker exec -i "travessa-$LAB-controle-1" node /lb/controle.mjs set server web/app02 state drain
docker exec -i "travessa-$LAB-controle-1" node /lb/controle.mjs set server api/app02 state drain
./m lab estado
./m lab http /api/pronta -fi
./m lab rota app02 ready
```

`./m lab rota app02 drain` teria aplicado as duas primeiras linhas. Drenar reduz a entrada de trabalho novo enquanto o que já foi aceito termina. Afinidade explícita pode alterar essa garantia. Não há persistência configurada aqui. Espere contagem corrente zero em ambas antes de parar processos. O socket administrativo 9999 tem capacidade de retirar todo o serviço. Fica preso ao loopback. Em R de lb01 execute `docker run --rm --network host -v "$PWD/controle.mjs:/controle.mjs:ro" node:26.14.0-alpine node /controle.mjs show stat` e substitua `show stat` pelas operações acima quando desejar. Não exponha esse socket à LAN.

## Versões e fontes

HAProxy 3.2.29 e ASP.NET Core 10. Os resultados da alternância foram observados em HTTPS com CA privada. Consulta em 18/12/2026. [configuração](https://docs.haproxy.org/3.2/configuration.html) · [administração](https://docs.haproxy.org/3.2/management.html) · [sondas](https://www.haproxy.com/documentation/haproxy-configuration-tutorials/reliability/health-checks/) · [cabeçalhos encaminhados](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0).

## Sua vez

Retire apenas web02 e repita as duas leituras. Depois retire apenas api02. Antes da segunda tentativa reponha web02. Restaure os dois estados ao fim e acrescente `duplicar estado rota algoritmo` ao `help` do caderno.

### Depois da tentativa

Retirar web02 deixa o caminho público da API intacto. Drenar api02 no balanceador também não impede web02 de ler a própria API por dentro. Para atualizar a dupla, retire os dois caminhos. É essa diferença que torna uma drenagem de apenas metade do nó enganosa.

[Baixar todos os arquivos do Travessa](arquivos/travessa.tar.gz) · [Voltar ao sumário](Sum%C3%A1rio.md)
