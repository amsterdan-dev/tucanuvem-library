# 9. Quem tem o direito de escrever?

O primário parou de responder ao monitor. Um operador consegue entrar em db02. Falta uma evidência antes de dar permissão de escrita à cópia. Será que db01 parou para todos ou apenas para quem está tentando alcançá-lo?

A troca de primário é um *failover*. Quando a equipe controla o instante e consegue suspender as escritas, também se usa *switchover*. A operação importante é transferir uma autoridade única. Dois primários aceitando encomendas independentes formam um *split-brain*. Ao restabelecer o enlace, as duas decisões podem ser incompatíveis. Uma restrição única em cada banco não protege o conjunto.

## Uma sequência que não pode ser invertida

![Parar as escritas, comparar recibos e isolar o antigo primário antes de promover db02 e redirecionar as aplicações.](imagens/desenho-09.png)

*Fencing* é o mecanismo que impede o servidor antigo de continuar produzindo efeitos. Pode ser corte de energia controlado por uma autoridade externa, revogação efetiva de armazenamento ou isolamento de todos os caminhos de escrita com garantia de que não voltam sozinhos. Alterar DNS, ver uma porta fechada ou revogar uma permissão de conexão sem encerrar clientes existentes não resolve por si só. Se não consegue provar exclusão, preserve a indisponibilidade de gravação enquanto investiga.

Na bancada há um único operador. Removemos o contêiner antigo depois de conferir que parou e não possui reinício automático. O volume permanece para inspeção. Isso modela o compromisso operacional, sem implementar uma autoridade distribuída. **Não execute `docker compose up` sem nomes de serviço**, nem volte a iniciar db01, nem realize duas intervenções simultâneas.

### Duas oficinas aceitam o mesmo número

Imagine a encomenda 81 confirmada nas duas bases. Há uma interrupção no enlace. Um operador consulta db02, não alcança db01 e promove a cópia. Outra parte da rede continua gravando no servidor antigo. Uma bancada entrega o número 82 para “azul”. A outra entrega 82 para “verde”. Quando a rede volta, qual registro representa o pedido de Bia?

Temos duas histórias incompatíveis, o chamado *split-brain*. Escolher o maior ID ou o maior horário não revela quem pagou nem qual produto foi entregue. Uma chave de idempotência gravada só em um lado também pode estar ausente no outro. É mais seguro suspender temporariamente novas encomendas do que inventar uma regra para decidir qual pessoa perderá a sua.

| Evidência disponível | Autoriza trocar o escritor? |
| --- | --- |
| O monitor perdeu contato e db02 responde | Não. O monitor pode estar isolado |
| O balanceador parou de encaminhar novas consultas | Não. Conexões abertas, tarefas agendadas e clientes internos podem continuar |
| A autoridade de controle confirmou o desligamento do antigo e impediu religamento, a cópia foi avaliada e a perda possível foi aceita | Pode-se iniciar a promoção pelo procedimento escolhido, mantendo as aplicações contidas até conferir o novo destino |

Se a divisão já aconteceu, suspenda gravações, preserve ambas as linhas do tempo e os registros externos, identifique os efeitos de cada lado e reconcilie divergências com quem detém a regra de negócio. Não reinicialize o antigo a partir do novo antes de conservar a única evidência de pedidos exclusivos daquele lado. A documentação de [troca de primário](https://www.postgresql.org/docs/18/warm-standby-failover.html) descreve a responsabilidade de impedir o retorno indevido.

## Troca planejada

Use a bancada após o capítulo 8, com a réplica em recuperação, o replay liberado e a tarefa `verniz` presente nas duas bases. O cliente guarda fora dos volumes do banco o corpo de cada confirmação e a chave que enviou. As provas deste capítulo comparam esse conjunto marcado, não o histórico inteiro de pedidos humanos.

```bash
(
  set -euo pipefail
  : "${LAB:?defina a bancada principal}"
  # A, janela principal
  ./m lab sql db01 -c 'SELECT pg_is_in_recovery()'
  ./m lab sql db02 -c 'SELECT pg_is_in_recovery(),pg_is_wal_replay_paused()'
  bash ops/promover planejada
  cat ".estado/${LAB:?defina a bancada principal}/confirmados"
  ./m lab sql db02 -c 'SELECT id,chave FROM patio.recibos ORDER BY id'
  ./m lab sql retorno -c 'SELECT pg_is_in_recovery()'
)
```

Antes de gravar, `ops/promover` procura a confirmação de `verniz` no arquivo do cliente e compara o ID com o da tarefa em db01. Se o recibo sumiu, continuar destruiria uma parte da prova. O roteiro acrescenta `seco`, confere também esse novo par e espera a réplica. Depois inicia o relógio, interrompe as aplicações e marca uma posição após a última escrita. Não há outros escritores autorizados na ilha. O script só segue quando a cópia alcança esse ponto. Depois de desligar e remover db01, pede `pg_promote(true,30)`. Os argumentos solicitam espera por até 30 segundos. Exija retorno verdadeiro e `pg_is_in_recovery()` falso antes de conectar as aplicações.

`DESTINO=5433` em `.estado/oficina/versoes` muda o endereço do banco para as duas APIs. Recriá-las elimina conexões antigas do pool. Uma atualização de nome DNS isolada não fecharia sockets já abertos. Após ambas as duplas estarem prontas, `forno` precisa ser aceito pela API e lido no primário novo. A aferição termina nesse ponto, antes de devolver redundância ao banco.

Na passagem integral de revisão, 5.003 ms separaram o início da parada e a gravação comprovada, com três recibos comparados e nenhuma divergência. RTO, *recovery time objective*, é a meta de duração aceitável para recuperar o serviço. O intervalo observado ajuda a confrontar uma meta, mas exclui descoberta do incidente, decisão humana e reconstrução. RPO, *recovery point objective*, é a perda aceitável em tempo. Nenhuma divergência nas três tarefas não prova perda zero para qualquer carga.

## A experiência que precisa de outro banco

Não podemos usar o novo primário como se ainda fosse a réplica original. Abra outro terminal, defina outro nome e reconstrua até o capítulo 8. Se a memória estiver curta, conclua os capítulos restantes da primeira bancada, registre os dados e encerre-a antes. A segunda sequência começa com imagens e volumes próprios. O percurso automático pula os cadastros extras dos capítulos 3 e 5. Compare os recibos marcados. As duas bancadas podem terminar com quantidades e IDs diferentes.

```bash
# A, outra execução independente, na mesma raiz do anexo
export LAB=particao
bash ops/roteiro 08 &&
  bash ops/promover surpresa &&
  cat ".estado/$LAB/confirmados" &&
  cat ".estado/$LAB/reconciliados" &&
  ./m lab sql db02 -c 'SELECT id,chave FROM patio.recibos ORDER BY id' &&
  ./m lab sql retorno -c 'SELECT id,chave FROM patio.recibos ORDER BY id'
```

Se o roteiro falhar, a sequência com `&&` para ali. Se já houver uma bancada com esse nome, preserve-a e escolha outro nome novo. Não promova uma bancada anterior para continuar a tentativa.

A prova começa com uma tarefa que sabemos estar nos dois discos. No secundário, `ALTER SYSTEM` substitui `primary_conninfo` por um endereço de loopback sem transmissor. Depois da recarga o teste espera o primário deixar de listar conexões de replicação. Essa alteração está limitada ao servidor descartável. No capítulo 8 apenas interrompemos a aplicação dos registros. A cópia ainda recebia WAL e poderia aplicá-lo ao promover. Aqui interrompemos o recebimento antes de gravar.

O cliente envia `isolado`, recebe sucesso e registra o ID. O script prova presença em db01 e ausência em db02 **antes** da queda abrupta. Derruba db01, verifica a parada, remove o processo e só então promove. O novo primário aceita `forno`. Verifique o relatório emitido antes da reconciliação. Dos quatro recibos marcados, um precisa divergir. Se todos aparecerem, o experimento não provou a perda que pretendia demonstrar. Compare os dois arquivos depois da execução. `confirmados` preserva quatro linhas, inclusive o primeiro ID de `isolado`. `reconciliados` guarda só o comprovante da nova gravação autorizada. Misturar os dois contaria a mesma tarefa duas vezes na lista original.

Na execução integral da surpresa, voltamos a gravar após 10.537 ms contados da interrupção. O teste leu os quatro recibos e apontou uma divergência, `isolado`. Isso inclui a identificação de uma gravação confirmada que o seguidor não recebeu. O tempo até recuperar a escrita não inclui a reconciliação posterior.

Na revisão, o primeiro comparador informou zero perdas. O erro estava no teste. O laço lia recibos pela entrada padrão e o cliente Docker, também ligado àquela entrada, podia consumir as próximas linhas. O arquivo tinha quatro. A consulta tinha verificado só uma. Veja o reparo em `ops/promover`, resumido neste recorte.

```bash
# A, recorte de ops/promover para leitura dentro do script
conferir_lista "$D/confirmados" "$modo"
perdidos=0
lidos=0
while read -r recibo nome <&3; do
  lidos=$((lidos+1))
  id=$(item db02 "$nome")
  if [[ $recibo != "{\"id\":$id}" ]];then
    echo "Divergência confirmada: $nome"
    [[ $modo == surpresa && $nome == isolado && -z $id ]] || exit 1
    test "$(sql db02 -c "SELECT count(*) FROM patio.recibos WHERE chave='isolado'")" = 0
    perdidos=$((perdidos+1))
  fi
done 3< "$D/confirmados"
esperados=3
if [[ $modo == surpresa ]];then esperados=4;fi
test "$lidos" = "$esperados"
```

O descritor 3 separa as leituras. Se apagarmos a linha de `seco`, contar linhas no mesmo arquivo só confirma que lemos tudo o que restou. `conferir_lista` compara as chaves com as previstas no roteiro. Na troca planejada esperamos `verniz`, `seco` e `forno`, uma vez cada. Na surpresa entra também `isolado`. Antes da interrupção já exigimos as duas primeiras. O formato do ID também é conferido. Uma chave desconhecida ou repetida interrompe o ensaio.

A função `item` consulta recibo, tarefa e categoria juntos. Um recibo com o ID correto e o serviço errado também é uma divergência. Na surpresa aceitamos uma única ausência, exatamente `isolado`, e verificamos que nem o recibo chegou. Antes de derrubar db01, comparamos o recibo de `isolado` com a tarefa ainda presente na origem. Depois da reconciliação a cópia nova em `retorno` deve conter as mesmas associações do primário. Por fim, exigimos que db02 mostre `retorno` em `streaming`. Uma cópia pode conter os dados de ontem e ter parado de receber os de hoje. As chaves de consulta são literais limitadas ao ensaio. O código da API usa parâmetros.

Depois de registrar a divergência, o ensaio autoriza explicitamente reenviar a única tarefa fictícia ausente. O arquivo passa a trazer também o novo recibo. Um mesmo nome de negócio pode ter outro ID depois da promoção. Uma sequência numérica pode apresentar saltos sem que nenhuma tarefa tenha sumido. Não use `max(id)` como contador de perdas. Em um pagamento, confronte o provedor externo antes de emitir outro efeito. Se o banco perdeu também a chave de idempotência, ele não lembra a intenção anterior.

### Compare as duas fichas de plantão

Na repetição de 20/12/2026 extraímos o pacote do leitor e executamos cada cenário com um laboratório novo. Estes são intervalos medidos pelo roteiro, sem o tempo humano de detectar o incidente ou provisionar máquinas. Eles complementam as medições anteriores.

| Cenário | Até provar outra gravação | Recibos comparados | Divergências antes da reconciliação |
| --- | --- | --- | --- |
| Troca planejada | 6.859 ms | 3 | 0 |
| Perda provocada com a réplica atrasada | 7.069 ms | 4 | 1, o recibo de `isolado` |

A diferença de 210 ms entre essas duas execuções isoladas ensina pouco sobre velocidade. A última coluna muda a decisão. Na primeira ficha podemos continuar investigando a retomada. Na segunda há uma pessoa com um comprovante que o novo escritor não reconheceu. Guarde o recibo antigo, a chave da intenção, o conteúdo esperado e a ação autorizada. Se houver uma cobrança ou entrega externa, consulte também o sistema que a executou antes de repetir. O experimento provocou a janela de perda de propósito. Um em quatro não é uma estimativa da probabilidade de perda do PostgreSQL.

## Voltar a ter uma cópia

Criamos o volume novo `retorno` em 5434, copiamos db02 com `pg_basebackup` e exigimos que o seguidor alcance um novo marco. A promoção pode ter criado uma linha do tempo diferente. Conectar o antigo diretório gravável como se fosse uma réplica saudável pode perder dados ou impedir a partida. Preserve evidências e compare as histórias. `pg_rewind` pode ser uma alternativa sob requisitos como checksums ou `wal_log_hints` habilitados previamente, WAL necessário disponível e configuração compatível. Para estes dados pequenos, uma reconstrução completa é mais simples de explicar e testar.

Em A, `./m lab sql db02 < db/estado.sql` deve mostrar `retorno` em streaming. Só após a conclusão da experiência, na segunda janela, confira `echo "$LAB"`, `./m lab dc ps -a` e os volumes de `travessa-$LAB`. Se quiser descartar esses dados, use `./m lab parar` nessa janela. Nos capítulos seguintes volte ao terminal com `LAB=oficina`. A linha de comando `./m promover planejada` ou `./m promover surpresa` é uma alternativa de passagem única. Atualize o caderno com `promover) exec bash ops/promover "$@" ;;`.

## A mesma decisão entre convidados

Na troca planejada, em R de cada aplicação use `docker compose stop web api`. Em db01 aguarde a ausência de clientes de escrita e obtenha um marco. Em db02 compare o LSN de replay com o marco anotado. Em H confirme o domínio e o disco antes de desligar.

```bash
# H, somente o primário de laboratório identificado
virsh -c qemu:///system domblklist travessa-db01 --details
virsh -c qemu:///system autostart travessa-db01 --disable
virsh -c qemu:///system shutdown travessa-db01
virsh -c qemu:///system domstate travessa-db01
```

Não prossiga durante o desligamento. Exija estado desligado, desconecte a placa de rede virtual do domínio antigo, preserve o disco separado e impeça outra pessoa ou automação de religá-la. Na simulação inesperada em **outra montagem descartável**, desconecte primeiro a placa de db02 no hipervisor. Confirme pelo console a ausência de streaming, registre uma escrita em db01 e interrompa a alimentação virtual só de db01 com o controle de desligamento forçado do domínio identificado. Reconecte db02 apenas depois do isolamento do antigo. Nunca force a parada do host.

```bash
# R, somente db02 após a prova de isolamento
docker compose exec -T banco psql -X -U postgres -d tarefas -c 'SELECT pg_promote(true,30)'
docker compose exec -T banco psql -X -U postgres -d tarefas -c 'SELECT pg_is_in_recovery()'
```

Em R de cada aplicação altere `BANCO=10.77.40.32` e execute `docker compose up -d --force-recreate api web`. Nas VMs ambas usam 5432. Se usou Redis em db01, a visita também perdeu sua dependência. Se quiser conservar o exercício de sessão, confira que `redis.conf` do pacote db02 aponta para .32. Permita 6379 somente das aplicações, inicie `docker compose up -d cache` em R de db02, ajuste `REDIS=10.77.40.32:6379` nas aplicações e recrie as APIs. Aceite a perda das visitas descartáveis. Como alternativa, remova a configuração de cache para o ensaio de tarefas. Teste a gravação pela entrada. Para reconstruir, preserve o disco antigo desconectado, prepare db01 com volume novo e repita o comando de cópia do capítulo 8 invertendo `ORIGEM=10.77.40.32` e `NO=db01`. Confirme recuperação e streaming nos dois lados.

## Versões e fontes

PostgreSQL 18.7, Npgsql 10.0.4 e Docker Engine 29.10.2. A separação foi feita no receptor de WAL, sem alterar a rede do host. Consulta em 18/12/2026. [promoção](https://www.postgresql.org/docs/18/warm-standby-failover.html) · [pg_rewind](https://www.postgresql.org/docs/18/app-pgrewind.html) · [quórum](https://etcd.io/docs/v3.6/faq/) · [pool Npgsql](https://www.npgsql.org/doc/connection-string-parameters.html).

## Sua vez

Automatizar uma promoção após dois timeouts resolveria a indisponibilidade? Considere uma falha que separa as duas VMs e mantém clientes de cada lado.

### Depois da tentativa

Um par isolado não distingue falha do outro e perda do enlace. Uma eleição com maioria de dois entre três participantes independentes pode arbitrar autoridade. Ainda são necessários mandato válido, mecanismo de exclusão, política de atraso máximo, redirecionamento de clientes e testes de retorno. Um terceiro voto não contém magicamente o WAL ausente. Nesta oficina o procedimento é manual.

[Baixar todos os arquivos do Travessa](arquivos/travessa.tar.gz) · [Voltar ao sumário](Sum%C3%A1rio.md)
