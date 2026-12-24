# 2. Um nó dentro da bancada

A placa respondeu, mas ainda não sabemos quem tomará providências se ela parar. Antes de testar uma queda, faça a pergunta que evita um acidente de operação. Em qual máquina o próximo comando vai agir?

## Localize os dois caminhos

O Docker inicia o cliente e o nó `estacao`. O nó é a máquina de trabalho que o Kubernetes enxerga. Neste laboratório também abriga o plano de controle, responsável por receber declarações e acompanhar o estado do conjunto.

![O cliente fala com a API administrativa ou com a placa. A placa distribui pedidos entre duas cópias no mesmo nó.](imagens/caixas.png)

A ferramenta `kubectl` envia pedidos administrativos à API do Kubernetes. Um pedido comum de passageiro vai à API que escrevemos em C#. Uma pode estar respondendo enquanto a outra tem problemas. Veja a separação entre [componentes do cluster](https://kubernetes.io/docs/concepts/overview/components/).

## Prepare o nó em compose.yaml

Abra a composição e localize as fronteiras. A imagem do cliente inclui o SDK e o executável de `kubectl`. A composição entrega ao cliente um arquivo local de acesso só para leitura. É uma credencial administrativa da bancada. O nó aguarda o arquivo de configuração que ele próprio gera e fornece ao cliente um endereço que resolve na rede Docker. O nome `no` também precisa ser aceito pelo certificado.

```yaml
services:
  no:
    build:
      context: .
      target: estacao
    volumes:
      - acesso:/cliente
    privileged: true
    hostname: estacao
    mem_limit: 2400m
    cpus: 2
    environment:
      GOMAXPROCS: "2"
    entrypoint: ["/bin/sh", "-ec"]
    command:
      - |
        ip=$$(ip -4 -o addr show eth0 | awk '{print $$4}' | cut -d/ -f1)
        ( until [ -s /etc/rancher/k3s/k3s.yaml ]; do sleep 1; done
          umask 077
          sed 's|https://127.0.0.1:6443|https://no:6443|' /etc/rancher/k3s/k3s.yaml >/cliente/entrada
          chown 1654:1654 /cliente/entrada
        ) &
        exec k3s server --tls-san=no --node-ip="$$ip" --flannel-iface=eth0 \
          --disable=traefik,servicelb,metrics-server,local-storage,coredns \
          --disable-network-policy --disable-cloud-controller \
          --snapshotter=native --pause-image=docker.io/rancher/mirrored-pause:3.6
    healthcheck:
      test: ["CMD-SHELL", "kubectl get node estacao --no-headers 2>/dev/null | grep -q ' Ready '"]
      interval: 5s
      timeout: 8s
      retries: 32
  dev:
    build:
      context: .
      target: dev
    environment:
      KUBECONFIG: /cliente/entrada
      DOTNET_PROCESSOR_COUNT: "2"
    depends_on:
      no: { condition: service_healthy }
    user: app
    init: true
    volumes:
      - .:/livro:ro
      - acesso:/cliente:ro
volumes:
  acesso:
networks:
  default:
    internal: true
```

A opção `--wait` observa o teste de saúde. A confirmação exige o nó `estacao` com condição `Ready`. O serviço do Docker estar em execução não prova essa condição. Desligamos componentes que o ensaio dispensa, entre eles o DNS interno dos pods e o servidor de métricas. A resolução de `no` pelo cliente pertence ao Compose.

## Verifique o alvo em aulas/02

```bash
docker compose run --rm -T dev kubectl get nodes -o wide
./m k get nodes -o wide
```

Selecione primeiro o nome errado com um rótulo, uma marca que associa uma chave e um valor ao objeto. Depois confronte o nome correto com a condição de prontidão. O atalho `k` no código da aula usa o cliente da bancada e o espaço `default`, onde colocaremos os objetos.

```sh
k get nodes
errado=$(k get nodes -l kubernetes.io/hostname=outra -o name)
[[ -z $errado ]]
registrar "o seletor não encontrou o nó"
no=$(k get nodes -l kubernetes.io/hostname=estacao -o name)
[[ $no == node/estacao ]]
k wait --for=condition=Ready node/estacao --timeout=60s
```

```bash
docker compose run --rm -T dev bash ensaio 02 aula
docker compose run --rm -T dev bash ensaio 02 erro

./m aula 02
./m erro 02
./m validar 02
```

O primeiro seletor produz uma lista vazia mesmo com o nó saudável. Uma resposta vazia não basta para concluir que o cluster caiu. Confira seleção, escopo e estado.

## Como a imagem chega até o nó?

`Dockerfile` publica a aplicação com o SDK usando a trava de dependências. Acrescenta os arquivos à imagem de execução. A etapa `imagens` usa `empacotar` para escrever dois arquivos locais com camadas, configuração e identificação. Um contém a API. O outro traz o processo mínimo usado na preparação dos pods. [K3s importa as imagens](https://docs.k3s.io/add-ons/import-images) ao iniciar. Assim o nó conhece `docker.io/estudo/frota:1` sem consultar um registro externo na execução.

Mantenha a distinção entre construir uma imagem e entregá-la ao ambiente de execução. Em vários nós, prepare um registro acessível e controle a identidade imutável da imagem. Aqui a bancada inteira é reconstruída quando o código muda.

---

[Uma placa para vários veículos](01%20-%20Uma%20placa%20para%20v%C3%A1rios%20ve%C3%ADculos.md) · [Sumário](Sum%C3%A1rio.md) · [O primeiro veículo em serviço](03%20-%20O%20primeiro%20ve%C3%ADculo%20em%20servi%C3%A7o.md)
