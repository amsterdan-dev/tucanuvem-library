# Acompanhamento do projeto e referências

## Verifique o que você construiu

Faça uma rodada sem consultar a solução. Se você desligou tudo, comece com `docker compose up -d dev postgres` na máquina. Entre com `docker compose exec dev bash` e confira se `pwd` mostra `/work`. Em cada etapa, registre o dado de entrada, o resultado que você prevê e o que observou. Quando os dois últimos divergirem, tente localizar a primeira decisão que explica a diferença.

| Ao terminar | Faça este teste |
| --- | --- |
| [Instalação e fundamentos](01%20-%20Ferramentas%20e%20primeiro%20programa.md) | Gere o primeiro build, acompanhe as mudanças de saldo e explique por que o código de saída depende da entrada. |
| [Domínio](04%20-%20Exemplares%20e%20emprestimos.md) | Crie dois exemplares com o mesmo título, empreste um e devolva o mesmo registro duas vezes. |
| [CLI e testes](07%20-%20Testes%20de%20dominio.md) | Importe títulos de um arquivo e obtenha sete testes de domínio aprovados. |
| [Cadastro HTTP](09%20-%20Contrato%20HTTP%20e%20modulos.md) | Crie um exemplar e consulte a URL indicada em `Location`. Explique onde o título foi validado. |
| [Empréstimos e módulos](09b%20-%20Emprestimos%20e%20contrato%20HTTP.md) | Empreste e devolva por HTTP. Aponte de qual projeto cada decisão depende. |
| [Banco relacional](11%20-%20EF%20Core%20e%20migrations.md) | Gere as duas migrations com o CLI, suba o banco em branco e aplique as duas. Reinicie o processo Web e recupere o mesmo ID. |
| [Integração](15%20-%20Integracao%20de%20ponta%20a%20ponta.md) | Obtenha 17 testes xUnit aprovados e um `201` e um `409` disputando o mesmo exemplar de duas instâncias. |
| [Operação](16%20-%20Publicacao%20e%20operacao.md) | Empacote a API, teste a prontidão e confira `401` para uma chamada anônima ao catálogo. |

## Respostas comentadas aos exercícios

**Argumentos da CLI.** No capítulo 2B, `" 1 "` é aceito porque `NumberStyles.Integer` aceita espaços externos. `"1,0"` é recusado pelo formato. Trocar `||` por `&&` deixa o zero passar pela validação, pois a conversão dá certo e a expressão da esquerda já é falsa. Confira também no capítulo 2A que 255 cabe em `byte` e 256, em `unchecked`, vira 0.

**Saldo retornado de um método.** No capítulo 3, `RemainingAfterLend` pode retornar `available - quantity`. Chame com `available = RemainingAfterLend(available, quantity)`. Se a atribuição for esquecida, o método calcula e o código descarta o resultado. O próximo loop ainda vê o saldo anterior, mesmo que uma mensagem tenha indicado sucesso.

**Exemplares e títulos.** No capítulo 4, o recibo precisa do ID do exemplar. No capítulo 5, contar por título agrupa cópias físicas distintas. Quando todos os exemplares de um título estão emprestados, o título desaparece do agrupamento da lista de disponíveis. Se a tela precisar mostrar `0`, inicialize a lista de totais a partir de todos os livros e junte aos disponíveis.

**Importação.** No capítulo 6, a terceira linha excede o limite. A CLI sai com `2` sem imprimir o primeiro título. Para aceitar um lote parcial, acumule os títulos válidos e os números das linhas recusadas separadamente. Informe as duas contagens para a bibliotecária saber o que precisa corrigir. Ao testar, inclua uma linha em branco antes do erro.

**Concorrência e resposta.** No capítulo 13, a API pode informar criação quando o PostgreSQL confirmou a escrita. Confirmar cedo abriria espaço para prometer um empréstimo que depois falhou. A competição pelos registros é resolvida no índice único. A perda de resposta depois do commit é possível e dá motivo para discutir chaves idempotentes.

## Desafio final · A devolução que chegou atrasada

Uma bibliotecária devolveu o exemplar e perdeu a conexão antes de ver a resposta. Outro leitor já conseguiu retirá-lo. Quando a conexão volta, o primeiro terminal repete a devolução. Desenhe o estado esperado antes de abrir `scripts/smoke.sh`.

1. Anote um `bookId` e dois IDs de empréstimo, A e B.
2. Escreva a URL que o terminal deve repetir e preveja o código HTTP.
3. Escolha o que ler depois para provar que B continuou ativo e que A manteve a data original.
4. Localize as condições correspondentes em `Loan.Return`, `MemoryCatalog.ReturnAsync` e `PostgresLoanStore.ReturnAsync`. O que mudaria se o filtro usasse só o ID do exemplar?

**Conferência.** O terminal repete `PUT /loans/{A}/return` e recebe `204`. Consulte os dois recibos. Compare o `returnedAt` de A com a primeira devolução e confirme que o de B continua nulo. Se o comando procurasse o empréstimo ativo pelo exemplar, poderia encerrar B. A identidade na URL é parte da proteção. No capítulo 15, procure `first_return`. Essa é a fotografia de A logo após a primeira devolução. O script chama `receipt` de novo com `old_loan` e compara os campos com essa fotografia. Para B, procure `before` e a nova leitura de `new_id`. A terceira comparação, com `other_before`, protege a outra cópia do mesmo título.

### E se a resposta perdida fosse a da retirada?

Agora mude uma única condição. A bibliotecária envia `POST /books/{id}/loans`, a API grava a retirada A e a conexão cai antes da chegada do recibo. O terminal guardou o exemplar e o código do leitor. Pense em dois horários para repetir o mesmo POST. No primeiro, A continua aberto. No segundo, outro balcão já devolveu A. Para cada horário, anote status, quantidade de recibos e empréstimos ativos. Você ligaria a repetição automática do terminal para a retirada e para a devolução? Que evidência permitiria distinguir a repetição de uma nova intenção?

**Depois de decidir**, confira sua previsão em `BorrowAsync` e no armazenamento. Enquanto A está aberto, o reenvio encontra conflito, com 409, um recibo e um empréstimo ativo. O conflito sozinho não identifica o vencedor. Se A já foi devolvido e ninguém levou o exemplar, o mesmo corpo pode criar B. A resposta traz 201 e outro identificador. Há dois recibos e um empréstimo ativo. A devolução repetida aponta para o recibo conhecido. Para repetir uma retirada às cegas faltou uma identidade da tentativa que o servidor reconhecesse e ligasse ao resultado original. Sem ela, interrompa a repetição e confira a situação com o balcão.

## Diagnóstico das etapas de backend

| Sintoma | Onde olhar primeiro |
| --- | --- |
| `Connection refused` antes de haver status HTTP | Confirme a porta e se o host Kestrel iniciou. Leia a linha `Now listening on`. |
| `404` usando um ID | Confira se o valor é GUID, se você consultou a instância certa e se o exemplar foi criado no banco atual. No capítulo 8, o log do handler distingue rota rejeitada de exemplar ausente. |
| O POST cria o exemplar, mas o GET depois de reiniciar dá `404` | Confira se ainda está no capítulo em memória ou se o host foi ligado ao adaptador PostgreSQL. |
| `relation "books" does not exist` | Compare a string de conexão da API com a das migrations. Confira o histórico no mesmo banco. |
| `401` com token | Verifique a origem do token, o ambiente, a audiência e o vencimento. No laboratório do provedor, consulte o discovery e o certificado. |
| `403` com token | O acesso ao endpoint exigiu uma autorização adicional. Compare a claim de role do token com a policy `circulation-write`. |
| Smoke test recebe `201` nos dois servidores | Confira se ambos apontam ao mesmo PostgreSQL e se o índice único parcial existe nesse banco. |
| `/health/live` dá `200` e `/health/ready` dá `503` | O processo atende. Confira a conexão e as tabelas usadas pelo teste de prontidão. |
| O teste pede `400` para `offset=x` e recebe `500` em desenvolvimento | Confira `ThrowOnBadRequest` no host e compare o ambiente dos servidores. |
| O nome `postgres`, `issuer` ou `api` não resolve | Confira em qual container está o cliente e quais serviços estão ligados à mesma rede. Use os arquivos Compose do capítulo em questão. |
| `dotnet` não encontrado | Execute `docker compose exec dev bash` na máquina e confira `pwd`. |
| O editor não consegue salvar os arquivos | Compare `id` em `dev` com o usuário da máquina. Revise `DEV_UID` e `DEV_GID` do capítulo 1. |
| Uma alteração não aparece na API | Confira a pasta montada e se iniciou `dotnet watch`. O serviço `api` do capítulo 16 exige reconstruir a imagem. |
| O emissor não responde | Aguarde a importação do realm e use `https://issuer:8443` dentro de `dev`. |

**Consulta e ordem.** No capítulo 12, inserir um item antes da posição que o offset pula pode deslocar um item da primeira página para a segunda. O cursor usa a última chave da página anterior e continua a partir dela.

**Commit ou rollback.** No capítulo 13, a tentativa B pode aguardar a decisão de A. Com o commit de A, o índice rejeita a escrita de B. Com o rollback de A, a escrita de B pode prosseguir. Essa observação pertence ao experimento de banco. O smoke do capítulo 15 verifica o resultado visto pelo cliente.

**Migração e prontidão.** No capítulo 16, repetir a aplicação do SQL não repete a criação do schema porque a migration já está no histórico. Um processo vivo com schema ausente deve continuar retornando `200` no liveness, enquanto o readiness falha ao consultar as tabelas.

## Retome o trabalho no dia seguinte

1. Saia dos terminais de `dev` com `exit`. Na máquina, use `docker compose down`. Seus arquivos continuam na pasta do editor.
2. Na mesma pasta, suba a bancada com `docker compose up -d --wait dev postgres`. Na máquina, rode `./m test`. Confira os 17 testes.
3. Siga a [consulta do catálogo de estudo](15%20-%20Integracao%20de%20ponta%20a%20ponta.md) em dois terminais. Gere em B uma credencial de leitura antes de executar `./m run` em A. Faça o GET em B com o ID anotado antes da pausa. Espere `200` e confira o título. Encerre a API com Ctrl+C em A e remova a credencial com `unset READ_TOKEN` em B.

A API que queremos agora usa o ambiente de desenvolvimento dentro de `dev`. A imagem publicada localmente no capítulo 16 usa outra configuração de emissor. Apontar para ela com o token local pode fazer você investigar um problema de autenticação antes mesmo de consultar o catálogo.

Se o ID desapareceu, compare o nome do projeto Compose e o volume do banco. Os dados da integração do capítulo 15 pertencem a outro projeto e são descartáveis.

### A mesma rotina pelo script

Todos os atalhos abaixo partem da **máquina**. Confira `./m help` na sua etapa. Se uma tarefa ainda não tem atalho, o comando do SDK continua disponível em `dev` ou por `./m dotnet`.

| O que você quer verificar | Comando em `dev` | Atalho na máquina |
| --- | --- | --- |
| Compilação da solução | `dotnet build Circula.slnx` | `./m build` |
| Importação da lista | `dotnet run --project src/Circula.Cli -- entrada.txt` | `./m cli entrada.txt` |
| Testes da solução | `dotnet test Circula.slnx` | `./m test` |
| Ferramentas do manifesto | `dotnet tool restore` | `./m dotnet tool restore` |
| Histórico do banco | `dotnet ef migrations list --project src/Circula.Infrastructure --startup-project src/Circula.Api` | `./m ef migrations list` |

Antes de repetir essa rotina, use `./m up`. Para atender requisições, escolha `./m run` ou `./m watch`. Outro terminal com `./m shell` mantém as variáveis dos seus pedidos HTTP. Encerre os serviços opcionais como nos capítulos 14 e 16 e use `./m down` para a bancada. O ensaio de `./m test integration` tem seu próprio ciclo de vida.

**Se um atalho falhar**, reproduza a operação por extenso. Se o comando funciona em `dev`, confirme a pasta, os argumentos e as aspas no ramo correspondente de `m`. Se as duas formas falham, compare o primeiro diagnóstico do SDK com o guia acima.

## Glossário de consulta

| Termo | Neste projeto |
| --- | --- |
| Assembly | Artefato com IL e metadados que o runtime carrega. |
| Binding | Conversão dos dados HTTP para parâmetros e modelos do handler. |
| DTO | Representação de dados na fronteira, como o recibo entregue à API. |
| Port | Contrato de que a aplicação depende, implementado por um adaptador. |
| Scope | Unidade de ciclo de vida dos serviços injetados, normalmente a requisição Web. |
| Materialização | Conversão das linhas de resultado em valores, entidades ou DTOs C#. |
| Migration | Mudança de schema versionada junto com as alterações de código. |
| Constraint | Regra que o banco impõe sempre que alguém altera os dados. |
| Idempotência | Repetir o mesmo comando tem o mesmo efeito observável sobre o estado final. |
| Readiness | Indicação de que a instância tem acesso aos recursos para receber tráfego. |

## Fontes e como foram usadas

Este livro usa um projeto e exemplos próprios. As referências ajudam na sequência didática, na terminologia e na verificação de APIs e ferramentas. As versões do laboratório foram escolhidas para dezembro de 2026.

- **C# Tutorial.** Referência para a progressão de decisões e métodos até coleções, LINQ e código assíncrono. [C# Tutorial](https://www.csharptutorial.net/)
- **Guia do C# da Microsoft.** Referência de sintaxe, semântica, configuração de versão e uso atual do SDK. O repositório permite localizar os Markdown e acompanhar correções. [Guia do C#](https://learn.microsoft.com/pt-br/dotnet/csharp/) · [dotnet/docs](https://github.com/dotnet/docs/tree/main/docs/csharp)
- **C# Programming Yellow Book, de Rob Miles.** Referência para apresentar programas pequenos no início e observar dados, decisões e objetos antes de construir sobre uma infraestrutura Web. [C# Yellow Book](https://www.robmiles.com/c-yellow-book)
- **.NET: From Zero to Hero.** Referência para a passagem dos fundamentos a HTTP, persistência, testes e publicação. [From Zero to Hero](https://dotnetz2h.com/)
- **Essential C# 12.0, de Mark Michaelis.** Referência para tratar tipos, generics, delegates, LINQ e operações assíncronas também como mecanismos, com detalhes além da sintaxe inicial. As versões e APIs atuais são checadas na documentação da Microsoft. [Essential C#](https://essentialcsharp.com/)

Para as escolhas de infraestrutura, consulte também a documentação da versão instalada. Os capítulos indicam páginas específicas onde o recurso é usado. [Política de suporte do .NET](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core) · [C# no Zed](https://zed.dev/docs/languages/csharp) · [PostgreSQL 18](https://www.postgresql.org/docs/18/)

## Uma biblioteca com devolução por caixa

Na próxima semana os leitores poderão depositar o livro numa caixa e o funcionário registrará a volta no fim do dia. Se ele registrar duas vezes a mesma ficha, que dados você conservaria? Onde mudaria o Circula se a caixa só trouxesse o número do exemplar?

**Resposta comentada.** Uma ficha com o identificador do empréstimo permite repetir a devolução sem fechar uma retirada posterior. Com o número do exemplar apenas, o sistema não consegue distinguir o atraso de uma devolução nova. Antes de criar outra rota, mude o que a caixa registra. Para provar a decisão, empreste, devolva, empreste de novo e reenvie a primeira ficha. Compare os dois recibos e tente uma terceira retirada.
