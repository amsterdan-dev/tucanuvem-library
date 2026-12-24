# 6. A placa certa na linha errada

A porta está certa. A equipe vê dois processos prontos. A placa, porém, está vazia. Uma pessoa sugere reiniciar os dois. Antes de afetar a parte que parece saudável, procure a relação entre o endereço e os responsáveis pela resposta.

## Faça a pergunta que falta

As observações a seguir partem da bancada da aula 05. Se encerrou com `./m down`, volte à pasta, confira o contexto e restaure o nome de estudo conforme a aula 1. Rode `./m up` e `./m aula 05`. Espere `RECUPERADA 05` antes de continuar.

Na bancada, o serviço escolhe pods com `app: linha`. O rótulo é uma associação por valor. Não há uma ligação automática com a palavra “linha” no nome de um arquivo. Uma mudança pequena no seletor pode deixar o serviço sem candidatos.

O resultado dessa seleção é publicado em objetos chamados [EndpointSlices](https://kubernetes.io/docs/concepts/services-networking/endpoint-slices/). Eles descrevem destinos e condições, inclusive se o endereço está pronto para uso. Em um serviço grande pode haver vários desses objetos. Uma verificação que lê apenas o primeiro pode contar mal.

```bash
docker compose run --rm -T dev kubectl get pods --show-labels
docker compose run --rm -T dev kubectl get endpointslice -l kubernetes.io/service-name=placa
./m k get service placa -o yaml
```

## Abra a caixa de ferramentas

Volte a `ensaio`. `destinos` percorre os conjuntos, imprime um nome e sua condição e seleciona os prontos. Dois registros com o mesmo nome seriam uma única réplica contada duas vezes. Por isso rejeitamos a repetição. Em `responde`, primeiro exigimos que a transferência termine. Depois comparamos o corpo inteiro com cada nome pronto. Se a ligação cair no fim, até uma frase que parece completa pode ter chegado com erro. `esperar` repete uma verificação até que o estado seja observado ou o prazo se esgote. O prazo de 150 segundos é conferido entre chamadas. Uma consulta travada não devolveria o controle ao laço. Por isso limitamos também cada `get` a dez segundos. A última rodada ainda pode consumir o tempo das suas próprias consultas. Uma consulta que falha não pode contar como uma lista vazia.

O serviço nos mostra uma viagem por vez. Para conferir todas as placas, consultamos cada destino pronto pelo caminho de administração do cluster da aula e comparamos até o nome do pod. Uma chamada individual não testa o balanceamento do serviço, por isso preservamos as duas provas. O acesso ao proxy dos pods é reservado ao operador do laboratório.

```bash
#!/usr/bin/env bash
set -euo pipefail
n=${1:?aula}
modo=${2:-aula}
[[ $n =~ ^(0[1-9]|1[0-4])$ && ( $modo == erro || $modo == aula ) ]] || exit 2
export KUBECONFIG=/cliente/entrada
servidor=$(kubectl config view --minify -o 'jsonpath={.clusters[0].cluster.server}')
[[ $servidor == https://no:6443 ]]
no=$(kubectl --request-timeout=10s get nodes -o name)
[[ $no == node/estacao ]]
k(){
  if [[ $1 == get ]]; then
    kubectl --request-timeout=10s -n default "$@"
  else
    kubectl -n default "$@"
  fi
}
esperar(){
  local fim=$((SECONDS+150))
  until "$@"; do
    if (( SECONDS >= fim )); then echo "Prazo excedido em $1" >&2; return 1; fi
    sleep 1
  done
}
falha=""
registrar(){
  [[ -z $falha ]]
  falha=$1
  echo "DEFEITO $n $falha"
}
placa(){ curl -fsS --max-time 3 http://no:30080/placa; }
destinos(){
  k get endpointslice -l kubernetes.io/service-name=placa \
    -o 'jsonpath={range .items[*].endpoints[*]}{.targetRef.name}={.conditions.ready}{"\n"}{end}' |
    awk -F= '$2=="true" {if ($1 !~ /^linha-[a-z0-9-]+$/ || vistos[$1]++) exit 1; print $1}' | sort
}
contar(){
  local total
  total=$(destinos | wc -l) || return 1
  [[ $total == "$1" ]]
}
pertence(){
  local pod
  while IFS= read -r pod; do
    if [[ -n $pod && $1 == "$2 v1 $pod" ]]; then return 0; fi
  done <<< "$3"
  return 1
}
responde(){
  local texto lista
  texto=$(placa 2>/dev/null) || return 1
  lista=$(destinos) || return 1
  pertence "$texto" "$1" "$lista"
}
conferir_placas(){
  local lista pod texto
  lista=$(destinos) || return 1
  [[ -n $lista && $(wc -l <<< "$lista") == "$1" ]] || return 1
  while IFS= read -r pod; do
    texto=$(kubectl --request-timeout=10s get --raw \
      "/api/v1/namespaces/default/pods/$pod:8080/proxy/placa") || return 1
    [[ $texto == "$2 v1 $pod" ]] || return 1
  done <<< "$lista"
}
estavel(){
  k rollout status deployment/linha --timeout=150s
  esperar contar "$1"
  esperar responde "${2:-Praia}"
  esperar conferir_placas "$1" "${2:-Praia}"
}
base(){
  k apply -f k8s/config.yaml -f k8s/linha.yaml -f k8s/placa.yaml
  k scale deployment/linha --replicas=2
  estavel 2
}
reinicios(){
  local total
  total=$(k get pod "$1" -o 'jsonpath={.status.containerStatuses[0].restartCount}') || return 1
  [[ $total =~ ^[0-9]+$ ]] || return 1
  echo "$total"
}
source "aulas/$n"
[[ -n $falha ]]
if [[ $modo == erro ]]; then echo "FALHA $n $falha" >&2; exit 42; fi
echo "RECUPERADA $n"
```

Em `aulas/06` mude o seletor do serviço. Preserve as etiquetas dos pods. Espere tanto a retirada dos destinos quanto o fracasso da chamada. Depois reaplique o arquivo da placa e confira a recuperação das duas camadas.

```sh
base
k patch service placa --type=merge -p '{"spec":{"selector":{"app":"outra"}}}'
esperar contar 0
sem_rota(){
  local codigo rc=0
  codigo=$(curl -sS --max-time 3 -o /dev/null -w '%{http_code}' http://no:30080/placa 2>/dev/null) || rc=$?
  [[ $codigo == 000 && $rc =~ ^(7|28|52|56)$ ]]
}
esperar sem_rota
registrar "serviço sem destinos prontos"
k apply -f k8s/placa.yaml
estavel 2
destinos
```

```bash
docker compose run --rm -T dev bash ensaio 06 aula
docker compose run --rm -T dev bash ensaio 06 erro

./m aula 06
./m erro 06
./m validar 06
```

Os dois indícios são independentes. `contar` só usa o total depois de uma consulta administrativa bem-sucedida. A sonda exige ainda que a tentativa não tenha obtido código HTTP. Uma página 404 prova que alguém respondeu, mesmo sem a placa procurada.

## Explique o intervalo

O controlador atualiza os destinos e o encaminhamento da rede precisa acompanhar essa mudança. A gravação do seletor não prova que o efeito já chegou à próxima conexão. Essa é a razão de observarmos a lista administrativa e de fazermos também uma chamada pelo caminho do passageiro.

Se o programa imprimir apenas um nome após a recuperação, examine `kubectl get pods` pelo atalho e compare as colunas de prontidão e reinícios. Se os nomes estiverem presentes mas a chamada falhar, revise a porta, o protocolo, o endereço e a rota da aplicação.

## Leve para outro ambiente

Em um sistema de pedidos, uma etiqueta de versão indevida pode enviar tráfego para uma aplicação de teste. Além do número de destinos, confira a identidade e a versão que respondem. Durante a troca final, essa segunda condição vai detectar algo que uma simples contagem de respostas HTTP bem-sucedidas deixaria passar.

---

[Um endereço para todas as réplicas](05%20-%20Um%20endere%C3%A7o%20para%20todas%20as%20r%C3%A9plicas.md) · [Sumário](Sum%C3%A1rio.md) · [Uma linha nova sem recompilar](07%20-%20Uma%20linha%20nova%20sem%20recompilar.md)
