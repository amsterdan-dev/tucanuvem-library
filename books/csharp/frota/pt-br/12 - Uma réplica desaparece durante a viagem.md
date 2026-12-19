# 12. Uma réplica desaparece durante a viagem

Lia pergunta pela linha enquanto alguém retira uma das placas de serviço. Cinco minutos mais tarde tudo parece normal. Consultar a placa agora prova que ela conseguiu uma resposta naquele instante?

## Construa um observador independente

Queremos registrar o percurso do passageiro sem interrompê-lo para rodar comandos administrativos. Crie o arquivo `trafego`. Uma função inicia um processo em segundo plano que consulta o endereço do serviço, registra a resposta ou uma falha e aguarda um pequeno intervalo. A outra função encerra a coleta e explica o resultado.

```shell
iniciar(){
  trilha=$(mktemp -d)
  (
    while [[ ! -f "$trilha/fim" ]]; do
      if r=$(placa 2>/dev/null); then echo "$r"; else echo FALHOU; fi
      sleep 0.2
    done
  ) >"$trilha/leituras" &
  sonda=$!
  trap 'touch "$trilha/fim"; wait "$sonda" || true' EXIT
  chegaram(){ [[ $(grep -c '^Praia v1 linha-' "$trilha/leituras") -ge 3 ]]; }
  esperar chegaram
}
concluir(){
  inicio=$(wc -l <"$trilha/leituras")
  mais(){ (( $(wc -l <"$trilha/leituras") >= inicio + 5 )); }
  esperar mais
  touch "$trilha/fim"
  wait "$sonda"
  trap - EXIT
  sort "$trilha/leituras" | uniq -c
  awk '
    /^Praia v1 linha-/ { ok++; next }
    /^FALHOU$/ { falhas++; next }
    { inesperadas++ }
    END {
      print "amostras", NR, "falhas", falhas+0, "inesperadas", inesperadas+0
      exit !(ok>=8 && inesperadas==0 && falhas*4<=NR)
    }' "$trilha/leituras"
  tail -5 "$trilha/leituras" | awk '!/^Praia v1 linha-/ { exit 1 }'
}
```

Antes de agir, espere três sucessos. Depois da recuperação aguarde pelo menos cinco amostras novas. Cada chamada tem prazo de três segundos e há uma pausa de 0,2 segundo depois dela. Uma resposta lenta reduz o número de amostras. Este é um cliente sequencial, inadequado para medir capacidade máxima.

Observe a regra do exercício. Precisamos de pelo menos oito respostas compatíveis, nenhuma resposta com conteúdo inesperado e cinco respostas válidas no fim. O teste admite perdas de transporte até um quarto das tentativas, registra todas e falha acima disso. É uma tolerância de laboratório para distinguir instabilidade de ausência contínua. Uma única perda já seria relevante no relato de uma tarefa crítica.

## Retire uma unidade em aulas/12

Anote os dois nomes e exclua exatamente um dos pods escolhidos pelo Service. Deixe o [controlador de réplicas](https://kubernetes.io/docs/concepts/workloads/controllers/replicaset/) trabalhar. Compare as identidades depois de recuperar a quantidade disponível.

```sh
source trafego
base
antes=$(destinos)
retirado=$(head -n1 <<< "$antes")
iniciar
k delete pod "$retirado" --wait=true --timeout=90s
registrar "perdemos o pod $retirado"
estavel 2
depois=$(destinos)
[[ $depois != *"$retirado"* && $depois != "$antes" ]]
echo "$depois"
concluir
```

```bash
docker compose run --rm -T dev bash ensaio 12 aula
docker compose run --rm -T dev bash ensaio 12 erro

./m aula 12
./m erro 12
./m validar 12
```

## Transforme a saída em relato

Em uma execução de construção do projeto contamos 75 tentativas. A unidade retirada respondeu a cinco. A que permaneceu, a 59. A substituta, a onze. A soma confere e não observamos falhas de transporte nessa amostra. Não exigimos os mesmos nomes, totais ou divisão nas próximas execuções.

Essa exclusão passa pelo encerramento normal do Kubernetes. Uma queda súbita de energia, uma partição de rede e a perda do único nó são incidentes diferentes. Até uma coleta sem falhas deixa intervalos entre os pedidos. Evite concluir disponibilidade contínua com base nessa amostra.

## Escolha uma proteção de manutenção

Um [orçamento de interrupção](https://kubernetes.io/docs/tasks/run-application/configure-pdb/) pode limitar remoções voluntárias que passam pelo mecanismo de despejo. A exclusão direta usada aqui não é um teste dessa proteção. Na manutenção de vários nós, planeje a retirada pelo mecanismo adequado e reserve espaço para reagendar. Se o terminal não tiver outra plataforma, uma política de remoção não cria uma por conta própria.

---

[A hora de aumentar a frota](11%20-%20A%20hora%20de%20aumentar%20a%20frota.md) · [Sumário](Sum%C3%A1rio.md) · [A versão que não consegue entrar](13%20-%20A%20vers%C3%A3o%20que%20n%C3%A3o%20consegue%20entrar.md)
