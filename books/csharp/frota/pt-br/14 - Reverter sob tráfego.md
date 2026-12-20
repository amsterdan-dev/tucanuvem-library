# 14. Reverter sob tráfego

São oito da manhã. A placa deve continuar indicando Praia. A equipe vai instalar a nova configuração, acompanhar a tentativa e decidir se a mantém. Desta vez queremos guardar evidências suficientes para explicar a decisão a quem estava na plataforma.

## Escreva as condições de parada

Se qualquer resposta anunciar a edição ruim, interrompa a promoção. Se a candidata não ficar pronta, identifique a causa. Se a placa falhar durante a experiência, guarde o número de perdas mesmo que a volta funcione. Ao terminar, confirme o destino, as réplicas prontas, a configuração ativa e a retirada da candidata.

Essas condições cruzam dados de duas fontes. A administração conhece os objetos que deveriam atender. O cliente mostra o que efetivamente recebeu.

## Junte as duas trilhas em aulas/14

Reutilize os arquivos `trafego` e `entrega`. Leia a ordem das chamadas antes de executar. A coleta começa antes de mudar o modelo e termina depois da verificação da volta. O processo que observa o tráfego não dispara o comando de recuperação. Aqui o roteiro representa uma decisão explícita do operador.

```sh
source entrega
source trafego
base
iniciar
bloquear
destinos
voltar
concluir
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

A última leitura ocorre depois que a coleta terminou. Ela também precisa trazer v1 e um dos nomes da lista final. A contagem de acertos anterior não autoriza ignorar uma resposta ruim agora. Se o processo parar antes de `voltar`, examine a revisão e os destinos no laboratório. A saída encerra a sonda, mas não desfaz a publicação. Use o recuo da aula 13 e confirme a versão de cada réplica antes de repetir o teste. Não anuncie recuperação só porque o terminal voltou.

## Confira uma execução real

No ensaio de construção, duas réplicas responderam com a edição v1. Uma atendeu a quarenta pedidos e a outra a trinta. Entre as setenta tentativas não observamos erro de transporte nem texto inesperado. A candidata registrou o início e ficou fora dos destinos prontos. O pedido de reversão devolveu o modelo v1 e o objeto da candidata saiu. Na sua execução, registre a distribuição observada, inclusive se ela for desigual.

Se surgir um valor diferente, preserve os eventos antes de encerrar a bancada.

```bash
docker compose run --rm -T dev kubectl rollout history deployment/linha
./m k get deployment,replicaset,pods
./m k get endpointslice -l kubernetes.io/service-name=placa
./m k get events --sort-by=.metadata.creationTimestamp
```

Uma história de atendimento sem uma única resposta incorreta ainda pode esconder conexões interrompidas, lentidão e intervalos sem observação. A prova é de substituição em um nó, com um cliente e dados descartáveis. Não mede a sobrevivência a falhas regionais ou indisponibilidade do cluster.

## Devolva o terminal

Repita a sequência completa se quiser avaliar uma mudança. Ela cria e substitui apenas os recursos deste exercício na bancada própria. Não rode dois ensaios simultâneos no mesmo projeto.

```bash
docker compose run --rm -T dev bash validar
./m validar
docker compose ps -a
docker compose down --volumes
```

Escolha a forma completa ou abreviada da validação. Encerre sempre o nó privilegiado e remova o volume temporário de acesso. Guarde fora dele o código que escreveu.

Lia não precisou saber quantos computadores existiam atrás da placa. Você, por outro lado, já consegue explicar qual deles foi retirado, por que a versão nova ficou de fora e o que foi observado durante a volta.

---

[A versão que não consegue entrar](13%20-%20A%20vers%C3%A3o%20que%20n%C3%A3o%20consegue%20entrar.md) · [Sumário](Sum%C3%A1rio.md)
