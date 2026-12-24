# 7. O dia em que o disco sumiu

A última cópia aparece como concluída às 02h19. Às 17h o disco deixa de responder. A pergunta da oficina é se a jarra cadastrada às 10h voltou. O horário verde no painel é insuficiente para responder.

## Transforme a perda em dois compromissos

RPO, *recovery point objective*, é a perda tolerável de dados medida em tempo. RTO, *recovery time objective*, é o tempo aceitável para recuperar o serviço. Para a oficina vamos negociar, como exercício, até 24 horas de registros refeitos manualmente e duas horas para voltar a operar. Se uma encomenda paga não puder ser perdida, descarte essa premissa.

Uma cópia lógica iniciada às 02h15 reflete um ponto consistente do banco próximo do início da leitura. Um cadastro posterior pode ficar de fora mesmo que o envio termine depois dele. Uma execução diária usa praticamente toda a folga de 24 horas. Uma única falha estoura a meta. Adiante o alerta e aumente a frequência conforme a margem exigida. Para minutos de perda, estude cópia física de base com arquivamento contínuo de WAL, o registro das alterações, e restauração até um instante escolhido. Esse caminho exige outro ensaio e verificação de continuidade.

![Os dois bancos e a configuração seguem ao cofre. A recuperação exige a chave separada, uma máquina limpa e testes de leitura e escrita.](imagens/desenho-07.png)

Cada `pg_dump` observa seu próprio banco. A e B não formam um instante atômico comum. Aqui não há transação de negócio dividida entre as duas bases. Se uma tarefa passasse a depender de um item recém-inserido no outro banco, teríamos de coordenar uma pausa de escritas ou desenvolver reconciliação.

## Três maneiras de voltar às 10h e só uma volta às 10h12

Às 10h12 a oficina cadastrou uma jarra. Às 10h13 alguém apagou a categoria errada com acesso administrativo. Às 10h14 você descobre o problema. Evite clicar em “Restaurar” enquanto ainda não sabe o que aquele botão substituirá. Comece preservando o estado atual e a hora do erro, com fuso, e contenha novas alterações se elas tornarem a reconciliação impossível.

| Recurso que você preparou antes | O que ele permitiria neste caso | O que a oficina ainda perderia |
| --- | --- | --- |
| Imagem da VPS às 10h | Recuperar o estado capturado do disco inteiro, sujeito à consistência dos serviços | Mudanças posteriores, inclusive em Tarefas, que nem sofreu o erro |
| Exportação lógica do Catálogo às 02h15 | Montar outro banco, localizar dados e reconciliar apenas o necessário | A cópia sozinha desconhece a jarra nova |
| Cópia física anterior e sequência completa dos registros de alterações | Reproduzir em instância isolada até antes da transação indevida, depois extrair o que falta | É preciso identificar a transação ou o instante e conciliar gravações posteriores válidas |

O terceiro caminho chama-se recuperação até um ponto no tempo, ou **PITR**. WAL é o diário que o PostgreSQL grava antes de persistir as mudanças nas páginas de dados. Para usá-lo assim, guarde uma base física compatível e arquive os segmentos continuamente fora da máquina. Um trecho faltando pode interromper a reprodução antes do alvo. Um `pg_dump` e o WAL de hoje não formam essa base. No ensaio deste livro usamos a segunda linha. Se a pessoa responsável não aceita refazer as operações do dia, mude o plano **antes** de aceitar essas operações. Consulte a [recuperação contínua do PostgreSQL](https://www.postgresql.org/docs/18/continuous-archiving.html).

### Qual botão do hPanel atende à emergência?

Na [orientação da Hostinger sobre cópias e restauração](https://www.hostinger.com/support/1583232-how-to-back-up-or-restore-a-vps-at-hostinger/) conferida em 20/12/2026, a frequência automática informada é semanal, com opção diária se habilitada, além de uma captura manual, o *snapshot*. A captura manual documentada ocupa uma única posição e expira após um dia. Fazer outra substitui a anterior. Confira no painel a frequência efetiva, a data e as condições do plano. Uma captura antes de uma intervenção curta ajuda a voltar o disco inteiro. Não conte com ela na auditoria do mês que vem.

Restaurar a VPS substitui o conteúdo presente. Não ensaie o botão sobre a única máquina em uso. A experiência abaixo cria outro banco justamente para continuar comparando o velho e o novo. Se perder o acesso à conta da provedora, pode perder junto o acesso às cópias do painel. O próximo passo trata disso.

## Qual parte da jarra vai para a cópia?

Se retomou a partir de uma bancada nova, use `bash scripts/etapa 06` e exporte o nome impresso. A etapa 07 já conclui a restauração, encerra o destino e não insere o prato intermediário. Para medir a perda no exercício manual, anote `date -u` antes e depois de cada gravação e da cópia. A tabela não registra a hora dos itens.

Na bancada suspenda as escritas desde antes de `copiar` até o comando terminar. O laboratório gera a cópia e depois consulta as linhas para calcular a marca. Uma inclusão entre esses dois momentos mudaria apenas a marca e faria uma cópia íntegra parecer defeituosa. Registre a jarra antes da cópia, crie uma segunda peça só na origem depois do término e uma terceira apenas no destino restaurado. Antes de aceitar a terceira, espere encontrar a primeira sem a segunda. A pausa aqui é um acordo com quem usa a bancada. As travas do roteiro estabilizam as configurações de entrega e deixam os formulários livres.

Abra `laboratorio/testar.sh`. Ele envia bytes sintéticos para `PUT /api/itens/1/arquivo` em Catálogo, usando `application/octet-stream`. O corpo tem tamanho conhecido, entre 1 e 65.536 bytes. O dado fica em `bytea` junto da linha. Esse limite permite usar o mesmo mecanismo de consistência do banco. No caso de fotos grandes em armazenamento de objetos, seria preciso preservar as versões referenciadas e conferir cada chave e hash no mesmo exercício. Um dump com nomes de arquivos não recupera seus bytes.

```bash
# A, depois de voltar à API v1, sem outras escritas durante a comparação
docker exec "patio-${PATIO_LAB:?}-db" pg_dump -U postgres -Fc -x catalogo > ".estado/${PATIO_LAB:?}/amostra.dump"
docker exec -i "patio-${PATIO_LAB:?}-db" pg_restore --list < ".estado/${PATIO_LAB:?}/amostra.dump"
bash laboratorio/lab copiar
# Só na origem e depois do fim da cópia
docker run --rm --network container:"patio-${PATIO_LAB:?}-db" \
  -v "$PWD/.estado/${PATIO_LAB:?}/login:/login:ro" mcr.microsoft.com/dotnet/sdk:10.0.405 \
  curl -fsSi --netrc-file /login -H 'Content-Type: application/json' \
  -d '{"nome":"Prato posterior","categoria":"Barro"}' http://127.0.0.1:18082/api/itens
bash laboratorio/lab restaurar
for banco in "patio-${PATIO_LAB:?}-db" "patio-${PATIO_LAB:?}-novo-db"; do
  echo "$banco"
  docker exec "$banco" psql -X -U postgres -d catalogo \
    -c 'SELECT id,nome FROM patio.itens ORDER BY id'
done
```

Confira o 201 do prato e procure os nomes nas duas listas. A jarra está nas duas, o Prato posterior só na origem e Retorno-Catalogo só na cópia. O número do prato pode ser igual ao do retorno. São escritas em bancos que seguiram caminhos separados.

A API só mostra os 100 maiores identificadores. Depois do cadastro 101, o primeiro pode sumir da tela mesmo com a restauração intacta. A bancada confirma o registro inicial por SQL, procura o maior identificador no começo da resposta da API e o localiza no atributo `data-item` do HTML. Leia o anexo pelo endereço do item 1. Faça essas comparações sem outras escritas concorrentes. A comparação integral acontece antes de cadastrar no destino.

`-Fc` escolhe o formato de arquivo customizado do PostgreSQL. `-x` omite concessões de privilégios. `--list` confirma que o índice é legível. Ainda precisamos ler o conteúdo. Na bancada, `laboratorio/cofre` embala ambos os dumps e as configurações, executa `restic check --read-data`, simula retenção e recupera tudo em uma pasta vazia. `./m lab copiar` e `./m lab restaurar` são os atalhos. Cada operação cria sua pasta uma vez. Para repetir, comece outro laboratório.

O servidor novo inicializa em outro espaço de rede. Primeiro recriamos os papéis. `pg_dump` de um banco não inclui os papéis globais. `pg_restore --role=dono_catalogo --no-owner --no-acl` deixa a criação com o dono correto sem importar concessões antigas. `--single-transaction` reverte aquele arquivo inteiro em caso de erro. Depois `01.sql` reaplica permissões. Restaurar uma fonte desconhecida como administrador pode executar código perigoso. Só use arquivos de origem confirmada.

O teste compara o SHA-256 de duas exportações ordenadas por ID de `db/conferir.sql`. A primeira inclui as categorias, a segunda nomes, referência à categoria e bytes do anexo em hexadecimal. A ordem estável evita confundir ordem de leitura com alteração do conteúdo. A expansão do capítulo 6 acrescentou `origem` a Tarefas. O Catálogo ainda pode estar na versão anterior. Por isso a consulta também converte a linha com `to_jsonb(i)`, registra se o campo existe e lê seu valor com `->>`. Uma [chave ausente](https://www.postgresql.org/docs/18/functions-json.html) produz nulo na extração. A marca de presença separa essa situação de um valor nulo em uma coluna existente. O teste compara os dados disponíveis. Tabela vazia exige conferir a estrutura separadamente.

### A jarra voltou. Já dá para receber a próxima?

Preveja o resultado se todas as linhas voltarem mas o contador de identificadores recomeçar em 1. A consulta da jarra pode passar. A próxima gravação pode tentar ocupar justamente o número dela. A comparação anterior também passaria, pois a sequência não faz parte das linhas exportadas.

Depois de conferir os dados e as permissões, a bancada envia um cadastro novo a **cada aplicação recuperada**. Procure `Retorno-Tarefas` e `Retorno-Catalogo`. Para cada um, o programa exige 201, extrai o número e procura o mesmo par de número e nome em outra leitura. A seguir confirma que a jarra e o anexo antigos continuam disponíveis. As exportações do destino devem agora diferir das originais. Se essa divergência aparecesse antes das escritas, interromperíamos o ensaio.

Faça uma escrita adicional por conta própria. O número depende de quantas peças havia quando a cópia começou. Mantenha a bancada de origem intocada.

```bash
# A, somente na cópia com sufixo novo
docker exec "patio-${PATIO_LAB:?}-novo-db" psql -X -U postgres -d tarefas -c 'SELECT id, origem FROM patio.itens'
docker run --rm --network container:"patio-${PATIO_LAB:?}-novo-db" \
  -v "$PWD/.estado/${PATIO_LAB:?}/novo/login:/login:ro" mcr.microsoft.com/dotnet/sdk:10.0.405 \
  curl -fsSi --netrc-file /login -H 'Content-Type: application/json' \
  -d '{"nome":"Prova de retorno","categoria":"Barro"}' http://127.0.0.1:18082/api/itens
bash laboratorio/lab parar-novo
```

Espere 201 com ID novo. O roteiro já exige conteúdo dos dois HTMLs, leitura da API, anexo e recusas de acesso cruzado e DDL. Antes de acrescentarmos as escritas automáticas, em uma execução editorial a restauração levou **9 segundos**, da leitura do cofre local à conferência dos serviços e permissões. Eram dados diminutos e as imagens estavam disponíveis. Numa segunda passagem cronometrada foram 12 segundos e, em seguida, os dois apps aceitaram uma nova escrita em bancos com dois itens cada, devolvendo ID 3. O relógio do seu RTO inclui detecção, acesso, provisionamento, download, validação e troca de tráfego. O diretório local do ensaio desapareceria com o computador.

## Dê à cópia um destino independente

No servidor use um destino SFTP, transferência de arquivos sobre SSH, em outra máquina ou conta. Pode ser armazenamento cobrado. Crie um usuário restrito à pasta de backup e uma chave exclusiva. Confira a chave do host de destino por canal independente. Guarde o acesso de recuperação e a senha do repositório restic em um cofre que continue disponível sem a VPS. A senha cifra os dados. Se a perder, até uma cópia íntegra pode ser inútil.

```bash
# R, apenas no servidor, com destino já autorizado
apt install restic openssh-client
restic version
install -d -m 700 /etc/patio /root/.ssh
ssh-keygen -t ed25519 -f /root/.ssh/patio_cofre -N ''
install -m 600 infra/backup.env.example /etc/patio/backup.env
install -m 600 infra/alerta.curl.example /etc/patio/alerta.curl
```

Cadastre somente a chave pública no destino. Adicione a entrada abaixo em `/root/.ssh/config`, modo 600, com o nome verdadeiro. Registre previamente a chave verificada em `/root/.ssh/known_hosts`. Teste em R `sftp cofre` e confirme o diretório remoto. Saia com `bye`.

```text
Host cofre
    HostName backup.example.org
    User patio
    IdentityFile /root/.ssh/patio_cofre
    IdentitiesOnly yes
    StrictHostKeyChecking yes
    BatchMode yes
```

Ajuste `/etc/patio/backup.env` com o caminho SFTP e `/etc/patio/alerta.curl` para um receptor HTTPS que aceite o corpo de texto mostrado em `infra/patio-alerta.service`. Proteja a URL se contiver um token. Confirme as opções com a versão do restic instalada. Na série 0.18 da bancada o fluxo foi o seguinte para um repositório **novo**, aqui adaptado ao destino remoto.

```bash
# R, só para inicializar um cofre que ainda não existe
umask 077
read -rsp 'Senha guardada separadamente: ' CHAVE
test -n "$CHAVE" && printf '%s\n' "$CHAVE" > /etc/patio/cofre.chave
unset CHAVE
set -a
. /etc/patio/backup.env
set +a
restic init
```

`set -a` exporta a configuração para os subprocessos. Carregue somente o arquivo administrativo, sem espaços nem código de terceiros. Em recuperação, recupere a chave existente e use `restic snapshots`. Não inicialize outro cofre.

```bash
# R, após configurar o destino e o canal de alerta
install -m 644 infra/patio-* /etc/systemd/system/
systemctl daemon-reload
systemctl start patio-copia.service
systemctl status patio-copia.service --no-pager
restic snapshots --tag patio
systemctl enable --now patio-copia.timer
systemctl list-timers patio-copia.timer
```

Se o Catálogo perder a configuração, os dois bancos ainda podem responder. Onde o operador encontraria a revisão do segundo site para restaurar? Antes de enviar, o roteiro exige os dois arquivos de estado, confere a oficina de cada um e valida a configuração no Compose. Só esses dois estados acompanham os dados. As marcas de integridade incluem os dois arquivos e os dois bancos. Se faltar um estado, a tentativa termina antes da retenção e preserva a hora da última cópia concluída.

A unidade é `oneshot`, pode estar inativa após terminar com sucesso. O timer agenda 02h15 UTC e `Persistent=true` recupera uma ativação perdida. `scripts/copia` serializa cópias e disputa os mesmos arquivos de trava da entrega. Cria uma pasta temporária restrita, confere os dumps e inclui parâmetros, segredos e estados de revisão. Planeje espaço para os dois dumps em claro. O registro de sucesso `.estado/ultima-copia` só muda no final.

O script verifica estrutura e aplica `forget` por host e tag, conservando sete pontos diários, quatro semanais e seis mensais. Classes podem coincidir. Simule alterações com `--dry-run`. Remover referências não libera necessariamente os blocos. Programe `restic prune` em janela separada, com espaço e cópia independente, depois de revisar a política. Faça periodicamente `restic check --read-data` e restaure uma amostra. Ler o cofre inteiro custa tráfego. Credenciais com permissão de remover cópias também servem a um invasor que comprometa a VPS. Preserve uma segunda retenção imutável ou controlada por outra identidade.

Em uma VM de exercício, com receptor de teste, valide a entrega do aviso iniciando `systemctl start patio-alerta.service` e simule falha de uma unidade de cópia apontada para destino de teste indisponível. Confira `OnFailure` e o recebimento. Um verificador externo deve alertar se o sinal de sucesso atrasar, inclusive se a VPS inteira cair. Snapshot da provedora pode acelerar recuperação do disco, mas confira escopo, frequência, consistência e efeito de sobrescrita. Não resgate um snapshot sobre o único original antes de preservar o estado atual.

Atualize a ajuda do caderno com `lab copiar|restaurar|parar-novo`. O despacho `lab` já preserva os novos argumentos sem ganhar uma lista paralela de opções.

## Alguém que tomou a VPS consegue apagar todo o passado?

O destino SFTP sobrevive à perda do disco de origem. Se a chave da VPS puder apagar o repositório remoto, ele ainda compartilha o risco de uma invasão. E como o script guarda `.segredos` e configuração, a senha do repositório e a chave de transporte precisam de proteção independente. Faça duas perguntas separadas. Quem consegue ler o conteúdo? Quem consegue destruir a última cópia boa? Criptografia trata a primeira.

Aqui a rotina também executa `forget`. Para adotar um destino que só admite acréscimos, separe envio e retenção. Mantenha a expiração e a limpeza em um ambiente administrativo independente, com credencial própria e revisão das datas. Simule a retenção antes de aplicá-la. Confirme a compatibilidade do serviço com o restic. Tornar o destino simplesmente somente leitura quebraria a próxima cópia. Outra opção é uma segunda cópia com retenção protegida em outra conta. Teste o acesso de resgate a partir de uma máquina limpa. Veja [expiração e limpeza no restic](https://restic.readthedocs.io/en/stable/060_forget.html).

### Uma restauração que passou em todos os testes e perdeu a meta

Suponha 20 minutos para perceber a perda, 25 para provisionar a substituta, 40 para buscar os dados, 27 para restaurar e 18 para provar login, gravação e leitura externa. Deu **130 minutos** até voltar a operar. O compromisso era 120. O comando de restauração consumiu só 27. Antes de otimizar o banco, tente reduzir a detecção para cinco minutos com uma verificação externa. O total teórico cairia a 115, ainda com pouca folga. Cronometre novamente com a quantidade de dados de hoje.

No registro do ensaio guarde o identificador do ponto, a hora da última operação recuperada, a primeira ausente, o tempo por etapa, o resultado do teste do anexo e a próxima ação. Registre referências aos segredos, jamais seus valores. Se o relógio começou quando o administrador abriu o terminal, a parte mais dolorosa ficou fora da conta.

## Fontes e versões

Consulta em 18/12/2026. PostgreSQL 18.7 e restic 0.18.0 na bancada. [pg_dump](https://www.postgresql.org/docs/18/app-pgdump.html), [pg_restore](https://www.postgresql.org/docs/18/app-pgrestore.html), [cópia](https://restic.readthedocs.io/en/stable/040_backup.html), [verificação](https://restic.readthedocs.io/en/stable/045_working_with_repos.html), [retenção](https://restic.readthedocs.io/en/stable/060_forget.html), [restauração](https://restic.readthedocs.io/en/stable/050_restore.html), [timer](https://www.freedesktop.org/software/systemd/man/latest/systemd.timer.html) e [recuperação da Hostinger](https://www.hostinger.com/support/1583232-how-to-back-up-or-restore-a-vps-at-hostinger/). SFTP, systemd e webhook reais dependem do seu ambiente.

## Duas provas com a mesma jarra

Na cópia de teste, a foto voltou inteira. A equipe consegue ler tarefas, mas o primeiro cadastro novo devolve erro. Você apontaria a sequência como culpada? Escolha um controle que permita separar falta de permissão e colisão de número.

**Resposta comentada.** Procure o erro da operação no banco de teste. Uma recusa de privilégio e uma violação de unicidade pedem correções diferentes. Confira o papel usado pela aplicação e a restrição citada. Uma gravação bem-sucedida como administrador não prova que o programa consegue cadastrar. Repita pelo mesmo endereço e releia o novo item antes de liberar o acesso.

## Sua vez

Registre o horário de um item criado antes da cópia e de outro gravado só depois. Na cópia limpa, preveja qual deve existir. Cronometre desde a decisão de recuperar até validar uma gravação. O capítulo 10 refaz também o sistema.

### Depois da tentativa

A primeira peça e o anexo precisam voltar, a segunda exige reconciliação. Uma senha errada, um novo ID que colide ou uma leitura entre bancos reprova o exercício. Registre separadamente a idade do último dado recuperado e quanto demorou para voltar a servir.

[Baixar os exemplos do Pátio](arquivos/patio.tar.gz) · [Voltar ao sumário](Sum%C3%A1rio.md)
