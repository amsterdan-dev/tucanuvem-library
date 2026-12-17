# eShopOnWeb e MyMeetings · conferência de 17 de dezembro de 2026

## Que versões estamos comparando?

A base do acervo é `00dea964b7191a1d67e29a9e6d0d6750adf8a9eb`. Para cada projeto, confirmei a ancestralidade pelo histórico Git e comparei o identificador da árvore inteira de `project/` com o da revisão importada, antes das mudanças desta auditoria. A coluna de importação se refere aos clones modernizados. O texto segue uma reconstrução própria.

| Estudo | Origem e revisão importada | Árvore importada no acervo |
| --- | --- | --- |
| [Loja](../books/csharp/eshop-on-web/pt-br/Sumário.md) | [MicrosoftLearning/eShopOnWeb](https://github.com/MicrosoftLearning/eShopOnWeb/tree/4306a451e8e376ab4c11bb68ceb894f55b3947f8) → `8ad2c7e3798db01026cc82558d6c1a853d34752a` | `74077af1f8489fa96198f629da9cccdce9053206` |
| [MyMeetings](../books/csharp/mymeetings/pt-br/Sumário.md) | [Kamil Grzybek, Modular Monolith with DDD](https://github.com/kgrzybek/modular-monolith-with-ddd/tree/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8) → `195a276c6ddc78c2d0bc9c3d554ed3e4ff002461` | `48e826f4a1d684354ba8efaea7aeed7aec1a5235` |

Para repetir, execute na raiz do acervo. Troque as variáveis pelos valores da tabela para o outro projeto. O código 0 de `merge-base` confirma que a primeira revisão é ancestral da segunda. Os dois comandos finais devem imprimir a mesma árvore.

```bash
livro=eshop-on-web
origem=4306a451e8e376ab4c11bb68ceb894f55b3947f8
importacao=8ad2c7e3798db01026cc82558d6c1a853d34752a
git -C "../$livro" merge-base --is-ancestor "$origem" "$importacao"
git -C "../$livro" rev-parse "$importacao^{tree}"
git rev-parse "00dea964b7191a1d67e29a9e6d0d6750adf8a9eb:books/csharp/$livro/project"
```

**Créditos.** Os dois projetos preservam a licença MIT. Os doze PNGs numerados da loja em `apps/storefront/public/catalog` têm os mesmos objetos Git de `src/Web/wwwroot/images/products` na origem. Treze imagens da edição MyMeetings coincidem com arquivos de `docs/Images` e `docs/C4` da origem. Quatro desenhos C4 em português não têm PNG idêntico naquela árvore. O projeto preserva os arquivos PlantUML. Confira as legendas do capítulo 3 ao editar essas representações. As capas ficam fora dessa contagem.

## Leitura do mapa

A coluna central diz o que se compara com a linhagem original. À direita está a prova a observar na aula. Compilar uma etapa demonstra que as referências e os tipos fecham. Não implica que cada experiência manual descrita à direita foi repetida. Os resultados registrados ao final delimitam o que se executou.

### Loja

O fork MicrosoftLearning é a origem usada aqui. A comparação cobre o catálogo, o carrinho, pedidos e separação de responsabilidades do exemplo em .NET 8. A adaptação levou o backend para .NET 10 e PostgreSQL. Os antigos projetos Web, BlazorAdmin e PublicApi dão lugar ao desenho atual da API e da vitrine TanStack Start com SolidJS. A reconstrução cria as próprias migrations. Os horários nos arquivos gerados variam.

| Capítulo | Relação com a origem e a adaptação | Evidência da aula |
| --- | --- | --- |
| 01 | Substituir a aplicação completa pelo primeiro recorte da API | Resposta inicial e health check |
| 02 | Separar SDK, build e execução | Inspecionar o processo na imagem final |
| 03 | Preservar a regra de produtos e separar domínio | Testar limite e indisponibilidade |
| 04 | Trocar persistência pelo PostgreSQL da edição | Gerar `Catalog` e aplicar a carga de demonstração |
| 05 | Evoluir a leitura do catálogo | Filtrar, paginar e conferir entradas inválidas |
| 06 | Formalizar o contrato da nova API | Gerar cliente e observar incompatibilidade de tipos |
| 07 | Renderizar a vitrine no servidor | Ver catálogo sem depender do JavaScript do navegador |
| 08 | Transformar filtros e produto em navegação | Reabrir o link com o mesmo estado |
| 09 | Retomar a cesta anônima | Gerar `Carts` e alterar quantidades |
| 10 | Incorporar conta e confirmação por e-mail | Gerar `Accounts` e confirmar cadastro |
| 11 | Transportar a cesta para o usuário identificado | Conferir fusão após login |
| 12 | Dar proteção adicional à administração | Recusar alteração sem o segundo fator |
| 13 | Separar cotação e preço registrado do pedido | Gerar `Orders` e comparar o total |
| 14 | Tratar a reserva como transação | Disputar estoque e contar pedidos |
| 15 | Proteger a repetição do checkout | Reabrir após perda da resposta e recuperar o mesmo pedido |
| 16 | Simular pagamento e cancelamento | Conferir transição e devolução do estoque |
| 17 | Introduzir expiração | Comparar reserva válida e vencida |
| 18 | Gravar pedido e mensagem juntos | Gerar `OrderConfirmationOutbox` e testar rollback |
| 19 | Recuperar a entrega de e-mail | Repetir após falha e conferir `Message-ID` |
| 20 | Integrar PostgreSQL e navegador | Separar testes rápidos da compra completa |
| 21 | Comparar contratos | Detectar remoção de uma rota |
| 22 | Adicionar telemetria | Seguir a confirmação no Grafana |
| 23 | Aplicar carga ao checkout | Medir respostas e comparar saldo |
| 24 | Isolar o staging | Verificar HTTPS e dados próprios |
| 25 | Ensaiar a operação | Repetir a prova de fumaça |

### MyMeetings

O desenho de módulos, a linguagem dos encontros e as decisões de Kamil Grzybek orientam a sequência. A referência importada conserva `CompanyName.MyMeetings.sln`, os módulos e o build NUKE. A edição constrói `MyMeetings.slnx` passo a passo. PostgreSQL, DbUp, a identidade da edição e a interface SSR alteram o percurso anterior com SQL Server e IdentityServer. Os testes dessas duas soluções têm contagens diferentes.

| Capítulo | Relação com a origem e a adaptação | Evidência da aula |
| --- | --- | --- |
| 01 | Instalar API e migrador mínimos | Conferir os schemas e a prontidão |
| 02 | Ler Event Storming a partir da proposta | Identificar comando, evento e conflito |
| 03 | Comparar o C4 histórico com a edição | Desenhar a fronteira e identificar o dono dos dados |
| 04 | Expor Meetings por contrato | Atravessar o módulo pela primeira rota |
| 05 | Construir o agregado | Testar invariantes de proposta |
| 06 | Distinguir comandos e consultas | Conferir leitura por membro |
| 07 | Recuperar a ideia dos decorators | Validar ordem, logs e unidade de trabalho |
| 08 | Transportar a proposta para Administration | Conferir reentrega e deduplicação |
| 09 | Levar decisão entre módulos | Concorrer pela aprovação |
| 10 | Adaptar a identidade e a confirmação | Conferir conta e sessão |
| 11 | Publicar o grupo | Conferir catálogo após aprovação |
| 12 | Agendar o encontro | Aplicar regras de agenda |
| 13 | Limitar inscrição concorrente | Confirmar um vencedor na última vaga |
| 14 | Administrar a fila | Promover ao cancelar |
| 15 | Introduzir Payments | Conferir a assinatura após cobrança |
| 16 | Projetar pagamentos | Reconstruir leitura e comparar com a anterior |
| 17 | Tratar o tempo no domínio | Reproduzir renovação e vencimento |
| 18 | Formalizar a API | Comparar documento OpenAPI |
| 19 | Usar cliente gerado | Conferir SSR e tipos |
| 20 | Integrar fluxo web | Percorrer cadastro, proposta e moderação |
| 21 | Encurtar o ciclo no Docker | Verificar recarga após edição |
| 22 | Proteger fronteiras e persistência | Testar dependências e disputas em PostgreSQL |
| 23 | Evitar deriva entre cliente e API | Regenerar o cliente e exercitar Chromium |
| 24 | Transpor o pipeline da origem para o laboratório | Detectar dependência inválida e impedir avanço |
| 25 | Correlacionar a proposta | Acompanhar uma operação entre módulos |
| 26 | Restaurar fora da instância de estudo | Confrontar a cópia com a origem e recusar banco preenchido |

## Resultados da revisão local

- Nos projetos de referência, `./m test` em contêiner isolado aprovou 22 testes do eShopOnWeb e 290 do MyMeetings, com PostgreSQL descartável. O segundo total soma as execuções por assembly e as suítes de integração. O ensaio em Docker usa o SDK diretamente. O workflow também preserva o percurso NUKE.
- Na loja, o anexo 20 e o texto agora usam PostgreSQL em rede privada para a suíte em contêiner. Cada fixture cria um banco. O executor nativo continua com Testcontainers. A aplicação em Docker dispensa o socket do host.
- No MyMeetings, o capítulo 24 separa verificação estática, execução dos comandos na ordem e execução no GitHub. O YAML do capítulo passou no actionlint em Docker. Os scripts de referência aceitam `./m test`, `./m dotnet` e `./m shell`. Essa conveniência dos projetos privados ainda não substitui todos os comandos históricos dos livros.
- A [receita de validação](validacao.md) mantém as duas trilhas separadas. Os dois tutoriais antigos ainda usam utilitários do host em parte dos exercícios, incluindo curl, tar, OpenSSL e, no MyMeetings, Python e Make. A revisão não certifica uma leitura integral com apenas Bash e Docker. Para as próximas obras vale o [padrão editorial](didatica.md).

| Prova local | Resultado observado |
| --- | --- |
| Loja, percurso do livro | 25 capítulos percorridos, 17 pacotes aplicados em ordem, cinco migrations geradas e 27 testes aprovados na última execução em Release. A sequência inclui a tabela de estoque do capítulo 3. |
| Loja, projeto de referência | 22 testes em Release incluem a última unidade disputada, recuperação da tentativa, transação e nova entrega do recibo após falha. Build e checagem de tipos com Node 26 passaram. O oasdiff aceitou o contrato idêntico e detectou a remoção de uma rota de pedidos. Os seis cenários de Chromium passaram, inclusive a perda da resposta do checkout. |
| MyMeetings, percurso do livro | 26 capítulos percorridos, com duas etapas de modelagem sem código novo e 19 pacotes aplicados. As provas de domínio, arquitetura e infraestrutura chegaram a 50 testes, além de sete com PostgreSQL. Incluem aprovações concorrentes, a última vaga e promoção da fila. |
| MyMeetings, projeto de referência | Os 290 testes em Release foram complementados por verificação do OpenAPI, regeneração do cliente, checagem de tipos e duas jornadas no Chromium. A primeira percorreu cadastro, proposta e aprovação. A segunda cobriu a tela estreita. |
| Regressão do próprio validador | Uma alteração em bloco da loja e outra no pacote 08 do MyMeetings foram recusadas em cópias temporárias. Na primeira reconstrução do MyMeetings, o teste de arquitetura detectou um caminho de projeto montado com uma variável MSBuild. O reconstrutor passou a gerar referências relativas como a CLI do livro. A regra original foi mantida e a sequência passou. |

**Limites.** A montagem automatizada trata blocos selecionados como dados, usa equivalentes dos templates iniciais e aplica os anexos. Compila o backend e executa os testes disponíveis. Os percursos de navegador acima usam as soluções de referência. Ficam fora dessa evidência a execução manual de cada comando de aula e a reprodução completa de carga, painéis, staging, rollback e restauração. Não houve acesso ao ambiente de produção.
