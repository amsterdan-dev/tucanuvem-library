# 6. Quando a esteira deve parar?

A oficina fecha em cinco minutos. A correção está pronta. Você tem uma janela curta para decidir se entrega. O que precisa acontecer para que o terminal possa dizer **aprovada** sem que você tenha de acreditar na memória de quem rodou os comandos?

A integração contínua, ou CI, reúne as mudanças com frequência e verifica cada integração por um processo repetível. Vamos escrever a parte que pode rodar tanto na sua máquina quanto em um executor de CI com Docker. Hoje você a dispara manualmente. O próximo limite é a entrega contínua, em que a revisão aprovada fica pronta para ser promovida. Ainda falta provar o caminho até o tráfego dos clientes. Nenhuma ação deste capítulo publica a imagem em um registro ou muda um servidor externo.

## Faça uma lista de recusas

Volte ao capítulo 1. Um processo pode iniciar com a revisão errada e o banco pode estar indisponível. No capítulo 3 uma requisição repetida pôs à prova a identidade do pedido. Agora imagine que alguém aprove a candidata depois de executar `./m provar` contra a API de estudo que ficou de pé desde ontem.

Nossa regra será começar com um banco vazio, construir uma imagem, observar a identidade do processo e só então aceitar o comportamento. No final, faremos uma consulta independente. Uma revisão que devolve os recibos corretos enquanto grava duas vezes deve ser recusada.

## Uma rede que só conhece a candidata

Na Máquina A, feche a bancada de desenvolvimento com `./m down`. Os volumes de estudo permanecem. Para o novo ensaio, crie outro arquivo na mesma raiz.

**Arquivo `compose.prova.yaml`**

```yaml
services:
  db:
    extends:
      file: compose.yaml
      service: db
  pacote:
    image: ${CANDIDATA:?Informe a imagem}
    pull_policy: never
    volumes:
      - chaves:/chaves:ro
    depends_on:
      db:
        condition: service_healthy
    healthcheck:
      test: ["CMD", "dotnet", "Virada.dll", "pronta", "http://127.0.0.1:8080"]
      interval: 3s
      timeout: 5s
      retries: 8
  cliente:
    image: ${CANDIDATA:?Informe a imagem}
    pull_policy: never
volumes:
  dados:
  chaves:
```

`extends` aproveita a definição do serviço de banco. Os volumes precisam ser declarados no projeto que usa a definição. Escolheremos um nome novo a cada execução para evitar que a mesma chave de volume reencontre dados anteriores. Os serviços `pacote` e `cliente` recebem a imagem acabada. Nenhum dos dois monta `./saida`. Se montássemos essa pasta sobre `/app`, poderíamos esconder a DLL que estamos tentando provar.

O cliente conhece o protocolo da mesma compilação. Isso simplifica o laboratório e cria um ponto cego. Uma mudança incompatível aplicada ao mesmo tempo ao cliente e ao servidor pode passar. Em uma implantação real, acrescente um consumidor da versão anterior e uma prova de contrato independente. A consulta externa ao banco já nos dá uma segunda perspectiva sobre a gravação.

## Execute uma vez à mão

Use um terminal Bash novo na raiz. Execute os blocos desta seção na ordem. Se uma linha falhar, pare ali, investigue e execute a limpeza desta seção antes de repetir. A função `lab` só fixa o nome e o arquivo da bancada que acabamos de criar. A variável `nome` precisa continuar no mesmo terminal até o fim.

```bash
# Máquina A
revisao=rc1
esperada=rc1
nome="virada-ci-$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)"
export CANDIDATA="$nome:$revisao"
lab() { docker compose -p "$nome" -f compose.prova.yaml "$@"; }
```

O primeiro identificador será incorporado à DLL. O segundo representa a revisão que a equipe decidiu verificar. Deixe um diferente do outro somente para o teste de recusa. Um UUID vindo do Linux no contêiner separa os recursos deste ensaio. `-p` escolhe o projeto explicitamente. `pull_policy: never` impede que a ausência da candidata local seja disfarçada pelo download de outra imagem.

```bash
# Máquina A
docker build --no-cache --build-arg REVISAO="$revisao" -t "$CANDIDATA" .
id=$(docker image inspect --format '{{.Id}}' "$CANDIDATA")
docker run --rm --network none "$id" versao "$revisao"
lab up -d --wait --wait-timeout 75 pacote
instancia=$(lab ps -q pacote)
test "$(docker inspect --format '{{.Image}}' "$instancia")" = "$id"
```

`--no-cache` troca velocidade por uma nova execução das instruções de build, inclusive a restauração com auditoria. Isso não obriga a atualizar as imagens de base. Para isso precisaríamos de uma decisão separada de atualização e revisão. Leia a diferença nas [opções de construção do Docker](https://docs.docker.com/reference/cli/docker/image/build/).

O teste pela DLL usa o ID que acabamos de resolver. O Compose inicia o servidor pela etiqueta. É por isso que logo depois comparamos `.Image` do contêiner ativo com aquele ID. `test` fica em silêncio quando a comparação passa. Confira `echo "$?"` imediatamente se quiser observar o zero. Uma divergência aqui torna inútil o melhor resultado funcional que vier depois.

```bash
# Máquina A
lab run --rm --no-deps -T cliente conferir http://pacote:8080 "$esperada"
lab run --rm --no-deps -T cliente provar http://pacote:8080
total=$(lab exec -T db sh -ec 'export PGPASSWORD="$(cat /chaves/api)"; exec psql -X -h 127.0.0.1 -U balcao -d oficina -v ON_ERROR_STOP=1 "$@"' sh -Atc 'SELECT count(*) FROM agenda')
echo "reservas=$total"
test "$total" = 1
```

A primeira chamada verifica a revisão por HTTP. `--no-deps` evita recriar serviços enquanto estamos avaliando a instância. A segunda executa o teste completo. A consulta final usa `-A` para dispensar alinhamento e `-t` para retornar só os valores. Esperamos `reservas=1` e retorno zero. Contar a tabela inteira só funciona porque este banco nasceu vazio e o teste é o único escritor.

```bash
# Máquina A
lab down --volumes
docker image rm "$CANDIDATA"
```

Confirme que `nome` contém o identificador exclusivo recém-criado e que está usando `lab` antes de executar essa limpeza. `--volumes` remove definitivamente os dados do ensaio. A última linha descarta a etiqueta manual que acabamos de criar. Em seguida automatizaremos a rotina e conservaremos a imagem quando ela passar.

## A última linha precisa ser confiável

**Arquivo `ci`**

```bash
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
[[ $# == 2 && $1 =~ ^[a-z0-9][a-z0-9.-]{0,39}$ && $2 =~ ^[a-z0-9][a-z0-9.-]{0,39}$ ]] || exit 2
revisao=$1
esperada=$2
nome="virada-ci-$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)"
export CANDIDATA="$nome:$revisao"
lab() { docker compose -p "$nome" -f compose.prova.yaml "$@"; }
aprovada=0
encerrar() {
  codigo=$?
  trap - EXIT
  lab down --volumes || codigo=16
  if (( codigo == 0 && aprovada != 1 )); then codigo=17; fi
  if (( codigo != 0 )); then
    docker image rm "$CANDIDATA" >/dev/null 2>&1 || true
    exit "$codigo"
  fi
  echo "APROVADA $CANDIDATA $id"
}
trap encerrar EXIT
docker build --no-cache --build-arg REVISAO="$revisao" -t "$CANDIDATA" .
id=$(docker image inspect --format '{{.Id}}' "$CANDIDATA")
docker run --rm --network none "$id" versao "$revisao"
lab up -d --wait --wait-timeout 75 pacote
instancia=$(lab ps -q pacote)
test "$(docker inspect --format '{{.Image}}' "$instancia")" = "$id"
lab run --rm --no-deps -T cliente conferir http://pacote:8080 "$esperada"
lab run --rm --no-deps -T cliente provar http://pacote:8080
total=$(lab exec -T db sh -ec 'export PGPASSWORD="$(cat /chaves/api)"; exec psql -X -h 127.0.0.1 -U balcao -d oficina -v ON_ERROR_STOP=1 "$@"' sh -Atc 'SELECT count(*) FROM agenda')
echo "reservas=$total"
test "$total" = 1
aprovada=1
```

Acompanhe a execução que deve falhar. O Bash começa com `set -euo pipefail`. Uma falha simples interrompe o fluxo, variáveis ausentes são erro e a falha de um componente de pipeline é considerada no retorno. Existem exceções para comandos usados como condições. Veja como a validação dos argumentos trata explicitamente a entrada inválida.

`trap` registra uma função para a saída do shell. Sua primeira instrução guarda `$?` antes que qualquer comando de limpeza o substitua. Isso evita um erro sutil. Imagine a consulta HTTP recusando a revisão com 13. Se passarmos adiante apenas o sucesso do último comando de limpeza, o executor poderá interpretar o ensaio como aprovado.

O marcador interno só muda para 1 depois da conferência SQL. Uma falha de limpeza recebe 16 e uma saída normal antecipada sem a prova completa recebe 17. Uma falha tenta retirar a etiqueta daquela execução. Mesmo se a remoção da imagem falhar, a execução continua reprovada. A linha de aprovação só aparece no caminho de sucesso. Um desligamento abrupto da máquina pode impedir o tratamento de saída. Em uma frota de executores, use ambientes descartáveis ou uma rotina que localize recursos abandonados por identificador e idade.

```bash
# Máquina A
bash ci rc1 rc2
echo "$?"
bash ci rc1 rc1
echo "$?"
```

Na primeira passagem, procure `esperada=rc2 recebida=rc1` e retorno 13, sem linha de aprovação. Uma falha no download da imagem de base também impediria a entrega, mas não demonstraria o controle de versão. Na segunda, espere o par 201 e 409, a repetição 200, a alteração 409, o inválido 400 e uma linha de reserva. Guarde a linha que começa com `APROVADA` e confirme o retorno zero. Ela contém a etiqueta local e o ID completo da candidata.

**Em `m`, substitua**

```bash
  help) echo "versao | servir | publicar | subir | conferir | pronta | provar | sql | restaurar | auditar | imagem | inspecionar | conferir-imagem | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "versao | servir | publicar | subir | conferir | pronta | provar | sql | restaurar | auditar | imagem | inspecionar | conferir-imagem | ci | dotnet | shell | down" ;;
  ci) exec bash ci "$@" ;;
```

```bash
# Máquina A
./m ci rc1 rc2
echo "$?"
./m ci rc1 rc1
echo "$?"
```

Cada passagem cria um nome diferente. Guarde a candidata que pretende estudar. Para descartar outra, atribua a `CANDIDATA` a etiqueta exata que saiu na aprovação correspondente e use a remoção explícita mostrada antes. Não reaproveite a variável da rodada manual. O script roda em um processo filho e não muda as variáveis do terminal pai.

## Um erro que passa pela conferência de versão

Em uma cópia descartável da etapa 6, mantenha tanto a revisão quanto a expectativa em `rc1`. No fim de `Virada/Agenda.cs`, na linha que testa o resultado de `ler.ExecuteScalarAsync`, troque somente `: Results.Ok(p);` por `: Results.Conflict();`. Guarde o original. Essa mudança é temporária e fica fora do projeto que seguirá para o próximo capítulo.

Antes de executar, preveja o que o celular de Bia vai mostrar se ela ganhar a disputa e precisar repetir o pedido. O que o banco terá gravado?

```bash
# Máquina A, na cópia descartável
bash ci rc1 rc1
echo "$?"
```

A revisão é a esperada. Um pedido continua recebendo 201, o outro recebe 409. Mesmo assim, procure `repetir=409 alterar=409 inválido=400` e retorno 15. O recibo perdido não pode mais ser recuperado por repetição. O cliente fica sem saber se tem ou não uma vaga. A primeira inserção já aconteceu, mas a rotina falha antes da conferência SQL e desfaz o ambiente descartável. Não confunda a falha no ensaio com uma reversão da gravação original.

Restaure `: Results.Ok(p);` nessa linha e repita com `./m ci rc1 rc1`. A repetição deve voltar a 200, a contagem deve chegar a um e só então a imagem pode ser aprovada. Mesmo em uma emergência, conferir apenas a revisão teria deixado passar uma regressão perceptível para a pessoa no balcão.

## Sua vez

A candidata de ontem passou. A de hoje falhou durante a prova de escrita. O executor encontrou uma imagem antiga com uma etiqueta conhecida e o operador propõe enviá-la como a entrega de hoje. Registre a decisão, o risco para Bia e a evidência necessária para reconsiderar.

### Depois da tentativa

Eu interromperia a promoção de hoje. Manter a versão corrente e promover uma versão histórica são decisões diferentes. Para promover a histórica, identificaria o artefato aprovado, registraria a mudança de intenção e verificaria a compatibilidade com os dados atuais. Procurar a última linha de aprovação em um log compartilhado abre espaço para confundir execuções.

Bia já tem uma prova de que a candidata responde dentro da rede de teste. Seu celular ainda entra por outro caminho. Quando colocarmos um intermediário na frente da API, como ela saberá de onde veio o pedido e em quais informações pode confiar?

## Quem atendeu Bia?

A compilação terminou e todos os testes da candidata passaram. Bia continua recebendo a resposta antiga. O que o resultado dessa integração contínua permite afirmar?

**Resposta comentada.** A evidência acompanha a candidata testada. Anote sua identidade e consulte a versão pelo caminho de Bia. Se uma imagem diferente ainda está servindo os pedidos, repetir a compilação não explica o desvio. A etapa seguinte precisa ligar o que foi aprovado ao que recebe as chamadas.

[Voltar ao sumário](Sum%C3%A1rio.md)
