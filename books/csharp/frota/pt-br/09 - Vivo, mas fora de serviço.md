# 9. Vivo, mas fora de serviço

Um veículo está com o motor ligado e as portas fechadas. A equipe ainda está organizando a entrada. Queremos que outro veículo receba os próximos passageiros. Desligar o primeiro só prolongaria a espera.

## Faça três perguntas diferentes

A sonda de inicialização, `startupProbe`, pergunta se o processo já terminou a parte inicial necessária. Enquanto ela não passa, as sondas de vida e prontidão aguardam. A sonda de prontidão, `readinessProbe`, decide se a réplica deve receber novos pedidos pelo serviço. A sonda de vida, `livenessProbe`, procura situações em que recuperar o processo exige reiniciá-lo.

![A inicialização libera as verificações de prontidão e vida. Uma falha de prontidão retira o destino. Falhas sucessivas de vida levam ao reinício.](imagens/sondas.png)

No nosso modelo, a inicialização tolera até trinta falhas com intervalo configurado em dois segundos. A prontidão reage com uma falha. Isso define uma cadência de observação. O intervalo entre uma mudança real e a alteração percebida pelo cliente também depende do encaminhamento da rede. Consulte a [semântica das sondas](https://kubernetes.io/docs/concepts/workloads/pods/probes/).

## Suspenda uma cópia em aulas/09

Escolha um dos destinos prontos e anote o número de reinícios. O programa vê o arquivo `/tmp/espera` como uma condição temporária. O teste o cria dentro daquele contêiner. A rota `/pronto` passa a devolver 503, enquanto `/vivo` continua respondendo normalmente. Não criamos uma operação pública que permita ao visitante provocar esse estado.

```sh
base
p=$(destinos | head -n 1)
antes=$(reinicios "$p")
echo "Marcador de estudo em $p"
trap 'k exec "$p" -- rm -f /tmp/espera || echo "Confira o marcador no pod $p" >&2' EXIT
k exec "$p" -- touch /tmp/espera
esperar contar 1
ativa=$(destinos)
[[ -n $ativa && $ativa != "$p" && $ativa != *$'\n'* && $(reinicios "$p") == "$antes" ]]
kubectl --request-timeout=10s get --raw \
  "/api/v1/namespaces/default/pods/$p:8080/proxy/vivo" >/dev/null
registrar "réplica viva fora da escala de atendimento"
esperar responde Praia
k exec "$p" -- rm -f /tmp/espera
trap - EXIT
estavel 2
[[ $(reinicios "$p") == "$antes" ]]
destinos
```

```bash
docker compose run --rm -T dev bash ensaio 09 aula
docker compose run --rm -T dev bash ensaio 09 erro

./m aula 09
./m erro 09
./m validar 09
```

O conjunto de prontos deve cair para um e deixar o outro pod disponível. A placa continua respondendo. Ao retirar a marcação o primeiro volta à lista sem mudar a contagem de reinícios. Uma conexão estabelecida antes da retirada pode ter outro destino. Para escoar trabalho longo, combine essa estratégia com término gracioso. Durante a retirada, o roteiro consulta `/vivo` diretamente pelo proxy da API do Kubernetes com o nome do pod. A chamada precisa ter sucesso antes de remover o marcador. Só comparar a contagem de reinícios permitiria confundir uma sonda saudável com uma sonda que ainda não falhou vezes suficientes para reiniciar o processo. Se a execução parar no meio, a rotina de saída tenta retirar `/tmp/espera`. Em uma parada abrupta ela pode não rodar. Confira o nome impresso e `./m k get pods -l app=linha`. Apenas no pod do ensaio que você identificou, verifique `./m k exec NOME -- ls /tmp/espera`. Se a marca continuar, use `./m k exec NOME -- rm -f /tmp/espera`. Troque `NOME` pelo nome anotado. Espere as duas réplicas prontas antes de repetir. A primeira etapa espera por elas e falharia antes de chegar à limpeza.

## Que dependência entra na prontidão?

Um serviço de consulta pode manter uma cópia local útil mesmo durante uma indisponibilidade temporária da origem. Tirar todas as réplicas de circulação em resposta à mesma falha externa pode piorar o incidente. Pergunte qual tarefa a instância ainda consegue entregar com segurança.

No ASP.NET Core, [verificações de integridade](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/health-checks?view=aspnetcore-10.0) permitem separar grupos e destinos. Aqui usamos arquivos para controlar a experiência sem depender de um banco real. Na aplicação, mantenha a verificação barata, com prazo, sem revelar detalhes privados. O que importa é a ação que o resultado autoriza.

---

[Uma vaga que ninguém consegue ocupar](08%20-%20Uma%20vaga%20que%20ningu%C3%A9m%20consegue%20ocupar.md) · [Sumário](Sum%C3%A1rio.md) · [Quando vale reiniciar](10%20-%20Quando%20vale%20reiniciar.md)
