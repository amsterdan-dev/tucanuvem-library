# 5. Um endereço para todas as réplicas

As duas placas estão em funcionamento. Lia deveria guardar no celular o endereço de uma delas? Se alguém trocar justamente essa cópia, o endereço que parecia bom durante a visita anterior pode deixar de existir.

## Dê um endereço ao atendimento

Um [Service](https://kubernetes.io/docs/concepts/services-networking/service/) oferece uma forma estável de chegar a um conjunto de destinos. Em `k8s/placa.yaml` escolha as cópias com `app: linha`. O nome `web` remete à porta declarada no contêiner do Deployment. Os pods podem mudar de nome e de endereço sem alterar a forma como o cliente faz a pergunta.

```yaml
apiVersion: v1
kind: Service
metadata:
  name: placa
spec:
  type: NodePort
  selector: { app: linha }
  ports:
    - { name: http, port: 80, targetPort: web, nodePort: 30080 }
```

Há três números envolvidos. Dentro da rede do cluster a porta de serviço é 80. O processo escuta 8080. Nosso cliente fica ao lado do nó na rede do Compose, fora da rede dos pods. Usará a porta 30080 do nó por meio do tipo `NodePort`. A porta está disponível na bancada. O Compose não publicou uma entrada no computador do leitor.

## Observe os dois lados

As observações a seguir partem da bancada da aula 04. Se encerrou com `./m down`, volte à pasta, confira o contexto e restaure o nome de estudo conforme a aula 1. Rode `./m up` e `./m aula 04`. Espere `RECUPERADA 04` antes de continuar.

```bash
docker compose run --rm -T dev kubectl apply -f k8s/placa.yaml
docker compose run --rm -T dev kubectl get service placa
docker compose run --rm -T dev curl -fsS --connect-timeout 2 --max-time 4 --retry 5 --retry-connrefused --retry-delay 1 http://no:30080/placa
./m k get pods -l app=linha -o wide
```

O nome `no` é resolvido pelo Docker. Compare a última parte da resposta com a coluna de nomes dos pods. A resposta pode sair repetidamente da mesma instância. Um serviço de rede não promete alternar os nomes na ordem em que você lê a lista. A criação do Service pode terminar antes de o caminho de rede estar pronto. O cliente repete por alguns segundos. Se ainda falhar, confira as réplicas e os destinos como na aula 6 antes de atribuir o erro à porta.

Escreva `aulas/05`. A função `base` aplica configuração, Deployment e Service e espera duas cópias prontas. Compare a porta sem atendimento com a declarada.

```sh
base
rc=0
codigo=$(curl -sS --max-time 2 -o /dev/null -w '%{http_code}' http://no:29999/placa 2>/dev/null) || rc=$?
[[ $codigo == 000 && ( $rc == 7 || $rc == 28 ) ]]
registrar "a porta 29999 não responde"
k get service placa
texto=$(placa)
echo "$texto"
lista=$(destinos)
pertence "$texto" Praia "$lista"
```

```bash
docker compose run --rm -T dev bash ensaio 05 aula
docker compose run --rm -T dev bash ensaio 05 erro

./m aula 05
./m erro 05
./m validar 05
```

Na porta fechada exigimos ausência de status HTTP e a saída 7 de conexão recusada ou 28 de prazo esgotado. Qualquer resposta HTTP, mesmo de erro, mostra que algo respondeu. Um erro de resolução do nome também interrompe o exercício. A correta deve começar com `Praia v1 linha-`. Uma resposta 404 ao errar `/placa` seria uma situação diferente. Nesse caso há alguém atendendo ao pedido HTTP.

## Desenhe uma publicação externa

Para atender celulares fora do terminal, onde terminaria o TLS? Quem administraria o endereço público e seus certificados? Precisaríamos decidir como encaminhar tráfego externo, por exemplo com uma implementação de Gateway e uma política de acesso. Este NodePort serve ao ensaio interno. Abrir portas indiscriminadamente não resolve autenticação, autorização ou proteção contra excesso de requisições.

---

[Quem mantém a frota em movimento](04%20-%20Quem%20mant%C3%A9m%20a%20frota%20em%20movimento.md) · [Sumário](Sum%C3%A1rio.md) · [A placa certa na linha errada](06%20-%20A%20placa%20certa%20na%20linha%20errada.md)
