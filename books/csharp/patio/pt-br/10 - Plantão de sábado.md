# 10. Plantão de sábado

Sábado, começo do expediente. A página de Tarefas parou logo depois de uma entrega. A pessoa do balcão precisa registrar outra peça agora. Você pode interromper as publicações por alguns minutos. Não pode perder essa venda por ter reiniciado a máquina errada.

## Primeiro plantão, contenha o dano

Reserve dois terminais em A, na mesma pasta da bancada, sem dados reais. Em ambos, repita `export PATIO_LAB=estudo` ou a exportação com o nome que escolheu. Confirme com `printenv PATIO_LAB`. Para uma execução nova, `bash scripts/etapa 09` prepara a bancada saudável e imprime a linha de exportação. Se usou `bash scripts/etapa 10`, a pane já está ativa. Vá direto a **Diagnóstico da pane ativa**.

### Navegação opcional antes da pane

O cliente de navegador é opcional. A imagem contém o Chromium e o script `laboratorio/navegador.mjs`. O teste preenche o formulário e exige 201 e a linha visível após recarregar. Portanto grava itens de verdade na bancada. Registre os totais antes e depois.

```bash
# A, só com a bancada saudável
docker build -t "patio-${PATIO_LAB:?}-navegador":local laboratorio
docker run --init --rm --network container:"patio-${PATIO_LAB:?}-db" \
  -v "$PWD/.estado/${PATIO_LAB:?}/chave:/lab/chave:ro" "patio-${PATIO_LAB:?}-navegador":local
```

### Injete uma vez na bancada saudável

Anote a identidade do contêiner do Catálogo para comparar depois. Se você veio do capítulo 4 apenas para conferir o formulário, volte para lá agora.

```bash
# A, com ou sem navegador
docker inspect -f '{{.Id}}' "patio-${PATIO_LAB:?}-catalogo"
./m lab sql -d catalogo -c 'SELECT id,nome FROM patio.itens ORDER BY id'
date -u
bash laboratorio/lab quebrar
```

O último comando injeta a falha, solicita a sonda e registra um vaso no outro site. `./m lab quebrar` é a mesma injeção, não a repita. Se estiver em dupla, peça à outra pessoa que execute só essa linha e deixe o restante do diagnóstico com você. Sem Chromium, compare os status pelos comandos de curl abaixo.

```bash
# A, só se construiu o cliente
bash laboratorio/navegador falha
```

No modo `falha` o navegador espera erro em Tarefas e usa o formulário do Catálogo. Em nossa execução, a primeira página devolveu 500 e o outro site aceitou uma criação com o prefixo “Caneca âmbar”. Cada execução acrescenta um identificador novo e procura uma ocorrência na página e na leitura da API. Registre primeiro o que o usuário percebe. Depois meça em qual salto a lista falhou.

### Diagnóstico da pane ativa

Se recebeu a bancada já em pane, use a exportação impressa pela etapa 10. Anote agora o identificador do Catálogo com `docker inspect -f '{{.Id}}' "patio-${PATIO_LAB:?}-catalogo"`. Essa comparação cobre somente o intervalo do reparo. Não injete a pane de novo.

```bash
# A
docker run --rm --network container:"patio-${PATIO_LAB:?}-db" \
  -v "$PWD/.estado/${PATIO_LAB:?}/login:/login:ro" mcr.microsoft.com/dotnet/sdk:10.0.405 \
  curl --netrc-file /login -sS -o /dev/null -w '%{http_code}\n' http://127.0.0.1:18081/
docker run --rm --network container:"patio-${PATIO_LAB:?}-db" mcr.microsoft.com/dotnet/sdk:10.0.405 \
  curl -si http://127.0.0.1:18081/api/pronta http://127.0.0.1:18082/api/pronta
docker logs --since 5m --tail 20 "patio-${PATIO_LAB:?}-porta"
docker logs --since 5m --tail 20 "patio-${PATIO_LAB:?}-web-tarefas"
docker ps --filter "label=tucanuvem.patio=${PATIO_LAB:?}"
```

O Caddy devolve 502 para a prontidão de Tarefas. A resposta da outra API deve trazer `catalogo`. O proxy está acessível. A falha de HTML ainda admite duas hipóteses, a web não iniciou ou iniciou e falhou ao carregar a lista. Leia o log de destino recusado e compare com o teste **dentro da própria API**.

```bash
# A
docker exec "patio-${PATIO_LAB:?}-tarefas" dotnet Patio.dll saude
echo "$?"
docker inspect -f '{{range .Config.Env}}{{println .}}{{end}}' "patio-${PATIO_LAB:?}-tarefas" | grep '^PORTA='
docker run --rm --network container:"patio-${PATIO_LAB:?}-db" mcr.microsoft.com/dotnet/sdk:10.0.405 \
  curl -si http://127.0.0.1:8099/api/pronta
```

![O Caddy procura Tarefas em 8081 e a API responde em 8099. O Catálogo continua disponível em 18082.](imagens/desenho-10.png)

A publicação defeituosa mudou a porta da API para 8099. Seu teste interno consulta a porta configurada no próprio processo. Passa mesmo quando todos os consumidores continuam na 8081. O Caddy falha ao conectar diretamente. O Node recebe a página, tenta carregar dados na porta antiga e falha durante o SSR. São dois códigos de erro e uma causa. Um diagnóstico restrito ao estado do contêiner concluiria que está tudo bem.

## Volte pelo menor caminho

```bash
# A
bash laboratorio/lab recuperar
./m lab testar
docker inspect -f '{{.Id}}' "patio-${PATIO_LAB:?}-catalogo"
./m lab sql -d catalogo -c 'SELECT id,nome FROM patio.itens ORDER BY id'
date -u
```

Agora confirme uma nova escrita em **cada** aplicação. Se preparou o cliente, use `bash laboratorio/navegador` e confira as duas linhas de sucesso. Sem Chromium, escolha esta prova da API e do HTML.

```bash
# A, alternativa sem o navegador
docker run --rm --network "container:patio-${PATIO_LAB:?}-db" \
  -v "$PWD/.estado/${PATIO_LAB:?}:/lab:ro" -v "$PWD/laboratorio:/prova:ro" \
  mcr.microsoft.com/dotnet/sdk:10.0.405 bash /prova/testar.sh retorno
```

A alternativa sem navegador cria `Retorno-Tarefas` e `Retorno-Catalogo`. Para cada nome exige 201, procura o identificador devolvido na lista e exige esse mesmo ID junto ao nome em um único item do HTML. Um cadastro antigo de mesmo nome não basta. Só o navegador exercita o envio pelo formulário. Anote os dois resultados antes de encerrar o plantão.

`./m lab recuperar` recria só a API de Tarefas na porta contratada. `quebrar` guarda a imagem em uso antes de trocar a porta. Se a pane começar na v2, a recuperação deve conservar a v2. O teste compara o identificador da imagem, pois o contêiner muda ao ser recriado. Compare o identificador da API vizinha com o inicial e procure o par de número e nome `Vaso-…` que a sonda registrou durante a falha. Ela exige 201 e relê o par enquanto Tarefas ainda responde 502. Depois do reparo consulta por SQL o identificador anotado e compara o nome. Mesmo que mais cem cadastros tenham tirado esse vaso da lista, a consulta ainda pode encontrá-lo. Encontrar o vaso de um plantão anterior não serve como prova. O roteiro abre um comprovante vazio antes da injeção e só grava o par depois da leitura. Se o comprovante faltar, a API volta primeiro e a conferência termina com erro. Registre a lacuna antes de repetir o ensaio. Verifique a criação em ambas e o anexo da jarra. Um 200 com HTML de erro ou dados de outro aplicativo reprovaria a recuperação. Registre o intervalo entre o primeiro sintoma confirmado e a volta verificada. Se o seu navegador retomou antes da última verificação, registre os dois momentos.

### Relato curto do ensaio editorial

| Campo | Registro |
| --- | --- |
| Impacto | Tarefas sem página funcional e sem prontidão externa. Catálogo aceitou inclusões. |
| Evidência | Chromium a 390 px recebeu 500. A sonda via Caddy recebeu 502. A sonda interna aceitou a nova porta. |
| Causa | Configuração da API mudou sem atualizar o endereço em dois consumidores. |
| Resposta | Recriação isolada na porta anterior, leitura do registro e do anexo e novas gravações pelos formulários. |
| O que faltou medir | A duração percebida por um usuário real. Os tempos da reconstrução do banco são outro exercício. |
| Prevenção | Responsável pela entrega deve testar a sonda pela entrada e o SSR antes de aceitar cada revisão. |

Um relato útil descreve as condições que permitiram o erro passar. Acrescente a sua linha do tempo UTC e uma data para repetir o teste. “Prestar mais atenção” não define uma verificação executável.

## Segundo plantão, o servidor desapareceu

Para praticar em uma VM separada, use desde o início uma cópia de estudo com dados fictícios e conta web descartável. Restaurar o diretório de segredos restaura também a conta. Trocar os nomes dos sites não troca essa conta. Na recuperação real, valide o HTTPS antes de qualquer uso autenticado. Releia no capítulo 6 como preparar o anexo de teste antes da cópia.

Agora trate o servidor original como indisponível. O exercício precisa de uma **segunda VM vazia**, com nome e endereço distintos e envio de mensagens reais bloqueado. Se só tiver a bancada, execute a recuperação isolada do capítulo 7 e deixe marcada a lacuna de rede, acesso e reconstrução do sistema. Não aponte DNS para o ensaio.

1. Comece o relógio e registre o último horário de escrita conhecido. Confirme que o antigo não poderá reaparecer aceitando escritas concorrentes. Se a perda envolver possível invasão, preserve evidências e planeje trocar credenciais. Não restaure cegamente executáveis de um servidor comprometido.
2. Repita a instalação, identidade SSH e proteção dos capítulos 1 a 3 até ter Docker e `/srv/patio` **sem iniciar banco**. Recupere do repositório confiável a revisão da infraestrutura correspondente à cópia, com seu `m`, scripts e SQL. Use pacote verificado como alternativa. Não rode `scripts/preparar` para gerar senhas novas.
3. Recupere por canal independente o acesso SFTP, autenticidade do cofre e a chave de recuperação. Instale restic e configure os arquivos administrativos como no capítulo 7. Preserve o repositório remoto. Escolha pelo ID o último ponto íntegro anterior à perda.

```bash
# R, somente na VM nova, com /etc/patio/backup.env restaurado
umask 077
set -a
. /etc/patio/backup.env
set +a
restic snapshots --host patio --tag patio
read -rp 'ID verificado da cópia: ' PONTO
destino=$(mktemp -d /var/tmp/retorno.XXXXXXXX)
restic restore "$PONTO" --target "$destino"
find "$destino" -type f -name SHA256SUMS
```

O roteiro atualizado confere as marcas dos dois estados e dos dois bancos. Se o ponto foi criado com a versão antiga, as marcas cobrem apenas os bancos. Antes de prosseguir, confira cada revisão e o campo `APP` de ambos os estados com o inventário externo da entrega.

O diretório que contém `SHA256SUMS` é a origem para o próximo bloco. Examine nomes, integridade e correspondência com o inventário. Os arquivos `tarefas.env` e `catalogo.env` foram copiados para a raiz da cópia. Eles voltam para `.estado`. Separe a configuração de teste da de produção **antes** de iniciar a entrada.

```bash
# R, apenas na máquina nova sem .estado, .segredos ou volume de dados anterior
read -rp 'Diretório absoluto que contém SHA256SUMS: ' D
(cd "$D" && sha256sum -c SHA256SUMS)
install -d -m 700 .estado
install -m 600 "$D/.env" .env
cp -a "$D/.segredos" ./
install -m 600 "$D/tarefas.env" "$D/catalogo.env" .estado/
nano .env
docker compose config -q
docker compose up -d --wait db
bash scripts/restaurar --destino-novo "$D"
```

Use os nomes privados do capítulo 4 no ensaio. Mantenha as redes coerentes com os IPs de proxy. O script confere os hashes e recusa a presença de qualquer um dos bancos. Se houver falha parcial, preserve o diagnóstico e recomece em outro destino vazio. Os dois dumps são transações separadas. Subir as APIs sobre uma restauração parcial confundiria as provas.

4. Restabeleça a identidade de leitura do registro ou carregue os arquivos das imagens v1 guardados fora do disco. Confira digests e arquitetura. Se o estado apontar para etiquetas locais sem o arquivo correspondente, reconstrua a partir do commit preservado e repita a validação. A cópia do banco sozinha não contém as imagens.
5. Em R execute `./m app tarefas up -d --wait`, `./m app catalogo up -d --wait` e `./m base up -d porta`. Nas páginas privadas confira registros esperados, anexo e inclusão com novo ID. Use em R `bash scripts/permissoes` para exigir as duas recusas por identidade nessa VM isolada. Compare uma amostra com o inventário de antes da perda. Não abra o tráfego real no ensaio.
6. Em uma recuperação real, mantenha o antigo impedido de escrever, prepare os nomes públicos, valide rotas e certificados e só então libere o uso. Emita novamente se o volume de certificados se perdeu, considerando os limites e a validação ACME. Confira de fora após a troca de A e AAAA. Reponha monitoramento, automação e cópia com nova validação. Cancele o acesso do servidor perdido ao cofre e ao registro quando aplicável.

Pare o relógio quando puder atender e gravar com segurança. Registre separadamente a demora até o DNS convergir para os clientes. A pasta temporária contém segredos decifrados. Restrinja o acesso e descarte a VM de exercício após registrar evidências sem dados sensíveis. Nunca misture esses registros de teste ao banco original.

Complete a ajuda do caderno com `lab quebrar|recuperar`. Compare `./caderno/m help` com `./m help`. Os verbos livres do SDK e do npm estão explicados no README do pacote. O cliente de navegador é independente dos dois.

## Terceiro plantão, uma chave que ninguém reconhece

Na segunda-feira os sites respondem. O inventário mostra uma chave nova em `authorized_keys` e não há mudança aprovada. Uma invasão ainda é uma hipótese, mas a prioridade mudou. Publicar outra imagem resolveria um defeito da aplicação. Quem controla o host pode recolocar a chave, alterar registros e ler os segredos da próxima entrega.

1. De um dispositivo confiável confira se houve intervenção autorizada. Registre hora UTC, conta, impressão **pública**, máquinas afetadas e alterações no painel e no DNS. Se a conta da provedora também estiver em dúvida, use o processo de recuperação por canal independente.
2. Proteja o controle da conta e o resgate. Contenha o tráfego na camada confiável da provedora, pause automações e preserve evidências sob acesso restrito. Restrição só de entrada não impede saída de dados por uma conexão já aberta. Não destrua a máquina nem a última cópia limpa para “voltar logo”.
3. Invalide acessos expostos pelo lado confiável. Inclua sessões, chaves de entrega, registro de imagens, banco, credenciais de backup e tokens de DNS que a máquina conseguia ler. Uma chave pública em disco não prova vazamento da privada pessoal. Avalie onde cada segredo viveu. Não instale os novos segredos no host suspeito.
4. Reconstrua em ambiente limpo com imagens verificadas, contas mínimas e chaves novas. Escolha uma cópia de antes da primeira alteração suspeita. Examine também scripts e arquivos de configuração recuperados antes de executá-los como root. Separe o que deve ser reconciliado depois desse ponto.
5. Antes de mudar o DNS, prove de novo os limites do capítulo 2 e as rotas do capítulo 4. Confira que a credencial antiga já não funciona, registre o intervalo possivelmente afetado e acione os responsáveis pelos dados. Preserve os registros necessários para investigar o acesso.

Compare o procedimento com as orientações de [resposta a incidentes do NIST](https://csrc.nist.gov/Projects/incident-response) e de [preservação de evidências e reconstrução do ACSC](https://www.cyber.gov.au/ism/latest/guidelines-for-cyber-security-incidents), consultadas em 20/12/2026.

Em uma simulação de mesa entregue ao colega apenas três fatos, uma chave desconhecida, uma cópia íntegra de ontem e um token do registro ainda válido. Peça a ordem de recuperação. Se ele escolher enviar a nova senha à máquina antiga, pergunte quem mais pode lê-la. Se escolher restaurar ontem sem investigar a data inicial, pergunte quando a chave apareceu pela primeira vez.

## Fontes e versões

Consulta em 18/12/2026. Docker Engine 29.10.2, Playwright 1.66.0, PostgreSQL 18.7 e restic 0.18.0. [Compose up](https://docs.docker.com/reference/cli/docker/compose/up/), [cópia lógica](https://www.postgresql.org/docs/18/backup-dump.html), [restic restore](https://restic.readthedocs.io/en/stable/050_restore.html) e [relatos de incidentes no livro SRE](https://sre.google/sre-book/postmortem-culture/). A perda integral de uma VM e a virada de DNS permanecem procedimentos assistidos.

## Sua vez

Entregue a outra pessoa apenas o inventário sem segredos, o repositório e a localização dos meios autorizados de recuperação. Peça que identifique onde a operação pararia se faltasse uma das chaves. Na bancada, encerre com `./m lab parar` em A quando não precisar mais dos dados.

### Depois da tentativa

A primeira prova exige B funcionando durante a falha de A e ambas as interfaces após o recuo. A segunda exige destino limpo, dados, anexo, privilégios e escrita com sequência correta. Registre RPO e RTO observados ou a etapa exata que ainda impede medi-los. Uma futura pessoa de plantão precisa saber o que foi realmente ensaiado.

[Baixar os exemplos do Pátio](arquivos/patio.tar.gz) · [Voltar ao sumário](Sum%C3%A1rio.md)
