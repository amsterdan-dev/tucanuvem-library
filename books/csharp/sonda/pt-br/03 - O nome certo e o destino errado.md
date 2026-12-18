# 3. O nome certo e o destino errado

A organização mudou o catálogo de servidor às 9h. Às 9h01, duas livrarias consultam o mesmo nome. Uma recebe a ficha 42. A outra tenta o endereço de ontem. Para contornar o problema, a equipe cria um nome alternativo. Um colega já tinha tentado esse nome antes de ele existir e continua recebendo uma resposta de que o nome não existe.

Quem está desatualizado em cada caso? Antes de reiniciar o que estiver à mão, decida qual comparação faria a suspeita sair da API e recair sobre a resolução do nome.

## Quando você digita feira

Mantenha o estado da aula anterior. Suba o serviço se tiver parado e interrogue o cliente por duas vias.

```bash
# Máquina A
./m up
docker compose run --rm -T dev getent ahostsv4 feira
docker compose run --rm -T dev dig feira A +noall +answer
./m pontas
```

`getent` pede ao sistema as entradas IPv4 disponíveis para a aplicação. Dependendo da configuração, o sistema pode consultar arquivos locais e servidores de nomes. Três linhas com `STREAM`, `DGRAM` e `RAW` e o mesmo IP representam modalidades de socket. Contar essas linhas como servidores inflaria nossa estimativa.

`dig` faz uma pergunta DNS. `A` solicita um endereço IPv4, `+noall` esconde as seções e `+answer` recupera a resposta. Em nosso ensaio apareceu algo como `feira. 600 IN A 192.168.224.2`. Leia o nome, o tempo de vida em segundos, a classe Internet, o tipo e o endereço. Compare o IP com o destino da seta da Sonda. Os comandos são observações separadas. Uma recriação no intervalo pode mudar o resultado.

O Compose mantém nomes na rede do projeto. Fora dela ninguém adquiriu o direito de publicar um domínio chamado `feira`. Para ir além, vamos criar uma pequena parte da árvore de nomes em um espaço [reservado para testes](https://www.rfc-editor.org/rfc/rfc2606.html). Tudo termina dentro do laboratório.

## Onde uma resposta pode ficar guardada

DNS é um sistema distribuído de nomes. Em `livros.feira.test.`, o último ponto representa a raiz. Da direita para a esquerda, encontramos `test`, `feira` e `livros`. Uma **zona** é a parte da árvore pela qual uma administração responde. Um servidor **autoritativo** publica os dados dessa zona. Um **resolvedor recursivo** assume a tarefa de obter uma resposta para o cliente.

Imagine um nome público sem resposta em cache. O resolvedor pode começar na raiz e receber uma indicação de servidores responsáveis pelo domínio de topo. Consulta um deles, recebe outra indicação, alcança a autoridade da zona e obtém o dado. As perguntas que seguem indicações são iterativas. O pedido original do cliente ao resolvedor é recursivo. Com respostas válidas salvas, partes inteiras do percurso desaparecem. A [RFC 1034](https://www.rfc-editor.org/rfc/rfc1034.html#section-4.3) detalha os papéis.

Aqui reduzimos a árvore. Em vez de contactar servidores públicos, um resolvedor encaminha a pergunta diretamente à nossa autoridade. Os dois processos usam a implementação BIND e ficam em um único contêiner de cliente. Portas altas permitem que o usuário comum os inicie. A porta usual do DNS é 53.

```text
dev
 ├─ dig → 127.0.0.1:1053 → zona da feira
 └─ dig → 127.0.0.1:1054 → cache → 1053 se necessário

dev → curl com o IP escolhido → feira:8080
```

Separar os caminhos permite fazer a mesma pergunta com e sem cache. O último passo usará o IP observado e conservará o nome na requisição HTTP. Não alteraremos o resolvedor do computador.

## Dê ao erro um endereço conhecido

**Arquivo `dns/feira.zone`**

```text
$TTL 120
@  IN SOA ns.feira.test. equipe.feira.test. ( 1 3600 600 86400 90 )
@  IN NS    ns.feira.test.
ns IN A     127.0.0.1
@  IN A     127.0.0.1
livros IN CNAME feira.test.
seis   IN AAAA  ::1
```

O símbolo `@` representa o nome da própria zona, `feira.test.`. Um nome sem ponto final, como `livros`, recebe o sufixo da zona. `NS` indica o servidor responsável. `SOA` reúne a autoridade principal, o contato administrativo e os números de controle. O 1 é a versão, chamada serial. Os três valores seguintes regulam atualização, nova tentativa e expiração para servidores secundários. O último participa do cache de respostas negativas.

`A` contém IPv4. `AAAA` contém IPv6. `CNAME` cria um apelido para outro nome. Para resolver `livros`, siga a seta para `feira.test.` e procure o endereço desse nome. Colocamos `127.0.0.1` de propósito. Pelo capítulo 2, você já sabe onde o curl vai parar. O registro `seis` tem apenas IPv6 e servirá para separar dois tipos de ausência.

**Arquivo `dns/autoridade.conf`**

```text
options {
    directory "/tmp/autoridade";
    listen-on port 1053 { 127.0.0.1; };
    listen-on-v6 { none; };
    pid-file "named.pid";
    session-keyfile "session.key";
    recursion no;
    notify no;
};
controls {};
zone "feira.test" { type primary; file "feira.zone"; };
```

`primary` manda ler a zona do arquivo. Proibimos recursão nessa instância e dispensamos notificações a secundários. Cada processo ficará no próprio diretório com os próprios arquivos de controle. A escuta se restringe ao loopback. `controls {}` dispensa a interface de administração remota.

Experimente primeiro apenas a origem. Copie a zona para o espaço temporário, verifique sua sintaxe e inicie o servidor em segundo plano.

```bash
# Máquina A
./m shell
```

```bash
# dev
mkdir /tmp/autoridade
cp dns/feira.zone /tmp/autoridade/
named-checkzone feira.test /tmp/autoridade/feira.zone
named -g -4 -n 1 -c "$PWD/dns/autoridade.conf" >/tmp/log 2>&1 &
autoridade=$!
dig @127.0.0.1 -p 1053 livros.feira.test. A +nocookie +norecurse +noall +comments +answer
```

Espere `OK` na verificação. `-g` mantém o servidor em primeiro plano com registros no terminal, `-4` limita o transporte a IPv4, `-n 1` limita os trabalhadores e `-c` escolhe o arquivo. O Bash redireciona os registros para `/tmp/log` e `&` devolve o terminal. `$!` identifica o processo criado. No `dig`, `@` escolhe o servidor e `-p` a porta. Dispensamos a opção de cookie DNS e a recursão. Pedimos comentários e resposta para enxergar tanto as flags quanto os dados. Se a inicialização ainda estiver em andamento, repita só a pergunta. Se persistir, consulte o registro com `cat /tmp/log`.

Procure `aa`, sinal de resposta autoritativa, e siga a cadeia.

```text
livros.feira.test.  120 IN CNAME feira.test.
feira.test.         120 IN A     127.0.0.1
```

Encerre apenas o processo que você iniciou. `wait` espera que ele saia. Feche o contêiner antes do próximo ensaio.

```bash
# dev
kill "$autoridade"
wait "$autoridade"
exit
```

## Duas respostas antigas para o mesmo incidente

**Arquivo `dns/resolvedor.conf`**

```text
options {
    directory "/tmp/resolvedor";
    listen-on port 1054 { 127.0.0.1; };
    listen-on-v6 { none; };
    pid-file "named.pid";
    session-keyfile "session.key";
    recursion yes;
    allow-recursion { 127.0.0.1; };
    dnssec-validation no;
    forward only;
    forwarders { 127.0.0.1 port 1053; };
    empty-zones-enable no;
};
controls {};
```

`forward only` restringe a busca ao destino configurado. A instância é exclusiva deste ensaio e só recebe consultas locais. Usamos uma zona privada sem assinaturas. Desativamos a validação DNSSEC e a criação de zonas vazias automáticas neste resolvedor isolado para controlar o cenário. Não leve essas escolhas para um resolvedor compartilhado. Consulte as [opções do BIND](https://bind9.readthedocs.io/en/v9.18.39/reference.html) para ambientes administrados.

Antes do próximo arquivo, faça uma tabela de previsões. Vamos pedir `livros A`, `nova A` e `seis A`. Depois atualizaremos o endereço da feira e criaremos `nova`. O que a porta 1053 vai responder? E a 1054?

| Primeira consulta | Informação recebida | Validade inicial neste ensaio |
| --- | --- | --- |
| `livros A` | Apelido e endereço antigo | 120 s em cada registro |
| `nova A` | `NXDOMAIN`, esse nome não existe | 90 s |
| `seis A` | `NOERROR` com resposta vazia, o nome existe sem esse tipo | 90 s |

O **TTL** limita o tempo de reaproveitamento de uma informação em cache. No exemplo, `$TTL` dá aos registros uma validade padrão de 120 segundos. Para respostas negativas normais com SOA, a [RFC 2308](https://www.rfc-editor.org/rfc/rfc2308.html#section-5) usa o menor valor entre o TTL do SOA e o campo mínimo. Aqui, 90. A ausência do nome pode ser aproveitada em consultas por outros tipos. A ausência apenas de `A` não elimina o `AAAA` de `seis`. Sem o status, uma saída vazia de `dig +short` esconderia a distinção.

## Reproduza a mudança antes que o cache expire

O arquivo seguinte reúne a experiência para que o tempo de digitação não consuma o TTL. Leia em três passadas.

1. Até `trap`, prepare o IP real pelo nome do Compose, uma função de consulta e um teste de prontidão que espera uma resposta específica. O limite de tentativas evita uma espera infinita. `trap` encerra apenas os dois processos iniciados pelo roteiro.
2. Até `kill -HUP`, preencha o cache, confira os códigos e mude **a cópia** da zona. O `sed` avança o serial e troca o endereço. O sinal HUP pede ao BIND que recarregue os dados. A consulta por `nova` confirma a nova versão.
3. No fim, compare a resposta direta e a guardada. `curl --resolve` define apenas o endereço para aquele par nome e porta. `--noproxy '*'` mantém a chamada direta. Registre o código da falha antes de reiniciar só o resolvedor de teste e repetir.

**Arquivo `dns/prova.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail
dir=/tmp/autoridade
mkdir "$dir" /tmp/resolvedor
cp dns/feira.zone "$dir/"
ip=$(getent ahostsv4 feira | awk 'NR==1 {print $1}')
[[ $ip && $ip != 127.* ]]

iniciar() {
    named -g -4 -n 1 -c "$PWD/dns/$1.conf" >"/tmp/$1/log" 2>&1 &
    pid=$!
}
perguntar() {
    dig @127.0.0.1 -p "$1" "$2.feira.test." "$3" +nocookie +tries=1 +time=1 "${@:4}"
}
aguardar() {
    for i in {1..50}; do
        if [[ $(perguntar "$1" "$2" A +short) == "$3" ]]; then return 0; fi
        sleep .1
    done
    tail /tmp/{autoridade,resolvedor}/log
    return 1
}
limpar() {
    for p in "${cache:-}" "${origem:-}"; do
        if [[ $p ]]; then kill "$p" 2>/dev/null || true; wait "$p" || true; fi
    done
}
trap limpar EXIT
iniciar autoridade; origem=$pid
aguardar 1053 ns 127.0.0.1
iniciar resolvedor; cache=$pid
aguardar 1054 ns 127.0.0.1

perguntar 1053 livros A +norecurse +noall +comments +answer
perguntar 1053 seis AAAA +short
[[ $(perguntar 1053 seis AAAA +short) == ::1 ]]
[[ $(perguntar 1054 livros A +short) == $'feira.test.\n127.0.0.1' ]]
negativa=$(perguntar 1054 nova A +noall +comments +authority)
echo "$negativa"
[[ $negativa == *NXDOMAIN* && $negativa == *SOA* ]]
vazia=$(perguntar 1054 seis A +noall +comments +authority)
echo "$vazia"
[[ $vazia == *NOERROR* && $vazia == *"ANSWER: 0"* && $vazia == *SOA* ]]

sed -i "s/( 1 /( 2 /; s/^@  IN A .*/@ IN A $ip/" "$dir/feira.zone"
echo "nova IN A $ip" >>"$dir/feira.zone"
named-checkzone feira.test "$dir/feira.zone"
kill -HUP "$origem"
aguardar 1053 nova "$ip"
[[ $(perguntar 1053 livros A +short) == "feira.test."$'\n'"$ip" ]]
antigo=$(perguntar 1054 livros A +short | tail -1)
[[ $antigo == 127.0.0.1 ]]
[[ $(perguntar 1054 nova A +comments) == *NXDOMAIN* ]]
echo "Autoridade $ip | cache $antigo | nova ainda NXDOMAIN"

consultar() {
    curl -fsS --max-time 3 --noproxy '*' --resolve "livros.feira.test:8080:$1" \
        http://livros.feira.test:8080/api/livros/42
}
rc=0
consultar "$antigo" || rc=$?
[[ $rc == 7 ]]
kill "$cache"; wait "$cache"; cache=
iniciar resolvedor; cache=$pid
aguardar 1054 nova "$ip"
atual=$(perguntar 1054 livros A +short | tail -1)
[[ $atual == "$ip" ]]
ficha=$(consultar "$atual")
[[ $ficha == *'"id":42'* && $ficha == *'A terceira margem'* ]]
echo "Cache novo $atual | $ficha"
```

O roteiro usa o Bash com `-e` para parar em erros não tratados, `-u` para rejeitar variáveis ausentes e `pipefail` para preservar falhas em sequências ligadas por `|`. O `awk` retém o primeiro endereço do serviço. O par `+tries=1 +time=1` limita cada tentativa de consulta, e `+authority` mostra a seção que carrega o SOA. A expressão `rc=0` antes da chamada defeituosa registra sucesso como ponto de partida. Se o curl falhar, `|| rc=$?` guarda o retorno em vez de encerrar o roteiro. Assim conseguimos exigir precisamente a recusa prevista.

Cada chamada começa num contêiner novo. O script requer que o servidor do capítulo anterior esteja saudável. Execute-o por extenso.

```bash
# Máquina A
docker compose run --rm -T dev bash dns/prova.sh
echo "$?"
```

Examine o estado DNS, a quantidade de respostas e o SOA nas seções de autoridade. No final procure estes três sinais, com os endereços da sua rede.

```text
Autoridade 192.168.224.2 | cache 127.0.0.1 | nova ainda NXDOMAIN
curl: (7) Failed to connect to livros.feira.test port 8080 ...
Cache novo 192.168.224.2 | {"id":42,"titulo":"A terceira margem"}
```

O **roteiro** deve devolver zero. Ele exige que o primeiro **curl** devolva 7 e o segundo encontre o livro certo. Se você suspender a máquina entre as consultas e o TTL expirar, repita em um cliente novo. O tempo de validade é um limite e um resolvedor também pode descartar dados antes disso.

Reiniciar nosso resolvedor descartável produz um cache novo. Essa experiência prova que guardá-lo fazia diferença. Ela não mediu o instante da expiração natural. E `--resolve` comprova o efeito dos endereços selecionados, sem afirmar que o navegador ou o cliente .NET passou pelo BIND. Os nomes do Compose continuam sob controle do Docker.

Agora que você sabe o que a prova reúne, adicione o atalho.

**Em `m`, substitua**

```bash
  help) echo "build | up | logs | tela | curl | dotnet | shell | down | pontas" ;;
```

**Por**

```bash
  help) echo "build | up | logs | tela | curl | dotnet | shell | down | pontas | dns" ;;
  dns) dev bash dns/prova.sh "$@" ;;
```

```bash
# Máquina A
./m dns
./m pontas
./m tela
```

## Quanto tempo antes da mudança?

1. Troque o campo final do SOA para 60 em uma cópia e refaça o ensaio. Antes de rodar, preveja o TTL que aparecerá ao lado do SOA da resposta negativa e o do primeiro CNAME. Restaure a zona e repita.
2. A próxima migração será às 14h. O endereço antigo tem TTL de uma hora. Às 13h59 a equipe reduz o TTL para 30 segundos. Pode desligar o servidor antigo às 14h01? Escreva um plano de transição com pelo menos duas observações, um risco e um critério de recuo.

### Depois da tentativa

No primeiro exercício espere 60 na resposta negativa recém-criada e 120 no CNAME. O tempo restante diminui nas consultas ao cache. Um serial maior informa a versão da zona. Ele não envia uma ordem a todos os clientes para esquecer o que leram.

No segundo, um resolvedor pode ter consultado o IP às 13h58 e guardá-lo até 14h58. Reduza a validade com antecedência suficiente para expirar o TTL anterior. Mantenha os dois destinos operantes durante a transição, compare autoridade e resolvedores e confira o tráfego restante no servidor antigo. Se o novo falhar, corrigir o registro de volta ainda deixa clientes com a resposta nova. Considere também conexões abertas. A troca de nome não obriga um cliente a encerrar uma conversa em andamento.

Ao explicar o caso das livrarias, distinga uma informação positiva antiga de uma negativa antiga. Em ambos os casos, descobrir o endereço é só o começo. Como os bytes da ficha chegam à outra ponta?

[Voltar ao sumário](Sum%C3%A1rio.md)
