# 12. Uma réplica desaparece durante a viagem

Lia pergunta pela linha enquanto alguém retira uma das placas de serviço. Cinco minutos mais tarde tudo parece normal. Consultar a placa agora prova que ela conseguiu uma resposta naquele instante?

## Construa um observador independente

Queremos registrar o percurso do passageiro sem interrompê-lo para rodar comandos administrativos. Crie o arquivo `trafego`. Uma função inicia um processo em segundo plano que consulta o endereço do serviço, registra a resposta ou uma falha e aguarda um pequeno intervalo. A outra função encerra a coleta e explica o resultado.

```shell
amostra(){
  local codigo rc=0 texto
  codigo=$(curl -sS --max-time 3 --output "$trilha/corpo" --write-out '%{http_code}' \
    http://no:30080/placa 2>/dev/null) || rc=$?
  if [[ $codigo != 000 && $codigo != 200 ]]; then
    echo "HTTP $codigo"
  elif (( rc != 0 )); then
    case $rc in
      7|18|28|52|55|56) echo FALHOU ;;
      *) echo "CURL $rc" ;;
    esac
  elif [[ $codigo == 200 && $(wc -l <"$trilha/corpo") == 0 ]]; then
    texto=$(<"$trilha/corpo")
    if [[ $texto =~ ^Praia[[:space:]]ruim[[:space:]]linha-[a-z0-9-]+$ ]]; then echo "EDICAO INDEVIDA"
    elif [[ $texto =~ ^Praia[[:space:]]v1[[:space:]]linha-[a-z0-9-]+$ ]]; then printf '%s\n' "$texto"
    else echo "CORPO INESPERADO"; fi
  else
    echo "RESPOSTA INESPERADA"
  fi
}
julgar(){
  awk '
    FILENAME == ARGV[1] { placas["Praia v1 " $0]=1; next }
    {
      n++
      if ($0 in placas) ok++
      else if ($0=="FALHOU") falhas++
      else inesperadas++
    }
    END {
      print "amostras", n, "falhas", falhas+0, "inesperadas", inesperadas+0
      exit !(ok>=8 && inesperadas==0 && falhas*4<=n)
    }' "$trilha/permitidos" "$trilha/leituras" || return 1
  if [[ ! -s $trilha/durante ]]; then
    echo 'Coleta inconclusiva. Nenhuma tentativa completa durante a intervenção.' >&2
    return 1
  fi
  awk '
    FILENAME == ARGV[1] { placas["Praia v1 " $0]=1; next }
    $0 in placas { acertos++ }
    END { print "acertos durante a intervenção", acertos+0; exit !(acertos>0) }
  ' "$trilha/permitidos" "$trilha/durante" || return 1
  tail -5 "$trilha/leituras" | awk '
    FILENAME == ARGV[1] { placas["Praia v1 " $0]=1; next }
    !($0 in placas) { exit 1 }
    END { if (FNR!=5) exit 1 }' "$trilha/finais" -
}
parcial(){
  local codigo=$?
  trap - EXIT
  touch "$trilha/fim" || :
  wait "$sonda" || :
  echo "Coleta parcial, resultado inconclusivo" >&2
  sort "$trilha/leituras" | uniq -c >&2 || :
  exit "$codigo"
}
partida(){
  head -3 "$trilha/leituras" | awk '
    FILENAME == ARGV[1] { placas["Praia v1 " $0]=1; next }
    { if ($0 in placas) ok++ }
    END { exit !(ok==3) }' "$trilha/iniciais" -
}
iniciar(){
  trilha=$(mktemp -d)
  destinos >"$trilha/iniciais"
  [[ $(wc -l <"$trilha/iniciais") == 2 ]]
  : >"$trilha/durante"
  : >"$trilha/leituras"
  (
    while [[ ! -f "$trilha/fim" ]]; do
      dentro=0
      if [[ -f $trilha/mudanca ]]; then dentro=1; fi
      resultado=$(amostra)
      if (( dentro )) && [[ ! -f $trilha/estavel ]]; then
        printf '%s\n' "$resultado" >>"$trilha/durante"
      fi
      printf '%s\n' "$resultado"
      sleep 0.2
    done
  ) >"$trilha/leituras" &
  sonda=$!
  trap parcial EXIT
  chegaram(){ [[ $(wc -l <"$trilha/leituras") -ge 3 ]]; }
  esperar chegaram
  partida || { echo "Confira as três primeiras placas antes de intervir." >&2; return 1; }
}
concluir(){
  touch "$trilha/estavel"
  destinos >"$trilha/finais"
  [[ $(wc -l <"$trilha/finais") == 2 ]]
  sort -u "$trilha/iniciais" "$trilha/finais" >"$trilha/permitidos"
  inicio=$(wc -l <"$trilha/leituras")
  mais(){ (( $(wc -l <"$trilha/leituras") >= inicio + 5 )); }
  esperar mais
  touch "$trilha/fim"
  wait "$sonda"
  trap - EXIT
  sort "$trilha/leituras" | uniq -c
  julgar
}
```

Antes de agir, exija que as três primeiras leituras correspondam às placas dos dois destinos iniciais. Todas podem vir da mesma réplica. Uma placa de outro nome impede o início da intervenção. Depois da recuperação aguarde pelo menos cinco amostras novas. Cada chamada tem prazo de três segundos e há uma pausa de 0,2 segundo depois dela. Uma resposta lenta reduz o número de amostras. Este é um cliente sequencial, inadequado para medir capacidade máxima.

Observe a regra do exercício. Precisamos de pelo menos oito respostas compatíveis, nenhuma resposta com conteúdo inesperado e cinco respostas válidas no fim. O teste admite perdas de transporte até um quarto das tentativas, registra todas e falha acima disso. É uma tolerância de laboratório para distinguir instabilidade de ausência contínua. Uma única perda já seria relevante no relato de uma tarefa crítica. Faça a conta com três leituras boas antes, duas perdas durante e cinco boas depois. São oito acertos e 20% de perdas. Ainda falta uma resposta útil durante a intervenção. O coletor marca o início da janela depois de a API aceitar a expulsão e o fim ao concluir a conferência de estabilidade. Só entra em `durante` a tentativa iniciada e concluída dentro dela. Uma janela sem tentativa completa torna a coleta inconclusiva. Repita o ensaio e registre o limite observado.

Imagine dez chamadas. Nove mostram a linha certa e uma recebe `503`. A conexão funcionou e o servidor respondeu com um erro. Se usássemos apenas `curl -f` e contássemos qualquer saída diferente de zero como falha de transporte, poderíamos aprovar esse cenário. A coleta separa o status recebido e o código de saída. Aceitamos na faixa de perdas apenas os códigos de conexão, transferência incompleta, prazo, resposta vazia, envio e recepção indicados no `case`. Um status HTTP de erro reprova a rodada. Uma resposta da candidata recebe a categoria `EDICAO INDEVIDA`. Um formato estranho reprova com outra categoria. Se o roteiro terminar antes da conferência, a rotina de saída tenta imprimir as contagens parciais sem mudar o código de erro. Guarde o que apareceu no terminal. O cliente temporário remove os arquivos ao sair. Uma interrupção abrupta pode impedir inclusive o resumo.

Também precisamos saber **quem** respondeu. Para este único incidente, admitimos as placas completas dos nomes prontos antes ou depois da mudança. As cinco últimas precisam vir dos destinos finais. O prefixo `linha-` sozinho deixaria passar um pod estranho. Se houvesse várias trocas consecutivas, os dois retratos poderiam deixar de fora uma réplica intermediária legítima. Nesse caso seria preciso registrar também a evolução dos destinos.

## A empresa prometeu manter dois veículos disponíveis

Há dois veículos prontos e a manutenção quer tirar um deles. Se a regra exige dois disponíveis, quem deveria impedir a saída? O Deployment tenta manter a quantidade desejada. Criar uma substituta **depois** da remoção deixa uma janela. Um `PodDisruptionBudget`, ou PDB, expressa quantos pods saudáveis precisam permanecer durante as interrupções voluntárias que respeitam essa política. Registre `apos_recusa` em uma instrução separada. Com `set -e` e `pipefail`, o roteiro para se a consulta termina em erro mesmo imprimindo antes dois nomes aparentemente válidos. Uma comparação feita dentro de `[[ ]]` sozinha poderia aceitar uma lista parcial.

Na aula vamos escolher `minAvailable: 2` de propósito, sem folga para a manutenção. `2/2/0` significa dois pods esperados, dois saudáveis e nenhuma interrupção disponível. Esperamos o controlador calcular esses três números antes de fazer o pedido. Um zero lido sozinho durante a inicialização poderia levar a uma conclusão falsa.

Em vez de apagar diretamente um pod, vamos pedir à [API de despejo do Kubernetes](https://kubernetes.io/docs/concepts/scheduling-eviction/api-eviction/) para removê-lo. O comando `kubectl create --raw` envia o objeto `Eviction` ao subrecurso do pod escolhido. Uma recusa pode vir por vários motivos. A prova exige que a resposta mencione o orçamento **e** que os dois destinos continuem os mesmos. Assim uma perda de rede não vira um sucesso do teste.

Na segunda passagem, a bancada volta à situação original, sem PDB, e repete o pedido para o mesmo nome. Esta é a contraprova em um nó descartável, sem clientes reais. Em uma operação que precisa respeitar a garantia, mantenha a política. Amplie primeiro a capacidade, espere a terceira réplica saudável e confirme a margem antes de iniciar a manutenção. Se a margem permanecer zero, adie a retirada e investigue. Anote os dois nomes antes e depois. Se A sair de uma dupla A e B, aceite B com uma nova réplica. Uma dupla C e D também somaria duas, mas indicaria a troca das duas identidades. A conferência usa a mesma lista final que avalia os cinco últimos pedidos.

## Retire uma unidade em aulas/12

Anote os dois nomes e exclua exatamente um dos pods escolhidos pelo Service. Deixe o [controlador de réplicas](https://kubernetes.io/docs/concepts/workloads/controllers/replicaset/) trabalhar. Compare as identidades depois de recuperar a quantidade disponível.

```sh
source trafego
base
antes=$(destinos)
retirado=$(head -n1 <<< "$antes")
# No laboratório, um pedido voluntário deve preservar as duas réplicas.
k apply -f - <<'PDB'
apiVersion: policy/v1
kind: PodDisruptionBudget
metadata: {name: viagem}
spec:
  minAvailable: 2
  selector: {matchLabels: {app: linha}}
PDB
orcamento(){
  local estado
  estado=$(k get pdb viagem -o 'jsonpath={.status.expectedPods}/{.status.currentHealthy}/{.status.disruptionsAllowed}') || return 1
  [[ "$estado" == 2/2/0 ]]
}
esperar orcamento
expulsar(){
  printf '{"apiVersion":"policy/v1","kind":"Eviction","metadata":{"name":"%s","namespace":"default"}}' "$retirado" |
    kubectl --request-timeout=12s create --raw "/api/v1/namespaces/default/pods/$retirado/eviction" -f -
}
if motivo=$(expulsar 2>&1); then
  echo "Remoção aceita antes de haver margem" >&2
  exit 1
fi
grep -qi 'disruption budget' <<< "$motivo" || { echo "$motivo" >&2; exit 1; }
apos_recusa=$(destinos)
[[ $apos_recusa == "$antes" ]]
echo "Manutenção recusada pelo orçamento com as duas réplicas presentes"
printf 'Motivo confirmado pelo filtro de disruption budget. Destinos originais\n%s\n' "$antes"
k delete pdb viagem
iniciar
[[ $(<"$trilha/iniciais") == "$antes" ]]
expulsar >/dev/null
touch "$trilha/mudanca"
k wait --for=delete "pod/$retirado" --timeout=90s
registrar "perdemos o pod $retirado"
estavel 2
concluir
depois=$(<"$trilha/finais")
preservado=$(grep -Fxv "$retirado" <<< "$antes")
[[ -n $preservado && $preservado != *$'\n'* ]]
if grep -Fxq "$retirado" <<< "$depois"; then exit 1; fi
grep -Fxq "$preservado" <<< "$depois"
echo "$depois"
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

O código 42 de `./m erro 12` é um sinal do roteiro, emitido depois de repetir o incidente e a recuperação. Para demonstrar a proteção, procure antes o motivo da recusa e os dois destinos originais. Só a segunda solicitação deve retirar o pod escolhido. Uma pane do nó pode derrubar as duas réplicas mesmo com o orçamento ativo.

## Escolha uma proteção de manutenção

O [orçamento de interrupção](https://kubernetes.io/docs/tasks/run-application/configure-pdb/) protege uma classe específica de manutenção. Uma exclusão direta do pod ou uma pane do nó não recebe essa mesma barreira. A política de troca do Deployment é outra decisão. Compare `minAvailable` com o `maxUnavailable` da estratégia de atualização antes de passar à próxima aula. As duas réplicas deste ensaio continuam no mesmo nó.

---

[A hora de aumentar a frota](11%20-%20A%20hora%20de%20aumentar%20a%20frota.md) · [Sumário](Sum%C3%A1rio.md) · [A versão que não consegue entrar](13%20-%20A%20vers%C3%A3o%20que%20n%C3%A3o%20consegue%20entrar.md)
