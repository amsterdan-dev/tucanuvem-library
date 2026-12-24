# 8. Uma vaga que ninguém consegue ocupar

Há espaço para dois ônibus na plataforma. A programação pede um terceiro durante a troca de turno. O coordenador insiste que nenhum poderá sair antes da chegada do novo. Onde ele vai estacionar?

## Faça a conta antes de pedir capacidade

Em `k8s/linha.yaml` cada cópia pede 25 milésimos de uma unidade de CPU, escritos `25m`, e 48 MiB de memória. Duas cópias somam 50m e 96 MiB em pedidos. A vaga temporária da troca leva o total a 75m e 144 MiB. Acrescente ainda o custo do sistema e de outras aplicações.

O [pedido de recurso](https://kubernetes.io/docs/concepts/configuration/manage-resources-containers/), ou *request*, participa da decisão sobre onde colocar o pod. O limite é outra decisão. Aqui cada contêiner pode chegar a 500m de CPU e tem limite de memória de 128 MiB. CPU pode sofrer restrição de tempo de processamento. O excesso de memória pode levar o sistema a encerrar processos. Esses números servem para a experiência e não representam dimensionamento de uma API real.

## Peça o impossível sem consumir a máquina

Em `aulas/08` crie uma nova revisão cujo pedido de CPU seja maior que qualquer capacidade da bancada. Escrever `99999` sem o sufixo `m` pede unidades inteiras. Ajuste o limite também, para o objeto ser válido e o problema aparecer na decisão de agendamento. Não vamos iniciar uma carga de CPU.

```sh
base
k set resources deployment/linha --requests=cpu=99999,memory=48Mi --limits=cpu=99999,memory=128Mi
pendente(){
  k get pods -l app=linha -o 'jsonpath={.items[*].status.conditions[*].message}' |
    grep -q 'Insufficient cpu'
}
esperar pendente
k get pods -l app=linha
responde Praia
registrar "o novo pod não cabe no nó"
k rollout undo deployment/linha
estavel 2
cpu=$(k get deployment linha -o jsonpath='{.spec.template.spec.containers[0].resources.requests.cpu}')
[[ $cpu == 25m ]]
```

```bash
docker compose run --rm -T dev bash ensaio 08 aula
docker compose run --rm -T dev bash ensaio 08 erro

./m aula 08
./m erro 08
./m validar 08
```

## Investigue o que ficou pendente

A prova espera a mensagem `Insufficient cpu`. O novo pod não recebeu lugar. O código ainda confirma uma resposta `Praia v1` durante o incidente. O modelo preserva cópias anteriores enquanto a tentativa nova não está disponível.

Use outro terminal com o mesmo projeto durante a execução para observar o nó e os eventos. Se chegar depois, a reversão já pode ter retirado o pod.

```bash
docker compose run --rm -T dev kubectl describe node estacao
./m k get events --sort-by=.metadata.creationTimestamp
```

Ao desfazer a revisão, o ensaio volta ao pedido `25m`. Ele não muda a potência da máquina. A diferença entre a capacidade física, a quantidade alocável ao Kubernetes e o limite do contêiner externo é particularmente importante neste nó de laboratório.

## Dimensione uma troca

Imagine cinco cópias de uma API de relatórios, cada uma pedindo 200 MiB. Com espaço para exatamente 1.000 MiB de pedidos, caberia uma cópia extra? Faltariam 200 MiB antes de contar qualquer outro custo. Escolha entre reservar capacidade temporária ou reduzir o número disponível durante a troca. Tome a decisão com a capacidade de atendimento medida na mão.

---

[Uma linha nova sem recompilar](07%20-%20Uma%20linha%20nova%20sem%20recompilar.md) · [Sumário](Sum%C3%A1rio.md) · [Vivo, mas fora de serviço](09%20-%20Vivo%2C%20mas%20fora%20de%20servi%C3%A7o.md)
