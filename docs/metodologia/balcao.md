# Balcão · validação local do projeto e do livro

19/12/2026 · Acervo `d292c19` · [projeto de referência](../../books/csharp/eshop-on-web/project/README.md) · [livro em português](../../books/csharp/eshop-on-web/pt-br/Sum%C3%A1rio.md) · [critérios de escrita](../didatica.md#fontes-escrita-e-revisão) · [padrão de estudo](../didatica.md).

**Estado da revisão.** Esta auditoria preserva o diagnóstico da edição anterior. O [registro da correção local](#correção-local) separa as novas provas das observações históricas.

**Decisão na auditoria.** O Balcão atende em parte ao padrão atual. A loja passou nas provas de negócio. O aluno que usa só um editor, Bash e Docker ainda encontra obstáculos para iniciar, repetir e retomar o estudo. A prioridade técnica está na primeira partida da referência e na geração do cliente pelo validador. A prioridade pedagógica está na passagem para os anexos a partir do capítulo 9.

[Projeto](#1-projeto-de-referência) · [Livro](#2-livro-e-projeto-construído-pelo-estudante) · [Revisão por capítulo](#revisão-por-capítulo) · [Amostras](#três-amostras-de-revisão) · [Próximos passos](#decisão-e-ordem-de-trabalho)

## 1. Projeto de referência

O projeto de referência é a versão completa que o acervo guarda para comparação. O estudante constrói outra versão ao seguir as aulas. As provas das duas versões estão separadas neste parecer.

### Qual é a referência

A árvore importada em `00dea96` coincide com `74077af1f8489fa96198f629da9cccdce9053206` do clone modernizado `8ad2c7e`. A revisão de origem `4306a45` do MicrosoftLearning/eShopOnWeb é ancestral desse clone. O [registro de origem e créditos](../auditoria-estudos.md) descreve o que mudou. O projeto preserva a licença MIT. Sete arquivos do acervo mudaram após a importação, concentrados na preparação dos testes com Docker, na documentação e na escolha do PostgreSQL de teste. A referência usa ASP.NET Core, PostgreSQL e uma vitrine em SolidJS. O livro e a referência têm históricos de migrations próprios.

### O que foi verificado

Usei cópias descartáveis da revisão indicada, sem configuração pessoal. Docker Engine 29.10.2 e Compose 5.8.1. Foram usados os serviços locais da loja e dados de demonstração. A primeira tentativa de criar duas redes automáticas simultâneas esgotou as faixas disponíveis nesta máquina. Repeti a prova web depois que a rede do backend foi liberada. Nenhuma rede preexistente foi removida.

| Prova | Resultado observado | Limite da conclusão |
| --- | --- | --- |
| `./m help`, `./m dotnet --version` e `./m shell` | SDK 10.0.405 e terminal com UID 1000. Os argumentos chegaram ao contêiner | A CLI livre monta a pasta de trabalho. A suíte com PostgreSQL tem bancada própria |
| `./m test` | 22 de 22 testes em Release com PostgreSQL 18.7 e restauração pelos arquivos de versões fixadas | O Compose fornece o banco a cada fixture. O caminho nativo com Testcontainers é outro ambiente |
| `./m web` | 6 de 6 testes em Chromium. Catálogo sem JavaScript, celular, conta e carrinho, pagamento, senha, resposta perdida e reconfirmação de carrinho alterado | Navegador da versão de referência, com Mailpit. O teste de celular verifica a largura e os filtros |
| Modelo, contrato e cliente | Nenhuma mudança de modelo pendente no EF Core. OpenAPI e cliente Orval regenerados idênticos byte a byte. Build e verificação de tipos passaram com Node 24.23.0 | O ensaio separou SDK e Node em contêineres. O README ainda ensina parte do trabalho com binários locais |
| Alteração incompatível | O oasdiff aceitou o contrato idêntico e rejeitou a remoção de `/api/orders/{id}` numa cópia | A remoção foi feita em Docker com Node. O script de referência usa `jq` na máquina |
| [Carga](../../books/csharp/eshop-on-web/project/tests/load/checkout.js) | 5 compradores, 20 reservas seguidas de cancelamento, 137 verificações aprovadas e estoque final igual ao inicial. Zero falhas HTTP em 202 requisições | O p95 do checkout foi 999,87 ms para limite local de 1.000 ms. Uma rodada curta sob carga simultânea de validação dá pouca margem para generalizações |
| Telemetria | Prometheus contou 20 checkouts. A API do Grafana encontrou o painel `eshop-checkout`. O Tempo devolveu 14 rastros de checkout na primeira consulta com resultados | A busca inicial retornou zero. A ingestão leva tempo. O teste não mediu completude dos rastros nem inspecionou o desenho do painel |
| Homologação local | Caddy com a CA local validada, migração executada em tarefa separada, API pronta, HTML de catálogo e cookie antifalsificação com Secure e HttpOnly | Rede interna, sem portas externas. Segredos efêmeros e cliente HTTPS em Docker. A primeira tentativa do ensaio não alimentou o gerador pela entrada padrão. A repetição corrigiu a bancada sem mudar a loja |

**Por que os testes importam.** Em [PlaceOrder](../../books/csharp/eshop-on-web/project/src/Shop.Application/Checkout/PlaceOrder.cs), uma repetição só reaproveita o pedido se o resumo e o endereço conferirem. A [implementação de persistência](../../books/csharp/eshop-on-web/project/src/Shop.Api/Persistence/CheckoutStore.cs) abre uma transação, coordena o carrinho e ordena os produtos a reservar. [Os testes de fluxo](../../books/csharp/eshop-on-web/project/tests/Shop.Tests/ShopFlowTests.cs) exercitam a disputa pela última unidade, a reversão quando um item falta e a devolução do estoque após expiração. [Os testes de notificações](../../books/csharp/eshop-on-web/project/tests/Shop.Tests/OrderNoticeTests.cs) cobrem nova tentativa e retomada de trabalho vencido. Vale preservar essas provas durante a revisão.

### O que impede a aprovação integral do projeto

| Prioridade e ponto | Evidência reproduzível | Critério para encerrar |
| --- | --- | --- |
| Alta · iniciar sem OpenSSL | Em cópia sem `.env` e com `openssl` ausente do caminho de busca, [setup-local.sh](../../books/csharp/eshop-on-web/project/scripts/setup-local.sh) criou a chave de senha sem valor. O `printf` teve sucesso mesmo com a falha do gerador. A próxima execução encontra o arquivo e pula a geração | Gerar dentro do Docker, conferir o resultado antes de gravar e explicar a recuperação sem sobrescrever um arquivo do estudante. Testar primeira partida, repetição e valor vazio |
| Alta · desenvolvimento completo em Docker | O [README](../../books/csharp/eshop-on-web/project/README.md) pede ferramentas nativas para regenerar o cliente e criar migrations. [Exportação](../../books/csharp/eshop-on-web/project/scripts/export-contract.sh), [contrato](../../books/csharp/eshop-on-web/project/tests/contract/check-breaking-change.sh) e [homologação](../../books/csharp/eshop-on-web/project/scripts/staging.sh) supõem combinações de .NET, Node, curl, jq e OpenSSL | Repetir a criação e a alteração de uma rota, atualizar o cliente, criar uma migration, conferir tipos e validar HTTPS numa máquina com o conjunto mínimo. Documentar o comando expandido antes do atalho e conservar a CLI livre |
| Alta · recuperar um capítulo | [Os sete marcos](../../books/csharp/eshop-on-web/project/docs/checkpoints-do-livro.md) existem no clone irmão `eshop-on-web`. O repositório do acervo não tem essas referências. A pasta `project/` fica fora do leitor público | Guardar a retomada em material autorizado da edição ou ensinar como reconstruir cada ponto a partir dos arquivos públicos. Testar sem o clone privado e indicar separadamente os marcos históricos |
| Média · isolamento e ciclo de uso | Os atalhos de teste isolam dados. As configurações de desenvolvimento e homologação têm nomes e portas padrão. O roteiro de carga usa `down`, que conserva os volumes. No meu ensaio, encerrar a homologação sem o perfil `mail-capture` deixou o Mailpit ativo. Ele foi encerrado separadamente | Explicar como escolher nome e portas e encerrar também os perfis opcionais. Distinguir parar, retomar e recomeçar com dados novos. Provar reinício e recarga em uma cópia isolada com um dado conhecido |

**Limites do ensaio.** A composição de desenvolvimento com observabilidade passou na validação de configuração. Não fiz edição interativa no modo Watch. Carga e telemetria foram verificadas em rede privada, com as portas externas removidas. O teste de notificações simula falha de transporte. A interrupção real do Mailpit foi reservada para o ensaio da loja construída pelo estudante. Nenhum serviço de produção foi utilizado.

## 2. Livro e projeto construído pelo estudante

O [manual](../../EDITORIAL.md) já reconhece exceções nos estudos de caso históricos. A comparação aqui usa a meta atual da coleção para orientar uma nova edição.

**Parecer editorial.** Recomendo manter o caso da última caneca. Ele liga uma regra concreta a vários experimentos que realmente distinguem soluções certas de soluções erradas. O trecho que mais precisa de trabalho vai da montagem da vitrine à criação do pedido. No capítulo 8, o estudante ainda escreve a navegação. No 9, recebe 23 arquivos novos ou alterados de uma vez. O texto oferece um mapa, mas a partir daí fica fácil prosseguir com a loja pronta sem ter tomado as decisões mais difíceis. A revisão deve devolver essas decisões ao estudante.

### Como conferir o parecer

1. Em uma cópia limpa do acervo, sem dados pessoais, rode `bash .github/validar-livro.sh eshop-on-web`. O [reconstrutor](../../.github/casos/reconstruir.py) compara os blocos dos 25 capítulos e os 17 pacotes dos capítulos 9 a 25 com o [registro](../../.github/casos/eshop-on-web.json). A [receita de compilação](../../.github/casos/compilar.sh) aplica as mudanças em sequência, gera as migrations e testa o backend nas etapas selecionadas. Ela não executa os comandos livres da prosa.
2. Em uma segunda pasta, reconstitua as etapas na mesma ordem. Gere `Catalog`, `Carts`, `Accounts`, `Orders` e `OrderConfirmationOutbox` nos capítulos 4, 9, 10, 13 e 18. Confira a ausência de mudanças de modelo pendentes. Exporte o OpenAPI da própria etapa e use os manifests do capítulo 6. Para a prova final, obtenha também os 12 PNGs e a licença do capítulo 7. Usei os arquivos da revisão `4306a45` já disponível no Git local. A disponibilidade do servidor de downloads não foi ensaiada.
3. Compare a geração do cliente com as duas posições do arquivo de configuração abaixo. Rode os exercícios de tipos e contrato e só então as provas com PostgreSQL, Mailpit e Chromium. Use um projeto Compose exclusivo. Ao repetir com estoque limitado, confira o saldo inicial ou use dados novos.
4. Na leitura, peça ao estudante para prever um efeito, localizar a decisão no código e comprovar o resultado. A tabela por capítulo registra o que investigar. As propostas de reescrita são amostras para a próxima revisão.

### O que os ensaios demonstram

- **Reconstrução.** O verificador percorreu 25 etapas, conferiu os 17 pacotes, compilou em 22 etapas e executou testes em 21. A suíte passou de 7 casos no capítulo 3 para 9 no 13, 11 no 14 e 27 no 20. Os 27 passaram em cada etapa de 20 a 24. A última aula adiciona o script de homologação e passou pela montagem, sem nova compilação. A segunda montagem gerou as cinco migrations, compilou em Release e passou em `dotnet ef migrations has-pending-model-changes`. O exercício do capítulo 21 aceitou o contrato idêntico e a extensão opcional e rejeitou a remoção de `GET /api/orders/{id}` com o diagnóstico de rota removida.
- **Falha do verificador no capítulo 6, prioridade alta.** O [texto da aula](../../books/csharp/eshop-on-web/pt-br/06%20-%20OpenAPI%20e%20o%20cliente%20da%20loja.md) manda criar `apps/storefront/orval.config.ts`. A função `shop` do reconstrutor grava `orval.config.ts` na raiz. O script de geração delega ao pacote `@shop/storefront`. Com o arquivo na raiz, `npm run generate:client` saiu com código 1 e `No config file found in /aluno/apps/storefront`. Ao mover só o arquivo para a pasta indicada pelo livro, a geração funcionou. Reproduzi a diferença com o contrato do capítulo 6 e com o da última aula. No exercício do capítulo 6, o número `1` passou, a string `"1"` falhou com `TS2322` e a restauração do número passou. Na montagem final, `npm run build` e `npm run check` também passaram. O manifesto compara o conteúdo dos blocos e pacotes. Uma mudança de destino no Python pode passar por essa comparação. Em uma cópia do Python, mudei a entrada para `web + 'orval.config.ts'` e comparei as duas montagens. O manifesto passou com as duas. Apenas o destino desse arquivo mudou. Aplicar a correção no acervo em uma próxima etapa, validar o caminho e incluir a geração do cliente seguida de verificação de tipos. Preservar a instrução correta do livro.
- **Vitrine.** Passaram 17 cenários selecionados em Chromium na versão final da loja do livro. Foram dez de catálogo, carrinho, conta, recuperação, pagamento e compra completa, dois de administração com segundo fator, um de disputa da última unidade, um de expiração e três de recuperação do e-mail. Na parada real do Mailpit, o script registrou `Paid|1|f|t` e, depois da volta, `Paid|1|t|t`. Encontrou o recibo do mesmo pedido e conferiu que o contêiner da API e seu início continuaram iguais.
- **Condições da prova web.** Construí as imagens a partir dos arquivos do aluno após posicionar o Orval conforme o livro. Usei rede privada sem publicar portas, origem do laboratório na porta interna 3000, gerador de valores temporários em Docker, verificação de prontidão e um navegador por vez. Uma primeira tentativa esbarrou na rede da homologação anterior. Repeti em outra faixa. A preparação do administrador emitiu `Cannot load library libgssapi_krb5.so.2`. Os dois cenários de administração passaram. Investigar a imagem antes de apresentar o terminal como livre de erros. O teste da fila ainda sem consumidor, do capítulo 18, exige o estado daquela etapa e não entrou nessa contagem.
- **Navegação e fontes.** O sumário e os 25 capítulos têm um título principal por arquivo. Foram conferidas 116 referências locais, incluindo a ida do sumário a todas as aulas, os retornos e os vizinhos. Nenhum destino local ausente. A edição conserva o aviso MIT e a diferença [documentada entre o título visível e o identificador](../titulos-e-capas.md). Não há assinatura editorial explícita na ficha desta edição. Confirmar a assinatura Tucanuvem em uma revisão autorizada, preservando atribuição e licença. Não houve revalidação das 110 ocorrências de links externos.
- **Escopo.** Os 111 blocos Bash dos capítulos passaram em `bash -n`. Isso verifica sintaxe. A revisão combinou inspeção do texto, reconstrução automatizada e experiências selecionadas. Não executei cada bloco manualmente, nem medi a compreensão de uma turma. Carga, telemetria e homologação da seção 1 pertencem ao projeto de referência. Uma nova edição ainda precisa repetir essas três provas pela trilha pública.

### O que muda entre as duas lojas

| Ponto | Referência privada | Projeto das aulas | Consequência para a revisão |
| --- | --- | --- | --- |
| Uso diário | `./m`, vitrine na porta 5110 | `shop_sdk`, `shop_node`, `shop_refresh`, vitrine em 5115 e API em 5214 | Manter as portas de cada trilha identificadas. Evitar que um aluno use uma loja para testar a outra |
| Primeiro acesso | A geração da senha ocorre dentro do `printf` | A atribuição da senha é separada. O script para se a geração falhar. Ainda pede OpenSSL | O arquivo vazio foi reproduzido na referência. O defeito não deve ser atribuído ao anexo |
| Operação | `--observe` e `scripts/staging.sh smoke` | `--observability` e `scripts/staging-smoke.sh` | Conferir os comandos de cada roteiro na respectiva cópia |
| Banco | Duas migrations históricas | Cinco migrations criadas ao longo das aulas | Preservar a sequência pedagógica. Comparar a regra e o estado final, sem exigir o mesmo histórico |
| Testes .NET | 22, incluindo dois de endereço do cliente e um de administração | 27, incluindo sete casos de `CanReserve` e um de falha na gravação do aviso | A comparação dos nomes de teste e da quantidade de casos por método encontra 19 casos em comum. Os totais medem conjuntos diferentes. Levar o teste de reversão à referência e manter a prova de administração do capítulo 12 |
| Identificação do cliente | Há tratamento do proxy confiável em [TrustedClientAddress](../../books/csharp/eshop-on-web/project/src/Shop.Api/TrustedClientAddress.cs) | A API usa o endereço do par direto. Os capítulos 10 e 24 já avisam que os clientes podem compartilhar o limite | Explicar em que cenário a simplificação deixa de atender e como verificar a separação. Tratar como diferença deliberada do laboratório |

### Onde o padrão editorial ainda encontra obstáculos

**Alta · reproduzir a jornada com o ambiente mínimo.** O sumário declara `curl`, `tar` e `openssl` na máquina. Há outras dependências nos anexos, como `realpath` em `scripts/check-contract.sh`. A primeira aula orienta usar o Zed. As três funções ajudam a aprender os comandos livres, mas precisam ser definidas de novo no terminal. Nenhum capítulo ensina `./m`. A consulta ao README privado não faz parte do percurso público. Ensinar o comando completo e construir o atalho na pasta do aluno desde o início. Testar novamente com terminal novo, outro editor e sem SDK, Node, OpenSSL ou utilitários de desenvolvimento no host.

**Alta · voltar ao estudo.** Um anexo a partir do 9 contém uma diferença sobre a etapa anterior. Um aluno que só tenha o arquivo 14 ainda precisa dos anteriores, dos arquivos digitados, do contrato, das migrations e do estado do banco. Oferecer uma retomada comprovada que indique o que é fonte, o que é gerado e o que deve ser preservado. Testar os pontos 8, 14 e 20 a partir de uma pasta vazia, sem recorrer às referências privadas ou copiar dados de outro estudante.

**Alta · aprender a implementar o que o anexo resolve.** Nas aulas de carrinho, reserva e entrega do recibo, selecionar uma função decisiva e deixar o estudante escrevê-la antes de comparar com a solução. Dar um teste que falhe com uma implementação plausível e incompleta. Os testes do capítulo 15 mostram por que contar apenas pedidos seria insuficiente. Uma implementação que crie um só pedido ainda pode aceitar, no primeiro clique, uma quantidade que a pessoa nunca viu. É preciso conferir também as linhas, o saldo e a necessidade de uma nova confirmação.

**Média · construir o vocabulário.** O sumário sai de “dois compradores” para concorrência de operações e uma lista de tecnologias em poucos períodos. O capítulo 1 explica bem a escolha do momento da reserva. Em seguida acumula invariante, monólito modular, liveness, readiness e fatias verticais. Começar pela experiência da pessoa comprando. Apresentar os nomes quando o estudante tiver uma pergunta que o termo ajude a responder.

**Média · orientar e depois retirar a ajuda.** Há 25 mapas, 25 seções de exercícios, 81 itens numerados e 25 encerramentos. Muitas tarefas já incluem explicação, comando e resposta juntos. Conservar tentativas guiadas e separar, onde for útil, enunciado, pista opcional e resolução comentada. Para o desafio independente, especificar como conferir a solução. Contar cabeçalhos não comprova progressão.

**Apoio visual.** Os capítulos não trazem blocos Mermaid nem imagens Markdown de explicação. Três desenhos têm função clara aqui. No 7, mostrar por onde passa o primeiro pedido de página. No 14, mostrar onde a segunda compra espera. No 16, mostrar as saídas de um pedido que aguarda pagamento. Seguir o [guia de didática](../didatica.md) e explicar a mesma conclusão em texto. O leitor `947c33e` apresenta o bloco Mermaid como código, portanto entregar também o desenho em formato que apareça na página.

**Como o guia se aplica.** A revisão trabalha os conceitos e a abertura na primeira aula, a leitura do código na 13, as decisões de arquitetura na 14, o diagnóstico na 19 e a progressão dos exercícios ao longo das seis partes. Para analogias e transições, há duas oportunidades concretas. Manter a comparação com o Circula, deixando explícito que o exemplar tem identidade própria enquanto a caneca é vendida por quantidade. Na passagem da aula 18 para a 19, acompanhar a mesma linha de notificação. Uma linha pendente ao fim de uma aula vira a pergunta da próxima. Quem vai enviá-la se a loja estiver atendendo outra compra?

### Revisão por capítulo

A coluna da direita traz propostas de ensino e critérios para uma próxima edição. O registro das execuções feitas nesta rodada está nas seções de ensaio.

| Capítulo | O que vale preservar | Próxima revisão e como conferir |
| --- | --- | --- |
| [01 · A primeira resposta](../../books/csharp/eshop-on-web/pt-br/01%20-%20Do%20Circula%20a%20primeira%20resposta.md) | A última caneca torna a disputa visível. Há uma boa comparação com o exemplar do Circula. | Adiar vocabulário de arquitetura. Antes de digitar a rota, o aluno deve explicar o que o carrinho promete e por que uma resposta de saúde ainda não prova que a compra funciona. |
| [02 · Construção da imagem](../../books/csharp/eshop-on-web/pt-br/02%20-%20Do%20codigo%20ao%20container.md) | A mesma edição pode aparecer no processo em desenvolvimento e faltar na imagem já criada. | Pedir a previsão antes de salvar. Abrir outro terminal e testar o novo atalho. O aluno deve identificar em qual processo a alteração apareceu e explicar por que recompilar. |
| [03 · Catálogo](../../books/csharp/eshop-on-web/pt-br/03%20-%20Catalogo%20em%20memoria.md) | O teste do limite de estoque distingue uma unidade de duas. A tabela de casos é útil. | Explicar o papel do teste adicional nos totais das suítes seguintes. Chamar a consulta duas vezes com saldo um e pedir que a pessoa prove que o saldo ficou em um. |
| [04 · Banco](../../books/csharp/eshop-on-web/pt-br/04%20-%20Catalogo%20no%20PostgreSQL.md) | Ao parar o banco, o estudante tem como distinguir processo vivo de loja pronta. | Incluir a prova de primeira partida sem ferramentas locais e uma recuperação segura. Comparar as duas respostas antes, durante e depois da parada do banco. |
| [05 · Busca](../../books/csharp/eshop-on-web/pt-br/05%20-%20Busca%20filtros%20e%20paginacao.md) | A segunda página exige ampliar o conjunto de produtos. | Identificar os itens temporários, pedir uma previsão sobre o total após o filtro e confirmar a volta aos 12 itens. Distinguir uma página vazia de um produto ausente. |
| [06 · OpenAPI](../../books/csharp/eshop-on-web/pt-br/06%20-%20OpenAPI%20e%20o%20cliente%20da%20loja.md) | O aluno altera o tipo de `page` e vê o compilador recusar uma chamada. | Corrigir o reconstrutor, gerar o cliente a partir do contrato desta etapa e exigir que a troca do número por texto falhe pelo motivo previsto. |
| [07 · HTML inicial](../../books/csharp/eshop-on-web/pt-br/07%20-%20Catalogo%20renderizado%20no%20servidor.md) | O HTML chega ao navegador antes de o JavaScript tornar a página interativa. | Desenhar navegador, servidor da vitrine e API. Desligar a API e localizar qual ligação falhou. Explicar por que o nome `api` só funciona dentro da rede do Compose. |
| [08 · Navegação](../../books/csharp/eshop-on-web/pt-br/08%20-%20Busca%20e%20navegacao%20no%20catalogo.md) | A URL consegue preservar uma seleção. Já há teste sem JavaScript. | Comparar o envio do formulário com a navegação depois que o JavaScript entra em ação. Conferir URL, nova requisição de documento e resultado após recarregar. |
| [09 · Carrinho](../../books/csharp/eshop-on-web/pt-br/09%20-%20Carrinho%20anonimo.md) | O aluno passa a receber pacotes. O carrinho de visitante altera quantidade sem reservar. | Construir primeiro a mudança de uma linha de um carrinho. Prever o que a segunda janela verá, testar sem o token e só depois integrar as demais alterações do pacote. |
| [10 · Confirmação](../../books/csharp/eshop-on-web/pt-br/10%20-%20Conta%20e%20confirmacao%20por%20email.md) | Uma conta recém-criada ainda precisa demonstrar acesso ao endereço. | Seguir a mesma conta até o Mailpit. Antes de explicar o link, pedir uma evidência que separe endereço digitado de endereço confirmado. Testar também um link inválido. |
| [11 · Fusão](../../books/csharp/eshop-on-web/pt-br/11%20-%20Login%20e%20fusao%20do%20carrinho.md) | Duas unidades na conta e duas no carrinho anônimo viram quatro. | Manter a repetição do login. Pedir que o leitor explique como chegaria ao resultado errado de seis e em qual passo a loja consome a origem. |
| [12 · Administração](../../books/csharp/eshop-on-web/pt-br/12%20-%20Administracao%20com%20MFA.md) | Conta, papel administrativo, segundo fator e revisão do produto influenciam a mesma alteração. | Usar uma tabela com uma condição diferente por linha. Distinguir permissão insuficiente de tentativa de gravar uma versão antiga. Indicar como preparar e desfazer as alterações. |
| [13 · Preço](../../books/csharp/eshop-on-web/pt-br/13%20-%20Pedido%20e%20preco%20da%20compra.md) | Duas canecas de US$ 8,50 preservam o total de US$ 17,00 no pedido. | Mostrar o preço anterior e o novo lado a lado. Comparar o cálculo pelo catálogo atual com o cálculo pela linha gravada. Pedir a diferença entre o carrinho e o pedido após a mudança. |
| [14 · Reserva](../../books/csharp/eshop-on-web/pt-br/14%20-%20Checkout%20e%20reserva%20atomica.md) | O teste combina disputa pela última unidade e falha na segunda linha. | Distinguir o bloqueio da leitura, a condição da escrita e o desfazimento de uma baixa. Seguir o saldo nos três momentos. Ver o exemplo abaixo. |
| [15 · Tentativa](../../books/csharp/eshop-on-web/pt-br/15%20-%20Recuperacao%20da%20tentativa.md) | A resposta pode se perder depois de o pedido existir. Outro cenário muda o resumo antes da confirmação. | Interromper a explicação antes da recuperação. Pedir ao aluno a evidência que diferencia repetir a mesma tentativa de pedir uma nova confirmação com dados diferentes. |
| [16 · Pagamento](../../books/csharp/eshop-on-web/pt-br/16%20-%20Pagamento%20e%20cancelamento.md) | Pagamento e cancelamento concorrentes têm um único vencedor. | Desenhar os estados e anotar o efeito no estoque em cada saída. Repetir o cancelamento e conferir a quantidade, além da resposta HTTP. |
| [17 · Expiração](../../books/csharp/eshop-on-web/pt-br/17%20-%20Expiracao%20da%20reserva.md) | O prazo pode ter vencido antes da próxima varredura. | Construir uma linha do tempo com criação, minuto 30 e limpeza. Verificar o pagamento no limite exato e relatar separadamente o que o teste que envelhece o pedido em 31 minutos demonstra. |
| [18 · Aviso](../../books/csharp/eshop-on-web/pt-br/18%20-%20Pagamento%20e%20outbox.md) | Pagamento e intenção de enviar o recibo precisam sobreviver juntos. | Pedir uma previsão para a falha ao gravar a notificação. Ligar a hipótese ao teste do capítulo 20. Explicar por que a contagem de envios igual a zero depende desta versão sem o processo de envio. |
| [19 · Recibo](../../books/csharp/eshop-on-web/pt-br/19%20-%20Entrega%20e%20recuperacao%20do%20email.md) | A parada do e-mail permite separar compra paga de recibo enviado. | Pedir a leitura das quatro colunas antes de mostrar a resposta. Comparar indisponibilidade conhecida com queda após o aceite pelo servidor. Explicar o que o teste não garante. |
| [20 · Integração](../../books/csharp/eshop-on-web/pt-br/20%20-%20Integracao%20e%20E2E.md) | O capítulo mostra primeiro o Compose completo e depois o script. | Reutilizar esse padrão desde o início. Mostrar um defeito que passa em um teste com substituto do banco e falha com PostgreSQL. A transação de duas linhas oferece o exemplo. |
| [21 · Contrato](../../books/csharp/eshop-on-web/pt-br/21%20-%20Testes%20de%20contrato%20OpenAPI.md) | A comparação de contratos tem caso aceito e caso rejeitado. | Fazer o leitor escolher a direção da comparação e explicar o que um cliente antigo perderia. Manter a checagem do diagnóstico e incluir `realpath` no trabalho feito dentro do Docker. |
| [22 · Observação](../../books/csharp/eshop-on-web/pt-br/22%20-%20Traces%20e%20metricas%20no%20Grafana.md) | Uma compra lenta exige seguir uma ocorrência. A frequência de compras lentas exige outra observação. | Separar intervalo de coleta, tempo de ingestão e filtro incorreto. Mostrar uma busca inicialmente vazia e a evidência necessária antes de concluir que não houve compras. |
| [23 · Carga](../../books/csharp/eshop-on-web/pt-br/23%20-%20Teste%20de%20carga%20do%20checkout.md) | Cinco compradores repetem a compra quatro vezes e devolvem o estoque. | Pedir uma interpretação de um p95 próximo ao limite. Conferir o saldo inicial e final e repetir sob condições controladas antes de falar em capacidade. |
| [24 · Homologação](../../books/csharp/eshop-on-web/pt-br/24%20-%20Staging%20com%20Docker%20e%20HTTPS.md) | A loja tem um banco separado de homologação e um papel para aplicar mudanças de esquema. | Mapear cada processo ao que precisa fazer. Testar leitura pela conta de execução e recusa de mudança estrutural. Explicar quem valida a autoridade certificadora local. |
| [25 · Verificação final](../../books/csharp/eshop-on-web/pt-br/25%20-%20Smoke%20test%20e%20operacao%20do%20staging.md) | A consulta depois da reinicialização pode indicar se a sessão sobreviveu. | Propor um ensaio autônomo com o mesmo cliente antes e depois da reinicialização. Registrar evidências de sessão, banco e catálogo. Fechar retomando a promessa da última caneca e os limites do pagamento simulado. |

### Três amostras de revisão

São propostas. O texto da edição, os anexos e o projeto foram preservados.

#### Apresentação do livro

> Neste livro, vamos construir o **Balcão**, uma loja pela internet. Nela, os clientes vão poder escolher produtos, fazer pedidos e acompanhar as compras.
>
> Ana encontrou uma caneca de que gostou e a colocou no carrinho. Enquanto ela escolhia uma camiseta, Bruno colocou a mesma caneca no carrinho dele. Só restava uma na loja.
>
> A loja poderia guardar a caneca para Ana assim que ela a colocasse no carrinho. Mas e se Ana fechasse a página sem fazer o pedido? Por quanto tempo Bruno teria de esperar?
>
> No Balcão, vamos deixar os dois montar seus carrinhos. Quando aceitar o primeiro pedido, a loja vai reservar a caneca para quem fez esse pedido e avisar a outra pessoa que o produto acabou. Você vai aprender a fazer a loja cumprir essa promessa mesmo que Ana e Bruno cliquem no botão de confirmar ao mesmo tempo.

Na seção de preparação, preservar o crédito ao eShopOnWeb, a relação com Circula, os pré-requisitos e o fato de o pagamento ser uma simulação. Explicar primeiro o que o estudante verá na primeira execução. Apresentar cada ferramenta no momento em que ela resolver um problema.

#### Capítulo 14 · Em que momento Bruno espera?

A frase sobre um `SELECT` seguido de uma baixa incondicional pode levar o leitor a supor que a leitura de `LockProducts` deixa a linha livre. O SQL mostrado no próprio capítulo inclui `FOR UPDATE`. A execução a seguir é uma ordem possível deduzida do código. Observar o saldo final não identifica em qual instrução houve espera.

> Imagine que a loja consulte o saldo da caneca sem impedir que outra compra altere esse saldo. Ana pode ler “uma disponível” e Bruno também. Se cada compra decidir com base nessa leitura e depois baixar uma unidade sem conferir de novo, a loja pode aceitar dois pedidos.
>
> Agora acompanhe o que acontece no Balcão. Cada pessoa tem seu próprio carrinho. O que elas disputam é a linha da caneca na tabela de produtos.
>
> 1. Suponha que a compra de Ana chegue primeiro a `LockProducts`. Se Bruno tentar reservar a caneca nesse instante, o `FOR UPDATE` faz a compra dele esperar nessa mesma leitura até que a transação de Ana termine.
> 2. A compra de Ana confere o preço e a quantidade. O comando de reserva exige saldo suficiente, altera uma linha e deixa o saldo em zero. Ao confirmar a transação, a loja grava o pedido e libera a linha.
> 3. A compra de Bruno pode prosseguir. Suponha que o preço e a quantidade do resumo continuem iguais. Ao tentar tirar uma unidade, a condição `Available >= 1` falha. O banco altera zero linhas. A loja mantém o carrinho de Bruno e informa que não conseguiu reservar a caneca.
>
> Se Bruno chegar primeiro, os nomes trocam de lugar. Continuamos com um pedido aceito, uma resposta de conflito e saldo zero.

**Prova complementar realizada.** Em PostgreSQL 18.7 isolado, duas sessões usaram uma tabela reduzida com saldo inicial um. A primeira sessão executou a leitura com bloqueio e a baixa. Uma terceira conexão confirmou, por `pg_blocking_pids` e `pg_stat_activity`, que a segunda estava esperando a primeira no `SELECT … FOR UPDATE`. Repeti o ensaio mudando só a decisão ao final da primeira transação.

| Fim da compra de Ana | Saldo que Bruno leu | Linhas que Bruno alterou | Saldo final |
| --- | --- | --- | --- |
| `COMMIT` | 0 | 0 | 0 |
| `ROLLBACK` | 1 | 1 | 0 |

O saldo final sozinho não revela qual compra venceu. Esse ensaio isola a espera no SQL. O cenário `chapter14.spec.ts` testa outra propriedade na loja, a combinação das respostas 200 e 409 com o estado dos pedidos e do estoque.

#### Capítulo 19 · A loja perdeu o pagamento ou o recibo?

> **Tente primeiro.** No exercício com o servidor de e-mail parado, a loja mostrou o pedido como pago. Antes de religar o serviço, anote que informação você precisaria encontrar no banco para decidir se o recibo ainda pode ser enviado.
>
> **Pista opcional.** Acompanhe o mesmo pedido nas duas consultas. Leia as colunas na ordem em que o script as imprime. A terceira informa se o envio foi registrado. A quarta informa se a tentativa já foi liberada para que o trabalho possa ser retomado.
>
> **Como conferir.** Em `Paid|1|f|t`, a compra está paga, uma tentativa falhou, o envio ainda não foi registrado e a tentativa foi liberada. Há também um horário a partir do qual a próxima tentativa pode começar. Quando a terceira coluna muda para `t`, procure no Mailpit a mensagem que aponta para esse mesmo pedido. O contador de falhas pode passar de um.
>
> **Agora decida.** Imagine que o servidor de e-mail aceitou o recibo e a loja parou antes de registrar o envio. Explique por que a próxima tentativa pode entregar outro recibo. Proponha um jeito de reconhecer as duas mensagens como avisos da mesma compra. Mostre qual informação permite essa associação e qual garantia ainda depende de quem recebe.

### Decisão e ordem de trabalho

1. **Projeto.** Corrigir a primeira partida e completar o desenvolvimento em Docker. Repetir os testes da referência em pasta limpa e em uma pasta que já tem dados. Preservar a licença.
2. **Validação.** Corrigir a montagem do capítulo 6 e criar uma prova que falhe quando o arquivo volta à raiz. Incluir as provas da vitrine, do contrato e dos fluxos dependentes da etapa correta. Não atualizar o manifesto automaticamente para fazer uma prova passar.
3. **Livro.** Ensinar e construir os atalhos no percurso público, tornar possível a retomada e trabalhar as passagens do quadro. Repetir a montagem sem o clone privado. Usar como leitura-piloto a abertura e os capítulos 9, 14 e 19. Pedir ao participante que explique a promessa da loja, implemente a decisão e investigue a falha sem consultar o resultado antes da tentativa.
4. **Fechamento.** Registrar os resultados e as limitações restantes. Tratar Encontros em uma revisão própria, começando pelo projeto. Nenhuma mudança de publicação decorre deste parecer.

## Correção local

19/12/2026 · Revisão no acervo após o commit editorial `8dfac42`. Escopo restrito ao Balcão. Os resultados abaixo foram obtidos em cópias descartáveis, sem publicar o livro nem consultar o R2.

### Projeto de referência

| Pergunta | Ensaio em Docker e evidência |
| --- | --- |
| O primeiro acesso deixa um arquivo inválido se o gerador falhar? | [Primeira partida](../../books/csharp/eshop-on-web/project/tests/primeira-partida.sh) recusou o Docker indisponível sem gravar nada, criou a senha com Bash e Docker, manteve os bytes na segunda partida e recusou um arquivo inválido sem substituí-lo. |
| Consigo trabalhar sem SDK ou Node instalados? | A [receita](../../books/csharp/eshop-on-web/project/README.md) exercitou a CLI, argumentos com espaços, retorno de erro, migration descartável, exportação de OpenAPI e geração do cliente. A regeneração inicial coincidiu com os arquivos de referência. Uma troca de rota na cópia apareceu no contrato e no cliente. O oasdiff aceitou o contrato original e recusou a remoção de uma rota. |
| Uma falha ao gravar o recibo pode deixar o pedido pago? | `./m test` passou nos 23 testes, incluindo a recusa da inserção na outbox, a leitura do pedido ainda pendente e o novo pagamento. `./m web` passou em seis cenários no Chromium. |
| O que sobrevive à troca de processo? | Começamos com 12 produtos. A mudança de 20 para 17 unidades no primeiro item persistiu depois de encerrar e reabrir a pilha. Uma alteração em C# e outra na vitrine apareceram em execução com Compose Watch. A homologação local passou por dois ciclos de implantação e verificação com CA local e encerrou também o Mailpit. |
| A carga devolveu o estoque? | Duas rodadas com cinco compradores e quatro iterações cada passaram em 137 verificações por rodada. O saldo inicial foi restaurado. P95 do checkout de 253,4 ms e 385,08 ms nos ambientes ensaiados. O segundo ambiente manteve as 17 unidades. Prometheus registrou 20 compras, Grafana encontrou o painel e Tempo devolveu rastros. Esses tempos caracterizam o laboratório. |

### Percurso das aulas

O [sumário](../../books/csharp/eshop-on-web/pt-br/Sum%C3%A1rio.md) abre com a escolha de Ana e Bruno. Os capítulos retomam essa promessa quando apresentam o código, as decisões e os ensaios. A primeira consulta, os comandos livres do SDK, o cliente TypeScript, a extração de anexos e a atualização da vitrine passam a ser ensinados na ordem de uso. Os [fontes dos desenhos](../../books/csharp/eshop-on-web/project/docs/diagramas/) acompanham o projeto. Os PNGs dos capítulos 7, 14 e 16 ficam no idioma da edição.

1. A montagem anterior pôs `orval.config.ts` na raiz. Reintroduzir o erro numa cópia fez o reconstrutor parar no 6. Com o caminho correto, o cliente foi gerado pelo Orval 8.53.0. A chamada com número passou, a chamada com texto produziu `TS2322` no arquivo do exercício e a restauração voltou a passar.
2. A montagem percorreu 25 etapas, com testes .NET em 21 delas, cinco migrations e 27 testes na última suíte. No 17, a prova temporária com relógio fixo deu 13 casos verdes. Substituir `<=` por `<` fez falhar só o caso dos 1.800 segundos. A restauração devolveu os 13 verdes. O exercício sai antes da mudança de contrato do 18.
3. A revisão conferiu os 17 anexos incrementais e os arquivos de retomada em relação à montagem pública. As pastas dos capítulos 8, 14 e 20 começaram vazias e os três bancos foram criados separadamente. Os pacotes tinham 67, 111 e 144 arquivos, respectivamente. A conferência normaliza apenas o instante gerado no identificador das migrations. Nenhum pacote traz dados da máquina, `.env`, dependências instaladas ou credenciais de serviço.
4. A retomada do 8 passou nos três cenários de catálogo com e sem JavaScript. Na passagem para o 9, o atalho `refresh` precisa ser escrito pelo estudante. Sem essa etapa o comando foi recusado. Com o ramo extraído do capítulo, o teste conferiu o carrinho inclusive após a escrita sem token. No 14, duas contas disputaram a última unidade e o segundo cenário desfez a primeira baixa. No 20, a compra chegou ao recibo e a comparação do 21 confirmou o contrato, aceitou uma extensão e rejeitou a remoção de rota.
5. No 18, o banco mostrou `Cancelled|0|0` e `Paid|1|0` antes da introdução do processo de envio. No 19, o servidor de e-mail foi desligado depois da criação do pedido. Observamos `Paid|1|f|t` durante a falha e `Paid|1|t|t` após a recuperação. O processo da API permaneceu o mesmo. O ensaio não estabelece entrega única em caso de interrupção depois do aceite pelo servidor de e-mail.
6. Na homologação do livro, uma conta de laboratório foi confirmada pelo Mailpit e a sessão permaneceu válida após o reinício da API. A conta de execução leu as cinco migrations, mas o PostgreSQL recusou a criação de tabela no esquema `public`. Uma segunda implantação no mesmo volume manteve o teste de HTTPS verde. Ao encerrar, o perfil `mail-capture` foi incluído para desligar o serviço de e-mail.
7. A suíte do leitor `818e5e6` passou nos 29 testes em Node 26 com tipos, build e catálogo. A validação editorial conferiu 21 obras e nove skills. Bash verificou a sintaxe de 123 blocos do roteiro. Isso não equivale a executar toda ação manual do livro.

### Repetição e limites

Na repetição local, separamos a [montagem do backend](../../.github/casos/compilar.sh) da [prova do cliente](../../.github/casos/vitrine.sh) e comparamos os 20 contratos de API entre execuções, byte a byte. O cliente foi gerado e verificado em todas as etapas de 6 a 25. A compilação da interface começa no 7. As três [retomadas](../../.github/casos/retomadas.py) foram comparadas outra vez após a geração. A troca de porta nos ensaios preservou a origem do contrato no teste do capítulo 21.

O primeiro ensaio da vitrine terminou com erro de leitura depois de uma edição no próprio script montado. A repetição usou cópia fixa e passou. O verificador agora separa os arquivos de execução das edições no checkout. A validação da referência e das aulas usou Docker em Linux. Não houve ensaio de instalação em cada sistema operacional, uso de provedores externos ou publicação.

### Leitura-piloto pendente

Apresente a abertura sem antecipar a resposta. Peça à pessoa que explique o que foi prometido a cada comprador. No 9, observe se ela consegue distinguir somar de substituir uma quantidade. No 14, peça que localize a espera e explique por que o saldo final não identifica o vencedor. No 19, peça a interpretação das quatro colunas antes de mostrar o diagnóstico. Registre onde a pessoa precisou de uma pista. A revisão técnica não mede a compreensão de um leitor real. O Encontros permanece para uma revisão independente.
