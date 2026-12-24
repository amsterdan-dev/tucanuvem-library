# 6. Publicar só a lista de tarefas

A revisão da API de Tarefas já foi aprovada. Você tem dez minutos até a oficina voltar do almoço. Qual imagem está no catálogo? Se essa pergunta só puder ser respondida procurando a última execução do pipeline, ainda falta uma peça na entrega.

## Primeiro separe construção e execução

Em `api/Dockerfile` o SDK restaura o grafo fixado por `packages.lock.json` com `--locked-mode`, compila em Release e publica em `/saida`. O segundo `FROM` começa outra imagem, com o runtime ASP.NET. Só a saída passa de uma etapa à outra. Esse é o sentido de *multi-stage*. `USER $APP_UID` deixa o processo sem privilégios administrativos. Em `web/Dockerfile`, `npm ci` exige coerência entre o manifesto e `package-lock.json`. Vite e Nitro produzem `.output`. No estágio final o usuário `node` inicia o servidor.

Copiar os manifestos primeiro permite reutilizar a instalação quando só o código mudou. `.dockerignore` reduz o que entra no contexto de construção. Os arquivos de dependências fixam o grafo, mas uma etiqueta de imagem base ainda pode ser republicada. Para exigir a mesma base, registre e fixe também os digests aprovados e programe sua atualização.

![Após testar as imagens, atualizar só Tarefas e conferir as duas aplicações. Em caso de falha, retornar à imagem anterior de Tarefas.](imagens/desenho-06.png)

Nesta primeira entrega, use a mesma arquitetura de CPU de destino. Compare `uname -m` em A e B. Se diferirem, construa em uma máquina compatível ou prepare Buildx para a plataforma do servidor e valide nela. O laboratório do capítulo 3 já executou estes builds. Em diretório novo, a forma explícita é a seguinte.

```bash
# A, só para construir manualmente se ainda não fez a bancada
docker build --build-arg REVISAO=v1 -t patio-estudo-api:v1 api
docker build --build-arg REVISAO=v2 -t patio-estudo-api:v2 api
docker build --build-arg REVISAO=v1 -t patio-estudo-web:v1 web
```

`REVISAO` aparece nas respostas e no rodapé. Aqui v1 e v2 diferem na identificação para isolar o mecanismo de entrega. A mudança persistente será o SQL 02. Antes de transferir, execute `./m lab testar` na bancada iniciada. Para o servidor inicial só precisamos dos dois objetos v1. Os nomes `patio-estudo-api:v1` e `patio-estudo-web:v1` da transferência pressupõem a bancada `estudo`. Se a sua bancada tiver outro nome, substitua `estudo` pelo nome anotado nas etiquetas das imagens em `docker save` e nos valores de `API` e `WEB` da primeira instalação. Confira com `docker image inspect "patio-${PATIO_LAB:?}-api:v1" "patio-${PATIO_LAB:?}-web:v1" --format '{{.RepoTags}}'`. Em R, use os nomes completos das etiquetas carregadas.

```bash
# A, IP conferido e mesma arquitetura
set -o pipefail
docker save patio-estudo-api:v1 patio-estudo-web:v1 | gzip > ../patio-v1.tar.gz
sha256sum ../patio-v1.tar.gz
scp -i ~/.ssh/patio_admin ../patio-v1.tar.gz operador@"$IP":
```

```bash
# B, compare a soma antes de continuar
sha256sum patio-v1.tar.gz
sudo docker load -i patio-v1.tar.gz
```

`save` mantém camadas e etiquetas. O hash identifica o arquivo transferido. `pipefail` torna visível uma falha do primeiro comando mesmo se o compactador terminar com sucesso. Na primeira instalação registre separadamente o estado desejado. Use o prefixo de rede ajustado no capítulo 3 se precisou mudá-lo.

```bash
# R, somente instalação inicial, sem estados anteriores
(
  set -euC
  umask 077
  test -d .estado
  for app in tarefas catalogo; do
    test ! -e ".estado/$app.env" && test ! -L ".estado/$app.env" || exit 2
  done
  rede=$(sed -n 's/^REDE=//p' .env)
  [[ $rede =~ ^10\.([0-9]{1,3})$ ]] || exit 2
  octeto=${BASH_REMATCH[1]}
  (( 10#$octeto <= 255 )) && [[ $octeto == "$((10#$octeto))" ]] || exit 2
  for app in tarefas catalogo; do
    bloco=10
    if [ "$app" = catalogo ]; then bloco=20; fi
    cat > ".estado/$app.env" <<EOF
APP=$app
API=patio-estudo-api:v1
WEB=patio-estudo-web:v1
PROXY=$rede.$bloco.2
SHA=v1
EOF
  done
)
echo "Resultado da preparação: $?"
```

Exija zero. Os parênteses contêm as opções do Bash e um eventual `exit`, preservando sua sessão. `-C` protege arquivos regulares já existentes. O bloco examina **os dois** destinos antes da primeira escrita. A segunda etapa ainda pode falhar, por exemplo por falta de espaço. Nesse caso, examine os arquivos restantes e resolva a causa antes de seguir. Se já havia instalação, use o procedimento de atualização, sem sobrescrever o histórico.

Compare os dois campos `PROXY` com os endereços de `porta` no modelo do capítulo 3. Com `REDE=10.226` eles terminam em `10.2` e `20.2` nas respectivas redes. Um prefixo errado pode manter a aplicação acessível e fazer o ASP.NET Core ignorar o esquema encaminhado. Evite sobrescrever `APP`, `API`, `WEB`, `SHA`, `PROXY` ou `REDE` por variáveis exportadas na sessão. Em R confira os programas primeiro.

```bash
docker compose --env-file .estado/tarefas.env -p patio-tarefas -f apps/compose.yaml up -d --wait
./m app catalogo up -d --wait
docker compose run --rm --no-deps porta caddy validate --config /etc/caddy/Caddyfile
```

Interrompa na primeira falha. Só com **as duas aplicações saudáveis**, validação aprovada e os nomes preparados, volte à abertura web do capítulo 2. Na máquina pública confira também as permissões na provedora. Na VM mantenha tudo restrito à rede de teste.

```bash
# R
docker compose up -d porta
./m base ps
./m app tarefas ps
./m app catalogo ps
```

`--env-file` escolhe a configuração, `-p` dá a identidade e `-f` aponta para o mesmo contrato nas duas implantações. Remova do shell variáveis homônimas exportadas que poderiam prevalecer sobre esses valores. `scripts/app` encapsula os três parâmetros. `--wait` aguarda a saúde. Validar o Caddyfile não testa os destinos nem a emissão. Faça agora as verificações externas do capítulo 4.

```bash
# R, apenas com DNS e HTTPS públicos já funcionando
bash scripts/conferir tarefas v1
bash scripts/conferir catalogo v1
```

O script exige exatamente 200 de `/api/pronta` com aplicação, HTTPS e revisão esperados, 401 tanto na página quanto em `/api/itens` sem credencial, e ainda verifica o HTML no servidor web interno. O título deve identificar o módulo e o rodapé deve trazer a revisão pedida para a web e a API. Essa instalação atualiza as duas imagens juntas. A bancada local pode combinar Web v1 com API v2. Ali, procure a versão dentro do rodapé. Uma tarefa com o mesmo nome não serve de prova. Na VM sem TLS use os testes por `Host` do capítulo 4 para os dois nomes e inspecione a página via máquina confiável. Na publicação real, abra cada página autenticada e crie uma peça sintética. Uma sonda verde não prova permissão de escrita.

### Prepare uma prova de anexo para a recuperação

Escolha apenas um dos dois percursos de estudo a seguir. Use dados fictícios e conta descartável. A bancada Docker já cria seu próprio anexo. O formulário cadastra a peça e mostra anexos existentes. Quem grava os bytes pela primeira vez usa a API.

**Com HTTPS já conferido.** Em C, nas ferramentas do navegador, abra a aba de rede antes de criar **uma nova peça de teste no Catálogo**. Anote o `id` que o POST devolveu com 201. Use somente esse item, pois PUT substitui um anexo existente. O número 1 da bancada não é uma previsão para a VM. Estes comandos pedem a senha interativamente em cada chamada.

```bash
# C, só no domínio de estudo do Catálogo e para a peça recém-criada
(
  set -eu
  read -r -p 'Domínio do Catálogo de estudo sem https://: ' site
  read -r -p 'ID da nova peça sem anexo: ' id
  [[ $site =~ ^[a-zA-Z0-9.-]+$ && $id =~ ^[1-9][0-9]*$ ]]
  url="https://$site/api/itens/$id/arquivo"
  codigo=$(curl --user operador -fsS -o /dev/null -w '%{http_code}' -X PUT \
    -H 'Content-Type: application/octet-stream' --data-binary 'amostra-patio-17' "$url")
  test "$codigo" = 204
  recebido=$(curl --user operador -fsS "$url")
  test "$recebido" = amostra-patio-17
  echo "Anexo de teste lido no item $id"
)
```

**Na VM privada do capítulo 4.** Em R, use apenas o loopback da própria VM fechada com `CATALOGO=http://catalogo.test`. O cabeçalho `Host` escolhe o Catálogo. Em cada chamada, digite a senha descartável quando solicitada. A consulta cria uma peça nova, anexa o texto e exige sua leitura.

```bash
# R, somente no ensaio local da VM privada
(
  set -eu
  catalogo() { curl --user operador -H 'Host: catalogo.test' -fsS "$@"; }
  itens=http://127.0.0.1/api/itens
  novo=$(catalogo -H 'Content-Type: application/json' \
    -d '{"nome":"Prato de ensaio","categoria":"Barro"}' "$itens")
  id=$(sed -nE 's/^\{"id":([1-9][0-9]*)\}$/\1/p' <<< "$novo")
  test -n "$id"
  url="$itens/$id/arquivo"
  codigo=$(catalogo -o /dev/null -w '%{http_code}' -X PUT \
    -H 'Content-Type: application/octet-stream' --data-binary 'amostra-patio-17' "$url")
  test "$codigo" = 204
  recebido=$(catalogo "$url")
  test "$recebido" = amostra-patio-17
  echo "Anexo de teste lido no item $id"
)
```

Na VM restaurada, consulte apenas `curl --user operador -fsS -H 'Host: catalogo.test' "http://127.0.0.1/api/itens/$id/arquivo"` depois de definir `id` com o número anotado. Espere `amostra-patio-17`. Se a conta ou o destino não forem de estudo, interrompa o ensaio.

Guarde o nome do módulo, o ID e o texto de teste fora do servidor. Depois de restaurar, abra o anexo pela peça correspondente e confira o conteúdo antes de escrever de novo. Repetir o PUT nesse momento esconderia uma perda.

## A imagem nova sabe recusar uma promessa falsa?

A oficina encomendou doze jarras. Imagine que a tela nova envie `{"nome":"Jarra","categoria":"Barro","quantidade":12}` para a API antiga. Ela só sabe cadastrar um item. Se ignorar o último campo e responder 201, a pessoa pode fechar a tela acreditando que registrou a dúzia. Uma entrega saudável para o monitor acabou de perder parte do pedido.

Há outra ambiguidade. Em `{"nome":"Copo","nome":"Jarra","categoria":"Barro"}`, qual nome vale? Recusamos os dois pedidos. Veja em `api/Program.cs` o trecho anterior a `b.Build()`.

```csharp
b.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.AllowDuplicateProperties = false;
    o.SerializerOptions.UnmappedMemberHandling =
        System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow;
});
```

O ASP.NET Core lê o corpo para montar `Entrada` antes de chamar a função de `MapPost`. A primeira opção impede [nomes repetidos](https://learn.microsoft.com/en-us/dotnet/api/system.text.json.jsonserializeroptions.allowduplicateproperties?view=net-10.0). A segunda rejeita [campos sem destino](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/missing-members). Uma falha de leitura aqui produz 400. Essa decisão vale para o JSON das Minimal APIs desta aplicação. O arquivo binário do anexo tem validação própria.

Na primeira subida da bancada do capítulo 3, `laboratorio/testar.sh` envia esses textos pela entrada autenticada. Procure `JSON ambíguo e campo desconhecido recusados sem gravar`. Após **cada** recusa o cliente consulta a lista e exige que continue vazia. Só então o pedido correto precisa devolver 201 e o corpo exato `{"id":1}`. Procurar só o começo do identificador também aceitaria 10. Para repetir essa etapa, use uma nova bancada com nome livre conforme o capítulo 3. A ação `testar` verifica os dados já criados. Serializar um objeto já montado em lugar do texto com dois nomes poderia apagar a ambiguidade antes do teste.

Essa escolha exige ordem na publicação. Se a oficina precisar de quantidades, primeiro ensine a API a aceitar, armazenar e devolver o valor. Mantenha o pedido antigo válido e só depois libere o campo na tela. Se precisar voltar a API, desative primeiro o envio do campo novo. Em um cliente que apenas lê respostas, tolerar campos extras pode ser desejável para que uma versão antiga continue funcionando. A pergunta é quem arca com a informação descartada.

## Faça e desfaça uma mudança na bancada

```bash
# A
(
  set -eu
  antes=$(docker inspect -f '{{.Id}}' "patio-${PATIO_LAB:?}-catalogo")
  test -n "$antes"
  bash laboratorio/lab publicar v2
  ./m lab sql -d tarefas -c 'SELECT id, origem FROM patio.itens'
  ./m lab publicar v1
  test "$antes" = "$(docker inspect -f '{{.Id}}' "patio-${PATIO_LAB:?}-catalogo")"
  echo "Catálogo preservado"
)
./m lab sql -d tarefas -c 'SELECT id, origem FROM patio.itens'
```

Em `caderno/m` acrescente `app) exec bash scripts/app "$@" ;;`. Atualize a ajuda com `app tarefas|catalogo` e `lab publicar v1|v2`. O comando longo de publicação do servidor é o `docker compose --env-file ...` que praticamos acima. As duas identidades de projeto fazem parte da proteção contra erros.

Observe a mensagem `Web v1 · API v2` e, depois da volta, `Web v1 · API v1`. A sonda lê tanto a revisão de Tarefas pela entrada quanto o rodapé entregue pela web. Se o script repetir v1 nas duas etapas, a consulta a `origem` pode passar porque a coluna já existe. Para provar a troca, precisamos identificar o programa em execução.

Se o processo saiu, por que esperar antes de recriá-lo? A remoção automática do contêiner pode terminar depois da parada. `parar` consulta o nome exato por até dois minutos. Se o nome continuar ocupado, interrompa e confira `docker ps -a` antes de repetir. Esse prazo limita a espera da bancada, sem definir uma meta para clientes reais.

O laboratório migra só Tarefas e troca apenas aquela API. `origem` permanece acessível após o recuo. Voltar a imagem só troca o programa. Se ele tivesse removido uma coluna e perdido dados, precisaríamos de outra estratégia, possivelmente restaurar numa base paralela e reconciliar as escritas posteriores. Compose pode parar a instância antiga antes de a nova responder. Registre a interrupção e mantenha uma janela. O catálogo preservou a identidade do processo neste ensaio, mas os dois ainda disputam CPU e disco.

## Uma volta depois da outra

No terminal A, simule três entregas de Tarefas. No exercício, as letras minúsculas `a`, `b` e `c` identificam revisões da aplicação.

```bash
bash scripts/testar-entrega
```

O primeiro aviso de falha é esperado. O roteiro testa `c` em uma instalação ainda sem alternativa e confere o arquivo recusado. Então começa a sequência com histórico. A revisão `a` passa. A `b` também. A `c` falha. O recuo automático deve deixar `b` no ar. Se você pedir a volta manual agora, qual versão merece aparecer? A revisão `a`. Se o script tivesse escrito `b` em `.anterior` antes de testar `c`, a volta anunciaria sucesso reinstalando `b`. Procure `OK, volta manual após recuo e repetição da mesma entrega`. A comparação inclui os dois endereços de imagem. Repetir uma entrega idêntica também precisa preservar a alternativa.

O ensaio troca o registro, o cliente HTTP e o Docker por simulações dentro de um contêiner sem rede. Ele confere as decisões do script. A instalação real ainda precisa das verificações de tráfego, migração e prontidão.

## Automatize o procedimento que você já consegue explicar

O workflow `.github/workflows/entrega.yml` funciona na raiz de **um repositório próprio do Pátio**, criado a partir do pacote limpo. Não coloque chaves, estados ou arquivos da oficina nele. Proteja `main`, restrinja alterações do workflow e crie o ambiente `producao` com aprovação e origem de branch restrita onde o plano do GitHub permitir. Verifique custo e disponibilidade de ambientes, minutos e pacotes privados.

O primeiro job recebe leitura de código e escrita de pacotes. Só roda para `main`. Compila fora da VPS, executa a bancada com as imagens candidatas e envia exatamente essas imagens ao GitHub Container Registry, GHCR. Cada tag usa o SHA do commit. Um *digest* identifica o conteúdo no registro, mesmo que outra imagem seja marcada com a mesma tag. O job extrai ambos os digests e falha se o formato não for reconhecido. Confira se os pacotes estão privados e vinculados ao repositório com a permissão de publicação necessária.

O segundo job não faz checkout e não recebe permissões de repositório. Envia por SSH uma linha com aplicação, commit, digest da API e digest da web. O servidor controla o prefixo `ghcr.io/dono/repositorio` em minúsculas no `.env`. O usuário de entrega só precisa disparar essa operação. Uma imagem autorizada ainda pode ler o segredo do próprio app. Restrinja quem publica imagens e aprova o ambiente.

### Prepare uma identidade sem terminal administrativo

```bash
# A, nova chave exclusiva para execução não interativa, protegida como segredo
ssh-keygen -t ed25519 -f ~/.ssh/patio_entrega -N ''
scp -i ~/.ssh/patio_admin ~/.ssh/patio_entrega.pub operador@"$IP":
```

```bash
# R, servidor dedicado, confirme a chave pública recebida
ssh-keygen -lf /home/operador/patio_entrega.pub
adduser --disabled-password --gecos '' entrega
install -o root -g root -m 755 scripts/entregar /usr/local/sbin/patio-entregar
install -o root -g root -m 755 scripts/receber /usr/local/sbin/patio-receber
install -d -o root -g root -m 755 /etc/ssh/patio
{ printf 'restrict,command="/usr/local/sbin/patio-receber" '; cat /home/operador/patio_entrega.pub; } > /etc/ssh/patio/entrega
chmod 644 /etc/ssh/patio/entrega
visudo -f /etc/sudoers.d/patio
```

Salve no sudoers somente a linha abaixo. As aspas vazias limitam a chamada a zero argumentos. Confirme em R com `visudo -c`. O caminho e todos os scripts e configurações usados pelo programa devem ser graváveis apenas pelo administrador.

```text
entrega ALL=(root) NOPASSWD: /usr/local/sbin/patio-entregar ""
```

Acrescente ao **fim** de `/etc/ssh/sshd_config`, após guardar uma cópia fora dos fragmentos incluídos e verificar as regras já presentes, o bloco a seguir. Ele limita a busca de chaves desse usuário ao arquivo administrado por root.

```text
Match User entrega
    AuthorizedKeysFile /etc/ssh/patio/entrega
    AuthenticationMethods publickey
    DisableForwarding yes
    PermitTTY no
    ForceCommand /usr/local/sbin/patio-receber
```

```bash
# R, mantenha a sessão de resgate e valide antes de recarregar
sshd -t
sshd -T -C user=entrega,host=localhost,addr=127.0.0.1 | grep -E 'authorizedkeysfile|forcecommand|permittty'
systemctl reload ssh
```

Repita o teste de `operador`. Em A, `printf 'invalido\n' | ssh -T -i ~/.ssh/patio_entrega entrega@"$IP"` deve sair com erro sem oferecer shell. O receptor usa `sudo -n` e a validação rejeita entradas fora das listas permitidas. Se mudar o script do repositório, revise e reinstale a cópia administrativa.

Para GHCR privado, conceda à identidade de leitura apenas acesso de leitura aos pacotes necessários. Use um token compatível com GHCR, escopo `read:packages`, validade curta e rotação. Em R autentique o cliente que fará o pull. Sem um gerenciador de credenciais, o Docker pode guardar material recuperável em `/root/.docker/config.json`. Proteja essa pasta e não a distribua.

```bash
# R, só na instalação real, sem rastreamento de comandos
read -rp 'Identidade de leitura: ' LEITOR
read -rsp 'Token de leitura: ' TOKEN
printf '%s' "$TOKEN" | docker login ghcr.io -u "$LEITOR" --password-stdin
unset TOKEN
```

No ambiente do GitHub cadastre a chave privada de entrega em `CHAVE_DEPLOY` e as variáveis `HOST` e `KNOWN_HOSTS`. A segunda deve conter a linha completa do nome exato usado por SSH, tipo e chave pública do host verificada no console. O workflow exige essa correspondência. Não preencha com uma coleta cega feita durante a conexão.

**Antes de disparar**, resolva a origem de rede do runner. O exemplo usa `ubuntu-24.04` hospedado. Se a porta 22 só aceita seu IP, ele não entra. Escolha para `instalar` um runner isolado com saída estável autorizada ou rede privada adequada e ajuste `runs-on`. Preserve a restrição do firewall. O caminho de rede e o custo dependem do seu provedor.

### Quando a entrega falha

Dispare manualmente o workflow para `tarefas`. `concurrency` agrupa por aplicação e evita cancelar uma execução em progresso. Uma pendente pode ser substituída. No servidor `flock -n` impede duas trocas simultâneas da mesma aplicação. O script baixa as imagens, aplica a migração compatível, guarda o estado ativo em uma reserva temporária e instala o arquivo candidato. Só depois de aprovar uma versão diferente é que move a reserva para `.anterior`. Se o teste falhar, tenta reinstalar e conferir a revisão anterior e sinaliza erro mesmo quando o recuo funciona. Se a primeira instalação falhar na conferência, a candidata vai para `.estado/<app>.recusada`. Ainda não há versão anterior. Confira o estado real dos contêineres antes de intervir, inclusive após uma desconexão abrupta.

Imagine iniciar a volta enquanto outra entrega troca o arquivo anterior. Se lermos o código da revisão antes da troca e os endereços das imagens depois dela, montamos uma versão que nunca foi publicada. Agora `scripts/voltar` repassa só o nome ao comando local `patio-entregar --voltar`. Ele adquire a trava do site antes de abrir o arquivo e mantém a posse até a verificação. Se o recurso estiver ocupado, o código 3 pede que você confira a entrega em curso antes de escolher de novo. O acesso remoto continua restrito à entrada sem argumentos. Reinstale o comando após uma atualização do roteiro.

Em R, `bash scripts/voltar tarefas` repete o processo com a revisão anterior **quando os dois endereços anteriores têm digest e o SHA é um commit**. Se a anterior ainda for a v1 manual, suspenda entregas concorrentes, confirme que as imagens continuam locais e copie `cp .estado/tarefas.anterior .estado/tarefas.env`. Rode `./m app tarefas up -d --wait` e `bash scripts/conferir tarefas v1`. Preserve a revisão defeituosa para diagnóstico. Repita a folha de verificação do guia em ambos os sites.

### Qual falso sucesso deve impedir a próxima entrega?

Imagine que alguém retirou a proteção de `/api/itens` e manteve o login no HTML. Você testa no navegador, vê o pedido de senha e aprova. Quem pedir os dados diretamente receberá a lista. É por isso que `scripts/conferir` exige a recusa **em duas rotas**. O inverso também engana. Um redirecionamento 302 pode carregar o corpo esperado e ainda mandar o próximo cliente a outro lugar. O script lê o código final daquela resposta separadamente do corpo e não segue o redirecionamento.

Faça uma mesa de decisão antes de automatizar.

| Evidência | Decisão e próxima prova |
| --- | --- |
| 200 da aplicação errada ou revisão antiga | Interromper a troca e comparar o nome recebido pela frente, destino e estado escolhido |
| 200 da lista sem senha | Conter a exposição, preservar os registros e avaliar acesso indevido mesmo que o recuo funcione |
| API correta e HTML de outra revisão | Conferir o par de imagens. Uma entrega coordenada pode exigir voltar ambas |
| As duas aplicações passam, mas escrever falha | Restringir a operação afetada e inspecionar a migração e as permissões antes de liberar |

Um digest identifica o conteúdo escolhido. Ele não diz quem aprovou aquele programa. Se uma pessoa puder editar o workflow, publicar imagens e aprovar sozinha o ambiente, uma chave com comando forçado não impedirá a execução de uma imagem adulterada. Restrinja escrita no registro, revise alterações no workflow e registre a relação entre commit revisado, digests e resultado do ensaio. Não entregue os segredos de produção a uma execução de código recebido de fora. Se a automação ainda não dispõe de uma origem de rede restrita ou de uma revisão confiável, conserve a entrega manual.

## Fontes e versões

Consulta em 18/12/2026. .NET SDK 10.0.405, ASP.NET 10.0.16, Node 26.14.0 e Docker 29.10.2. [Multi-stage](https://docs.docker.com/build/building/multi-stage/), [publicação no Actions](https://docs.github.com/en/actions/tutorials/publish-packages/publish-docker-images), [GHCR](https://docs.github.com/en/packages/working-with-a-github-packages-registry/working-with-the-container-registry), [concorrência](https://docs.github.com/en/actions/how-tos/write-workflows/choose-when-workflows-run/control-workflow-concurrency), [proteção de workflows](https://docs.github.com/en/actions/reference/security/secure-use), [checkout fixado](https://github.com/actions/checkout/commit/3d3c42e5aac5ba805825da76410c181273ba90b1) e [sshd_config](https://man.openbsd.org/sshd_config). Build e recuo locais foram exercitados. O workflow foi analisado estaticamente.

## Sua vez

Na bancada faça v1 → v2 → v1 e registre a identidade do catálogo, as revisões da lista e o valor de `origem`. Depois escreva qual seria sua saída se o GHCR estivesse indisponível antes do pull e depois de uma troca parcial.

### Depois da tentativa

Antes de baixar, o estado atual deve seguir intacto. Após uma troca, confira quais imagens ainda existem localmente, o arquivo escolhido e o banco. Seu plano precisa recuperar uma versão compatível sem reiniciar o vizinho e sem depender de consultar uma tag mutável.

[Baixar os exemplos do Pátio](arquivos/patio.tar.gz) · [Voltar ao sumário](Sum%C3%A1rio.md)
