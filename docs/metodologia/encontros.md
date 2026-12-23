# Encontros · auditoria do projeto e das aulas

19/12/2026 · Acervo `7ad1532` · [Referência](../../books/csharp/mymeetings/project/README.md) · [Edição em português](../../books/csharp/mymeetings/pt-br/Sum%C3%A1rio.md) · [Padrão de estudo](../didatica.md) · [Critérios de escrita](escrita.md#como-revisar).

A auditoria abaixo registra o estado anterior à [correção local](#correção-local).

**Parecer local da auditoria.** O Encontros atende em parte ao padrão atual. Recomendo corrigir primeiro a reentrega de aprovações na referência. Uma mensagem já recebida impediu a publicação de um segundo grupo. A versão das aulas concluiu essa mesma sequência, mas a suíte PostgreSQL deixou passar uma alteração que quebrava a proteção. Para o leitor, as prioridades são conseguir iniciar e retomar o estudo com Docker e entender a proposta de Lia antes de conhecer os módulos.

[Projeto de referência](#1-projeto-de-referência) · [Livro](#2-livro-e-projeto-do-estudante) · [Capítulos](#revisão-por-capítulo) · [Amostras](#três-amostras-para-a-revisão) · [Prioridades](#ordem-de-trabalho).

## 1. Projeto de referência

### De onde veio a aplicação

O acervo guarda a versão modernizada de [Modular Monolith with DDD, de Kamil Grzybek](https://github.com/kgrzybek/modular-monolith-with-ddd/tree/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8). Conferi a ancestralidade de `91c8ef2` no clone local `mymeetings`. A árvore de `195a276` é `48e826f4a1d684354ba8efaea7aeed7aec1a5235`, a mesma importada em `f03f4f2`. Desde então mudaram apenas `README.md`, `m`, `compose.provas.yaml`, `scripts/test-release.sh` e `scripts/test-web.sh` dentro da referência. Preserve a [licença MIT](../../books/csharp/mymeetings/project/LICENSE), os créditos, o [histórico dos desenhos](../auditoria-estudos.md) e a distinção entre a obra original, a adaptação e as aulas.

As provas começaram em cópias de `git archive`, sem configuração pessoal. Usei Docker Engine 29.10.2 e Compose 5.8.1. O SDK, o banco, o navegador e os clientes HTTP rodaram em contêineres. Quando duas provas pediram a última rede automática ao mesmo tempo, a web falhou antes de subir. A repetição em série passou. Nos ensaios adicionais usei nomes exclusivos, sub-redes próprias e nenhuma porta publicada. Nenhuma rede preexistente foi removida.

### Provas da referência

| Prova | Resultado observado | Alcance |
| --- | --- | --- |
| `./m help`, `./m dotnet --version`, `./m shell` | SDK 10.0.405, UID 1000, diretório `/work` | Os argumentos chegaram ao contêiner. A [bancada de testes](../../books/csharp/mymeetings/project/compose.provas.yaml) usa uma cópia independente |
| `./m test` em Release | 290 aprovações somadas por assembly, 132 de unidade, 118 de arquitetura e 40 de integração, com PostgreSQL 18.7 e migrations | O [executor](../../books/csharp/mymeetings/project/scripts/test-release.sh) usa o SDK. Não executei NUKE no host |
| `./m web` | 2 de 2 em Chromium. Contrato vivo comparado ao recorte da interface, cliente regenerado com Orval 8.53.0, comparação byte a byte e tipos aprovados | Os [cenários](../../books/csharp/mymeetings/project/tests/e2e/meetings.spec.ts) cobrem cadastro, confirmação no Mailpit, acesso de membro recusado com 403, aprovação, repetição com 409 e catálogo. O teste estreito verifica título, imagem e largura |
| Observabilidade | Repeti os dois cenários com o [ambiente de métricas](../../books/csharp/mymeetings/project/compose.observability.yaml). O Grafana entregou `mymeetings-overview`. Prometheus contou um envio e uma aprovação. Uma consulta ao Tempo pelo ID da proposta passou de zero a três rastros | Encontrei envio e aprovação com outbox, inbox e processamento interno. Outra tentativa de aprovação também produz rastro. Contar rastros não mede aprovações. A consulta ao painel foi pela API |
| Reinício | A segunda execução de `seed-web-demo.sh` reconheceu as duas contas existentes. Após `down` e nova subida, a consulta pelo mesmo ID encontrou um único grupo e as contas foram reconhecidas de novo | Mesmo projeto e volumes preservados. Não houve reinício da máquina |
| [Compose Watch](../../books/csharp/mymeetings/project/compose.dev.yaml) | Salvei alterações na abertura Solid e na rota de prontidão em `Startup.cs`. A nova frase chegou ao HTML. O log informou que aplicou o C#, mas a rota antiga ainda devolvia 200 e a nova, 404. Reiniciei apenas o backend. A nova passou a devolver 200 | Sincronizar arquivos e atualizar o código não executa novamente o registro de endpoints feito na partida. Conferi o HTML por HTTP, sem provar a manutenção de estado numa aba aberta |
| Homologação em rede privada | Imagens Release, migrador, Caddy com CA verificada, prontidão, HTML, HSTS e cookie antifalsificação com Secure e HttpOnly. O backup recuperou duas contas em um volume vazio. A repetição no banco preenchido foi recusada | Gerei material efêmero em Node no Docker e testei HTTPS pela rede do gateway. Exercitei `build`, `seed`, `backup` e `restore` do [script](../../books/csharp/mymeetings/project/scripts/staging.sh). A subida e o cliente HTTPS foram adaptados à bancada. Não troquei versões de imagem |

**O que merece permanecer.** O [teste de aprovações](../../books/csharp/mymeetings/project/src/Modules/Administration/Tests/IntegrationTests/MeetingGroupProposals/MeetingGroupProposalTests.cs) segura a linha, espera duas sessões bloqueadas e então as libera. Exige uma decisão vencedora, uma recusa de negócio e uma mensagem de aceitação com o ID da proposta. O [decorador](../../books/csharp/mymeetings/project/src/Modules/Administration/Infrastructure/Configuration/Processing/UnitOfWorkCommandHandlerDecorator.cs) põe a leitura com bloqueio e a gravação na mesma transação. Já a [disputa pela última vaga](../../books/csharp/mymeetings/project/src/Modules/Meetings/Tests/IntegrationTests/Meetings/MeetingCapacityTests.cs) identifica os dois participantes no final. A simples contagem de vagas deixaria passar a promoção da pessoa errada.

### Uma aprovação antiga impede a próxima

O teste da tela cobre duas tentativas de **decidir** a mesma proposta. Há outro momento em que algo pode se repetir. A administração já decidiu uma única vez, enviou a notícia e o módulo de encontros já a guardou. O processo pode parar antes que a administração consiga anotar que terminou o envio. Ao recomeçar, ela envia a mesma notícia de novo. O que acontece à proposta de outra pessoa?

Reproduzi essa janela em uma cópia isolada com `docker-compose.yml`, `compose.test.yaml` e a preparação de [test-web.sh](../../books/csharp/mymeetings/project/scripts/test-web.sh). Usei Chromium e PostgreSQL reais. A falha foi induzida no **estado do banco de teste**. Não medi a frequência de quedas reais.

1. Execute apenas o cenário de cadastro e aprovação com o filtro `-g 'cadastro por'` do Playwright. Conserve o ambiente. Guarde em uma tabela auxiliar o par `id` e `processeddate` da única linha de tipo `MeetingGroupProposalAcceptedNotification` em `administration.outboxmessages`. Confira que já há uma entrada de mesmo ID em `meetings.inboxmessages` e que o grupo apareceu.
2. Só nesse banco descartável, volte a `NULL` a data de processamento daquela saída. Mantenha a entrada e o grupo. Aguarde dez segundos. Repita o cenário com novo cadastro e nova proposta. Confira a operação que expirou e a restrição indicada nos logs.
3. Como controle, restaure a data exata guardada para a primeira saída, sem tocar na segunda. Consulte os mesmos quatro valores até o segundo grupo aparecer. Descarte a bancada. A intervenção é um controle experimental. Nunca marque envios como concluídos em uma base real por esse procedimento.

| Ponto observado | Saídas de aprovação | Dessas, pendentes | Entradas com os mesmos IDs | Grupos |
| --- | ---: | ---: | ---: | ---: |
| Primeira aprovação visível | 1 | 0 | 1 | 1 |
| Reentrega após dez segundos | 1 | 1 | 1 | 1 |
| Segunda aprovação, expirou a espera de 45 s por “Ver grupo” | 2 | 2 | 1 | 1 |
| Restauração da primeira data, sem reenviar o pedido | 2 | 0 | 2 | 2 |

**Por que acontece.** O [remetente](../../books/csharp/mymeetings/project/src/Modules/Administration/Infrastructure/Configuration/Processing/Outbox/ProcessOutboxCommandHandler.cs) ordena as pendências da mais antiga para a mais recente. Só grava a data depois de publicar. O [evento de aprovação](../../books/csharp/mymeetings/project/src/Modules/Administration/Application/MeetingGroupProposals/AcceptMeetingGroupProposal/MeetingGroupProposalAcceptedNotificationHandler.cs) conserva o identificador. O [destinatário](../../books/csharp/mymeetings/project/src/Modules/Meetings/Infrastructure/Configuration/EventsBus/IntegrationEventGenericHandler.cs) tenta inserir de novo a mesma chave primária. Os registros da API indicaram violação de unicidade. A exceção volta pelo [barramento em memória](../../books/csharp/mymeetings/project/src/BuildingBlocks/Infrastructure/EventBus/InMemoryEventBus.cs). A iteração termina antes da segunda saída. A restrição protegeu a primeira entrada. Ainda faltou garantir que as demais continuassem a ser entregues.

**Critério de correção.** Acrescentar uma prova que falhe com os quatro valores da terceira linha. A reentrega de mesmo ID, tipo e conteúdo deve ser reconhecida sem disparar outra criação de grupo. A segunda proposta deve avançar sem intervenção. Distinguir um ID reutilizado com conteúdo divergente e uma indisponibilidade do banco. Ignorar toda exceção ocultaria ambas. Demonstrar também o sentido Meetings → Administration, que tem [outro receptor](../../books/csharp/mymeetings/project/src/Modules/Administration/Infrastructure/Configuration/EventsBus/IntegrationEventGenericHandler.cs). Só provoquei a reentrega da aprovação.

### Outras pendências do projeto

| Prioridade | Evidência | Como encerrar |
| --- | --- | --- |
| Alta · preparar o ambiente | Executei o bloco de criação de `.env` do [README](../../books/csharp/mymeetings/project/README.md#run-the-release-checkpoint-with-docker-compose) em Bash com OpenSSL indisponível. O gerador falhou, o `printf` retornou 0 e criou um arquivo só com a parte fixa da senha. A guarda por existência impede uma nova geração | Gerar no Docker, conferir o resultado antes de gravar e proteger configuração própria. Provar a primeira execução, falha do gerador e repetição |
| Alta · recuperar uma tentativa interrompida | Na [homologação](../../books/csharp/mymeetings/project/scripts/staging.sh), a mesma ausência deixou um arquivo vazio. Primeira saída 127. A repetição saiu com 1 porque `noclobber` impede sobrescrever o arquivo | Escrever em temporário, instalar só o resultado válido e orientar a recuperação sem substituir chaves em uso. Cobrir também a falha do segundo arquivo |
| Alta · desenvolvimento sem ferramentas locais | A seção do laboratório explica o comando completo e `./m`. A manutenção do contrato pede npm local. O [diagnóstico da API](../../books/csharp/mymeetings/project/scripts/test-checkpoint.py) chama Docker a partir do Python. A homologação pede curl e OpenSSL | Mostrar como alterar e exportar uma operação, persistir o cliente, executar o diagnóstico e validar TLS só com Bash e Docker. Separar a orquestração Compose do código de prova. Conservar a CLI livre e os comandos expandidos |
| Média · começar por um marco | Os [oito marcos](../../books/csharp/mymeetings/project/docs/checkpoints-do-livro.md) estão no clone local de modernização. Não há essas branches no acervo. O leitor público não distribui `project/` | Manter o histórico como referência do autor. Oferecer retomadas da solução construída nas aulas e testar a partir dos downloads públicos |


## 2. Livro e projeto do estudante

### A primeira leitura

Sem abrir os capítulos, o leitor sabe que alguém propõe e outra pessoa decide. Ainda precisa deduzir o que o grupo oferece, por que uma pessoa proporia um grupo e o que outra pessoa procura no catálogo. A abertura exige uma lembrança de dois outros livros. Em seguida aparecem cinco nomes em inglês, schemas, Identity, fachadas e filas. “Vamos reconstruir o MyMeetings atualizado” ainda permite esperar uma cópia da aplicação privada.

O próprio [capítulo 1](../../books/csharp/mymeetings/pt-br/01%20-%20Da%20proposta%20ao%20primeiro%20ambiente.md) já tem a cena que resolve boa parte do problema. Lia quer reunir pessoas em Recife. Traga essa intenção para a apresentação, acrescente quem procura o grupo e deixe o leitor prever em qual momento ele deveria aparecer. Só depois relacione o problema aos outros volumes. A ficha indica o projeto de referência e o autor original. Ao rever a edição, aplicar a assinatura editorial Tucanuvem ao texto da coleção, mantendo o crédito de Kamil Grzybek, a licença e as atribuições das figuras.

### Dois programas que respondem à mesma pergunta

| Questão | Referência guardada no acervo | Solução do estudante |
| --- | --- | --- |
| O que se constrói? | `src/CompanyName.MyMeetings.sln`. Módulos da aplicação modernizada, com vários processos internos | `MyMeetings.slnx`, criado do zero. As aulas escolhem uma parte do negócio, ampliam a solução e criam seus próprios testes |
| Quem pode se inscrever? | O ensaio de capacidade cria membros do grupo, inclui o organizador na lotação e disputa a vaga restante | O [capítulo 13](../../books/csharp/mymeetings/pt-br/13%20-%20Abra%20as%20inscri%C3%A7%C3%B5es%20e%20proteja%20a%20%C3%BAltima%20vaga.md) simplifica a participação. Uma conta confirmada pode se inscrever. O teste de uma vaga começa com uma vaga disponível |
| Qual ID seguir? | O [grupo](../../books/csharp/mymeetings/project/src/Modules/Meetings/Domain/MeetingGroups/MeetingGroup.cs) usa o valor do ID da proposta | A partir do [capítulo 11](../../books/csharp/mymeetings/pt-br/11%20-%20Publique%20o%20grupo%20no%20cat%C3%A1logo.md), `meetinggroups.id` é próprio e `proposal_id` conserva a ligação. O script do capítulo exige IDs diferentes |
| Como a notícia volta? | A aprovação atravessa o barramento em memória e a inbox. A falha de reentrega ficou visível no ensaio acima | `ProposalDeliveryWorker` chama `PostgresApprovalInbox.ApplyAsync` e confirma a saída após a chamada. O recibo e o grupo são gravados na mesma transação. A repetição encontra o recibo e pode concluir o envio |
| Até onde vai a comparação? | A referência preserva vários casos de uso do autor, inclusive em Payments | A edição usa eventos para assinaturas e prazos de 30 dias. O [capítulo 17](../../books/csharp/mymeetings/pt-br/17%20-%20Renove%20a%20assinatura%20e%20respeite%20o%20vencimento.md) explicita a diferença em relação aos meses do original. O pagamento é simulado |

Use os nomes técnicos ao comparar as versões. No começo de uma aula basta declarar que faremos uma adaptação e qual comportamento poderemos comprovar. Os números de testes de uma solução não medem a cobertura da outra.

### Como reproduzir a auditoria

1. Exporte uma cópia limpa do acervo na revisão indicada. Rode `bash .github/validar-livro.sh mymeetings` na raiz. O [reconstrutor](../../.github/casos/reconstruir.py) confere os blocos e pacotes com o [registro](../../.github/casos/mymeetings.json). O [executor](../../.github/casos/compilar.sh) aplica deltas em ordem e escolhe quais versões do backend construir. Os capítulos 2 e 3 são de modelagem. Seus exercícios independentes não rodam nessa sequência.
2. Para inspecionar os arquivos, repita a primeira chamada de Docker do [verificador](../../.github/casos/verificar.sh) com `mymeetings` e uma pasta de saída vazia montada em `/etapas`. Sobreponha o conteúdo de `01` até `26` em uma pasta de trabalho, incluindo os arquivos ocultos. Os anexos são incrementais. Não copie a referência para completar a pasta.
3. Para o controle da interface, use `compose.yaml`, `compose.web.yaml`, `compose.openapi.yaml` e `compose.web-tests.yaml` da solução montada. Escolha outro nome de projeto, desative a leitura automática de `.env` e gere os valores temporários dentro do Docker. Retire as portas externas com uma sobreposição só da bancada. Na rede Compose, compare `http://api:8080/openapi/v1.json` com o JSON versionado usando a mesma ordenação, indentação e quebra de linha de `scripts/export-openapi.py`. Usei Python 3.13 em Docker. Execute `npm run check:client` em `web-tools`, construa e inicie `web`, provisione o moderador pela entrada padrão da API e rode `playwright` como em `scripts/test-web.sh`.
4. Na mesma bancada, reproduza a perda de confirmação **só na cópia descartável**. Guarde o ID da saída de aprovação já entregue. Volte a `NULL` apenas `published_at` dela em `administration.approval_outbox_messages`. Confira os quatro números da tabela anterior com as tabelas desta edição. Depois rode de novo só o teste “cadastra, confirma” com uma nova proposta. Descarte apenas os volumes do ensaio.

### Evidências e limites

| Ensaio | Resultado |
| --- | --- |
| Reconstrução | 26 etapas, 19 anexos incrementais e 203 arquivos na árvore reconstruída. O verificador executou 50 testes mais sete com PostgreSQL no capítulo 22. Repeti os 57 em conjunto na versão do capítulo 26, com banco vazio e aplicação das migrations antes da suíte. Todos passaram |
| [Contrato e navegador](../../books/csharp/mymeetings/pt-br/23%20-%20Verifique%20o%20OpenAPI%20e%20o%20fluxo%20no%20Chromium.md) | A API final expôs 19 caminhos. O JSON canônico coincidiu com o contrato. Orval, build e tipos passaram. Três cenários aprovados em Chromium, incluindo HTML inicial, cadastro e moderação em sessões separadas e leitura no servidor |
| Repetição da aprovação | Em ordem de saídas, pendências, recibos e grupos, medi `1, 0, 1, 1` no controle. Oito segundos depois de reabrir a entrega, medi `1, 0, 1, 1`. O novo cenário de cadastro e aprovação passou, com `2, 0, 2, 2`. A edição continuou entregando. Não testei mensagens adulteradas com o mesmo ID |
| [Fronteiras e CI](../../books/csharp/mymeetings/pt-br/24%20-%20Leve%20as%20verifica%C3%A7%C3%B5es%20para%20a%20CI.md) | O teste de fronteiras passou, recusou a referência de Payments.Domain para Meetings.Domain sugerida no exercício e voltou a passar após sua retirada. O actionlint 1.7.9 aceitou o YAML, recusou `needs: releases` por apontar para um job inexistente e aceitou a restauração. O workflow de exemplo não foi disparado no GitHub |
| Navegação e recursos | 140 referências Markdown locais com destino existente, incluindo 19 downloads e 33 usos de imagem com texto alternativo. Há 16 imagens distintas no corpo. A capa fica no cartão. `event-storming-payments.jpg` está disponível, mas o 15 usa a variante de alta resolução. Manter a licença. Conferir a finalidade da outra antes de qualquer remoção |

**Cobertura.** Conferi sintaxe dos scripts Python das etapas e Bash da versão final. O teste da interface usou as imagens da aplicação do estudante. O gerador de valores de teste e o acesso ao OpenAPI foram adaptados para dispensar ferramentas instaladas no host. Não montei o socket do Docker nos contêineres. As provas não equivalem a executar todos os comandos da prosa, nem os roteiros Python que orquestram o Docker, cada interface intermediária, o Watch do aluno ou os cenários completos de observabilidade e restauração da edição. Watch, telemetria e restauração da referência têm evidências próprias. Não houve leitura-piloto nem revisão externa dos links da bibliografia.


### Uma solução incorreta que ainda passava

O teste `Reentrega_antes_do_ack_abre_uma_unica_avaliacao` cobre a **ida**, de Meetings para Administration. Os ensaios de reaplicação dos capítulos 9 e 11 cobrem a **volta** com scripts próprios. O [capítulo 22](../../books/csharp/mymeetings/pt-br/22%20-%20Teste%20as%20fronteiras%20com%20PostgreSQL%20em%20Release.md) permite observar a diferença. Fiz uma cópia da edição final e retirei apenas `ON CONFLICT DO NOTHING` de `PostgresApprovalInbox.RecordReceiptAsync`. Os sete testes PostgreSQL passaram com a versão defeituosa. Isso delimita o alcance da suíte de integração. Não invalida os exercícios anteriores.

Para repetir a contraprova, monte a solução em uma pasta descartável, com PostgreSQL migrado e um banco de teste independente. Dentro de `tests/MyMeetings.PostgreSql.Tests/ProposalPersistenceTests.cs`, acrescente o seguinte método à classe já existente. Use os mesmos auxiliares do teste de persistência. O caso cria uma proposta em Meetings e simula a chegada da decisão. A segunda chamada deve receber **o mesmo objeto**. Criar uma nova decisão mudaria a pergunta.

```csharp
[Test]
public async Task MesmaAprovacaoChegaDuasVezes()
{
    var proposal = NewProposal();
    var u = new PostgresProposalUnitOfWork(dataSource);
    await u.AddAsync(proposal, Cancellation);
    await u.CommitAsync(Cancellation);
    var receiver = new PostgresApprovalInbox(dataSource);
    var decision = new MyMeetings.Administration.IntegrationEvents.MeetingGroupProposalAccepted(
        Guid.NewGuid(), proposal.Id.Value, DateTimeOffset.UtcNow);
    Assert.That(await receiver.ApplyAsync(decision, Cancellation), Is.True);
    Assert.That(await receiver.ApplyAsync(decision, Cancellation), Is.False);
    await using var check = dataSource.CreateCommand("""
        SELECT (SELECT count(*) FROM meetings.meetinggroups WHERE proposal_id = @id),
               (SELECT count(*) FROM meetings.approval_inbox_messages
                 WHERE proposal_id = @id AND message_id = @msg)
        """);
    check.Parameters.AddWithValue("id", proposal.Id.Value);
    check.Parameters.AddWithValue("msg", decision.MessageId);
    await using var row = await check.ExecuteReaderAsync(Cancellation);
    Assert.That(await row.ReadAsync(Cancellation), Is.True);
    Assert.That((row.GetInt64(0),row.GetInt64(1)),Is.EqualTo((1L,1L)));
}
```

Com o serviço `integration-tests` de `compose.tests.yaml`, reconstruído depois de cada mudança, ou com a bancada SDK do verificador, filtre pelo nome `MesmaAprovacaoChegaDuasVezes`. Usei a segunda forma. Com a linha removida, a segunda chamada falhou com SQLSTATE `23505` na restrição `approval_inbox_messages_pkey`. Com a linha restaurada, passou e o banco conservou um recibo e um grupo para a proposta. A prova do método sozinha não demonstra que o remetente confirmou a saída. Foi por isso que também acompanhei o processamento no programa em execução.

### Montagem, diagnóstico e retomada

| Prioridade | Passagem e obstáculo | Correção e repetição |
| --- | --- | --- |
| Alta | [01](../../books/csharp/mymeetings/pt-br/01%20-%20Da%20proposta%20ao%20primeiro%20ambiente.md), preparação. Sem OpenSSL, reproduzi a atribuição com resultado vazio, saída zero e `.env` persistente. A segunda tentativa pula a geração. Aqui falta todo o valor, enquanto a referência ainda grava uma parte fixa | Gerar em contêiner e interromper se o resultado não for válido. Orientar quem já criou o arquivo. Testar criação, repetição, falha e retomada sem alterar configuração própria |
| Alta | [01](../../books/csharp/mymeetings/pt-br/01%20-%20Da%20proposta%20ao%20primeiro%20ambiente.md), arquivo de exclusão. `meetings()` grava o bloco 2 de Bash integralmente como `.dockerignore`. Medi 19 linhas em vez das quatro do arquivo solicitado. Falta `.gitignore` até o pacote 9. O bloco ainda inclui padrões válidos, de modo que compilar não detecta a troca | Extrair os dois conteúdos separadamente, ignorar comandos de geração de dados locais e comparar com a árvore criada a partir dos templates reais. Na montagem separada com os templates do SDK e os arquivos corretos, o Compose recusou o valor vazio. Com a configuração gerada no Docker, observei vida e prontidão em `200/200`, `200/503` com banco parado e `200/200` após iniciar o banco. Reaplicar o migrador manteve uma linha no histórico |
| Alta | [06](../../books/csharp/mymeetings/pt-br/06%20-%20Separe%20escrita%20e%20leitura%20com%20CQRS.md) e [07](../../books/csharp/mymeetings/pt-br/07%20-%20Atravesse%20o%20pipeline%20do%20comando.md) já chamam Python local. [08](../../books/csharp/mymeetings/pt-br/08%20-%20Leve%20a%20proposta%20de%20Meetings%20at%C3%A9%20Administration.md) acrescenta tar e scripts Python que chamam `docker compose`. O Make aparece no [21](../../books/csharp/mymeetings/pt-br/21%20-%20Edite%20no%20Zed%20com%20hot%20reload%20no%20Docker.md). Os atalhos Bash de testes ainda dependem de OpenSSL. Não há `./m` progressivo | Manter a orquestração em Bash, rodar clientes HTTP, extração e consultas em contêineres. Fornecer ao cliente o endereço interno. Executar Compose pelo lado de fora. Explicar o comando completo antes de acrescentá-lo a `./m`. Preservar `dotnet` e o shell livres |
| Alta | [08](../../books/csharp/mymeetings/pt-br/08%20-%20Leve%20a%20proposta%20de%20Meetings%20at%C3%A9%20Administration.md), [15](../../books/csharp/mymeetings/pt-br/15%20-%20Da%20cobran%C3%A7a%20%C3%A0%20assinatura%20ativa.md) e [19](../../books/csharp/mymeetings/pt-br/19%20-%20Gere%20o%20cliente%20TypeScript%20e%20renderize%20a%20primeira%20interface.md). A edição chega a 42 arquivos reconstruídos no 7 e passa a entregar mudanças em pacotes. O 8 traz 18 arquivos, dez novos. No 15 chegam 37, incluindo 21 de C#. O 19 adiciona 20 arquivos novos. Há mapas úteis, mas a montagem exige todas as etapas anteriores | Separar as decisões que o aluno vai implementar da infraestrutura fornecida. Antes de extrair, pedir uma previsão com resultado verificável. Criar retomadas após 7, 14 e 20. Gerá-las usando a edição, sem `.env`, banco pessoal ou pastas de build. Conferir que os capítulos 8, 15 e 21 funcionam a partir delas |
| Alta | [19 a 26](../../books/csharp/mymeetings/pt-br/19%20-%20Gere%20o%20cliente%20TypeScript%20e%20renderize%20a%20primeira%20interface.md). O verificador de capítulos considera se houve mudança no backend. Não executa a sequência de cliente, navegador e operação só porque o hash do pacote confere. Os jobs da referência usam outra árvore | Adicionar verificações específicas nas etapas de interface. Demonstrar que uma mudança no contrato ou no cliente interrompe a etapa certa. Guardar a contraprova de reentrega nas provas de PostgreSQL da edição e a de continuidade no processo em execução |
| Média | [03](../../books/csharp/mymeetings/pt-br/03%20-%20Desenhe%20as%20fronteiras%20do%20mon%C3%B3lito%20modular.md) e [15](../../books/csharp/mymeetings/pt-br/15%20-%20Da%20cobran%C3%A7a%20%C3%A0%20assinatura%20ativa.md). As figuras têm texto alternativo e créditos. Os detalhes dos quadros originais são densos. A edição não contém nenhum bloco Mermaid | Preservar os originais e distinguir adaptação, tradução e figura histórica. Acrescentar recortes pequenos em português para as decisões que o aluno precisa seguir. Descrever o mesmo percurso em palavras. Conferir em tela estreita, nos dois temas. O [registro do leitor](memoria.md#escrita-e-revisão-da-tucanuvem) documenta a exibição de Mermaid como código. Fornecer uma figura renderizada junto da fonte até existir suporte |

### Revisão por capítulo

As propostas abaixo orientam uma próxima edição. As tabelas de ensaio identificam o que de fato foi executado.

| Capítulo | O que já ensina bem | Onde aprofundar e como verificar |
| --- | --- | --- |
| [01 · Ambiente](../../books/csharp/mymeetings/pt-br/01%20-%20Da%20proposta%20ao%20primeiro%20ambiente.md) | Lia no Recife dá uma finalidade ao sistema. A parada do banco separa vida de prontidão | Traga a cena para antes do mapa. Antes de parar o banco, peça duas previsões HTTP. Explique por que o processo pode responder enquanto a consulta não funciona |
| [02 · Event Storming](../../books/csharp/mymeetings/pt-br/02%20-%20Modele%20a%20proposta%20com%20Event%20Storming.md) | O quadro acompanha a proposta e distingue intenção e fato | Dê a Rui e Lia propostas com nomes iguais. Deixe o aluno recompor os fatos de cada uma pelos IDs. Identifique rejeição como possibilidade do modelo e delimite as rotas implementadas |
| [03 · C4](../../books/csharp/mymeetings/pt-br/03%20-%20Desenhe%20as%20fronteiras%20do%20mon%C3%B3lito%20modular.md) | A comparação entre a visão original e a adaptação distingue uma caixa C4 de um contêiner Docker. A experiência com visibilidade é concreta | Comece por uma pergunta por desenho. Peça que o leitor aponte a fronteira que um acesso SQL direto atravessaria mesmo com os projetos C# separados. Verifique qual permissão produz a recusa |
| [04 · Primeira entrada HTTP](../../books/csharp/mymeetings/pt-br/04%20-%20Abra%20a%20primeira%20entrada%20HTTP%20de%20Meetings.md) | Retirar o registro da fachada produz uma falha diferente de errar a rota | Apresente sem legenda três saídas, `200 []`, `404` e `500`. Só depois mostre o log da dependência ausente. O aluno deve localizar qual requisição chegou à rota |
| [05 · Agregado](../../books/csharp/mymeetings/pt-br/05%20-%20Modele%20a%20proposta%20como%20um%20agregado.md) | A recusa da segunda aprovação protege uma transição e a remoção da guarda testa a prova | Dê duas propostas do mesmo membro na mesma cidade. Peça identificar o que é igual por valor e o que são duas propostas. Explique por que a tela ainda mostra uma lista vazia |
| [06 · CQRS](../../books/csharp/mymeetings/pt-br/06%20-%20Separe%20escrita%20e%20leitura%20com%20CQRS.md) | Comparar recibo e lista e reiniciar o processo mostra o limite do armazenamento em memória | Acompanhe o mesmo ID no corpo da resposta, na lista e depois da reinicialização. Evite que a perda seja atribuída à separação de comandos e consultas. Retome esse ID no 8 com outro armazenamento |
| [07 · Caminho do comando](../../books/csharp/mymeetings/pt-br/07%20-%20Atravesse%20o%20pipeline%20do%20comando.md) | O caso de falha depois de preparar o lote esclarece o descarte. O texto distingue preparar e confirmar | Interrompa a leitura entre os 21 blocos. Percorra uma entrada válida e outra recusada. Desenhe a ordem de entrada dos decorators e o retorno. Troque a posição do log e pergunte qual recusa ficará invisível |
| [08 · Entrega](../../books/csharp/mymeetings/pt-br/08%20-%20Leve%20a%20proposta%20de%20Meetings%20at%C3%A9%20Administration.md) | O quadro de estados diferencia gravar, receber e avaliar. A falha no segundo INSERT tem alvo preciso | Antes de aplicar o pacote, peça escrever a menor transação que preserve o par proposta e mensagem. Depois compare com `PostgresProposalUnitOfWork`. Confronte o primeiro `received_at` com o da repetição |
| [09 · Aprovação](../../books/csharp/mymeetings/pt-br/09%20-%20Autorize%20e%20aplique%20a%20aprova%C3%A7%C3%A3o.md) | Separa autorização, concorrência e falha na mensagem de saída | Dê ao aluno duas contas autorizadas e uma sem permissão. Confronte quem foi recusado antes de decidir com quem perdeu a disputa. Repita só a mensagem vencedora e explique por que é outro experimento |
| [10 · Identidade](../../books/csharp/mymeetings/pt-br/10%20-%20Cadastre%2C%20confirme%20e%20autentique%20uma%20conta.md) | Cadastro, confirmação e sessão têm etapas próprias | Retire uma condição de cada vez. Compare conta sem confirmação, pessoa autenticada sem permissão e escrita sem comprovação antifalsificação. Registre a etapa da recusa sem copiar dados sensíveis |
| [11 · Catálogo](../../books/csharp/mymeetings/pt-br/11%20-%20Publique%20o%20grupo%20no%20cat%C3%A1logo.md) | A migração aproveita aprovações anteriores e o roteiro já verifica duas entregas | Produza uma ficha com ID da proposta, ID da mensagem, ID do grupo e criador. Explique por que comparar só a quantidade de grupos deixaria passar uma troca. Repita a entrega em teste de integração |
| [12 · Agenda](../../books/csharp/mymeetings/pt-br/12%20-%20Organize%20o%20primeiro%20encontro%20do%20grupo.md) | A mesma hora em dois fusos e a conta sem permissão separam instante e autoria | Antes de rodar, peça um intervalo inválido por começar agora e outro por ter duração zero. Só depois combine a regra de tempo com a permissão de quem agenda |
| [13 · Última vaga](../../books/csharp/mymeetings/pt-br/13%20-%20Abra%20as%20inscri%C3%A7%C3%B5es%20e%20proteja%20a%20%C3%BAltima%20vaga.md) | A explicação de por que a chave composta não protege a capacidade é forte | Em duas colunas desenhe a leitura das duas contas antes do bloqueio e depois dele. Compare o ID do `201` com o da linha gravada. Peça prever o retorno se a vencedora repetir o pedido |
| [14 · Espera](../../books/csharp/mymeetings/pt-br/14%20-%20Cancele%20inscri%C3%A7%C3%B5es%20e%20promova%20a%20lista%20de%20espera.md) | A promoção ocorre com o cancelamento na mesma transação | Com três pessoas, compare um cancelamento sem inscrição, o cancelamento da inscrita e a repetição dele. A primeira da fila entra uma só vez. A segunda permanece na posição 1 |
| [15 · Assinatura](../../books/csharp/mymeetings/pt-br/15%20-%20Da%20cobran%C3%A7a%20%C3%A0%20assinatura%20ativa.md) | O intervalo entre pagamento e permissão de agendar ensina uma consequência do processamento assíncrono | Divida o pacote de 37 arquivos em três investigações. Primeiro a cobrança pendente, depois a confirmação, por fim a entrega a Meetings. Exija um comprovante diferente para cada pergunta |
| [16 · Projeção](../../books/csharp/mymeetings/pt-br/16%20-%20Projete%20e%20reconstrua%20a%20consulta%20de%20cobran%C3%A7as.md) | A tabela liga cada pergunta à fonte que pode respondê-la | Antes de reconstruir, guarde dois IDs, titulares e valores de estado. Compare as linhas e o número de eventos depois da reconstrução. Uma lista de tamanho igual pode conter a cobrança de outra pessoa |
| [17 · Renovação](../../books/csharp/mymeetings/pt-br/17%20-%20Renove%20a%20assinatura%20e%20respeite%20o%20vencimento.md) | A renovação antecipada conserva os dias restantes e o teste injeta tempo | Complete o exemplo dos dias 15 e 25 com o instante exato do vencimento. Separe a repetição do mesmo UUID de uma segunda renovação criada com outro. Mostre como retornar ao relógio normal |
| [18 · OpenAPI](../../books/csharp/mymeetings/pt-br/18%20-%20Formalize%20o%20contrato%20HTTP%20com%20OpenAPI.md) | Tornar explícita a forma da resposta preservando o JSON é uma boa comparação | Alterar só uma descrição e depois o nome de um campo. As duas mudanças podem alterar o snapshot. Peça demonstrar qual exige adaptar o consumidor |
| [19 · Cliente e SSR](../../books/csharp/mymeetings/pt-br/19%20-%20Gere%20o%20cliente%20TypeScript%20e%20renderize%20a%20primeira%20interface.md) | Ler o HTML sem JavaScript isola o que o servidor já entregou | Faça seguir uma única requisição do navegador ao servidor web e daí à API. Separe os erros de geração do cliente, de acesso à sessão e de renderização. Dê ao aluno uma rota para ligar antes da solução pronta |
| [20 · Navegador](../../books/csharp/mymeetings/pt-br/20%20-%20Cadastre%2C%20confirme%20e%20aprove%20pelo%20navegador.md) | Membro e moderador enxergam estados distintos da mesma proposta | Peça capturar o instante em que a decisão existe mas a lista ainda não mudou. Diferencie uma página antiga de processamento pendente consultando novamente o mesmo ID. Não prometa que esse intervalo sempre será visível |
| [21 · Watch](../../books/csharp/mymeetings/pt-br/21%20-%20Edite%20no%20Zed%20com%20hot%20reload%20no%20Docker.md) | A aba aberta e o cabeçalho do backend fornecem efeitos observáveis | Declare o Zed opcional. Compare editar o corpo de um método com mudar um registro feito na partida. Confirme no contêiner se o arquivo chegou antes de culpar a recarga |
| [22 · PostgreSQL](../../books/csharp/mymeetings/pt-br/22%20-%20Teste%20as%20fronteiras%20com%20PostgreSQL%20em%20Release.md) | A conexão que bloqueia a linha dá evidência de concorrência. Há teste de rollback e reentrega da proposta | Acrescente a volta da aprovação. Mostre primeiro a implementação incorreta passando nos sete testes e depois o caso que a distingue. Confira o total novamente na versão final |
| [23 · Contrato e Chromium](../../books/csharp/mymeetings/pt-br/23%20-%20Verifique%20o%20OpenAPI%20e%20o%20fluxo%20no%20Chromium.md) | Separa API, contrato, cliente e comportamento antes da hidratação | Altere a API em uma cópia e peça prever a primeira divergência. Atualize o contrato sem regenerar o cliente e repita. Só então corrija o consumidor e rode o navegador |
| [24 · CI](../../books/csharp/mymeetings/pt-br/24%20-%20Leve%20as%20verifica%C3%A7%C3%B5es%20para%20a%20CI.md) | Distingue análise estática, comandos locais e execução hospedada. Há uma mutação de dependência verificável | Guarde o erro de `needs` e a violação entre módulos lado a lado. Um invalida o encadeamento, o outro é produzido por uma suíte que conseguiu iniciar |
| [25 · Observabilidade](../../books/csharp/mymeetings/pt-br/25%20-%20Acompanhe%20a%20proposta%20com%20OpenTelemetry.md) | A pergunta de Lia permite separar decisão humana de espera por processamento | A abertura dá a CI por executada. Retome o cenário verificado localmente e condicione a afirmação sobre o Actions a uma execução real. Peça cruzar o ID e o estado no banco antes de concluir que uma busca vazia indica perda |
| [26 · Homologação](../../books/csharp/mymeetings/pt-br/26%20-%20Fa%C3%A7a%20staging%20com%20HTTPS%20e%20restaure%20o%20PostgreSQL.md) | A proposta criada após o backup separa rollback e recuperação. Há transferência para outro negócio | Faça o aluno escolher entre trocar imagens e restaurar dados com duas propostas identificadas. Peça justificar compatibilidade e indicar a perda aceitável. Termine com uma resposta comentada para uma das alternativas |

### Três amostras para a revisão

As passagens são propostas editoriais. O livro publicado permanece como estava.

#### Sumário · Para que serve o Encontros?

> Lia quer reunir, no Recife, pessoas que gostam de conversar sobre arquitetura de software. Ela ainda não conhece ninguém na cidade com esse interesse. Como as pessoas vão descobrir o grupo?
>
> Neste livro, vamos construir o **Encontros**, um site onde qualquer pessoa com uma conta pode sugerir um grupo. Antes que ele apareça na lista, alguém da equipe precisa ler a proposta e aprová-la.
>
> Lia acabou de receber a confirmação de que a proposta chegou. Rui abre a lista e procura pelo grupo dela. Ele já deveria encontrá-lo?
>
> Você vai programar o caminho que começa com o pedido de Lia e termina quando Rui consegue encontrar o grupo. Depois vai cuidar da agenda e das inscrições. Quando duas pessoas quiserem a última vaga, será o seu programa que terá de decidir quem entra e quem espera.

Um leitor que nunca abriu Circula ou Balcão já pode explicar a diferença entre receber o pedido e publicar o grupo. A primeira seção de preparação pode então apresentar o estudo de MyMeetings e seus pré-requisitos. Ao introduzir o termo “módulo”, volte à pergunta sobre quem tem permissão de publicar.

#### Capítulo 8 · Receber de novo sem abrir duas avaliações

> Lia enviou uma proposta. Quem vai avaliá-la precisa encontrá-la na lista de trabalho. A equipe que recebe os pedidos guardou a proposta e, junto com ela, anotou que ainda precisa avisar a equipe de moderação.
>
> A moderação recebeu o aviso e guardou uma cópia. Nesse instante, o programa parou. A equipe que enviou o aviso ficou sem saber se ele chegou. O que ela deve fazer quando o programa voltar?
>
> Se desistir de enviar, uma proposta que nunca chegou poderá ficar esquecida. Se enviar de novo, a moderação poderá receber duas cópias. Vamos permitir uma nova tentativa e dar à moderação uma forma de reconhecer a cópia.
>
> Chame a proposta de **P** e o aviso de **M**. Na segunda tentativa, o aviso ainda é **M**. A tabela de saída de Meetings, a *outbox*, conserva o aviso até a confirmação. A tabela de entrada de Administration, a *inbox*, guarda o ID que já recebeu. A chave única de M impede uma segunda entrada.
>
> Antes de retomar a entrega, procure M nas duas tabelas. Uma linha na entrada e a data de envio vazia na saída podem coexistir. Agora repita a entrega. O horário do primeiro recebimento deve permanecer igual. Só depois de processar a entrada procure P na pauta. Quantas avaliações foram abertas?

**Resposta comentada.** Deve haver uma avaliação de P. Duas contagens iguais por si só permitiriam que a segunda tentativa apagasse e recriasse a entrada. Por isso também comparamos o mesmo ID e o instante original. Para demonstrar que outra proposta consegue avançar, repita a experiência com uma proposta diferente. A referência mostrou por que esse último passo importa.

#### Capítulo 14 · A fila andou duas vezes?

> O encontro tem uma vaga. Lia está inscrita. Rui é o primeiro da fila e Bia é a segunda. Lia cancela. A conexão cai antes de a página mostrar a resposta. Ela abre o site de novo e repete o cancelamento.
>
> Anote quem ocupa a vaga e em que posição Bia deve ficar depois de cada pedido. Agora imagine que as duas tentativas chegaram quase juntas. Como provar que o programa respeitou a mesma regra?
>
> **Pista opcional.** Uma pessoa inscrita e uma na fila ainda seriam resultados possíveis se o programa promovesse Bia por engano. Guarde a identidade das pessoas antes de começar.

**Resposta comentada.** O primeiro cancelamento que encontra a inscrição de Lia libera uma vaga e promove Rui. Quando o outro obtém a vez de consultar a inscrição, Lia já saiu. Ele não tem outra vaga a oferecer. Rui termina inscrito e Bia passa à posição 1. Para conferir a disputa, segure a linha do encontro e aguarde as duas tentativas, como no capítulo 22. Observe uma alteração e uma repetição sem efeito. Depois compare as pessoas, além das quantidades.

### Ordem de trabalho

1. **Referência.** Começar pelo teste da reentrega de aprovação com uma segunda proposta. Demonstrar a falha, corrigir a recepção e a continuidade, repetir as duas direções e preservar as provas de concorrência. Depois resolver geração de valores locais, contrato, diagnóstico e recuperação pelo Docker.
2. **Montagem das aulas.** Corrigir o capítulo 1 e seu reconstrutor juntos. Introduzir `./m` e levar os exercícios que chamam programas locais para contêineres. Conferir a interface a partir do 19 e automatizar a contraprova da volta da aprovação. Testar retomadas sem acesso ao acervo privado.
3. **Revisão editorial.** Começar pelo sumário, depois 7 a 11 e 15 a 17. Intercalar decisão, código escrito pelo aluno e resultado observável. Fechar 18 a 26 com uma investigação que atravesse o navegador, a entrega e o banco. Preservar as boas comparações existentes.
4. **Leitura-piloto.** Sem consultar `project/`, pedir que alguém explique quando Rui encontra o grupo, descubra se um aviso foi apenas recebido ou também processado, e prove quem ficou com a vaga. Registrar em que trecho precisou de ajuda e rever esse trecho. O resultado ainda está em aberto.

A auditoria termina aqui. Os ensaios que alteraram arquivos, registros de teste ou configurações foram feitos em cópias descartáveis. A correção do projeto e do texto fica para uma nova etapa.

## Correção local

19/12/2026 · Auditoria registrada em `51d1576`. A edição mantém os créditos, a licença, as URLs, a capa e a separação entre os dois programas. Nenhuma destas mudanças aciona a publicação enquanto estiver local.

### Primeiro, o MyMeetings de referência

Na [prova entre módulos](../../books/csharp/mymeetings/project/src/Tests/IntegrationTests/CreateMeetingGroup/CreateMeetingGroupTests.cs), a versão inicial interrompeu a próxima proposta após reabrir as saídas. A restrição de unicidade produziu `23505`. A primeira correção distinguiu duas mensagens de mesmo ID pelo tipo e pelo corpo, mas o instante do evento mudava na desserialização. A tentativa com `init` passou na prova de continuidade e falhou na regra de imutabilidade. Mantivemos essa regra intacta. Agora os construtores recuperam o instante e o ID do fato registrado. Uma ocorrência nova ainda recebe os valores na criação.

O [recebedor comum](../../books/csharp/mymeetings/project/src/BuildingBlocks/Infrastructure/EventBus/InboxWriter.cs) só ignora conflito da chave da entrada e confere a igualdade do tipo e do JSON em seguida. Um ID reutilizado para outra decisão produz erro. O recibo original conserva seu processamento e rastreamento. O teste reabre ida e volta, exige a publicação seguinte e tenta uma colisão. O Chromium também verifica o efeito da reentrega com os consumidores de Meetings e Payments ativos. Isso não implementa uma fila de quarentena, migração de recibos legados ou tolerância a falhas permanentes. Um recibo antigo com timestamp regenerado exige investigação.

O teste entre módulos chegava ao catálogo sem preparar o cadastro da pessoa que fez a proposta. O comando de e-mail falhava depois desse ponto e a prova não detectava o problema. Ao duplicar por engano uma condição SQL na cópia de diagnóstico, vi a nova prova acusar a falta dos avisos. A consulta original já filtrava pelo ID e foi preservada. Agora o teste cria a pessoa e aguarda os assuntos dos avisos no endereço daquela execução. Conferimos as linhas de `app.emails`, sem fazer envio a um provedor externo.

No [laboratório da referência](../../books/csharp/mymeetings/project/README.md), `./m setup` prepara a configuração, `./m api` exercita a API em uma cópia, `./m contract` regenera os dois artefatos de cliente e `./m staging` executa as operações locais. A preparação e o cliente HTTPS passaram para contêineres. Para reproduzir, leia as formas completas no README e use um projeto Compose e volumes próprios.

### Depois, o Encontros da edição

O [sumário](../../books/csharp/mymeetings/pt-br/Sum%C3%A1rio.md) parte do pedido de Lia. Os capítulos colocam a pergunta antes do mapa. A sequência acompanha quem decide, como seguir um pedido, quem ocupa a vaga e quais dados sobrevivem à troca da aplicação. Os seis diagramas dos capítulos 3, 7, 8, 14, 15 e 25 têm [fontes Mermaid](../../books/csharp/mymeetings/project/docs/diagramas/) e figuras em português junto das explicações. Os quadros históricos conservam os créditos.

O capítulo 1 introduz o atalho aberto a comandos livres. Os clientes HTTP, Python, OpenSSL, Node, tar e PostgreSQL rodam em contêineres. A partir do 8 o Bash mantém o controle de Compose. O laboratório aceita pedidos específicos pelo canal de entrada e saída. Não monte o socket do Docker no cliente. A [receita de validação](../validacao.md#alterar-um-dos-dois-estudos-de-caso) cobre o código cumulativo e as três retomadas. As retomadas contêm o código da edição e deixam de fora os resultados de compilação, a configuração pessoal e o banco. O estudante pode usá-las sem a referência. O comando de validação não executa Bash extraído do Markdown.

O teste `MesmaAprovacaoChegaDuasVezes` foi incorporado ao pacote 22. A contraprova acima documenta por que os sete anteriores passavam com a volta quebrada. As aulas conservam a implementação própria de recebimento e o ID do grupo separado da proposta. O teste da edição não pretende cobrir a colisão de conteúdos do MyMeetings.

### Evidências da revisão local em Docker

| Percurso | Resultado | O que foi conferido |
| --- | --- | --- |
| Referência | 291 aprovações, 132 de unidade, 118 de arquitetura e 41 de integração | `./m test` em Release com PostgreSQL 18.7. As contagens são somas por assembly, não execuções de todo o repositório original |
| Referência com navegador | Dois cenários e repetição do cadastro até a publicação de outro grupo | `./m web` compara o contrato, o cliente gerado e os tipos. Reabre a saída entre as jornadas e comprova duas entradas em cada destino e dois grupos |
| Ferramentas da referência | Preparação, API, contrato e homologação local | O ensaio de preparação cobriu falha e repetição. `./m api` funcionou com a rede privada. `./m contract` reproduziu o JSON e o TypeScript byte a byte. Testei HTTPS com a CA da bancada, seed e backup |
| Edição do aluno | 26 etapas, 50 testes sem banco e 8 de PostgreSQL no fim | `bash .github/validar-livro.sh mymeetings`. A suíte de banco também passou no 22. A compilação cumulativa usa os trechos escolhidos e os anexos. Aulas de análise e pacotes sem alterações de backend não recebem uma compilação fictícia |
| Primeiros exercícios | 1, 6 e 7 em execução | O banco parado separou vida de prontidão. Em um ensaio com porta dinâmica, o reinício mudou o endereço. A revisão consulta `docker compose port` após reiniciar. Repeti o recibo, a perda da lista em memória, a recusa HTTP 400 e a ordem dos registros |
| Roteiros do laboratório | Roteiros principais dos capítulos 8 a 18 em execução | Testei a primeira entrega e a volta de uma aprovação, contas, catálogo, agenda, concorrência, fila e pagamentos. No 15 o retorno de conflito encerrava o canal do Bash. Passei a preservar o código de saída, a resposta e o diagnóstico. A contraprova da reconstrução do 16 também precisa dessa distinção |
| Interface da edição | Clientes 19, 20, 21, 23 e 26. Três cenários no Chromium | O verificador compara o gerador de valores locais com a versão revisada e usa o roteiro web do pacote. Repeti os três cenários nessa configuração. Um acréscimo proposital no TypeScript da cópia do 19 foi recusado pelo `cmp` após o Orval. O `actionlint` aceitou o workflow da aula 24 e recusou um `needs` inexistente |
| Operação da edição | Recarga, telemetria e homologação com HTTPS, troca de versões, rollback e restauração em banco vazio | O primeiro ensaio de recarga podia alterar o controller durante a partida. Depois de aguardar prontidão e HTML iniciais, confirmei o novo cabeçalho, o log de Hot Reload, os IDs dos contêineres e a atualização do título na mesma aba. O roteiro de observabilidade consultou o Grafana. |
| Retomada e leitura | Três pacotes, seis figuras e 29 testes do leitor | Extração, preparação repetida e SDK 10.0.405 após 7, 14 e 20. Os inventários, permissões e bytes foram conferidos com o percurso reconstruído. Conferi as figuras com os estilos do leitor em Chromium nos dois temas a 320, 390 e 1280 px. A inspeção de largura não substitui a leitura humana |

O leitor corresponde a `818e5e6`. O primeiro contêiner mínimo estava sem Git para as provas de publicação incremental. A repetição usa Git dentro da imagem. Os registros dos estudos de caso foram comparados com a reconstrução. Os ensaios incluíram nomes próprios de projetos e redes privadas com sub-redes explícitas em cópias temporárias quando o Docker não dispunha de redes automáticas suficientes. Uma rodada sob carga concorrente excedeu a espera por uma proposta e a confirmação de cadastro. Repeti a suíte, o navegador e a homologação em sequência, preservando as esperas originais. No 18, ao chamar a prova HTTP isolada, encontrei uma leitura prematura do log de partida. O roteiro agora aguarda a prontidão. Conferi as 24 operações e a igualdade do documento exportado.

A execução do verificador cumulativo foi complementada por provas dirigidas depois dos ajustes no atalho, no Watch e no canal entre Python e Bash. Os testes de interface usam a aplicação da edição, sem depender do clone de Kamil. Os ensaios cobrem os caminhos indicados. Não equivalem a executar toda variação opcional do texto. Não houve execução hospedada no GitHub, leitura do bucket ou publicação.

### Leitura-piloto pendente

Entregue a uma pessoa que nunca usou o projeto o sumário e a retomada do capítulo 7. Peça que explique por que Rui ainda não vê o grupo, que localize uma entrada recebida mas ainda não processada e que prove quem ficou com a última vaga. Registre o primeiro trecho em que precisou de ajuda. As previsões, respostas comentadas, testes automáticos e comparações dos anexos não substituem essa observação.
