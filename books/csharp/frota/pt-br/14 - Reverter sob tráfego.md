# 14. Reverter sob tráfego

São oito da manhã. A placa deve continuar indicando Praia. A equipe vai instalar a nova configuração, acompanhar a tentativa e decidir se a mantém. Desta vez queremos guardar evidências suficientes para explicar a decisão a quem estava na plataforma.

## Escreva as condições de parada

Se qualquer resposta anunciar a edição ruim, reprove a tentativa. O coletor observa o incidente e julga a série no fim. Ele não comanda uma reversão automática ao ver uma resposta errada. Se a candidata não ficar pronta, identifique a causa. Se a placa falhar durante a experiência, guarde o número de perdas mesmo que a volta funcione. Ao terminar, confirme o destino, as réplicas prontas, a configuração ativa e a retirada da candidata.

Essas condições cruzam dados de duas fontes. A administração conhece os objetos que deveriam atender. O cliente mostra o que efetivamente recebeu.

## Junte as duas trilhas em aulas/14

Reutilize os arquivos `trafego` e `entrega`. Leia a ordem das chamadas antes de executar. A coleta começa antes de mudar o modelo e termina depois da verificação da volta. O processo que observa o tráfego não dispara o comando de recuperação. Aqui o roteiro representa uma decisão explícita do operador. A janela para exigir uma resposta útil nesta aula começa assim que `rollout undo` retorna com sucesso. Um acerto enquanto a candidata estava bloqueada não comprova leitura durante a reversão. A janela termina quando a volta é verificada. Ela mede o intervalo observado pelo cliente do ensaio. O controlador pode concluir o trabalho antes da última consulta.

```sh
source entrega
source trafego
base
iniciar
bloquear
destinos
voltar
concluir
cmp "$trilha/iniciais" "$trilha/finais"
echo 'A reversão preservou os dois destinos originais.'
k rollout history deployment/linha
ultima=$(placa)
pertence "$ultima" Praia "$(<"$trilha/finais")"
echo "$ultima"
```

```bash
docker compose run --rm -T dev bash ensaio 14 aula
docker compose run --rm -T dev bash ensaio 14 erro

./m aula 14
./m erro 14
./m validar 14
```

A última leitura ocorre depois que a coleta terminou. Ela também precisa trazer v1 e um dos nomes da lista final. A contagem de acertos anterior não autoriza ignorar uma resposta ruim agora. Se o processo parar antes de `voltar`, examine a revisão e os destinos no laboratório. A saída encerra a sonda, mas não desfaz a publicação. Não execute a aula 13 inteira para recuperar. Ela começaria introduzindo o defeito outra vez. Siga a conferência manual abaixo. Não anuncie recuperação só porque o terminal voltou. Confira também a igualdade entre `iniciais` e `finais`. Aqui a placa ruim nunca deve assumir o trabalho. Esperamos os mesmos dois nomes antes e depois do recuo. Na manutenção do capítulo 12 esperávamos um nome novo.

## Confira uma execução real

No ensaio de construção, duas réplicas responderam com a edição v1. Uma atendeu a quarenta pedidos e a outra a trinta. Entre as setenta tentativas não observamos erro de transporte nem texto inesperado. A candidata registrou o início e ficou fora dos destinos prontos. O pedido de reversão devolveu o modelo v1 e o objeto da candidata saiu. Na sua execução, registre a distribuição observada, inclusive se ela for desigual.

Se surgir um valor diferente, preserve os eventos antes de encerrar a bancada.

```bash
docker compose run --rm -T dev kubectl rollout history deployment/linha
./m k get deployment,replicaset,pods
./m k get endpointslice -l kubernetes.io/service-name=placa
./m k get events --sort-by=.metadata.creationTimestamp
```

### Se interrompeu antes do recuo

Na mesma bancada de estudo confira o histórico e a revisão do modelo.

```bash
./m k rollout history deployment/linha
./m k get deployment linha -o 'jsonpath={.spec.template.spec.containers[0].env[0].value}'
```

Se já estiver em `v1`, pule a alteração. Se estiver em `ruim` e você confirmou a mudança deste exercício, reponha explicitamente `./m k set env deployment/linha EDICAO=v1`. Para outro estado, preserve o diagnóstico e pare. A ordem manual repõe o valor conhecido sem depender das variáveis de um cliente anterior. Aguarde e confira.

```bash
./m k rollout status deployment/linha --timeout=150s
./m k get pods -l app=linha
./m k get endpointslice -l kubernetes.io/service-name=placa
```

Exija duas réplicas prontas, a candidata ausente e dois destinos disponíveis. Para cada nome pronto, substitua `NOME` em `./m k get --raw /api/v1/namespaces/default/pods/NOME:8080/proxy/placa`. Exija `Praia v1 NOME` com o nome correto. Uma recuperação manual depois de uma interrupção não completa a coleta anterior. Refaça a experiência para obter uma nova série.

Uma história de atendimento sem uma única resposta incorreta ainda pode esconder conexões interrompidas, lentidão e intervalos sem observação. A prova é de substituição em um nó, com um cliente e dados descartáveis. Não mede a sobrevivência a falhas regionais ou indisponibilidade do cluster.

## Devolva o terminal

Repita a sequência completa se quiser avaliar uma mudança. Ela cria e substitui apenas os recursos deste exercício na bancada própria. Não rode dois ensaios simultâneos no mesmo projeto.

```bash
docker compose run --rm -T dev bash validar
```

Se preferir, use `./m validar` no lugar da chamada completa. Confira a saída antes de prosseguir. Observe `RECUPERADA 14` e a saída zero. Se o roteiro falhar, preserve as evidências antes do descarte.

```bash
echo "${COMPOSE_PROJECT_NAME:?exporte o nome anotado}"
docker compose ps -a
docker volume ls --filter "label=com.docker.compose.project=${COMPOSE_PROJECT_NAME:?}"
```

Verifique se são os recursos do laboratório que pretende descartar. Guarde fora deles o código que escreveu. Para encerrar o nó privilegiado e retirar o volume de acesso da bancada confirmada, execute `./m down` ou `docker compose down --volumes`. Confira a retirada repetindo as consultas acima.

Lia não precisou saber quantos computadores existiam atrás da placa. Você, por outro lado, já consegue explicar qual deles foi retirado, por que a versão nova ficou de fora e o que foi observado durante a volta.

---

[A versão que não consegue entrar](13%20-%20A%20vers%C3%A3o%20que%20n%C3%A3o%20consegue%20entrar.md) · [Sumário](Sum%C3%A1rio.md)
