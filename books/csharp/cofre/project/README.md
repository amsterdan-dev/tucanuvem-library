# Cofre · mapa de provas

[Livro](../pt-br/Sum%C3%A1rio.md) · [pacote de estudo](../pt-br/arquivos/cofre.tar.gz) · [roteiro editorial](../../../../docs/validacao.md)

Ana deveria abrir seu próprio recibo. Bia recebe o mesmo endereço e continua sem direito ao conteúdo. O laboratório constrói um servidor ASP.NET Core com cliente HTTPS no mesmo contêiner, dois recipientes de cookies, PostgreSQL e um simulador do protocolo S3. As identidades e os dados são fictícios. Cada processo sobe, exerce as rotas e termina. Sem contas externas, porta do host, dados reais ou socket Docker nos serviços.

## Começar e retomar

No Bash desta pasta, reserve um nome Compose livre. Edite somente a extração do aluno quando experimentar. A receita completa de extração está no capítulo 1.

```bash
export COMPOSE_PROJECT_NAME=cofre_estudo_01
docker compose build dev s3
docker compose run --rm -T dev dotnet --version
docker compose run --rm -T dev bash montar 01 aula
docker compose run --rm -T dev bash montar 01 erro
```

A última linha deve devolver 42 por `regra pulso`. O executável `./m` conserva esse retorno. Experimente `./m help`, `./m dotnet --info` e `./m aula 01`. `docker compose run --rm dev bash` ou `./m shell` abre uma sessão. Nela execute `bash montar 05`, `cd /tmp/cofre` e `dotnet run --no-restore`. Investigue no diretório temporário. Nova execução monta de novo as fontes do host. O cache NuGet é preparado na imagem do SDK. Mudou o projeto ou a imagem, refaça o build.

## Ordem, decisão e ensaio

Cada `aulas/NN/Program.cs` é completo. O montador aplica os arquivos C# das aulas até NN em ordem, substituindo nomes repetidos. Os demais arquivos são comuns. A prova de erro usa o arquivo `defeito` daquela etapa em uma cópia isolada. A recuperação usa fontes novas. Cada linha abaixo foi exercitada com `./m aula NN` e por reconstrução. O verificador exige as dez pastas com programa e defeito antes de começar. Compara a linha inteira da regra, inclusive os códigos HTTP quando presentes. O montador de uma aula isolada só exige os programas até ela e recusa destino não vazio.

| Etapa e ponto inicial | Pergunta e observação | Mudança que precisa ser percebida | Transferência |
| --- | --- | --- | --- |
| 01 · pasta vazia | HTTPS responde 204? | Pulso devolve 200 | Certificado de diploma |
| 02 · cliente novo | 401, depois dois nomes distintos | Observador confunde a primeira identidade | Tablet compartilhado |
| 03 · dois cookies | Ficha de outra pessoa falha, cabeçalho CORS depende da origem | Ficha certa no caso errado | Integração de saldo |
| 04 · recibo em memória | 1.024 bytes passam com 204. Com 1.025 ou 1.026 esperamos 422. Campos extras 400 e transporte 413 | Aumentar o teto em dois bytes | Contador mobile |
| 05 · esquema vazio | Antes e depois do commit, D'Ávila só para a dona | Confundir a identidade na busca | Delegação |
| 06 · primeira linha | Um objeto, leitura válida e finalidade distinta recusada | Pedir lote diferente | Restauração |
| 07 · um endereço | 401, 404 e 200. Exigir o corpo e conferir anexo, tipo, nosniff, private e no-store | Usar a dona na prova de recusa | Extrato escolar |
| 08 · uma vaga | 201 e 409, login 429, dois objetos, duas linhas, um aceite | Permitir terceiro recibo | Transferência entre contas |
| 09 · chave antiga | Anel cresce, leitura persiste, senha anterior falha | Exigir crescimento incorreto | Duas réplicas |
| 10 · duas linhas | 503 sem efeito líquido, retomada e auditoria por identidade | Omitir compensação deixa objeto extra | Entrega hospitalar |

Os casos 01, 04, 08 e 10 alteram o comportamento do servidor. Os demais alteram a preparação ou a expectativa da prova. O objetivo é saber se o instrumento percebe a diferença anunciada. Nenhuma execução aceita erro de build como contraprova.

## Conferir a entrega

```bash
docker compose run --rm -T dev bash validar
docker compose --profile entrega run --build --rm -T bancada
docker compose ps
docker compose down
```

A primeira forma curta é `./m validar`, a última é `./m parar`. O perfil entrega executa a última aula com o runtime, sem SDK. Use `docker compose down --volumes` ou `./m descartar` apenas no projeto de estudo que deseja perder. O anel precisa sobreviver a uma parada normal. O banco usa volumes, cada processo remove seu esquema de teste. O Moto é volátil. Em caso de encerramento abrupto descarte apenas o projeto descartável.

Ao mudar fontes, execute `bash scripts/pacote.sh` aqui, depois `bash .github/validar-livro.sh cofre` na raiz do acervo. O anexo contém 38 arquivos. `packages.lock.json` fixa o conjunto do NuGet. A imagem de execução dispensa a negociação opcional de Kerberos no cenário local sem GSS. O executor inclui as oficinas de C# depois da reconstrução base. Ele cria um nome isolado, sobe db e s3, extrai o anexo no SDK e usa `diff` para comparar as etapas e a infraestrutura antes dos testes. O texto Markdown nunca é executado no host. Só o anexo da pasta de idioma vai ao leitor. Mantenha fora dele anel, segredos, credenciais, volumes e logs.

## Oficinas de quem está aprendendo

O capítulo 1 separa a pasta do gabarito da árvore de trabalho. Nos capítulos 2 a 10, a atividade de oficina acrescenta uma prova a `Program.cs`. O gabarito baixa com as asserções de referência. As extensões propostas ficam no texto para a pessoa escrever.

Em bancada descartável, com as imagens construídas, a partir de `project/`, confira os nove recortes com o compilador dentro do SDK. O script extrai apenas o primeiro bloco C# de cada seção “Oficina”, exige uma âncora única e insere o bloco em uma cópia da aula. O texto não comanda o shell da máquina. Ao atualizar o exemplo ou a âncora, confira primeiro qual versão o estudante tem em mãos.

```bash
docker compose run --rm -T -v "$PWD/../pt-br:/pt-br:ro" -v "$PWD/scripts:/editorial:ro" dev bash /editorial/oficinas.sh
```

## Evidência e revisão de 18/12/2026

- SDK 10.0.405, runtime 10.0.16, PostgreSQL 18.7 Alpine, Npgsql 10.0.4, AWSSDK.S3 4.1.100.2, Python 3.13 slim com Moto 5.1.17. Fontes primárias vinculadas aos trechos do livro. A instalação inicial usa rede. A rede de execução é interna.
- Execução incremental em Docker e reconstrução do pacote em composição independente. Dez asserções vermelhas com código 42 e dez recuperações com zero. Imagem de execução concluiu o plantão. Durante a construção, a aula 04 revelou uma variável sem uso. Acrescentamos o controle de título válido desde essa aula. A revisão independente encontrou dois corpos diferentes numa tentativa e sua repetição. A prova usa agora o mesmo recibo e mede 3/3/2 imediatamente após o 201 e novamente após o 404. O parecer final diferencia reversão conhecida de confirmação incerta.
- A observação por HttpClient mede cabeçalhos e sessões, sem emular a aplicação das políticas por um navegador. A disputa permite sobreposição, sem garantir o instante de espera. O histórico persistente cobre os aceites da API. Recusas 404 são contadas em memória. A linha inicial de carga não é um aceite.
- Uso exclusivo em laboratório. Banco com conta de preparação administrativa, simulador sem IAM, certificado de teste local, anel em volume sem proteção adicional, limites de instância e segredo de conta em memória. Sem certificação ASVS, indisponibilidade real do armazenamento, revogação distribuída, prova de retenção, rotação real do banco ou idempotência após resultado incerto. Nenhuma leitura-piloto humana registrada.

## O mesmo número de caixas

No capítulo 4, o título com 58 letras e uma pegada cabe nas 60 unidades UTF-16. Outra letra ultrapassa o limite. A quebra de linha é permitida no texto e recusada no título. No capítulo 10, duas entregas com conteúdo diferente disputam uma vaga. O identificador vencedor deve recuperar a própria via. Uma conexão de guarda retém a trava de Ana enquanto Bia alcança a falha prevista.

O plantão usa [o desenho da recuperação](diagramas/recibos.mmd) e duas leituras independentes. `Documentos` consulta os números no PostgreSQL e `Identificadores` lê o pequeno depósito do ensaio. A prova mantém a recusa por quantidade e verifica também a identidade dos dois recibos preservados e do terceiro criado. Depois da compensação e depois da retomada também relê os dois títulos de Ana e os dois textos. Trocar o conteúdo mantendo todos os identificadores deve falhar em `regra vias preservadas compensacao` ou `regra vias preservadas retomada`, conforme o momento da troca.

## Aula 04 · dois valores para o mesmo campo

No .NET 10, a opção [AllowDuplicateProperties](https://learn.microsoft.com/dotnet/api/system.text.json.jsonserializeroptions.allowduplicateproperties?view=net-10.0) permite exigir uma decisão no momento da leitura. O verificador editorial troca a opção em cópia isolada e exige 42 com `regra texto duplo esperado 400 obtido 204`. Na montagem normal, procure 400 na prévia e, desde a aula 08, 400 na gravação e contagens intactas. O ensaio cobre propriedades repetidas no objeto tipado, sem pressupor a política de outros consumidores.
