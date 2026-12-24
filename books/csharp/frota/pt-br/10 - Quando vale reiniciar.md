# 10. Quando vale reiniciar

A equipe abriu as portas e esperou. O veículo não sai do lugar. Agora há uma razão para tentar religá-lo. Como demonstrar que foi o processo que mudou e que o lugar reservado a ele continuou o mesmo?

## Compare três identidades

No capítulo 3 substituímos o pod inteiro. Agora anote o nome do pod, seu identificador único e a contagem de reinícios do contêiner. A previsão para uma recuperação local é conservar os dois primeiros e aumentar a última. O contador se refere aqui ao único contêiner do pod.

Em `k8s/linha.yaml` procure os três fracassos seguidos exigidos pela sonda de vida e seu período de três segundos. Um único tropeço não deve interromper o processo. Também há tempo para encerramento e para preparar o substituto. Em vez de dormir nove segundos e presumir o resultado, vamos aguardar o aumento real da contagem.

## Simule o sintoma em aulas/10

O arquivo `/tmp/travado` faz a rota `/vivo` devolver 503. É um defeito controlado na resposta de saúde. Não precisamos bloquear as threads da máquina nem criar uma falha real de infraestrutura para exercitar a decisão do Kubernetes.

```sh
base
p=$(destinos | head -n 1)
antes=$(reinicios "$p")
uid=$(k get pod "$p" -o jsonpath='{.metadata.uid}')
[[ -n $uid ]]
echo "Marcador de estudo em $p"
trap 'k exec "$p" -- rm -f /tmp/travado || echo "Confira o marcador no pod $p" >&2' EXIT
k exec "$p" -- touch /tmp/travado
reiniciou(){
  local atual
  atual=$(reinicios "$p") || return 1
  (( atual > antes ))
}
esperar reiniciou
registrar "o processo reiniciou após a marca de falha de vida"
limpar(){ k exec "$p" -- rm -f /tmp/travado; }
esperar limpar
trap - EXIT
k wait --for=condition=Ready "pod/$p" --timeout=120s
estavel 2
atual=$(k get pod "$p" -o jsonpath='{.metadata.uid}')
[[ $atual == "$uid" ]]
depois=$(reinicios "$p")
(( depois > antes ))
echo "Mesmo pod $p, reinícios de $antes para $depois"
```

```bash
docker compose run --rm -T dev bash ensaio 10 aula
docker compose run --rm -T dev bash ensaio 10 erro

./m aula 10
./m erro 10
./m validar 10
```

## Por que retirar a marca depois?

O caminho `/tmp` pertence aqui a um volume `emptyDir` ligado ao ciclo do pod. Seu conteúdo sobrevive à troca de contêiner dentro do mesmo pod. O teste retira a marca depois de detectar o reinício. Deixá-la para o processo novo poderia provocar outro ciclo, agora de falha da inicialização. O roteiro imprime o nome do pod e tenta limpar a marca se for interrompido. Antes de repetir, siga a conferência da aula 9 para o pod identificado, usando `/tmp/travado` em lugar de `/tmp/espera`. Se não houver tempo para executar um comando entre reinícios, guarde as evidências e refaça somente a bancada descartável como no capítulo 1.

Na bancada observamos o mesmo identificador e uma transição de zero para um reinício. Em execuções repetidas, o número pode começar maior. A prova compara o valor com o início da própria execução. O contador e o identificador demonstram o reinício no mesmo pod. Para atribuir a causa, confronte o horário com os eventos de falha da sonda e os registros da execução anterior.

```bash
docker compose run --rm -T dev kubectl get pods -l app=linha
./m k get events --sort-by=.metadata.creationTimestamp
```

Para investigar o histórico, escolha o nome que teve aumento e use `./m k logs NOME --previous`, substituindo `NOME` pelo valor observado. Essa janela de diagnóstico pode sumir com a próxima substituição. Veja o [ciclo de vida dos pods](https://kubernetes.io/docs/concepts/workloads/pods/pod-lifecycle/).

## Recuse uma tentação

Se todos os processos dependem do mesmo servidor de pagamentos e ele cai, reiniciar todas as réplicas locais cria capacidade de pagamento? Não. Pode ainda gerar reaberturas simultâneas de conexões. Escolha um sinal de vida que indique uma condição recuperável por reinício local e avalie a degradação da funcionalidade externa separadamente.

---

[Vivo, mas fora de serviço](09%20-%20Vivo%2C%20mas%20fora%20de%20servi%C3%A7o.md) · [Sumário](Sum%C3%A1rio.md) · [A hora de aumentar a frota](11%20-%20A%20hora%20de%20aumentar%20a%20frota.md)
