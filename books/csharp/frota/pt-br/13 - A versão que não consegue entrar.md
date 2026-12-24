# 13. A versão que não consegue entrar

A equipe entrega uma configuração nova. O programa inicia, anuncia sua versão nos registros e responde ao teste de vida. No entanto, declara que ainda não está em condições de receber passageiros. A versão antiga pode sair?

## Leia a estratégia como uma conta

A meta é duas réplicas. `maxSurge: 1` permite uma cópia adicional na troca. `maxUnavailable: 0` pede que a substituição planejada preserve a quantidade disponível. Enquanto a candidata não conquista essa condição, as anteriores devem continuar em serviço. O estado real pode ainda sofrer outras falhas fora do controle da estratégia.

![Duas réplicas disponíveis permanecem na rota enquanto a candidata não passa na prontidão. O operador verifica o bloqueio e desfaz a revisão.](imagens/troca.png)

## Produza uma revisão identificável

Crie `entrega`. A alteração de `EDICAO` modifica o modelo do Deployment e produz uma revisão. Usamos a mesma imagem com um comportamento defeituoso selecionado por configuração. É uma forma de separar o efeito da troca de uma eventual falha ao baixar uma imagem.

Aguarde uma candidata marcada `ruim` com inicialização concluída e prontidão falsa. Veja que o seletor de colunas depende da primeira variável do primeiro contêiner. Se mudar a ordem no manifesto, ajuste a inspeção. Confira o registro de início, os destinos e a resposta real.

```shell
bloquear(){
  k set env deployment/linha EDICAO=ruim
  novo(){
    candidato=$(k get pods -l app=linha \
      -o custom-columns='N:.metadata.name,V:.spec.containers[0].env[0].value,S:.status.containerStatuses[0].started,R:.status.containerStatuses[0].ready' \
      --no-headers | awk '$2=="ruim" && $3=="true" && $4=="false" {print $1}') || return 1
    [[ -n $candidato && $candidato != *$'\n'* ]]
  }
  esperar novo
  k logs "$candidato" | grep 'Praia ruim'
  if k rollout status deployment/linha --timeout=5s > /tmp/entrega.log 2>&1; then
    echo "A revisão indevida avançou" >&2
    exit 1
  fi
  grep -Fi 'timed out waiting for the condition' /tmp/entrega.log
  contar 2
  local prontos
  prontos=$(destinos)
  [[ -n $prontos && $prontos != *"$candidato"* ]]
  responde Praia
  registrar "revisão iniciada sem prontidão"
}
voltar(){
  k rollout undo deployment/linha
  if [[ $n == 14 ]]; then touch "$trilha/mudanca"; fi
  estavel 2
  edicao=$(k get deployment linha -o jsonpath='{.spec.template.spec.containers[0].env[0].value}')
  [[ $edicao == v1 ]]
  sumiu(){
    local nome
    nome=$(k get pod "$candidato" -o name --ignore-not-found) || return 1
    [[ -z $nome ]]
  }
  esperar sumiu
  destinos
}
```

## Observe em aulas/13

```sh
source entrega
base
bloquear
k get deployment,replicaset,pods
voltar
```

```bash
docker compose run --rm -T dev bash ensaio 13 aula
docker compose run --rm -T dev bash ensaio 13 erro

./m aula 13
./m erro 13
./m validar 13
```

O comando `rollout status` espera cinco segundos depois que encontramos a candidata. Se ele terminar com sucesso, nossa previsão falhou. Esperamos a mensagem de tempo esgotado, duas unidades atendendo e ausência do nome ruim nos destinos prontos. A marca de mudança em `voltar` é usada só no capítulo 14, quando o coletor está ativo. Na aula 13 ainda vamos conferir os destinos e as respostas diretamente. O registro e o estado `started=true` com `ready=false` documentam a candidata iniciada e indisponível. A previsão do 503 vem do código da aplicação. O roteiro não lê diretamente essa resposta no pod candidato. Se a execução parar antes de retirar a edição ruim, siga [a recuperação manual da aula 14](14%20-%20Reverter%20sob%20tr%C3%A1fego.md#se-interrompeu-antes-do-recuo) antes de repetir. O teste `novo` roda dentro do laço de espera. Ele devolve falha explicitamente quando o comando falha ou traz mais de uma candidata. Só uma resposta bem-sucedida e sem ambiguidade permite continuar.

## Qual relógio venceu?

Uma demora para falar com a API também pode conter as palavras `timed out`. Procuramos a mensagem específica de espera pela condição e voltamos a consultar o cluster. O prazo do comando diz quanto o observador ficou esperando. O campo `progressDeadlineSeconds` do Deployment está em noventa segundos e acompanha o progresso da entrega. A execução curta não demonstra que o controlador marcou a condição `ProgressDeadlineExceeded`. E mesmo esse aviso não deve ser confundido com uma reversão automática. A função `voltar` solicita explicitamente a revisão anterior. Compare com a [documentação de atualizações de Deployment](https://kubernetes.io/docs/concepts/workloads/controllers/deployment/).

Depois da recuperação, acompanhe o número de revisões. O histórico pode ganhar uma revisão nova ao voltar para um modelo antigo. Conferimos o valor de `EDICAO`, os destinos e a retirada do candidato, em vez de exigir que o número diminua.

O cliente pode avisar que desfazer a revisão não atualiza a anotação da última aplicação declarativa. Usamos a reversão para treinar a resposta imediata ao incidente. Depois dela, confira o arquivo versionado e o estado efetivo. Nesta bancada, o arquivo já declara v1. Em um fluxo contínuo, corrija também a origem da implantação para que o próximo envio não recoloque o defeito.

Antes de repetir essa estratégia em um sistema com dados, pergunte se o programa anterior ainda entende os registros gravados pela versão nova. Retomar um modelo de pod não desfaz uma migração de banco.

---

[Uma réplica desaparece durante a viagem](12%20-%20Uma%20r%C3%A9plica%20desaparece%20durante%20a%20viagem.md) · [Sumário](Sum%C3%A1rio.md) · [Reverter sob tráfego](14%20-%20Reverter%20sob%20tr%C3%A1fego.md)
