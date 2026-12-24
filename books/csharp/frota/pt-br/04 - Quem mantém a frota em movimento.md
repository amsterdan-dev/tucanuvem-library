# 4. Quem mantém a frota em movimento

A chefia escreve no quadro “duas placas em serviço”. Às oito da manhã há apenas uma. Quem percebe a diferença e pede a segunda? O pod avulso já mostrou que alguém precisa assumir essa responsabilidade.

## Escreva o resultado que espera

Um [Deployment](https://kubernetes.io/docs/concepts/workloads/controllers/deployment/) descreve a aplicação, a quantidade desejada e a estratégia para trocar uma versão por outra. Ele administra conjuntos chamados [ReplicaSets](https://kubernetes.io/docs/concepts/workloads/controllers/replicaset/). Cada conjunto mantém a quantidade de pods correspondente ao seu modelo. O controlador lê o estado, compara com o pedido e age para reduzir a diferença. Chamamos esse trabalho contínuo de reconciliação.

![O Deployment pede duas cópias. O ReplicaSet acompanha os pods e cria o que falta. Depois da criação ainda há sondas a aguardar.](imagens/dono.png)

## Percorra o arquivo em três passagens

Comece em `k8s/linha.yaml` por `replicas`. Localize `selector` e encontre o mesmo rótulo em `template.metadata.labels`. Ele liga o conjunto ao modelo que produzirá as cópias. Agora desça até `containers`. Reconheça a imagem e a porta e localize a entrada `LINHA`. Ela virá de um objeto de configuração. O arquivo `k8s/config.yaml` já o prepara com o valor Praia.

Na terceira passagem marque os trechos que vamos experimentar depois. Recursos reservam capacidade. Sondas decidem quando um processo pode receber pedidos ou precisa ser reiniciado. A estratégia limita o que pode acontecer durante uma troca.

```yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: linha
spec:
  replicas: 2
  revisionHistoryLimit: 3
  progressDeadlineSeconds: 90
  minReadySeconds: 2
  strategy:
    type: RollingUpdate
    rollingUpdate: { maxSurge: 1, maxUnavailable: 0 }
  selector:
    matchLabels: { app: linha }
  template:
    metadata:
      labels: { app: linha }
    spec:
      automountServiceAccountToken: false
      terminationGracePeriodSeconds: 12
      securityContext:
        runAsNonRoot: true
        seccompProfile: { type: RuntimeDefault }
      containers:
        - name: painel
          image: docker.io/estudo/frota:1
          imagePullPolicy: Never
          securityContext:
            capabilities: { drop: ["ALL"] }
            allowPrivilegeEscalation: false
            readOnlyRootFilesystem: true
          volumeMounts:
            - { name: temporario, mountPath: /tmp }
          ports:
            - { containerPort: 8080, name: web }
          env:
            - { name: EDICAO, value: v1 }
            - name: LINHA
              valueFrom:
                configMapKeyRef: { name: itinerario, key: linha }
          resources:
            requests: { cpu: 25m, memory: 48Mi }
            limits: { cpu: 500m, memory: 128Mi }
          startupProbe:
            httpGet: { path: /vivo, port: web }
            periodSeconds: 2
            failureThreshold: 30
          readinessProbe:
            httpGet: { path: /pronto, port: web }
            periodSeconds: 2
            failureThreshold: 1
          livenessProbe:
            httpGet: { path: /vivo, port: web }
            periodSeconds: 3
            failureThreshold: 3
      volumes:
        - { name: temporario, emptyDir: {} }
```

## Confronte o quadro com o atendimento

```bash
docker compose run --rm -T dev kubectl apply -f k8s/config.yaml -f k8s/linha.yaml
./m k get deployment,replicaset,pods
```

Monte `aulas/04`. Peça uma única cópia e aguarde a convergência. Compare o que o Kubernetes considera sucesso com a meta escrita no quadro. Depois restaure o pedido de duas e confira a quantidade disponível.

```sh
k apply -f k8s/config.yaml -f k8s/linha.yaml
k scale deployment/linha --replicas=1
k rollout status deployment/linha --timeout=140s
disponiveis(){
  local quantidade
  quantidade=$(k get deployment linha -o jsonpath='{.status.availableReplicas}') || return 1
  [[ $quantidade == "$1" ]]
}
esperar disponiveis 1
registrar "uma réplica disponível para uma meta de duas"
k scale deployment/linha --replicas=2
k rollout status deployment/linha --timeout=140s
esperar disponiveis 2
k get deployment,replicaset,pods
```

```bash
docker compose run --rm -T dev bash ensaio 04 aula
docker compose run --rm -T dev bash ensaio 04 erro

./m aula 04
./m erro 04
./m validar 04
```

A escala de uma cópia pode ter terminado com sucesso técnico. Nossa necessidade continuava sendo duas. Esta é uma razão para não usar apenas o código de saída do comando de entrega como prova de capacidade. Observe no resultado de `get` o modelo desejado, as unidades prontas e a coluna de disponíveis. O parâmetro `minReadySeconds` exige permanência no estado pronto antes de contar a disponibilidade.

## Um segundo ponto de falha

As duas cópias estão em um único nó. Elas ajudam quando um processo precisa sair. Se a máquina inteira cair, não há outro nó para recebê-las. Em uma implantação com vários nós, planeje como espalhar as cópias e se haverá capacidade para substituir uma delas. O número dois sozinho não descreve essa garantia.

---

[O primeiro veículo em serviço](03%20-%20O%20primeiro%20ve%C3%ADculo%20em%20servi%C3%A7o.md) · [Sumário](Sum%C3%A1rio.md) · [Um endereço para todas as réplicas](05%20-%20Um%20endere%C3%A7o%20para%20todas%20as%20r%C3%A9plicas.md)
