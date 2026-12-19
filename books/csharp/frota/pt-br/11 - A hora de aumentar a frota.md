# 11. A hora de aumentar a frota

A saída da escola traz mais passageiros. O terminal pode pedir uma terceira cópia da placa. Quando o movimento cair, talvez pareça econômico voltar a uma só. Mas o que acontece se justamente essa cópia precisar sair?

## Defina a margem antes do comando

Vamos adotar uma regra de estudo. Queremos duas réplicas disponíveis em horário comum e três no pico. Uma só representa uma violação mesmo que a consulta responda corretamente agora. São metas do exercício. Para dimensionar serviço real, meça taxa de pedidos, tempo de espera e capacidade de uma réplica dentro de uma meta de latência.

Primeiro desenhe uma tabela com três quantidades. O número desejado está na especificação. A quantidade disponível acompanha a estabilização dos pods. A quantidade de destinos prontos vem do serviço. Esperar que as três colunas mudem ao mesmo tempo criaria um teste frágil.

## Aumente, reduza e recupere

Em `aulas/11` solicite três réplicas, confira os destinos, reduza para uma e verifique a placa. Por fim retome o número de atendimento comum.

```sh
base
k scale deployment/linha --replicas=3
estavel 3
destinos
k scale deployment/linha --replicas=1
estavel 1
registrar "uma única cópia não atende à margem de duas"
k scale deployment/linha --replicas=2
estavel 2
destinos
```

```bash
docker compose run --rm -T dev bash ensaio 11 aula
docker compose run --rm -T dev bash ensaio 11 erro

./m aula 11
./m erro 11
./m validar 11
```

Observe que `estavel 1` também exige uma resposta correta da aplicação. A prova separa “a placa responde” de “há redundância suficiente”. É preciso registrar a regra que o monitor técnico sozinho desconhece.

## Quando automatizar?

Um [HorizontalPodAutoscaler](https://kubernetes.io/docs/concepts/workloads/autoscaling/horizontal-pod-autoscale/) ajusta a quantidade desejada a partir das métricas configuradas. Na aproximação mais simples, multiplique a quantidade atual pela razão entre a medição e a meta e arredonde para cima. Com duas réplicas, utilização média de 75% e alvo de 50%, temos três. O controlador real também considera fatores como dados ausentes, tolerâncias e estabilização.

Essa conta depende da definição de utilização e, para CPU relativa ao pedido, dos pedidos de CPU configurados. O servidor de métricas está desativado nesta bancada. Executamos a mudança manual e calculamos uma hipótese de automação. Não medimos o comportamento de um HPA.

## Encontre o limite de crescer

Se cada cópia abrir vinte conexões no banco e o orçamento da aplicação for cinquenta, três cópias poderiam pedir sessenta. Antes de automatizar a multiplicação dos processos, ajuste os limites de conexão, filas e trabalho simultâneo. Uma cópia extra pode simplesmente deslocar o problema.

Nossa próxima pergunta exige observação durante a mudança. Em vez de esperar a frota estabilizar para olhar a placa, vamos fazer requisições ao longo de toda a substituição.

---

[Quando vale reiniciar](10%20-%20Quando%20vale%20reiniciar.md) · [Sumário](Sum%C3%A1rio.md) · [Uma réplica desaparece durante a viagem](12%20-%20Uma%20r%C3%A9plica%20desaparece%20durante%20a%20viagem.md)
