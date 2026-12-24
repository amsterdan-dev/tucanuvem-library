# 12. Plantão na Travessa

A oficina já sabe perder uma bancada, trocar o banco e recolocar uma versão anterior. Agora a pergunta é se outra pessoa consegue reconstruir a mesma oficina a partir dos arquivos. Ao terminar, entregue ao próximo plantonista duas coisas que você não tinha no começo. Uma configuração repetível e um registro que permita contestar a sua conclusão.

## Repetir a intenção

Na primeira instalação você escolheu a placa, conferiu a identidade e abriu uma sessão. São decisões que exigem reconhecer o destino. Agora automatize uma parte que já consegue verificar à mão. Cada convidado precisa receber seu próprio conjunto de arquivos. Uma segunda execução sobre esse mesmo destino deve deixá-lo igual.

Um *playbook* do Ansible é uma lista de instruções para um conjunto de máquinas. O inventário liga nomes a grupos, endereços e opções de conexão. Aqui `ansible/inventario.ini` preserva os IPs para conferência, mas `ansible_connection=local` faz o trabalho no contêiner que executa o Ansible. Não tenta abrir seis sessões SSH. Cada nome corresponde a um diretório distinto. Assim podemos testar o mapeamento antes de transferir qualquer pacote.

![O inventário e o nome dos pacotes orientam a verificação antes da cópia. Repetir a execução revela mudanças inesperadas.](imagens/desenho-12.png)

Em A, use a bancada principal depois de verificar que db02 é o único primário. A preparação de VM do capítulo 3 estava em outro terminal, com outro nome. Aqui gere o conjunto padrão no laboratório `oficina`. São seis diretórios. É possível ensaiar até as extensões sem ligar nenhuma delas. Se `.estado/oficina/pacotes` já contém o conjunto padrão completo, pule `bash vm/pacotes padrao`. O comando cria uma pasta nova. Se houver apenas os dois destinos do perfil compacto, `./m configurar` interrompe o ensaio antes da cópia. Preserve o material da VM e prepare outra bancada padrão.

```bash
# A, nas duas formas
export LAB=oficina
export D="$PWD/.estado/$LAB"
```

Para usar o atalho, depois dessas duas linhas vá direto a `bash ops/configurar`. Para fazer à mão, continue abaixo.

```bash
bash vm/pacotes padrao
mkdir -m 700 "$D/instalado"
docker run --rm --network none --user "$(id -u):$(id -g)" \
  -v "$PWD/ansible:/obra:ro" -v "$D/pacotes:/origem:ro" \
  -v "$D/instalado:/destino" "travessa-${LAB:?defina a bancada principal}-controle:v1" \
  -i inventario.ini --forks 1 aplicar.yml
```

Repita **só** a chamada Docker. A imagem de `ansible/Dockerfile` traz o executável como ponto de entrada. `-i` seleciona o inventário. `--forks 1` limita a concorrência do controlador. `serial: 1` limita o lote do playbook a um destino. Se o primeiro falhar queremos entender por quê antes de avançar.

Abra `ansible/aplicar.yml` no Zed. O teste inicial exige um nome permitido e um arquivo `no` com a mesma identidade. O módulo `copy` sincroniza o conteúdo da pasta de origem, preservando os modos dos arquivos e criando diretórios privados. `no_log` evita que a tarefa registre seu conteúdo. A leitura final verifica o nome e declara `changed_when: false` porque ler não altera o destino. Forçar esse sinal na cópia esconderia modificações de verdade.

```bash
# A
diff -qr "$D/pacotes/app01" "$D/instalado/app01"
bash ops/configurar
```

O segundo comando reúne preparação se necessária, duas aplicações e comparação de conteúdo nos seis destinos. Pode ser o primeiro comando de quem escolheu a forma automatizada. Com destinos vazios vimos `changed=1` em cada nome e, na segunda passagem, `changed=0` em todos. Se já fez as duas chamadas longas, agora o esperado é zero nas duas. Confira também `failed`, `unreachable` e a existência dos seis nomes. Um inventário vazio pode terminar sem trabalho.

*Idempotência* significa chegar ao mesmo estado pretendido após reaplicar. Experimente criar uma diferença deliberada na **prévia**.

```bash
# A
export D="$PWD/.estado/${LAB:?defina a bancada principal}"
printf 'rascunho\n' > "$D/instalado/app01/no.novo"
mv "$D/instalado/app01/no.novo" "$D/instalado/app01/no"
bash ops/configurar
```

Na primeira aplicação apenas app01 deve exigir cópia. Na segunda, nenhuma. Um arquivo extra sem equivalente na origem pode permanecer, pois copiar não limpa o diretório. É por isso que comparamos também as árvores. Usar `--check` no lugar de aplicar ajuda a prever mudanças, mas comandos podem ser pulados nesse modo. Na prova com `--limit app01 --check` a verificação final foi pulada. Nunca troque o teste de leitura real por essa previsão.

## Levar a configuração a um convidado novo

Esta primeira instalação pressupõe o perfil padrão inicial do capítulo 3 em um conjunto separado, antes de qualquer promoção. O pacote aponta para db01 (.31). No R de db01 rode `docker compose exec -T banco psql -X -U postgres -d tarefas -c 'SELECT pg_is_in_recovery(), current_setting($$transaction_read_only$$)'`. Exija `f` e `off` e confirme no inventário que db01 é o único escritor autorizado. Se db02 foi promovido, preserve aquele conjunto. Não reutilize este pacote nele. A prontidão por leitura também pode passar em um seguidor.

Em H, escolha um app01 **novo**, isolado, já preparado conforme os capítulos 2 e 3, com o diretório do usuário, o pacote app01 e as imagens carregadas. Não sobrescreva uma máquina que já possui dados ou anel de chaves.

```bash
# H
scp -i ~/.ssh/travessa -pr ansible oficina@10.77.40.21:travessa/
```

```bash
# V, app01
NO=app01
hostname -s
cat "$NO/no"
ip -br address
```

Exija o nome app01 nas duas primeiras respostas e o IP .21 na rede isolada. O nome do domínio libvirt no host pode ter o prefixo `travessa-`. O nome **dentro** da VM aqui é app01. Se houver diferença, pare. A identidade escrita no pacote não prova que você abriu a sessão certa.

```bash
# V, app01
sudo install -d -m 700 /srv/previa-travessa
sudo docker run --rm --network none -v "$PWD/ansible:/obra:ro" \
  -v "$PWD/$NO:/origem/$NO:ro" -v /srv/previa-travessa:/destino \
  travessa-maquinas-controle:v1 -i inventario.ini --limit "$NO" aplicar.yml
sudo diff -qr "$NO" "/srv/previa-travessa/$NO"
```

Repita a aplicação e confira zero mudanças. Só o pacote daquele nó ficou acessível. Na **primeira** instalação, com `/srv/travessa` privado e vazio, em V use `sudo cp -a /srv/previa-travessa/app01/. /srv/travessa/` em lugar da cópia manual do capítulo 3. Confira o proprietário e siga a criação do anel e a subida de API e web. Essa fronteira deixa à vista o que faltaria num provisionamento integral. Rede, verificação inicial do host, instalação de Docker, restauração do banco e decisão sobre quem pode gravar continuam fora do playbook.

## Plantão sem consultar o gabarito

Volte a A. Não abra o script do incidente nem leia a seção seguinte por enquanto. Garanta que não há outro gerador fazendo gravações. Anote o horário UTC, o número de tarefas, o estado dos destinos e uma amostra de leitura. Exija a mensagem `Incidente pronto para investigar` e a última hora UTC do bloco antes de começar a contar seu tempo de resposta.

```bash
(
  set -euo pipefail
  : "${LAB:?defina a bancada principal}"
  # A, oficina
  date -u
  ./m lab sql db02 -c 'SELECT count(*) FROM patio.itens'
  ./m lab estado
  ./m lab http / -f -o /dev/null -w '%{http_code}\n'
  bash ops/incidente iniciar
  date -u
)
```

**Chamado.** Quem entra na oficina não consegue abrir a lista. Há trabalho já confirmado e a equipe quer saber se deve digitá-lo de novo.

Entregue uma medida de impacto, duas hipóteses concorrentes, a observação que permite descartar uma delas e a intervenção de menor alcance que você tentaria. Não altere o banco. Não peça ao usuário para reenviar. Separe em `registro.md` os horários do primeiro sintoma, da primeira resposta útil e da redundância restaurada. Se a preparação não indicar que o incidente está pronto, investigue as precondições primeiro.

## Investigação e recuperação

Comece como cliente, fora do caminho administrativo. Evite `-f` na primeira chamada para inspecionar uma resposta de erro.

```bash
# A
./m lab http / -i
./m lab http /api/itens -i
./m lab estado
./m lab dc logs --tail 8 web02 lb01
```

Na prova a página devolveu 503. A API ainda entregava a tarefa de Bia. Essa segunda resposta exige ler a lista. Ela reduz a plausibilidade de uma pane total do banco. Não prova que a próxima escrita vai funcionar. As duas chamadas chegaram por TLS à mesma entrada. Uma falha geral no certificado tampouco explica a diferença.

Leia os pares de grupo e servidor. Na web, app01 saiu da rotação por decisão administrativa e app02 falhou na sonda. Na API, app01 atendia e app02 estava em drenagem. Drenar o destino da API no HAProxy não desliga o processo a que o Node local se conecta diretamente. Teste esse salto e leia apenas as duas variáveis públicas de roteamento.

```bash
# A
docker exec -i "travessa-${LAB:?defina a bancada principal}-cliente-1" curl -fsS http://127.0.0.1:8082/api/pronta
docker exec -i "travessa-${LAB:?defina a bancada principal}-cliente-1" curl -fsS http://127.0.0.1:8082/api/itens
docker exec -i "travessa-${LAB:?defina a bancada principal}-web02-1" node -e 'console.log(process.env.APP,process.env.API_INTERNA)'
```

### Quando começar a contar

Durante a troca, a porta de web02 pode ficar fechada por um instante. A entrada pode devolver 503 mesmo se, logo em seguida, a página funcionar. Se você parar no primeiro 503, como saberá se viu a pane ou só a partida do processo?

Em outra janela A, volte à raiz do projeto e selecione a mesma bancada. Comece esta amostragem enquanto a falha persiste. Na primeira janela, só depois de decidir como intervir, execute a recuperação. Interrompa a amostragem com Ctrl+C quando os quatro destinos estiverem de volta.

```bash
export LAB=oficina
while true; do
  date -u +%FT%T.%3NZ
  if ./m lab pagina; then
    echo 'HTML útil'
  else
    echo 'Sem leitura útil'
  fi
  ./m lab estado
  date -u +%FT%T.%3NZ
  sleep 1
done
```

Anote o primeiro intervalo com HTML útil e o primeiro com as linhas de API e web dos dois nós em UP. O segundo pode vir depois do primeiro. O intervalo inclui a duração das consultas. O relógio após `recuperar` sozinho dá apenas um limite superior para a volta do serviço.

O roteiro exige três observações juntas. O Node já responde diretamente com a página `Lista indisponível`, a sonda já retirou web02 da rotação (`DOWN`) e a entrada continua devolvendo 503. Teste com `docker exec -i "travessa-${LAB:?defina a bancada principal}-cliente-1" curl -s http://127.0.0.1:3002/`. Aqui interessa o corpo da resposta, inclusive quando o código indica erro. Volte à entrada e compare as duas páginas. Quem escreveu cada uma? A página que cita a lista vem do Node. A recusa de encaminhar a chamada sem destino disponível vem do HAProxy.

O processo web02 esperava `catalogo` e recebeu `tarefas`. A guarda de `web/src/routes/index.tsx` interrompe a renderização se a identidade da lista divergir. Desabilitar a guarda exibiria conteúdo de um destino que o programa não reconhece. O arquivo temporário `desvio.yaml` em `.estado/oficina` explica a origem. A configuração habitual do Compose contém o valor correto. A divergência derrubou a única web em rotação.

```bash
# A
(
  : "${LAB:?defina a bancada principal}"
  bash ops/incidente recuperar
)
```

Antes de qualquer outro comando, confira a saída com `echo "$?"`. Exija código zero e a mensagem `HTML, quantidade e recibos conferidos`. Se faltar um dos dois, preserve o inventário anterior e, se já existir, o posterior e investigue o primeiro erro. Uma leitura pública posterior sozinha não confirma a recuperação. Depois do sucesso, faça a conferência independente.

```bash
(
  set -euo pipefail
  : "${LAB:?defina a bancada principal}"
  date -u
  ./m lab estado
  ./m lab pagina
  ./m lab sql db02 -c 'SELECT count(*) FROM patio.itens'
  ./m lab sql retorno -c 'SELECT pg_is_in_recovery(),count(*) FROM patio.itens'
)
```

O procedimento devolve a primeira bancada à rotação antes de recriar apenas web02 com o arquivo original. Aguarda as sondas, verifica o HTML da entrada e o de cada servidor diretamente nas portas 3001 e 3002, compara o inventário anterior, linha por linha, e procura recibos órfãos ou com nome ou categoria divergente. O inventário registra o número, o nome, a categoria, o SHA-256 do anexo quando existe e os dados do recibo em ordem estável. Mantenha a bancada sem outras escritas entre as duas leituras. Uma inclusão legítima também alteraria o resultado. Assim, trocar um anexo por outro do mesmo tamanho altera o inventário. Na aula 7, a comparação dos bytes também verifica o caminho de download nas duas APIs. Verifique se o seguidor já alcançou o primário como no capítulo 8. Quantidades iguais sozinhas não detectariam a substituição de uma tarefa por outra. Guarde também o resultado da comparação de recibos do capítulo 9. Uma leitura pública pode passar por app01 enquanto app02 ainda entrega uma lista incompleta. Por isso cada porta precisa mostrar a tarefa e o rodapé do seu nó com a revisão configurada.

### Relatório desta reprodução

| Campo | Evidência e decisão |
| --- | --- |
| Impacto | A listagem via página falhou. A leitura pela API permaneceu disponível. Não medimos a escrita durante a janela. |
| Condição anterior | Uma bancada podia atender a página enquanto a outra estivesse drenada. |
| Causa e amplificador | A identidade esperada pela web divergiu da API. A drenagem simultânea retirou a alternativa saudável. |
| Recuperação | Reabrir o caminho conhecido, corrigir a configuração e exigir duas sondas saudáveis por bancada. |
| Integridade | HTML, contagem e relação entre recibo e tarefa conferidos no ensaio. Nenhuma reentrada solicitada. |
| Lacuna | O verificador automático não mediu a duração percebida por uma pessoa. Anexe os tempos da sua execução. |
| Prevenção | Quem mantém o deploy deve testar a identidade e o conteúdo do HTML antes de drenar o último destino. Repetir a injeção na próxima revisão. |

Acrescente `configurar|incidente|roteiro) exec bash "ops/$acao" "$@" ;;` ao caderno, atualize a ajuda e compare com `m`. O atalho para reconstruir tudo é `./m roteiro 12 planejada`, sempre com um nome **novo**. Para parar o laboratório atual, confira em A `./m lab dc ps` antes de executar `./m lab parar`. Os volumes desse projeto serão removidos. O diretório privado permanece. Use o procedimento de descarte do capítulo 1.

## A decisão que leva de volta à primeira VPS

Bia propõe comprar outro servidor. Antes de responder, compare três ocorrências da mesma oficina.

**Na segunda, o site saiu do ar durante cinco minutos para atualizar o Ubuntu.** Outra API no mesmo host também reiniciaria. Se a janela é aceitável, avise os usuários, prove a recuperação e guarde o tempo. Se não é, o próximo teste precisa isolar máquinas e encaminhar pedidos enquanto uma delas está fora. Identifique também onde estão os dados e a entrada. Replicar só o processo deixaria as outras interrupções intactas.

**Na terça, a API ficou lenta sempre que a exportação começou.** Mudar o horário alterou junto o horário do problema. Separe os recursos disputados e repita a medição. Duas APIs lendo o mesmo armazenamento lento podem aumentar a fila. O resultado pode justificar outro disco, outra política de cópia ou um banco gerenciado antes de justificar outro servidor de aplicação.

**Na quarta, uma pessoa mostrou uma confirmação que a equipe não encontra.** Reúna a hora, a chave da intenção, o recibo e a identificação do escritor naquele momento. Preserve o histórico anterior à troca. Nenhuma compra de capacidade responde se é necessário refazer a operação.

Entregue uma ficha curta ao próximo plantão. Preencha a primeira linha com fatos que outro operador consegue repetir.

| Campo | Exemplo de preenchimento |
| --- | --- |
| Sintoma e alcance | A página abre, mas a consulta pública de prontidão recebeu 503 |
| Evidência e hipótese | As APIs responderam internamente. Verificar estados administrativos dos destinos antes de alterar processos |
| Ação limitada | Se não houver manutenção em curso e a versão for a esperada, devolver um destino saudável e observar |
| Prova de recuperação | Confirmar identidade, página e capacidade de registrar e consultar uma única tarefa de teste autorizada |
| Risco restante | Os dois caminhos ainda dependem de um único escritor e do host do laboratório |

Esse exemplo recupera a falha que você produziu no capítulo 4. O incidente deste capítulo exige outra ficha. Se a proposta de solução é a mesma para qualquer 503, falta registrar qual caminho estava de fato quebrado.

## Versões e fontes

Ansible Core 2.20.2 em Python 3.13. Dois passes e verificação de conteúdo locais. A aplicação no convidado é um roteiro de campo. Consulta em 18/12/2026. [playbooks](https://docs.ansible.com/projects/ansible/latest/playbook_guide/playbooks_intro.html) · [modo de verificação](https://docs.ansible.com/projects/ansible/latest/playbook_guide/playbooks_checkmode.html) · [cópia](https://docs.ansible.com/projects/ansible/latest/collections/ansible/builtin/copy_module.html) · [relato de incidente](https://sre.google/sre-book/postmortem-culture/) · [KVM 2](https://www.hostinger.com/br/servidor-vps).

## Sua vez

Uma pessoa mantém a oficina em uma única VPS Hostinger KVM 2. Consegue tolerar uma janela curta de publicação. Não aceita perder um dia de trabalho. Escreva a primeira decisão de investimento e uma evidência que a faria mudar. Desenhe o percurso de uma leitura e de uma gravação. Risque uma caixa por vez, inclusive o disco e o servidor físico.

### Depois da tentativa

Para essa tolerância, eu começaria cronometrando uma restauração em ambiente separado e conferindo a idade do registro mais recente que consigo recuperar. Uma cópia diária atrasada já pode violar a perda tolerada. Aumentar a frequência, guardar cópia fora da máquina e investigar arquivamento contínuo de WAL passam à frente de um segundo frontend. Inclua no custo quem recebe o alerta e quem verifica se a cópia voltou.

| Situação na única KVM 2 | Decisão | O que medir e que custo aceitar |
| --- | --- | --- |
| Hoje, antes de crescer | Uma implantação simples, TLS, sonda que lê, limites, backup externo testado e retorno da versão | Janela de parada, idade e tempo da restauração, disco livre, responsáveis e custo de armazenamento |
| CPU ou memória saturam sob carga representativa | Corrigir a consulta ou o trabalho caro, depois considerar mais recursos na mesma máquina | Repetir a carga e comparar cauda e fila. Escalar verticalmente mantém um único domínio de falha. |
| A aplicação esgota CPU e o banco tem folga | Testar duas aplicações em máquinas independentes com entrada comum e estado compartilhável | Medir capacidade com uma só restante. Orçar entrada, certificados, duas atualizações e conexões extras. |
| Banco e aplicação disputam disco ou memória | Ensaiar banco separado antes de contratar outro servidor | Comparar espera por I/O e custo do novo salto. Prever rede privada, proteção em trânsito, backups e plantão próprios. |
| Falha de uma máquina excede a janela tolerada | Ensaiar recuperação em outro domínio e negociar objetivos explícitos | Incluir entrada, dados, provedor e credenciais no mapa. Dois processos no mesmo Linux caem juntos. |
| Ainda sem metas e sem operação ensaiada | Deixar promoção manual, VRRP e partições neste laboratório | Um endereço público transferível depende do provedor. Orquestração e microsserviços acrescentam outras decisões. |

A peça que Bia encomendou cabe em uma linha. O trabalho da infraestrutura é poder dizer se aquela linha existe, de onde veio a confirmação e quem tem o direito de alterá-la quando uma máquina falta.

[Baixar todos os arquivos do Travessa](arquivos/travessa.tar.gz) · [Voltar ao sumário](Sum%C3%A1rio.md)
