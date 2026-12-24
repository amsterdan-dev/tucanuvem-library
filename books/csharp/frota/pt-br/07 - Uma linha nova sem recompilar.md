# 7. Uma linha nova sem recompilar

A linha da manhã é Praia. Para o turno da tarde a placa deve anunciar Museu. A equipe edita a configuração e recebe confirmação. Uma passageira olha para a placa. Ainda diz Praia. A edição se perdeu?

## Descubra quando o valor é lido

Um [ConfigMap](https://kubernetes.io/docs/concepts/configuration/configmap/) mantém configurações comuns separadas da imagem. Escreva `k8s/config.yaml` com uma chave `linha` e ligue essa chave à variável `LINHA` no modelo do pod.

```yaml
apiVersion: v1
kind: ConfigMap
metadata:
  name: itinerario
data:
  linha: Praia
```

Acompanhe o valor até `Program.cs`. A variável de ambiente é fornecida quando o contêiner é iniciado. O código lê o valor e o guarda em `linha`. Alterar o objeto da API administrativa não modifica a variável que o processo já recebeu. Mesmo uma aplicação que consultasse a variável em cada requisição continuaria vendo a cópia daquele ambiente.

## Planeje duas fotografias

As observações a seguir partem da bancada da aula 05. Se encerrou com `./m down`, volte à pasta, confira o contexto e restaure o nome de estudo conforme a aula 1. Rode `./m up` e `./m aula 05`. Espere `RECUPERADA 05` antes de continuar.

Na primeira, fotografe a chave atual do ConfigMap e o texto do atendimento. Na segunda repita as duas leituras depois de substituir os pods. A previsão é que no intervalo entre as fotos a configuração diga Museu e a resposta diga Praia.

```bash
docker compose run --rm -T dev kubectl get configmap itinerario -o yaml
docker compose run --rm -T dev curl -fsS http://no:30080/placa
```

Em `aulas/07` altere apenas o valor do objeto. Verifique o desencontro, solicite um reinício gradual e espere as duas réplicas. Ao fim, retome o valor do arquivo e substitua outra vez as cópias para deixar a sala pronta.

```sh
base
k patch configmap itinerario --type=merge -p '{"data":{"linha":"Museu"}}'
configurada=$(k get configmap itinerario -o jsonpath='{.data.linha}')
[[ $configurada == Museu ]]
responde Praia
conferir_placas 2 Praia
registrar "a placa manteve Praia após mudar a configuração"
k rollout restart deployment/linha
estavel 2 Museu
placa; echo
k apply -f k8s/config.yaml
k rollout restart deployment/linha
estavel 2
```

```bash
docker compose run --rm -T dev bash ensaio 07 aula
docker compose run --rm -T dev bash ensaio 07 erro

./m aula 07
./m erro 07
./m validar 07
```

Depois de alterar apenas o ConfigMap, exigimos Praia nas duas réplicas prontas consultadas. A prova compara as respostas e não registra as identidades antes da troca. Depois do reinício, `estavel 2 Museu` consulta o serviço e cada réplica pronta. A última etapa faz o caminho inverso. Se a primeira placa já mudou e a segunda continua antiga, um único pedido ao serviço poderia aprovar a troca cedo demais.

## Se parou enquanto a placa dizia Museu

Ao recomeçar, `base` reaplica o arquivo de Praia, mas um pod que recebeu Museu por variável de ambiente pode continuar a mostrá-lo. Se a espera expirar, confira o nome da bancada, o nó de estudo e `./m k get configmap itinerario -o yaml`. Só se a alteração pendente for a da aula, restaure a configuração e peça novas cópias.

```bash
./m k apply -f k8s/config.yaml
./m k rollout restart deployment/linha
./m k rollout status deployment/linha --timeout=150s
./m k get pods -l app=linha
```

Espere duas cópias prontas. Consulte cada uma com `./m k get --raw /api/v1/namespaces/default/pods/NOME:8080/proxy/placa`, trocando `NOME` pelo respectivo nome. Com as duas respostas `Praia v1 NOME`, repita `./m aula 07`. Se a substituição parar, veja os eventos e a prontidão antes de tentar outra vez.

## Essa troca pode mostrar duas linhas?

Durante a substituição, algumas instâncias já receberam Museu e outras ainda conhecem Praia. Nosso teste confirma o resultado depois da convergência. Se o destino precisasse mudar para todos em um horário exato, um reinício gradual seria uma ferramenta imprecisa. Considere distribuir as duas programações com antecedência e selecionar a válida pela hora de vigência, com uma política explícita para relógios divergentes.

## Escolha outra forma de entrega

Montar uma configuração como arquivo traz outro comportamento. Atualizações projetadas podem chegar com atraso. A aplicação precisa reler e validar o novo conteúdo. Uma montagem por `subPath` também altera as expectativas sobre atualizações. Teste a estratégia escolhida antes de contar com recarga dinâmica.

Senhas e chaves exigem outro tratamento. Não as coloque neste arquivo nem em imagens ou exemplos de terminal. Veja as propriedades e limitações dos [Secrets](https://kubernetes.io/docs/concepts/configuration/secret/) ao planejar controle de acesso, proteção no armazenamento e rotação. Aqui os únicos valores de negócio são nomes inventados para linhas do terminal.

---

[A placa certa na linha errada](06%20-%20A%20placa%20certa%20na%20linha%20errada.md) · [Sumário](Sum%C3%A1rio.md) · [Uma vaga que ninguém consegue ocupar](08%20-%20Uma%20vaga%20que%20ningu%C3%A9m%20consegue%20ocupar.md)
