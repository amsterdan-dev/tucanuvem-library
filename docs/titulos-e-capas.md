# Títulos de livros e nomes de projetos

[Guia para escrever](didatica.md) · [Modelo de capa](capas/README.md) · [Próximos volumes](colecao-dotnet.md)

O inventário inclui livros publicados e rascunhos locais, todos com projetos próprios. As 23 obras de referência e suas traduções ficam no [arquivo pessoal privado](https://github.com/caranguejo-mg/margem-arquivo). O arquivo não participa do catálogo nem dos fluxos de publicação.

## O nome da biblioteca

**Tucanuvem** identifica a biblioteca e assina as edições próprias. É uma palavra só, com apenas a inicial maiúscula e sem acento. O tucano recebe o leitor na paisagem da estante. A nuvem liga essa cena à leitura pela internet. Teste a frase “Li na Tucanuvem”. A assinatura completa é **Tucanuvem · Biblioteca de engenharia**.

Reserve Tucanuvem para a biblioteca. O tucano de Circula continua sendo a capa daquele volume. A [pesquisa de anterioridade](direitos/marca.md) registra o alcance da triagem. Nomes técnicos antigos e registros de entregas são históricos.

## Como consultar o inventário

A [lista por pasta](capas/colecao.json) reúne o título, o projeto, a situação do livro, o animal e a paleta. Consulte também as cores antigas em `reservadas`. Cada projeto mantém seu animal e uma paisagem com cor de fundo própria. A cor da tabela vem de um ponto da paisagem, registrado em `amostra`. Clique no nome do animal para abrir a capa.

O título e o projeto ficam no cartão do leitor. A imagem ocupa toda a capa, sem texto ou marca. Para criar outra, siga o [guia de capas](capas/README.md). O comando `gerar` atualiza o painel e a tabela abaixo na ordem do JSON. O comando `conferir` detecta divergências. Preserve os dois comentários que delimitam a parte gerada.

## C# e .NET

<!-- capas:inicio -->

![Capas na ordem da tabela](capas/colecao.webp)

| Livro | Projeto | Situação para lembrar | Animal e capa | Cor de fundo |
| --- | --- | --- | --- | --- |
| [C# para Backends](../books/csharp/circula/pt-br/Sum%C3%A1rio.md) | [Circula](../books/csharp/circula/project/README.md) | Empréstimo do último exemplar | [Tucano-toco](../books/csharp/circula/pt-br/imagens/capa.webp) | Verde-turquesa `#5EF9CE` |
| [APIs REST com ASP.NET Core](../books/csharp/pauta/pt-br/Sum%C3%A1rio.md) | [Pauta](../books/csharp/pauta/project/README.md) | Atendimento de chamados | [Perereca-de-olhos-vermelhos](../books/csharp/pauta/pt-br/imagens/capa.webp) | Azul-cobalto `#004ED5` |
| [EF Core e PostgreSQL](../books/csharp/almoxarifado/pt-br/Sum%C3%A1rio.md) | [Almoxarifado](../books/csharp/almoxarifado/project/README.md) | Contagem de peças no depósito | [Esquilo](../books/csharp/almoxarifado/pt-br/imagens/capa.webp) | Mel dourado `#FDD77E` |
| [Testes de APIs em .NET](../books/csharp/expedicao/pt-br/Sum%C3%A1rio.md) | [Expedição](../books/csharp/expedicao/project/README.md) | Etiquetas e despacho de encomendas | [Pinguim](../books/csharp/expedicao/pt-br/imagens/capa.webp) | Rosa-framboesa `#FA0879` |
| [Identidade e autorização com ASP.NET Core](../books/csharp/arquivo/pt-br/Sum%C3%A1rio.md) | [Arquivo](../books/csharp/arquivo/project/README.md) | Permissão para abrir uma pasta | [Onça-pintada](../books/csharp/arquivo/pt-br/imagens/capa.webp) | Violeta `#AC67E7` |
| [TDD e refatoração em C#](../books/csharp/tarifa/pt-br/Sum%C3%A1rio.md) | [Tarifa](../books/csharp/tarifa/project/README.md) | Cobrança no estacionamento | [Tartaruga-marinha](../books/csharp/tarifa/pt-br/imagens/capa.webp) | Amarelo-limão `#FFEB17` |
| [Padrões de projeto para backends em C#](../books/csharp/cotador/pt-br/Sum%C3%A1rio.md) | [Cotador](../books/csharp/cotador/project/README.md) | Cotação de frete para livros | [Beija-flor](../books/csharp/cotador/pt-br/imagens/capa.webp) | Azul-piscina `#34ECFD` |
| [DDD aplicado com C#](../books/csharp/oficina/pt-br/Sum%C3%A1rio.md) | [Oficina](../books/csharp/oficina/project/README.md) | Ordem de serviço na oficina | [Pica-pau](../books/csharp/oficina/pt-br/imagens/capa.webp) | Vermelho-tijolo `#C33F3E` |
| [Clean Architecture em ASP.NET Core](../books/csharp/reembolsos/pt-br/Sum%C3%A1rio.md) | [Reembolsos](../books/csharp/reembolsos/project/README.md) | Comprovantes de uma viagem | [Bicho-preguiça](../books/csharp/reembolsos/pt-br/imagens/capa.webp) | Verde-samambaia `#3E8C44` |
| [Integrações, filas e processamento assíncrono](../books/csharp/avisos/pt-br/Sum%C3%A1rio.md) | [Avisos](../books/csharp/avisos/project/README.md) | Notificação de exame pronto | [Lobo-guará](../books/csharp/avisos/pt-br/imagens/capa.webp) | Lilás-orquídea `#D384E1` |
| [Desempenho, observabilidade e operação de APIs](../books/csharp/vitrine/pt-br/Sum%C3%A1rio.md) | [Vitrine](../books/csharp/vitrine/project/README.md) | Latência e preços desatualizados em duas lojas | [Coruja-suindara](../books/csharp/vitrine/pt-br/imagens/capa.webp) | Azul-noite `#0B274D` |
| [CQRS e Event Sourcing com C# e PostgreSQL](../books/csharp/ingressos/pt-br/Sum%C3%A1rio.md) | [Ingressos](../books/csharp/ingressos/project/README.md) | Reconstrução de uma reserva de assento | [Borboleta-azul](../books/csharp/ingressos/pt-br/imagens/capa.webp) | Vinho `#7E0134` |
| [Carrinho, estoque e pedidos com ASP.NET Core](../books/csharp/eshop-on-web/pt-br/Sum%C3%A1rio.md) | [Balcão](../books/csharp/eshop-on-web/project/README.md) | Dois compradores e a última unidade | [Caranguejo](../books/csharp/eshop-on-web/pt-br/imagens/capa.webp) | Areia `#FCB46D` |
| [Monólito modular com DDD em C#](../books/csharp/mymeetings/pt-br/Sum%C3%A1rio.md) | [Encontros](../books/csharp/mymeetings/project/README.md) | Admissão de participantes em uma reunião | [Baleia-jubarte](../books/csharp/mymeetings/pt-br/imagens/capa.webp) | Azul-glacial `#C6E6F7` |
| [Redes de computadores e HTTP para quem desenvolve APIs](../books/csharp/sonda/pt-br/Sum%C3%A1rio.md) | [Sonda](../books/csharp/sonda/project/README.md) | Do cartaz da feira à resposta HTTP | [Tamanduá-bandeira](../books/csharp/sonda/pt-br/imagens/capa.webp) | Índigo `#513CD9` |
| [Processadores, concorrência e paralelismo com C#](../books/csharp/radar/pt-br/Sum%C3%A1rio.md) | [Radar](../books/csharp/radar/project/README.md) | Consultas às livrarias e cálculo de pacotes | [Polvo](../books/csharp/radar/pt-br/imagens/capa.webp) | Vermelhão `#FD3E1F` |
| [Transações, ACID e concorrência com PostgreSQL e C#](../books/csharp/escala/pt-br/Sum%C3%A1rio.md) | [Escala](../books/csharp/escala/project/README.md) | Dois plantonistas pedem para sair do mesmo portão | [Flamingo](../books/csharp/escala/pt-br/imagens/capa.webp) | Verde-bandeira `#27B752` |
| [Publicação, CI/CD e infraestrutura de APIs .NET](../books/csharp/virada/pt-br/Sum%C3%A1rio.md) | [Virada](../books/csharp/virada/project/README.md) | A oficina de bicicletas abre outro balcão enquanto duas pessoas pedem o último horário | [Raposa-do-ártico](../books/csharp/virada/pt-br/imagens/capa.webp) | Rosa-antigo `#ECA3AE` |
| [Minha primeira VPS em produção](../books/csharp/patio/pt-br/Sum%C3%A1rio.md) | [Pátio](../books/csharp/patio/project/README.md) | A lista de tarefas sai do ar e a mesma oficina ainda registra peças no catálogo | [Abelha](../books/csharp/patio/pt-br/imagens/capa.webp) | Verde-limão `#8AE102` |
| [Infraestrutura distribuída no meu Linux](../books/csharp/travessa/pt-br/Sum%C3%A1rio.md) | [Travessa](../books/csharp/travessa/project/README.md) | Uma bancada fecha enquanto a outra precisa cumprir o pedido de uma travessa sem perder nem duplicar a tarefa | [Formiga-cortadeira](../books/csharp/travessa/pt-br/imagens/capa.webp) | Coral-salmão `#FB8284` |
| [Segurança de APIs com ASP.NET Core](../books/csharp/cofre/pt-br/Sum%C3%A1rio.md) | [Cofre](../books/csharp/cofre/project/README.md) | Quem pode abrir o recibo? | [Tatu-bola](../books/csharp/cofre/pt-br/imagens/capa.webp) | Cobre queimado `#8C3A14` |
| [Programação assíncrona, concorrência e internals do .NET](../books/csharp/esteira/pt-br/Sum%C3%A1rio.md) | [Esteira](../books/csharp/esteira/project/README.md) | A última oferta sobrevive à interrupção? | [Salmão-vermelho](../books/csharp/esteira/pt-br/imagens/capa.webp) | Creme de baunilha `#FDF0B5` |
| [Design avançado de APIs e integrações públicas](../books/csharp/conector/pt-br/Sum%C3%A1rio.md) | [Conector](../books/csharp/conector/project/README.md) | O caixa e o painel concordam durante a troca? | [Camaleão](../books/csharp/conector/pt-br/imagens/capa.webp) | Verde-petróleo profundo `#004A45` |
| [Aplicações SaaS e Multi-tenancy com ASP.NET Core](../books/csharp/condominio/pt-br/Sum%C3%A1rio.md) | [Condomínio](../books/csharp/condominio/project/README.md) | A vizinha pode trabalhar durante a restauração? | [Castor](../books/csharp/condominio/pt-br/imagens/capa.webp) | Laranja poente `#FD6D0E` |
| [Sistemas distribuídos e microsserviços com .NET](../books/csharp/viagem/pt-br/Sum%C3%A1rio.md) | [Viagem](../books/csharp/viagem/project/README.md) | Uma reserva vale quando a resposta se perde? | [Andorinha](../books/csharp/viagem/pt-br/imagens/capa.webp) | Lavanda de altitude `#CAB3FD` |
| [Comunicação em tempo real com SignalR, WebSockets e SSE](../books/csharp/central/pt-br/Sum%C3%A1rio.md) | [Central](../books/csharp/central/project/README.md) | O que chegou à tela quando o sinal voltou? | [Golfinho](../books/csharp/central/pt-br/imagens/capa.webp) | Amora ao entardecer `#A10265` |
| [Redis avançado e sistemas de cache distribuído](../books/csharp/placar/pt-br/Sum%C3%A1rio.md) | [Placar](../books/csharp/placar/project/README.md) | Quem leva a primeira posição depois da correção? | [Lebre](../books/csharp/placar/pt-br/imagens/capa.webp) | Menta de primavera `#B8F5DC` |
| [Busca e indexação com OpenSearch](../books/csharp/acervo/pt-br/Sum%C3%A1rio.md) | [Acervo](../books/csharp/acervo/project/README.md) | Como encontrar a foto com outra grafia? | [Panda-vermelho](../books/csharp/acervo/pt-br/imagens/capa.webp) | Violeta de montanha `#8A23DE` |
| [GraphQL com ASP.NET Core](../books/csharp/galeria/pt-br/Sum%C3%A1rio.md) | [Galeria](../books/csharp/galeria/project/README.md) | Como manter o totem antigo na inauguração? | [Pavão](../books/csharp/galeria/pt-br/imagens/capa.webp) | Pêssego de verão `#FDC795` |
| [Kubernetes para aplicações .NET](../books/csharp/frota/pt-br/Sum%C3%A1rio.md) | [Frota](../books/csharp/frota/project/README.md) | A placa continuará respondendo durante a troca? | [Elefante](../books/csharp/frota/pt-br/imagens/capa.webp) | Carmim da savana `#E6174B` |
| [Processamento financeiro e consistência de dados](../books/csharp/razao/pt-br/Sum%C3%A1rio.md) | [Razão](../books/csharp/razao/project/README.md) | Quem gastou o último vale da feira? | [Capivara](../books/csharp/razao/pt-br/imagens/capa.webp) | Azul da lagoa `#0097CB` |
| [Arquitetura evolutiva e modernização de sistemas legados](../books/csharp/legado/pt-br/Sum%C3%A1rio.md) | [Legado](../books/csharp/legado/project/README.md) | Se voltarmos ao programa antigo, ele lembrará do casaco entregue? | [Garça-branca](../books/csharp/legado/pt-br/imagens/capa.webp) | Verde do brejo `#018745` |
| [Arquitetura de software com ASP.NET Core](../books/csharp/doca/pt-br/Sum%C3%A1rio.md) | [Doca](../books/csharp/doca/project/README.md) | Agendamento e saída de cargas no cais | [Pelicano-branco](../books/csharp/doca/pt-br/imagens/capa.webp) | Azul-pervinca `#5669FE` |
| [Sistemas intensivos em dados com ASP.NET Core](../books/csharp/rastro/pt-br/Sum%C3%A1rio.md) | [Rastro](../books/csharp/rastro/project/README.md) | Posição de caminhões com leituras atrasadas | [Lagartixa](../books/csharp/rastro/pt-br/imagens/capa.webp) | Ameixa da duna `#661651` |
| [IA generativa em aplicações ASP.NET Core](../books/csharp/resma/pt-br/Sum%C3%A1rio.md) | [Resma](../books/csharp/resma/project/README.md) | Uma caixa ou dez resmas na cotação | [Zebra-das-planícies](../books/csharp/resma/pt-br/imagens/capa.webp) | Oliva dourado `#A7982E` |

<!-- capas:fim -->

Circula abre a coleção. De Pauta até Ingressos ficam os onze volumes da primeira série. Balcão e Encontros são estudos de caso. Sonda, Radar e Escala pertencem à trilha de fundamentos. Virada abre a segunda fase da coleção. Pátio e Travessa formam a trilha paralela de operação de infraestrutura. Os [nomes que já têm destino](colecao-dotnet.md) ficam reservados mesmo antes de haver pasta ou capa.

### Como chegamos aos dois títulos dos estudos de caso

**Carrinho, estoque e pedidos com ASP.NET Core** acompanha o que muda de mãos durante a compra. O preço visto no carrinho pode mudar, o estoque pode acabar e uma repetição do pedido pode produzir uma cobrança indevida. Os [testes da loja](../books/csharp/eshop-on-web/project/tests/Shop.Tests/ShopFlowTests.cs) permitem localizar a disputa pela última unidade e o tratamento de uma confirmação desatualizada. **Balcão** é o ponto em que o comprador recebe a mercadoria. A base é eShopOnWeb. O nome da edição em `book.json` continua sendo “Do catálogo ao checkout com ASP.NET Core”.

**Monólito modular com DDD em C#** coloca a decisão arquitetural em primeiro plano. A proposta e a aprovação de um grupo, as inscrições e a [disputa pela última cadeira](../books/csharp/mymeetings/project/src/Modules/Meetings/Tests/IntegrationTests/Meetings/MeetingCapacityTests.cs) tornam concretas as fronteiras e as regras de cada módulo. **Encontros** dá nome ao domínio. O original de Kamil Grzybek continua identificado como MyMeetings. O nome da edição permanece “MyMeetings — Arquitetura de um monólito modular com DDD”.

Os novos nomes identificam os projetos na coleção. Preserve créditos, licenças, soluções, namespaces, anexos e caminhos das fontes. Quem abrir o material técnico encontrará os identificadores de origem.

## Como escolher o próximo par

### 1. Comece por uma decisão que o leitor vai conseguir tomar

Escreva uma frase com uma pessoa, um recurso e uma escolha verificável. Para Radar, duas escolas disputam um painel e precisamos descobrir onde esperar, limitar ou recusar. Leia a abertura, um capítulo intermediário, o desafio final e o teste que distingue as soluções. Em projeto herdado, identifique ainda o repositório de origem e compare o vocabulário das rotas, das regras e dos testes.

### 2. Dê ao livro um título que o leitor saiba procurar

- Escreva duas ou três opções em português brasileiro. Comece pela técnica ou pelo problema e acrescente a plataforma quando ela muda o aprendizado. Leia cada opção como resposta a “o que vou aprender?”.
- Use caixa de frase e a grafia oficial de C#, .NET, ASP.NET Core, EF Core e PostgreSQL. Siglas consagradas podem abrir o título. Explique-as no início do livro. Guarde a versão para a ficha e para a bancada.
- Prefira palavras que também aparecem nas decisões do projeto. “Concorrência” exige um conflito demonstrável. “Testes” exige uma prova que descubra um defeito. Corte elogios, promessas genéricas de domínio e listas de ferramentas acessórias à decisão principal.
- Faça o teste da busca. Quem procura “DDD” precisa distinguir o recorte de Oficina, sobre regras de domínio, do de Encontros, sobre módulos. Leia os títulos isolados e no cartão do celular. Confira se o assunto ainda fica claro com a capa escondida. O título é texto acessível no cartão, e o animal ajuda a reencontrar o livro na estante.

### 3. Dê ao projeto um nome que uma pessoa usaria em uma conversa

Faça uma lista curta de substantivos do domínio, em geral uma palavra. Pode ser um lugar como **Oficina**, uma ação habitual como **Expedição**, um documento como **Pauta** ou um instrumento como **Sonda**. Prefira nomes pronunciáveis em português e com uma cena fácil de desenhar. Use singular ou plural conforme o uso natural. Preserve os acentos em **Balcão** e **Expedição**. Mantenha a pasta nova em minúsculas ASCII, sem espaços.

Diga em voz alta “hoje vamos construir o …” ou “hoje vamos trabalhar na …”. Se o nome servir para qualquer outro domínio, busque um objeto mais específico. “ApiTeste” não diz o que pode dar errado. Em “Expedição”, uma caixa com duas etiquetas já sugere a pergunta que abre a aula.

Verifique colisões ignorando caixa e acentos. Procure também palavras próximas e futuros projetos na [fila editorial](colecao-dotnet.md). Escala identifica o plantão da feira. Virada, Cofre, Esteira, Conector, Condomínio, Viagem, Central, Placar, Acervo, Galeria, Frota, Razão e Legado já têm temas aprovados. Atualize a fila junto com qualquer mudança nessa reserva.

### 4. Registre a decisão sem perder o histórico

Em livro novo, alinhe o nome em `book.json`, o primeiro título do sumário em português, o título visível no cartão e o registro de capas. Identifique o projeto na abertura e no guia técnico. Em edição já distribuída, o nome, a edição e a data do JSON participam do endereço. Para uma mudança editorial, ajuste o título do sumário e o registro do inventário, confira o endereço anterior e registre a correspondência como nos dois estudos acima. Planeje uma migração separada se houver motivo para mudar o identificador.

O título visível vem do primeiro cabeçalho do sumário. A partir da abertura da biblioteca, um espaço após `#` é suficiente. A identificação da edição no JSON preserva os endereços já distribuídos.

Antes de encerrar, deixe evidências no guia do projeto. Aponte o conflito, o teste que o reproduz e a consequência para o leitor. No [registro de capas](capas/colecao.json), associe o par a um animal ainda livre e a uma cor inédita. Siga o [roteiro de composição e conferência](capas/README.md). Confirme a navegação na revisão do leitor indicada pelo acervo.
