# Virada · guia do projeto

[Sumário](../pt-br/Sum%C3%A1rio.md) · [Padrão editorial](../../../../docs/didatica.md) · [Validação](../../../../docs/validacao.md)

**1ª edição de 18 de dezembro de 2026.** A pasta de referência corresponde ao fim do capítulo 15. Para construir a partir do zero siga os arquivos e substituições do [livro](https://tucanuvem.up.railway.app/livros/publicacao-ci-cd-e-infraestrutura-de-apis-net-1-edicao-2026-12-18/pt-br/sumario). Para recuperar versões anteriores use as instruções abaixo.

Bia e Caio disputam um único início de revisão na oficina. Uma tentativa de promoção precisa manter a identidade da compilação, o contrato do recibo e a exclusividade da reserva. O plantão final reverte uma regressão sob carga contínua e reconcilia os recibos com o PostgreSQL. Todo o ensaio acontece em Docker local, sem domínio público nem serviços comerciais.

## Mapa de decisões

| Etapa | Pergunta | Evidência | Falha deliberada | Transferência |
| --- | --- | --- | --- | --- |
| 01 · Identidade | Qual compilação estou executando? | Versão do artefato, Linux e UID | Esperar a revisão errada | Distinguir versão, ambiente e instância |
| 02 · Rede | Quem alcança o Kestrel? | Duas origens e o mesmo endereço de escuta | Confundir o próprio loopback com o serviço | Separar prontidão local de alcance |
| 03 · Dados | Um horário cabe em duas bicicletas? | Pedidos HTTP concorrentes e SELECT externo | Repetir a intenção com dados diferentes | Definir o que protege a agenda durante a troca |
| 04 · Dependências | O que torna a restauração verificável? | Grafo travado, auditoria e testes | Alterar uma declaração e manter o lock | Planejar uma atualização revisada |
| 05 · Imagem | Como separar construção e execução? | ID da imagem, versão da DLL e usuário | Pedir uma versão diferente da empacotada | Escolher uma evidência de promoção |
| 06 · CI | Quando uma entrega deve parar? | Um único fluxo, status, candidato e limpeza | Submeter um contrato divergente | Evitar aprovar uma imagem antiga |
| 07 · Proxy | Quem pode afirmar a origem? | Cabeçalhos encaminhados e limite de confiança | Forjar origem no cliente local | Auditar redirecionamentos |
| 08 · TLS | Qual nome está no certificado? | Autoridade local, cadeia e DNS | Usar outro nome | Renovar sem perder a validação |
| 09 · Registro | Qual revisão promover? | Publicar, puxar e comparar digest em registro local | Deslocar uma etiqueta | Descrever a cadeia de origem |
| 10 · Infraestrutura | Como repetir um ambiente? | Plano declarativo e segunda aplicação | Deriva manual | Definir fronteiras e custo |
| 11 · Compatibilidade | Duas versões podem escrever? | Migração em fases e matriz de leitores | Remover a coluna cedo | Definir o limite do recuo |
| 12 · Blue-green | Quem recebe novas conexões? | Proxy, prontidão e duas revisões | Trocar para instância indisponível | Voltar ao conjunto saudável |
| 13 · Canário | Que grupo revela a regressão? | Coortes estáveis, sinal de controle e amostra | Ativar a falha por flag | Distinguir ruído de incidente |
| 14 · Encerramento | E o pedido que ainda estava em voo? | Retirar da rotação, drenar e parar | Prazo curto demais | Reconciliar pedidos interrompidos |
| 15 · Virada | Promover ou reverter? | Carga contínua, decisão automática e auditoria SQL | Degradar parte do tráfego | Defender a decisão de plantão |


## Rodar a referência

Use uma conta comum, editor, Bash, Docker e Compose v2 em modo Linux. Execute em `project/`. A rede é necessária para imagens e NuGet. Os programas do livro rodam nos contêineres. O Bash coordena o Docker de fora. Não monte o socket do Docker dentro do projeto.

```bash
export DEV_UID="$(id -u)" DEV_GID="$(id -g)"
docker compose run --rm -T dev dotnet restore Virada --locked-mode -p:NuGetAudit=true -p:NuGetAuditMode=all -warnaserror
docker compose run --rm -T dev dotnet publish Virada -c Release -o /work/saida
docker compose up -d --wait --wait-timeout 60 db
docker compose up -d --no-deps --force-recreate --wait --wait-timeout 45 api
docker compose run --rm -T dev dotnet /work/saida/Virada.dll conferir http://api:8080 dev
docker compose run --rm -T dev dotnet /work/saida/Virada.dll pronta http://api:8080
docker compose run --rm -T dev dotnet /work/saida/Virada.dll provar http://api:8080
docker compose exec -T db sh -ec 'export PGPASSWORD="$(cat /chaves/api)"; exec psql -X -h 127.0.0.1 -U balcao -d oficina -v ON_ERROR_STOP=1 "$@"' sh -c 'SELECT oficina, cliente, horario FROM agenda ORDER BY oficina;'
docker compose down
```

A bancada usa o nome `virada`. Defina `COMPOSE_PROJECT_NAME` de forma diferente em cada cópia se trabalhar em paralelo. Mantenha-o nos terminais correspondentes. Não há portas expostas no host. O processo de estudo lê uma pasta de publicação. Ao mudar o código, pare a API, publique e recrie o processo. A rotina abaixo conserva os volumes de estudo.

```bash
./m help
./m restaurar
./m publicar
./m subir
./m conferir http://api:8080 dev
./m pronta http://api:8080
./m provar http://api:8080
./m sql -c 'SELECT oficina, cliente, horario FROM agenda ORDER BY oficina;'
./m down
```

`./m dotnet` aceita comandos livres, por exemplo `./m dotnet --info`. `./m shell` abre o Bash do SDK e `./m servir` mantém o terminal interativo para Ctrl+C. Para os dois modos de servidor, prepare o banco antes. Ao investigar falhas, use `docker compose ps`. Uma prontidão negativa com versão correta pede investigação da tabela, da credencial e da conexão. Os volumes de dados e chaves formam um par. Não remova o de chaves isoladamente. A bancada não serve para dados pessoais nem segredos reais.

## Verificar uma imagem

```bash
bash ci rc1 rc2
echo "$?"
bash ci rc1 rc1
echo "$?"
```

A primeira tentativa sai com 13 e a segunda com zero. `./m ci rc1 rc2` e `./m ci rc1 rc1` fazem a mesma verificação. A candidata é criada com um nome exclusivo. O ensaio derruba somente seu projeto e seus volumes e preserva a etiqueta aprovada para estudo. Para descartar uma imagem de estudo, confira a etiqueta e o ID impressos no fim daquela execução, conforme o capítulo 6. Se o Docker não encontrar uma sub-rede livre, inspecione as redes locais e encerre apenas laboratórios descartáveis seus antes de repetir. Não limpe o ambiente inteiro. A prova de limpeza em `scripts/ensaio.sh` exige que cada consulta ao Docker termine com sucesso antes de conferir se houve sobras. Se a consulta falhar, restabeleça o acesso ao Docker e confira os recursos pelo nome exclusivo do ensaio.

## Repetir a virada no estado final

No Bash em `project/`, execute `bash scripts/plantao.sh`. O script usa um nome exclusivo e a faixa privada `10.219.43.0/24`. Se estiver ocupada, defina `VIRADA_REDE` com três octetos privados livres antes de executar. Use Docker local com Compose recente que ofereça `--dry-run`, contexto Linux e espaço para SDK, runtime, NGINX, PostgreSQL e Distribution. A rede da bancada manual usa `10.219.42.0/24` por padrão. Não rode dois palcos na mesma faixa.

O ensaio começa sem agenda, gera a autoridade, valida duas imagens pela CI, coloca ambas em um registro temporário de loopback e aplica as referências por digest. Confere a reaplicação, a falha de nome TLS e os dois sentidos da repetição. Simula uma interrupção logo após a troca para verde e verifica a recuperação da azul nos dois grupos. Força um encerramento prematuro e compara com a drenagem. A candidata indisponível deve ser recusada. A rotina de promoção roda duas vezes com carga e verifica a ausência de recibos na prova negativa. O script encerra seu próprio ambiente e remove seus volumes. Registra os diretórios temporários de relatórios para inspeção. Use somente dados fictícios.

Uma recarga do NGINX pode levar tempo. Durante o canário, uma consulta comum já vê a azul. Em cada tentativa de `./m trocar`, o cliente abre conexões novas para os grupos `controle` e `piloto`. Ambos precisam responder com a versão pedida para o comando anunciar `ativo`. O plantão simula um recuo sem recarregar as rotas. A consulta comum ainda vê a azul e a do piloto vê a verde. A confirmação deve terminar com 21. Compare com 20, que indica uma falha antes da troca, ao conferir a prontidão ou a versão da candidata.

As duas decisões também são exercitadas com `umask 077`. O diretório temporário preserva os relatórios do operador. O fiscal recebe apenas a subpasta de sinais, em modo de leitura. O arquivo com o nome da cor precisa estar legível pelo usuário desse processo antes da troca de nome que publica o sinal.

Para explorar manualmente a partir do estado final, abra uma bancada nova. A imagem azul de referência usa o modo compatível do código atual. Para exercitar a mudança de binário de uma versão anterior, siga os capítulos 7 a 11 e mantenha a imagem criada no capítulo 7.

```bash
export AZUL="virada-${COMPOSE_PROJECT_NAME:-virada}:azul"
export VERDE="virada-${COMPOSE_PROJECT_NAME:-virada}:verde"
./m imagem azul
./m imagem verde
./m ambiente plano
./m ambiente aplicar
./m palco exec -T db psql -X -U postgres -d oficina -v ON_ERROR_STOP=1 < db/expandir.sql
./m palco up -d --wait --wait-timeout 75 verde
./m fiscal ponte http://azul:8080 http://verde:8080
./m virar defeito
echo "$?"
./m virar canario
echo "$?"
./m trocar azul
./m palco down
```

Execute a tentativa com defeito em terminal interativo. Ela termina intencionalmente com 23. Os arquivos de evidência ficam no caminho impresso em cada passagem. `./m palco down` conserva volumes. Para criar um laboratório totalmente novo prefira um nome de projeto e faixa disponíveis. Um certificado vencido requer nova emissão e recriação da porta conforme o capítulo 8.

## Recuperar uma etapa

A partir desta referência com `../pt-br` ao lado, use a numeração de dois dígitos. Escolha uma pasta de trabalho limpa. O destino não pode existir.

```bash
export DEV_UID="$(id -u)" DEV_GID="$(id -g)"
docker compose run --rm -T -v ../pt-br:/pt-br:ro dev bash scripts/validar.sh 05
```

O exemplo grava a bancada da etapa 5 em `etapas/05`. Para recuperar todas de uma vez em outra cópia limpa, troque `05` por `--todas`. A reconstrução usa somente os arquivos e substituições marcados nas aulas. Não executa os blocos de terminal. Os scripts editoriais e este guia ficam fora dos 30 arquivos da aplicação. Reveja os arquivos recuperados e compare com a referência antes de executar qualquer script na máquina. Ao abrir uma etapa separada, mude o nome Compose para não reencontrar a agenda de outra cópia.

## Verificar o livro

Na raiz do acervo, execute `bash .github/validar-livro.sh virada`. O serviço editorial monta livro e projeto para leitura, reconstrói as quinze versões sequencialmente em diretório temporário, executa testes no SDK com PostgreSQL descartável e compara a última versão byte a byte. O arquivo de lock mantém o formato gerado pelo NuGet, sem LF final. A verificação exige uma única ocorrência de cada trecho substituído.

Para testar também o empacotamento real, em `project/` execute `bash scripts/ensaio.sh`. O ensaio usa os scripts de referência, constrói quatro imagens em sequência e testa as duas entradas da CI com recusa e aprovação. Confere o ID, a persistência e o descarte dos próprios recursos. Este ensaio complementar roda localmente. O executor editorial do acervo não precisa de acesso ao mecanismo Docker dentro de um serviço.

| Capítulo | Sinal observado em 18 de dezembro de 2026 |
| --- | --- |
| 01 | SDK 10.0.405, compilação Release sem avisos, versão divergente 10, correta 0 e CLI inválida 2. Servidor interativo encerrado com Ctrl+C. |
| 02 | Processo saudável, loopback de dev 12, alvo errado 13, serviço correto 0. |
| 03 | PostgreSQL 18.7, Npgsql 10.0.4. Os dois vencedores apareceram em ensaios distintos. SQL confirmou uma linha por oficina. Parada do banco produziu 503 e retorno 14, recuperação produziu 200. |
| 04 | Divergência de faixa NU1004, restauração travada válida e relatório sem alertas naquele momento. A consulta depende da fonte disponível. |
| 05 | Runtime ASP.NET Core 10.0.16, UID 1654, revisão rc1, divergência 10 e argumento inválido 2. |
| 06 | Revisão divergente 13 sem aprovação. Na etapa recuperada, recusar um recibo repetido produziu 15. A correção voltou a 200 para repetição, um registro e retorno 0. |
| 07 | No acesso direto e pelo NGINX 1.30.2 o cliente não conseguiu substituir a origem por um cabeçalho forjado. |
| 08 | OpenSSL e curl do SDK. Emissor desconhecido e nome divergente devolveram 60, identidade correta devolveu zero. |
| 09 | Distribution 3.0.0 em loopback. Etiqueta deslocada devolveu 10 e cada digest preservou a revisão. |
| 10 | A segunda aplicação manteve o ID da API. A aplicação seguinte recuperou o processo parado. |
| 11 | Inserção 201 e repetição 200 nos dois sentidos. Consulta externa conferiu o canal. Retirar a coluna em transação descartável impediu a leitura. |
| 12 | Verde parada produziu retorno 20. Troca e recuo preservaram o recibo. |
| 13 | Controle sem erros, piloto com 10 em 10 e código 23. Sem a falha, ambos passaram. |
| 14 | Encerramento curto devolveu 502, drenagem suficiente devolveu 201. A repetição retornou 200 na azul em ambos. |
| 15 | Recuo para azul com 23 e promoção verde com zero. A auditoria rejeitou duplicação e omissão de recibos com 27. |

O agendamento é pontual. Não modelamos a duração da manutenção. O teste concorrente não força uma ordem de execução. O cliente e a API usam o mesmo código de contrato e o banco da CI nasce vazio. Os pedidos são sintéticos. A regra de grupo enviada pelo cliente, o simulador de falhas, o registro sem autenticação e a autoridade efêmera destinam-se exclusivamente à bancada. O laboratório não mede capacidade nem tolerância à perda da máquina.

**Autoria.** Texto e projeto originais da Tucanuvem. A cena da capa foi gerada para o volume e está registrada na [direção das ilustrações](../../../../docs/capas/ilustracoes.md). As referências técnicas aparecem junto das decisões nos capítulos. Ainda não houve leitura-piloto humana.

## Identidade entre versões

O laboratório da etapa 3 exige `nome=409 instante=200 outro=409 segundo=400`. A ponte da etapa 11 compara meio-dia UTC com nove horas a UTC−03 e recusa a troca de cliente em ambos os sentidos. A etapa 15 comprova por HTTPS o destino dos dois grupos em conexões novas antes de admitir a primeira dupla da amostra. Uma tentativa precede cada resposta na trilha. O vínculo entre essas linhas verifica inclusive a identidade de recusas que nunca geram reservas.

## O que o banco não conta

Confira [as duas medidas](diagramas/trilha.mmd) da etapa 15. Em `scripts/plantao.sh`, o recuo passa por quatro controles adicionais. Omitir só uma recusa, repetir a amostra, corromper o identificador ou trocar apenas o número de uma resposta 503 por outro identificador válido deve devolver 27. A trilha inteira volta a passar. O total pressupõe dez pares de amostra e dois pedidos por volta completa da carga.

## Revisão de 20/12/2026

Aula 7, ASP.NET Core 10. `provar` sem destino também compara duas configurações de [encaminhamento de cabeçalhos](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0). A contraprova mantém a rede de loopback entre as origens de confiança e exige saída 28. A retomada exige uma leitura direta por HTTP e a outra encaminhada como HTTPS. O ensaio não abre porta no host nem estabelece TLS real.
