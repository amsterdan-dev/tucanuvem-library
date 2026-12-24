# 10. Quando a entrada desaparece

As duas bancadas estão abertas. O banco responde e a réplica alcançou o último recibo. Desligamos o processo que recebe os pedidos. A pessoa na rua consegue aproveitar alguma dessa redundância?

## Faça a falha antes da segunda entrada

Comece em A no laboratório `oficina` com as duas APIs saudáveis depois da promoção. Observe os dois pontos internos. No teste direto o esquema pode ser HTTP, pois saltamos a entrada TLS.

```bash
# A
export LAB=oficina
./m lab estado
docker exec -i "travessa-${LAB:?defina a bancada principal}-cliente-1" curl -fsS \
  http://127.0.0.1:8081/api/pronta http://127.0.0.1:8082/api/pronta
bash ops/entrada
```

O roteiro para apenas lb01. A conexão do curl à porta 8443 precisa falhar com código 7. Em seguida os dois clientes internos ainda veem respostas válidas. O caminho de retorno é iniciar o HAProxy, aguardar as sondas e conferir de novo o HTTPS. Se o exercício for interrompido, em A use `./m lab dc start lb01` e `./m lab estado`. A abreviação `./m entrada` repete o ciclo inteiro. Adicione `entrada) exec bash ops/entrada "$@" ;;` ao caderno.

O resultado foi uma recusa de conexão. Um 502 teria outro significado, a entrada ainda conseguiria responder. Um pacote descartado por firewall pode consumir todo o prazo do cliente. Do ponto de vista da ceramista, a lista não abre nos três casos. Para o operador, são intervenções diferentes.

## Um endereço que pode mudar de dono

No perfil padrão o endereço do site está preso à VM .10. Uma segunda VM .11 com configuração idêntica ainda exige que o cliente saiba chegar até ela. Dois registros DNS podem fornecer alternativas, mas a escolha, o cache e o comportamento após falha dependem do cliente. Vamos experimentar um endereço de serviço, chamado IP virtual ou VIP, com um único dono de cada vez.

![O cliente usa o endereço virtual. O segundo balanceador pode assumir o caminho até as duas aplicações.](imagens/desenho-10.png)

Keepalived implementa VRRP, protocolo de redundância de roteadores virtuais. No mesmo segmento de enlace, o dono anuncia sua presença e prioridade. A ausência de anúncios por tempo suficiente permite ao reserva assumir. A atualização das associações IP/MAC informa aos vizinhos o novo caminho. O endereço dos clientes continua .9. O estado TCP e as chaves de sessão TLS negociadas na conexão anterior continuam pertencendo ao processo antigo.

**Não existe transferência automática da conexão aberta.** Uma requisição que já terminou no banco pode estar sem resposta no cliente. Volte ao exercício do recibo antes de habilitar repetições nessa camada.

## Extensão em VMs, com a rede realmente isolada

O ensaio exige suporte ao mesmo domínio de camada 2, aos anúncios e à mudança de endereço. Verifique que .9 está livre no inventário e não é oferecido por DHCP, que o identificador 77 não conflita e que o hipervisor permite esse IP adicional. O arquivo usa anúncios unicast entre os dois convidados. Eles restringem os pares, mas não fornecem uma prova de identidade criptográfica. Use o segmento dedicado.

Se falta memória, faça a experiência numa montagem sem db02 antes de praticar a promoção, ou retire o seguidor apenas após documentar a perda temporária da redundância. Mantenha o primário correto. Suba lb02 pelo pacote gerado no capítulo 3. Os dois terminais devem conseguir servir com o mesmo nome de certificado antes de anunciar o endereço virtual.

```bash
# H
for ip in 10.77.40.10 10.77.40.11; do
  curl --resolve "travessa.test:8443:$ip" --cacert .estado/maquinas/ca.crt \
    -fsS https://travessa.test:8443/api/pronta
done
```

Os dois arquivos fixam `version 3` para usar a mesma versão de VRRP. O arquivo do lb01 usa prioridade 140 e o do lb02 usa 100. Ambos começam como BACKUP. Confira `unicast_src_ip` e `unicast_peer` invertidos nos dois arquivos gerados. A diretiva `dynamic_interfaces` permite que o serviço aguarde uma interface. Isso também pode esconder um nome digitado errado. Exija conferência da placa existente, o nome real pode diferir de `enp1s0`. Ajuste os dois pontos que citam a placa.

Em V de cada entrada, permita **protocolo IP 112** somente do outro par. Não é porta TCP nem UDP. No Ubuntu com UFW ativo, faça pelo console uma cópia de `/etc/ufw/before.rules` fora da pasta e insira a regra da família IPv4 em `*filter` antes do COMMIT correspondente. A linha a seguir é para lb01. Inverta origem e destino em lb02.

```text
-A ufw-before-input -i enp1s0 -p 112 -s 10.77.40.11/32 -d 10.77.40.10/32 -j ACCEPT
```

Confira a interface, valide a sintaxe em R com `iptables-restore --test < /etc/ufw/before.rules`, aplique `ufw reload` e confirme que SSH e HTTPS continuam funcionando. Em caso de falha restaure a cópia anterior e recarregue pelo console. Se a distribuição usa outra política, estabeleça nela a mesma permissão específica. Não combine gerenciadores sem entender a precedência das regras.

```bash
# R, em cada balanceador novo, depois de revisar os arquivos
ip -br addr
install -o root -g root -m 755 verificar-porta /usr/local/sbin/travessa-porta
install -o root -g root -m 600 keepalived.conf /etc/keepalived/keepalived.conf
/usr/local/sbin/travessa-porta
keepalived --config-test -f /etc/keepalived/keepalived.conf
systemctl start keepalived
journalctl -u keepalived -n 20 --no-pager
ip -br addr
```

O script de saúde verifica a porta local por HTTPS usando o nome verdadeiro e a CA do laboratório. Com `fall 2` e `rise 2` uma verificação isolada não basta para trocar de estado. Sem peso explícito, uma falha persistente do script monitorado tira a instância da disputa. A rota escolhida passa pela API viva. O HAProxy só envia esse pedido a APIs aprovadas por `/api/pronta`. Se o banco ficar inacessível, ambas as APIs podem estar vivas e ainda assim sair da rotação. Nesse caso os dois balanceadores podem falhar na sonda e o IP .9 ficar sem dono, mesmo com a troca de anúncios funcionando. É uma escolha deliberada que merece revisão se você quiser servir páginas estáticas durante queda do banco.

## Dois ensaios separados

Em H faça uma leitura por segundo com um prazo curto, sempre preservando o nome. Anote os horários e observe `ip neigh show 10.77.40.9` antes e depois. Cada chamada do laço abre uma conexão. Para estudar reuso, em outra janela passe duas URLs ao mesmo curl com `-v` e compare o registro de reutilização sem enviar cookies. Não registre segredos.

```bash
# H, enquanto outra pessoa opera somente os convidados
for i in {1..25}; do
  date -u +%T
  curl --resolve travessa.test:8443:10.77.40.9 --cacert .estado/maquinas/ca.crt \
    --max-time 2 -sS -o /dev/null -w '%{http_code} %{time_total}\n' https://travessa.test:8443/api/pronta
  sleep 1
done
```

Para observar **uma conexão que já existe**, abra outro terminal H. Abaixo, a primeira leitura deve completar antes da intervenção. Aos dois segundos, na janela R do proprietário, pare somente `porta`. A segunda requisição usa a mesma sessão TLS, sem reconexão automática. O intervalo de seis segundos procura ficar abaixo do prazo de oito segundos do cliente no proxy e acima do tempo de troca. Se perder a janela, repita a prova com os horários anotados.

```bash
# H, sessão independente na rede isolada
pedido() { printf 'GET /api/pronta HTTP/1.1\r\nHost: travessa.test:8443\r\nConnection: %s\r\n\r\n' "$1"; }
{ pedido keep-alive; sleep 6; pedido close; } |
  timeout 12 openssl s_client -quiet -connect 10.77.40.9:8443 \
    -servername travessa.test -verify_hostname travessa.test -verify_return_error \
    -CAfile .estado/maquinas/ca.crt
```

Faça primeiro um controle sem parar nada. Espere duas respostas HTTP úteis. Com a troca, guarde a última resposta completa e o erro ou prazo do cliente. Um novo curl bem-sucedido junto de uma segunda leitura ausente no tubo é evidência de que o endereço voltou antes daquela sessão. Se o controle já falhar, investigue timeout de inatividade e fechamento normal antes de culpar o VRRP.

Primeiro pare só o processo com `docker compose stop porta` em R do dono atual. O convidado ainda pode anunciar VRRP. É o script de saúde que precisa detectar o defeito. Confirme no reserva que .9 mudou de dono. Volte com `docker compose start porta` e aguarde estabilizar. Em seguida, com o estado inicial confirmado, desligue a VM ativa pelo hipervisor, usando `virsh -c qemu:///system shutdown travessa-lb01` em H se ela for a ativa. A ausência do anúncio agora importa. Anote o intervalo sem respostas úteis. Reinicie a VM, a porta e o serviço. A prioridade maior pode provocar uma segunda transição ao retornar.

Se ambos alegarem possuir .9, interrompa a experiência, pare Keepalived no reserva pelo console e investigue interface, identificador, unicast e protocolo 112. Para desfazer, pare Keepalived em ambos, confirme ausência de .9, restaure as regras anteriores e volte à entrada fixa .10. O HAProxy em si permanece utilizável. A bancada Docker não produz essa eleição.

## Posso repetir isso nas duas VPS que aluguei?

No desenho local, H e os dois balanceadores compartilham um segmento de rede sob nosso controle. Um vizinho pode atualizar a associação entre o endereço virtual e a placa que agora responde por ele. Na internet, quem encaminha pacotes destinados ao IP público é a rede da provedora. Acrescentar um endereço à interface da segunda máquina não altera por si só esse encaminhamento. Nunca atribua um endereço público sem delegação explícita.

Antes de contratar outra máquina, peça ao desenho três informações. Quem detém o endereço? Qual mecanismo autorizado pode mudar seu destino? Quem impede os dois lados de se declararem ativos se perderem contato?

| Opção | Como o cliente chega ao substituto | Ensaio que ainda falta |
| --- | --- | --- |
| Balanceador gerenciado | A entrada estável escolhe entre origens autorizadas | Retirar um destino sem expor a origem e conferir a identidade do salto anterior |
| IP transferível oferecido pela provedora | A rede da provedora passa a entregar o mesmo endereço em outro destino | Testar permissão mínima, tempo de transferência, volta e comportamento de conexões abertas |
| Trocar o registro DNS | Uma resolução nova pode escolher o endereço novo | Medir clientes com cache anterior e impedir gravações indevidas no antigo |
| Uma única VPS com restauração documentada | Reconstruir, validar e mudar a entrada durante uma janela | Cronometrar a recuperação completa com cópia externa |

Uma conexão em andamento ainda pode falhar na troca mais rápida. Volte à decisão de Bia no capítulo 6. Repetir o pedido exige descobrir o resultado da primeira tentativa. Deixar as duas entradas ativas não transfere a autoridade sobre o banco. Se o prazo de recuperação medido numa máquina é aceitável, a quarta linha pode ser a escolha mais responsável enquanto a equipe não consegue operar as outras.

## Versões e fontes

HAProxy 3.2.29, Keepalived 2.2.8 e VRRPv3. A interrupção do processo e a sintaxe do arquivo foram verificadas. A eleição e os filtros entre convidados dependem de duas VMs. Consulta em 18/12/2026. [VRRPv3](https://www.rfc-editor.org/rfc/rfc9568) · [Keepalived](https://www.keepalived.org/documentation/keepalived-conf/) · [HAProxy](https://docs.haproxy.org/3.2/management.html).

## Sua vez

Desenhe o corte mínimo que ainda interrompe o serviço após o segundo balanceador. A provedora da sua VPS deixa que um IP público passe para outra placa por um anúncio local?

### Depois da tentativa

A perda do host físico, da ponte ou de um primário sem substituto mantém o risco. O teste de VIP não concede direito a outro IP público. Consulte roteamento, proteção contra endereços não autorizados e mecanismos de IP móvel ou balanceamento da provedora antes de propor essa solução fora da rede local.

[Baixar todos os arquivos do Travessa](arquivos/travessa.tar.gz) · [Voltar ao sumário](Sum%C3%A1rio.md)
