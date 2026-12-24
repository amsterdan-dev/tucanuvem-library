# Arquivo · Identidade e autorização com ASP.NET Core

Projeto dos [12 capítulos em português](../pt-br/Sum%C3%A1rio.md). Cada etapa começa com a decisão anterior. O projeto aqui representa o último capítulo. A seção de reconstrução permite recuperar uma etapa em uma pasta nova.

Ana é dona da ata da escola. Leo pode receber um convite. Rui administra a escola e Bia administra uma oficina. O desafio é preservar essa fronteira na consulta, listagem, exportação e escrita, inclusive depois de conceder e retirar o acesso. Os nomes, endereços e documentos são fictícios.

## Bancada

Use um editor, Bash e Docker com Compose para containers Linux. Entre em `project/`. Na primeira execução será preciso baixar imagens e pacotes. O SDK, SQLite, curl, jq, OpenSSL, Python, Node, Chromium e Keycloak rodam nos containers. Os projetos usam .NET 10. As integrações não dependem de contas, senhas ou serviços externos.

```bash
# Máquina
./m help
./m up
./m dotnet --version
./m dotnet restore Arquivo.slnx
./m build -warnaserror
./m test --no-build --minimum-expected-tests 19
./m only SharingTests
./m run
```

O script cria `.env` com UID e GID se necessário. Se seu editor removeu a permissão de execução, use `chmod +x m`. A porta da bancada é `127.0.0.1:5509`. Escolha outra com `export ARQ_PORT=5510` antes de iniciar. Para manter cópias em paralelo, atribua a cada uma também um `COMPOSE_PROJECT_NAME` distinto.

```bash
# Máquina, terminal B
docker compose exec dev bash
```

```bash
# dev B
curl -i http://127.0.0.1:5509/pronto
curl -i http://127.0.0.1:5509/eu
exit
```

Espere 200 e 401 sem redirecionamento. Use a porta HTTP de desenvolvimento apenas para sondagens sem credencial. As jornadas autenticadas acontecem nos testes com endereço seguro ou na rede HTTPS do laboratório. Não crie uma conta real. Pare o servidor com Ctrl+C. Para observar mudanças de código, use `./m watch` em lugar de `./m run`. Confira a resposta da rota após editar, a primeira asserção que falhou e o status antes de consultar os logs.

| Máquina | O que observar |
| --- | --- |
| `./m shell` | Abre Bash em `/work`. Lá dentro use `dotnet` diretamente |
| `./m dotnet new console --dry-run -o "pasta de teste"` | Repassa argumentos ao SDK, preservando espaços |
| `./m build` | Compila o projeto de testes e a API por referência |
| `./m test --filter-class OriginTests --output Detailed` | Oferece opções da Microsoft.Testing.Platform |
| `./m only FactorTests` | Exige pelo menos um caso na classe indicada |
| `./m down` | Encerra o serviço e mantém o volume de perfil para a próxima partida |

`./m up` retoma o trabalho. O volume de perfil inclui o cache do SDK e os dados que o servidor de estudo criou em `/state/student`. As fábricas de teste usam diretórios descartáveis. Para examinar a cadeia de pacotes, use `./m dotnet list tests/Checks package --vulnerable --include-transitive`.

## Integração isolada

Cada par na tabela é equivalente. Execute uma coluna por vez. Os scripts de orquestração rodam no Bash da máquina. Eles não montam o socket do Docker nos serviços e não precisam da bancada ligada.

| Comando completo | Atalho | Prova |
| --- | --- | --- |
| `bash scripts/cluster.sh` | `./m cluster` | A mesma sessão HTTPS chega a três instâncias. Espere 200, 200 e 401 |
| `bash scripts/federation.sh` | `./m federation` | Provedor real em rede privada, cliente de serviço e quatro sessões de navegador |

```bash
# Máquina
./m down
./m cluster
./m federation
```

Os scripts imprimem o nome exclusivo de cada ensaio. Por padrão o Docker escolhe a rede. Se o pool estiver esgotado, use `ARQUIVO_REDE` só no comando de integração, com uma sub-rede disponível em `10.0.0.0/8` e prefixo de 24 a 28. Por exemplo, use `ARQUIVO_REDE=10.253.246.224/28 ./m cluster` apenas se essa faixa estiver livre. A opção também vale para `./m federation`.

Ambas as provas constroem a imagem Release. Os volumes com certificados, chaves e credenciais aleatórias nascem em projetos Compose separados. O inicializador prepara permissões e os servidores rodam com usuário sem privilégios. O certificado vale um dia. O laboratório de Keycloak usa uma configuração de desenvolvimento sem portas publicadas no computador. A primeira partida pode levar mais de um minuto. A sondagem do provedor admite novas tentativas por até seis minutos. Exija a última mensagem de sucesso e verifique o código de saída de cada script.

A rotina `cluster` compara a chave de proteção de dados com a do primeiro servidor. O nome TLS e o host do cookie continuam sendo `api`. A rotina `federation` espera que o cliente de serviço possa ler apenas a escola, receba 403 ao escrever e mantenha o título intacto. O Chromium precisa concluir a matriz de Ana, Leo, Rui e Bia. Observe a revogação mantendo o token de Leo.

O encerramento normal e a saída por erro removem os recursos temporários daqueles projetos. Em caso de interrupção externa, identifique o projeto exato em `docker compose ls` e confira os serviços antes de limpar somente aquele ensaio. Não faça limpeza global. Não ative rastreamento de shell, registros de corpo ou cabeçalhos verbosos nas jornadas de identidade.

## Recrie a edição a partir dos blocos

Mantenha `../pt-br` ao lado do projeto. O reconstrutor lê apenas os marcadores de arquivos e substituições, exige os destinos previstos e rejeita edições ambíguas. Ele compara os 42 arquivos finais com esta referência. Não executa os terminais do texto. A validação usa um projeto Compose separado com o material montado somente para leitura.

```bash
# Máquina, em project/
(
  set -eu
  id=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
  export COMPOSE_PROJECT_NAME="arquivo-editorial-${id:?}"
  trap 'docker compose down --volumes --rmi local' EXIT
  docker compose run --rm --build --no-deps -T \
    -v .:/work:ro -v ../pt-br:/pt-br:ro dev bash scripts/validar.sh
)
```

Para cada etapa, o script compila com avisos tratados como erros e exige o mínimo de casos. Nos exercícios negativos, a falha planejada deve aparecer com o sinal esperado. Um erro de compilação não serve como prova. Os laboratórios de rede são executados separadamente pelos dois comandos anteriores.

| Capítulo | Casos | Evidência |
| --- | ---: | --- |
| 01 | 2 | Remover a exceção pública muda a prontidão para 401 |
| 02 | 4 | A conta pendente não entra. Confirmá-la muda o resultado para 204 |
| 03 | 8 | Retirar a fronteira organizacional permite a consulta individual indevida |
| 04 | 11 | O formulário incompleto não revoga o convite. Leo lê o documento individual com o convite e recebe 404 antes e depois. A edição suspensa recebe 409 e a nova tentativa recebe 404 |
| 05 | 12 | O teste verifica a entrada com cada senha antes de julgar a resposta da sessão antiga. Com o intervalo longo a sessão ainda recebe 200 |
| 06 | 13 | Um segundo cliente não pode terminar uma entrada iniciada no primeiro |
| 07 | 17 | A aprovação indevida da porta 9443 surge na resposta de CORS |
| 08 | 17 e rede | A instância sem as mesmas chaves recusa o cookie |
| 09 | 18 | A política externa não aceita a sessão da mesa |
| 10 | 18 e serviço | O token do relatório autoriza leitura restrita e não permite alteração |
| 11 | 18 e navegador | A credencial de identidade é recusada pela API. O acesso acompanha a situação atual do convite |
| 12 | 19 | Duas recusas geram identificadores distintos e preservam o conteúdo privado |

## Recupere um capítulo

Escolha de `01` a `12`. O exemplo recupera a sétima etapa e exige os seus 17 testes. Se mudar o número, use o mínimo da linha correspondente na tabela. A recuperação lê os capítulos até o escolhido mesmo que você tenha editado a referência. A prova integral continua comparando todos os arquivos. O diretório de destino precisa ser novo para preservar o que o estudante já editou.

```bash
# Máquina, em project/
./m up
docker compose run --rm --no-deps -T -v ../pt-br:/pt-br:ro dev bash scripts/validar.sh 07
docker compose exec dev bash
```

```bash
# dev
cd etapas/07
dotnet test --project tests/Checks --minimum-expected-tests 17
exit
```

Para desenvolver nessa cópia, pare a bancada da raiz e use `./m up` a partir de `etapas/07` com um nome de projeto Compose próprio. O comando `cluster` entra no capítulo 8 e `federation` no 10. A jornada de pessoas é acrescentada no 11.

## Limites da demonstração

A caixa de correio e a ativação do autenticador pertencem ao ensaio local. As associações de pessoas e órgãos são fixas. O esquema SQLite nasce por `EnsureCreated` e não cobre evolução com migrações. As réplicas estão no mesmo computador. Os segredos e as chaves são descartáveis. Não há proteção de longo prazo em repouso nem uma política de recuperação do provedor. O navegador simula o retorno da aplicação local. O teste de registros cobre apenas as mensagens formatadas do processo observado.

A composição foi preparada para Linux com SDK 10.0.405, runtime ASP.NET Core 10.0.16, EF Core e Identity 10.0.16, xUnit v3 4.0.4, Otp.NET 1.4.1, Keycloak 26.8.3, Node 26, Playwright Core 1.66.0 e openid-client 6.9.1. As imagens do sistema e o Chromium podem mudar conforme a distribuição. O livro não configura publicação nem ambientes de produção.

## Provas realizadas em 17 de dezembro de 2026

- A construção incremental e a reconstrução pelo Markdown passaram nas 12 etapas. Os 42 arquivos ensinados coincidiram com a referência. As oito alterações intencionais falharam pelo sinal esperado e a variação do segundo navegador no capítulo 6 foi recusada. A etapa 7 recuperada separadamente passou em 16 casos.
- A referência em uma pasta limpa passou com 18 testes. Foram conferidos o comando livre com espaços, o código 8 para uma seleção vazia, opções rejeitadas e a recarga com alteração e restauração da resposta de prontidão. A consulta do NuGet incluindo dependências transitivas não apontou pacotes vulneráveis depois da correção do capítulo 9.
- Com a mesma sessão, as três instâncias HTTPS responderam 200, 200 e 401. O cliente de serviço recebeu 200 na lista, 404 para o documento alheio, 403 ao escrever e 200 ao reler o documento intacto.
- A primeira execução com o balcão precisou de um mapeamento explícito de sujeito no token de acesso. Uma partida sob carga ultrapassou a espera inicial de um minuto. Depois de ajustar a sondagem, o provedor local e as quatro jornadas no Chromium passaram na cópia limpa. Verificamos o uso recusado do ID token e a revogação mantendo o mesmo access token.
- O leitor em Node 26 passou nos 14 testes com o R2 desativado. No Chromium a 360 px conferimos o sumário e os 12 capítulos, 23 links internos, 148 blocos de código iguais ao texto e a cópia do primeiro bloco de cada capítulo. O acesso ao sumário sem sessão foi redirecionado.

## Registre a decisão no instante em que ela acontece

Na [aula 4](../pt-br/04%20-%20A%20%C3%BAltima%20edi%C3%A7%C3%A3o%20de%20Leo.md), compare o título e a revisão depois de cada tentativa de escrita. Na 7, uma negociação aprovada precisa anunciar o método e os cabeçalhos necessários ao painel. Na 12, use somente marcadores fictícios distintos. Um alerta deve indicar a verificação que falhou sem imprimir os valores. [Fonte do diagrama](diagramas/convite.mmd).

### Revisão de 20/12/2026 · registros no .NET 10

A etapa 12 usa [LoggerMessage](https://learn.microsoft.com/en-us/dotnet/core/extensions/logging/source-generation) para o evento 1201. O teste exige duas recusas de entrada e uma consulta de sessão recusada. Há quatro marcadores sintéticos, um por canal. O validador provoca identificador fixo, exposição de consulta e exposição do cabeçalho de autorização em cópias, depois restaura o código e repete a prova. A captura só observa as mensagens formatadas e os campos de texto acessíveis ao provedor em memória.
