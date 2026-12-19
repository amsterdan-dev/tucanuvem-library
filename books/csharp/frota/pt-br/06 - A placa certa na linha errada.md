# 6. A placa certa na linha errada

A porta está certa. A equipe vê dois processos prontos. A placa, porém, está vazia. Uma pessoa sugere reiniciar os dois. Antes de afetar a parte que parece saudável, procure a relação entre o endereço e os responsáveis pela resposta.

## Faça a pergunta que falta

Na bancada, o serviço escolhe pods com `app: linha`. O rótulo é uma associação por valor. Não há uma ligação automática com a palavra “linha” no nome de um arquivo. Uma mudança pequena no seletor pode deixar o serviço sem candidatos.

O resultado dessa seleção é publicado em objetos chamados [EndpointSlices](https://kubernetes.io/docs/concepts/services-networking/endpoint-slices/). Eles descrevem destinos e condições, inclusive se o endereço está pronto para uso. Em um serviço grande pode haver vários desses objetos. Uma verificação que lê apenas o primeiro pode contar mal.

```bash
docker compose run --rm -T dev kubectl get pods --show-labels
docker compose run --rm -T dev kubectl get endpointslice -l kubernetes.io/service-name=placa
./m k get service placa -o yaml
```

## Abra a caixa de ferramentas

Volte a `ensaio`. `destinos` percorre os conjuntos, imprime um nome e sua condição e seleciona os prontos. `esperar` repete uma verificação até que o estado seja observado ou o prazo se esgote. Esse prazo evita que um erro de configuração se transforme em uma espera infinita.

```bash
#!/usr/bin/env bash
set -euo pipefail
n=${1:?aula}
modo=${2:-aula}
[[ $n =~ ^(0[1-9]|1[0-4])$ && ( $modo == erro || $modo == aula ) ]] || exit 2
export KUBECONFIG=/cliente/entrada
[[ $(kubectl config view --minify -o 'jsonpath={.clusters[0].cluster.server}') == https://no:6443 ]]
[[ $(kubectl get nodes -o name) == node/estacao ]]
k(){ kubectl -n default "$@"; }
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
    awk -F= '$2=="true" {print $1}' | sort
}
contar(){ [[ $(destinos | wc -l) == "$1" ]]; }
responde(){ [[ $(placa 2>/dev/null) == "$1 v1 linha-"* ]]; }
estavel(){
  k rollout status deployment/linha --timeout=150s
  esperar contar "$1"
  esperar responde "${2:-Praia}"
}
base(){
  k apply -f k8s/config.yaml -f k8s/linha.yaml -f k8s/placa.yaml
  k scale deployment/linha --replicas=2
  estavel 2
}
reinicios(){ k get pod "$1" -o 'jsonpath={.status.containerStatuses[0].restartCount}'; }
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
sem_rota(){ ! placa >/dev/null 2>&1; }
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

## Explique o intervalo

O controlador atualiza os destinos e o encaminhamento da rede precisa acompanhar essa mudança. A gravação do seletor não prova que o efeito já chegou à próxima conexão. Essa é a razão de observarmos a lista administrativa e de fazermos também uma chamada pelo caminho do passageiro.

Se o programa imprimir apenas um nome após a recuperação, examine `kubectl get pods` pelo atalho e compare as colunas de prontidão e reinícios. Se os nomes estiverem presentes mas a chamada falhar, revise a porta, o protocolo, o endereço e a rota da aplicação.

## Leve para outro ambiente

Em um sistema de pedidos, uma etiqueta de versão indevida pode enviar tráfego para uma aplicação de teste. Além do número de destinos, confira a identidade e a versão que respondem. Durante a troca final, essa segunda condição vai detectar algo que uma simples contagem de respostas HTTP bem-sucedidas deixaria passar.

---

[Um endereço para todas as réplicas](05%20-%20Um%20endere%C3%A7o%20para%20todas%20as%20r%C3%A9plicas.md) · [Sumário](Sum%C3%A1rio.md) · [Uma linha nova sem recompilar](07%20-%20Uma%20linha%20nova%20sem%20recompilar.md)
