# 3. O primeiro veículo em serviço

Quem assume o atendimento se o único computador sair? Vamos pedir ao Kubernetes que inicie uma unidade de trabalho, anotar sua identidade, retirá-la e procurar quem deveria colocar outra em seu lugar.

## A menor unidade que vamos operar

Um [pod](https://kubernetes.io/docs/concepts/workloads/pods/) reúne contêineres que compartilham o contexto de rede e podem compartilhar volumes. Nosso primeiro pod tem um único contêiner da aplicação. O nome `avulso` permite encontrá-lo. O identificador `uid` permite distinguir essa ocorrência de outra criada mais tarde com o mesmo nome.

Em `k8s/isolado.yaml` escreva o tipo do objeto, os metadados e a especificação. `imagePullPolicy: Never` exige a imagem importada. Uma grafia diferente no nome não será resolvida com um download silencioso. A aplicação roda sem raiz e sem a montagem automática da credencial de serviço. As permissões do nó não precisam ser transferidas ao processo da placa.

```yaml
apiVersion: v1
kind: Pod
metadata:
  name: avulso
spec:
  automountServiceAccountToken: false
  securityContext:
    seccompProfile: { type: RuntimeDefault }
    runAsNonRoot: true
  containers:
    - name: painel
      image: docker.io/estudo/frota:1
      imagePullPolicy: Never
      securityContext:
        allowPrivilegeEscalation: false
        capabilities: { drop: ["ALL"] }
      resources:
        requests: { cpu: 25m, memory: 48Mi }
        limits: { cpu: 500m, memory: 128Mi }
```

## Acompanhe uma criação

```bash
docker compose run --rm -T dev kubectl apply -f k8s/isolado.yaml
docker compose run --rm -T dev kubectl get pod avulso -o wide
./m k wait --for=condition=Ready pod/avulso --timeout=120s
./m k logs avulso
```

`apply` entrega a declaração. `get` lê o estado naquele instante. `wait` acompanha uma condição e estabelece quanto você está disposto a esperar. Como ainda não configuramos uma sonda da rota, a condição de prontidão deste primeiro pod é fraca. Procure também a linha de início. Se vier cedo demais, repita a inspeção dos logs.

## Investigue o desaparecimento

Escreva `aulas/03`. O roteiro registra a identidade, exclui apenas o pod de treino e verifica que o objeto saiu. Reaplica o arquivo, exige outra identidade e lê a mensagem de início. Por fim retira a peça avulsa para liberar espaço.

```sh
k apply -f k8s/isolado.yaml
k wait --for=condition=Ready pod/avulso --timeout=120s
antes=$(k get pod avulso -o jsonpath='{.metadata.uid}')
k delete pod avulso --timeout=60s
[[ -n $antes ]]
restou=$(k get pod avulso --ignore-not-found -o name)
[[ -z $restou ]]
registrar "a placa avulsa não tem controlador"
k apply -f k8s/isolado.yaml
k wait --for=condition=Ready pod/avulso --timeout=120s
depois=$(k get pod avulso -o jsonpath='{.metadata.uid}')
[[ -n $depois && $depois != "$antes" ]]
iniciou(){ k logs avulso | grep -q 'início avulso Praia v1'; }
esperar iniciou
k delete pod avulso --timeout=60s
```

```bash
docker compose run --rm -T dev bash ensaio 03 aula
docker compose run --rm -T dev bash ensaio 03 erro

./m aula 03
./m erro 03
./m validar 03
```

A segunda ocorrência recebeu o mesmo nome e um identificador diferente. Fomos nós que a solicitamos. Não há neste arquivo um controlador incumbido de manter uma cópia depois da exclusão do objeto. Reiniciar um processo de um pod existente é uma responsabilidade diferente de criar outro pod depois que o objeto deixou de existir.

A leitura que procura o objeto é uma decisão à parte. Primeiro confirme que `kubectl` terminou com sucesso. Só então uma saída vazia com `--ignore-not-found` prova ausência. Na recriação, os dois identificadores precisam estar preenchidos e ser diferentes. Se o servidor estiver inacessível, não temos uma resposta sobre o pod.

## Transfira para uma fila de trabalho

Um programa que consome tarefas precisa sobreviver à substituição de sua unidade de execução. Onde guardaria o último trabalho confirmado? Um arquivo dentro da unidade avulsa pode desaparecer com ela. Antes de aumentar o número de cópias, defina como outra instância reconhecerá uma tarefa pendente e como evitará repetir um efeito já confirmado.

---

[Um nó dentro da bancada](02%20-%20Um%20n%C3%B3%20dentro%20da%20bancada.md) · [Sumário](Sum%C3%A1rio.md) · [Quem mantém a frota em movimento](04%20-%20Quem%20mant%C3%A9m%20a%20frota%20em%20movimento.md)
