# 22. Teste as fronteiras com PostgreSQL em Release

## Mapa do capítulo

- Transformar uma decisão dos diagramas C4 em um teste de arquitetura.
- Escolher o que verificar no domínio, nas referências entre projetos e no PostgreSQL.
- Rodar as suítes em Release no Docker, com migrations e um banco descartável.
- Observar o commit da proposta, o rollback quando a outbox falha e a reentrega de uma mensagem.
- Introduzir uma referência proibida, interpretar a falha e restaurar a fronteira.

## Quando a dependência compila e o desenho começa a mudar

No [capítulo 21](21%20-%20Edite%20no%20Zed%20com%20hot%20reload%20no%20Docker.md), o hot reload encurtou o caminho entre salvar uma edição e ver o efeito. Agora imagine que Lia precise exibir o estado de uma proposta na fila de Administration. A classe de persistência de Meetings parece ter todos os dados. Uma referência de projeto faria a solução compilar, mas acoplaria Administration aos detalhes de Meetings. Uma mudança na persistência passaria a exigir mudanças em dois módulos.

O ADR 0017 do MyMeetings original automatiza esse tipo de decisão. Kamil Grzybek usa NetArchTest para verificar regras de dependência e de organização do código. Nesta edição, começamos pelo grafo de referências dos arquivos `.csproj`, que mostra quais projetos recebem acesso às APIs públicas de outros assemblies. O teste usa NUnit e o leitor XML do .NET. [ADR 0017 do MyMeetings](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/docs/architecture-decision-log/0017-implement-archictecture-tests.md)

![Componentes de Meetings e Administration, com dependências entre os módulos apontando para contratos de eventos.](imagens/c4-componentes-dos-modulos.png)

*Figura 1. Recorte C4 original de Kamil Grzybek, retomado no capítulo 3. Licença MIT.*

## 1. Transforme as setas em regras que o teste consegue ler

O projeto `MyMeetings.Architecture.Tests` encontra os `.csproj` em `src/Modules`. Para cada `ProjectReference`, ele resolve o caminho a partir do projeto de origem e identifica o módulo e a camada do destino. A mensagem de falha mostra a seta concreta, com o nome dos dois projetos.

| Origem | Dependências que a edição permite |
| --- | --- |
| `Domain` e `IntegrationEvents` | São projetos folha. Ficam livres de referências a outros projetos e de pacotes externos declarados neles. |
| `Application` | Pode referenciar o `Domain` do seu módulo. |
| `Infrastructure` | Pode referenciar a `Application` e os `IntegrationEvents` do seu módulo. Pode consumir `IntegrationEvents` de outros módulos. |
| Host HTTP | Monta as fachadas e os adaptadores na composição da aplicação. Projetos dos módulos ficam impedidos de referenciar o host. |

A parte mais importante da política está neste trecho de `ModuleBoundaryTests.cs`.

```csharp
if (source.Module != target.Module)
{
    return source.Layer == "Infrastructure" && target.Layer == "IntegrationEvents";
}

return source.Layer switch
{
    "Application" => target.Layer == "Domain",
    "Infrastructure" => target.Layer is "Application" or "IntegrationEvents",
    _ => false
};
```

Por exemplo, `Administration.Infrastructure` pode receber `MeetingGroupProposed`, de `Meetings.IntegrationEvents`. A mensagem traz os dados necessários para Administration abrir sua própria avaliação. Ela preserva a capacidade de mudar o armazenamento de Meetings sem obrigar Administration a acompanhar essa mudança.

O alcance do teste são as referências declaradas nos `.csproj` dos módulos. A regra também verifica os pacotes declarados nos dois tipos de projeto folha. Uma consulta SQL escrita à mão pode acessar outro schema sem adicionar referência alguma. Para avaliar a propriedade desses dados, ainda precisamos revisar o SQL e verificar o fluxo com o banco real.

## 2. Escolha a evidência para cada pergunta

| Pergunta | Onde verificamos |
| --- | --- |
| A proposta aceita uma transição de estado válida? | No teste de domínio, chamando o agregado. |
| Administration passou a depender de detalhes internos de Meetings? | No teste de arquitetura, lendo as referências entre projetos. |
| Quando uma gravação falha, o PostgreSQL preserva a atomicidade do lote? | No teste de integração, com as constraints instaladas pelas migrations. |
| Uma mensagem reenviada abre só uma avaliação? | No teste de integração, consultando a inbox e a pauta após a reentrega. |
| Duas operações realmente disputam a mesma vaga ou proposta? | No teste de integração, observando as duas transações bloqueadas antes de conferir o estado gravado. |

Os testes de domínio que escrevemos ao longo do livro continuam rodando. Os testes de infraestrutura com armazenamento em memória ainda verificam o decorator e a Unit of Work do capítulo 7. Acrescentamos `MyMeetings.PostgreSql.Tests` para chamar os adaptadores de produção com Npgsql e ler os efeitos que ficaram persistidos. O acesso da suíte a classes `internal` foi declarado com `InternalsVisibleTo` para aquele assembly de testes. A API pública de Meetings segue sendo a fachada.

No cenário de rollback, a Unit of Work insere a proposta e, em seguida, a mensagem. Antes do commit, o teste instala, só no banco descartável, uma restrição que rejeita a mensagem daquele ID. O PostgreSQL interrompe a segunda escrita com `23514`, o código de violação de uma restrição `CHECK`. Depois da exceção, o teste abre outra operação para ler o que ficou no banco. A proposta e sua mensagem precisam ter contagem zero. Se o código gravasse a proposta em uma transação separada e só depois tentasse gravar a outbox, a exceção ainda aconteceria, mas a contagem da proposta seria um. O teste remove a restrição no `finally`.

Na entrega, a mensagem é recebida pela inbox antes de a outbox receber o ack. O teste volta a ler a mensagem pendente da outbox e entrega o mesmo ID a uma nova instância do adaptador de inbox. A primeira entrega retorna `true` e a segunda retorna `false`. Depois de confirmar a saída e processar a inbox duas vezes, o banco deve conter uma entrada processada e uma avaliação `ToVerify` com o ID da mensagem de origem. É o mesmo ponto de interrupção que estudamos no [capítulo 8](08%20-%20Leve%20a%20proposta%20de%20Meetings%20at%C3%A9%20Administration.md), agora com as etapas controladas pelo teste.

Em `ConcurrentWritesTests.cs`, uma conexão extra segura a linha que os dois adaptadores precisam alterar. O teste usa `pg_stat_activity` para confirmar que as duas tentativas chegaram ao banco e estão esperando. Só então faz rollback na conexão do teste e libera a linha. Isso torna a disputa observável mesmo em uma máquina rápida, em que apenas chamar `Task.WhenAll` pode deixar a primeira operação terminar antes da segunda chegar.

As três regressões verificam uma única confirmação para a última vaga, uma única promoção após dois cancelamentos e uma única decisão de moderação com uma mensagem na outbox. O teste também confere que o cancelamento feito sem inscrição preserva a fila. Aqui comparamos os resultados dos adaptadores e os dados gravados. Os roteiros HTTP dos capítulos 9, 13 e 14 verificam como esses mesmos resultados chegam ao cliente.

## 3. Monte a suíte a partir de um banco vazio

O alvo `test-sdk` do `Dockerfile` restaura a solução com as suítes de teste. O comando `dotnet test --configuration Release` compila e executa o código com essa configuração dentro do SDK. Isso verifica o build que usamos para distribuição, inclusive caminhos que poderiam divergir do Debug. O ambiente ASP.NET Core, quando subimos o host, é uma configuração separada. Nesta suíte, os adaptadores são chamados diretamente pelos testes. [Comando dotnet test](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-test)

O `compose.tests.yaml` reaproveita o serviço PostgreSQL 18.7 e o migrador DbUp que já usamos no aplicativo. O migrador espera o healthcheck do PostgreSQL. O container de integração só inicia depois que o migrador termina com sucesso, usando `service_completed_successfully`. A primeira verificação da suíte confere a versão principal do PostgreSQL e consulta o journal para confirmar que as migrations da proposta e das renovações foram aplicadas. [Ordem de inicialização no Docker Compose](https://docs.docker.com/compose/how-tos/startup-order/)

O script gera um nome de projeto e uma senha descartáveis para cada execução. Esse nome dá ao PostgreSQL do teste seu próprio volume e sua própria rede. O banco é acessado na rede interna do Compose. Ao sair, o script remove os containers e o volume daquele ensaio. O `make dev` usa outro projeto e tem seu próprio volume.

## Exercício 1 · Extraia o anexo e rode todas as suítes

Na raiz da pasta `mymeetings-livro` do capítulo 21, baixe o [anexo incremental do capítulo 22](arquivos/mymeetings-capitulo-22-testes-release.tar.gz) ao lado de `MyMeetings.slnx`.

```bash
tar -tzf mymeetings-capitulo-22-testes-release.tar.gz
tar -xzf mymeetings-capitulo-22-testes-release.tar.gz
make test-release
```

Você também pode usar `bash scripts/test-release.sh`. O script usa Docker Compose, Bash e OpenSSL para gerar os valores temporários. Confira se o teste das referências passa, se o DbUp aplica as migrations e se aparecem os sete testes de integração aprovados. Execute uma segunda vez e procure no log um volume novo e a reaplicação das migrations.

## Exercício 2 · Faça o compilador aceitar uma dependência proibida

Abra `src/Modules/Payments/MyMeetings.Payments.Domain/MyMeetings.Payments.Domain.csproj`. Dentro de `<Project>`, acrescente este bloco provisório.

```xml
<ItemGroup>
  <ProjectReference Include="../../Meetings/MyMeetings.Meetings.Domain/MyMeetings.Meetings.Domain.csproj" />
</ItemGroup>
```

Rode só o teste de arquitetura no container, usando o `.env` do laboratório. A opção `--no-deps` evita iniciar PostgreSQL ou migrador neste exercício.

```bash
docker compose -p mymeetings-arquitetura -f compose.yaml -f compose.tests.yaml \
  run --build --rm --no-deps tests \
  dotnet test tests/MyMeetings.Architecture.Tests --configuration Release --no-restore
```

A falha deve indicar `MyMeetings.Payments.Domain → MyMeetings.Meetings.Domain`. A referência liga dois projetos válidos e ainda assim atravessa um limite que decidimos preservar. Remova o bloco temporário e repita o comando. O teste deve passar. Em seguida, encerre o projeto desse exercício.

```bash
docker compose -p mymeetings-arquitetura -f compose.yaml -f compose.tests.yaml down
```

## Exercício 3 · Leia as duas provas de persistência

Em `tests/MyMeetings.PostgreSql.Tests/ProposalPersistenceTests.cs`, localize o cenário que força a falha na outbox. Antes de rodar, escreva o resultado esperado na ordem `(propostas, mensagens)`. Compare com o assert. Pense em que resultado apareceria se a proposta fosse confirmada antes de a outbox tentar gravar a mensagem.

No teste de reentrega, localize o intervalo entre `ReceiveAsync` e `AcknowledgeAsync`. Identifique qual operação pode ser repetida, qual mensagem carrega o mesmo ID e qual chave impede que essa repetição abra duas avaliações. Rode `make test-release` e compare os dois cenários com o [capítulo 8](08%20-%20Leve%20a%20proposta%20de%20Meetings%20at%C3%A9%20Administration.md), onde a migration `002_create_proposals_and_messages.sql` cria as duas tabelas de mensagens.

No [próximo capítulo](23%20-%20Verifique%20o%20OpenAPI%20e%20o%20fluxo%20no%20Chromium.md), vamos juntar a verificação do contrato OpenAPI com os testes no Chromium para conferir o fluxo do navegador até os módulos.
