# Escrever para a Tucanuvem

Um carro sai depois de 101 minutos. O caixa cobra R$ 16, exatamente o teto da diária. A pessoa que implementou o limite quer encerrar a tarefa. Você aceitaria a entrega?

Em [Tarifa](books/csharp/tarifa/pt-br/Sum%C3%A1rio.md), a conta sem teto já dava R$ 16. Só ao avançar até 121 minutos a tarifa bruta chega a R$ 18,50. A segunda cobrança distingue um limite que funciona de um limite que ninguém implementou. A primeira ainda é útil para conferir uma fronteira. Saber escolher as duas entradas é uma competência que o leitor leva para o próximo sistema.

## Para quem escrevemos

Quem está começando pode ter copiado um exemplo que funciona e ainda não saber defender uma decisão em revisão de código. Diga logo qual problema a pessoa vai resolver sozinha, o que já precisa saber e o que pode experimentar sem computador. Mesmo num volume avançado, reconstrua a premissa que muda a decisão. Uma referência a outro livro ajuda a aprofundar. Deixar um serviço daquele livro rodando cria uma dependência invisível.

Converse em português brasileiro. Chame o leitor de você, preserve os nomes da API e traduza a ideia na primeira aparição. “O servidor reconheceu Bia. Quem disse que ela pode ler a pasta de Ana?” abre espaço para distinguir autenticação de autorização. “Basta configurar as políticas adequadas” esconde a pergunta decisiva. Evite tratar um erro como distração de quem aprende. Mostre que observação faria uma pessoa competente abandonar a mesma hipótese.

## Da primeira página ao vocabulário técnico

Apresente o projeto a quem ainda desconhece a história. Explique quem terá ajuda, qual é o problema e o que o estudante vai construir. Antes de falar em importar um arquivo, explique o que há na lista e por que ela repete um pedido. Construa os conceitos ao longo da obra. Dê a cada termo técnico um exemplo e uma razão para aparecer naquele ponto.

Use o [guia de escrita e revisão](docs/metodologia/escrita.md) para distinguir a apresentação da obra da abertura de cada capítulo, explicar código, justificar decisões, investigar falhas e graduar o apoio nos exercícios. Ele inclui exemplos de analogias, transições e um [modelo de parecer](docs/metodologia/escrita.md#como-revisar).

## Da encomenda à última página

A [fila](docs/colecao-dotnet.md) reúne propostas. O [ciclo](AGENTS.md#ciclo-de-cada-livro) define quem pode iniciar e entregar cada uma. Registre o alcance do sim e as restrições vigentes na [memória](docs/metodologia/memoria.md). Um pedido de trabalho local continua valendo na retomada. Identifique em que pasta está o original antes de tocar nele.

1. Escreva a cena de formatura. Dê à pessoa um problema novo com pelo menos duas causas plausíveis. Que ação distinguiria as causas? Registre no projeto um mapa que ligue cada capítulo a uma parte dessa prova.
2. Volte à primeira pequena vitória. Na pasta vazia, a pessoa deve conseguir observar um fenômeno e fazer uma previsão. Se a introdução pede três novas ferramentas para chegar até aí, ensine o papel de cada uma ou adie a integração.
3. Construa um capítulo e seu estado executável juntos. Aplique o [percurso didático](docs/didatica.md). Identifique o ponto de partida, desenhe o caminho dos dados, introduza a mudança e volte ao incidente. Cada seção deve alterar uma previsão, uma escolha ou uma forma de medir.
4. Dê autonomia aos poucos. Primeiro resolva em voz alta, depois ofereça uma pista, por fim mude o domínio. Coloque a resposta depois da tentativa. Admita soluções distintas e diga quais evidências tornariam cada uma aceitável.
5. Ao criar ou atualizar a obra ou seu projeto, siga as [duas rodadas independentes](docs/metodologia/montagem.md#regra-permanente-de-reconstrução). Entregue aos agentes estudantes apenas o texto e Docker. Uma pessoa que copia um bloco inteiro ainda precisa saber por que ele funciona. Peça que preveja o efeito de uma mudança, teste a previsão e explique o resultado. A [biblioteca comentada](docs/metodologia/exemplos.md) ajuda a calibrar a revisão.

## O que significa aprofundar

Uma explicação completa permite prever o efeito da próxima mudança. Siga uma operação até onde o efeito pode ser observado. Quem tomou a decisão? Que informação tinha naquele instante? Se a confirmação se perder, qual parte ainda estará gravada? Ponha lado a lado duas soluções com a mesma carga, a mesma falha e o mesmo orçamento. Explique qual custo estamos aceitando e que mudança de contexto justificaria trocar de escolha.

Uma aula conceitual pode terminar com um diagrama anotado, duas sequências de eventos e um veredito verificável. Uma aula executável precisa também de entradas, comando, resultado e inspeção do estado. Um teste vermelho por falta de banco nada diz sobre o teto de uma diária. Procure o sintoma exato da hipótese e mostre o controle que continuou funcionando. Em experiências com tempo, declare condições e variação. Em segurança, delimite o laboratório e a ameaça que permanece.

Quando a explicação depender da ordem das chamadas, das relações entre projetos ou de uma mudança de estado, use [diagramas em Mermaid](docs/didatica.md#diagramas-em-mermaid). Mostre ao leitor como interpretar o desenho com um exemplo do capítulo.

## Pesquisa que o leitor pode conferir

Na preparação, anote a pergunta e a versão. Consulte primeiro especificações, documentação dos responsáveis e notas da versão usada. Um ensaio de autor respeitado ajuda a comparar alternativas. Ligue a fonte diretamente ao parágrafo que depende dela e anote data, versão e limites no projeto. Separe quatro vozes. “A especificação exige” pede uma seção precisa. “A biblioteca oferece” pede a API e a versão. “Neste laboratório vimos” pede um ensaio repetível. “Escolhemos” pede a alternativa e o custo.

Se o experimento contradisser a documentação, reduza o caso, confira versões, configuração e dados de partida. Publique a divergência como limitação enquanto ela existir. Escreva exemplos próprios e registre origem, licença, alterações e créditos de qualquer material incorporado. Uma página pública pode servir como referência sem autorizar redistribuição.

A política autorizada da Tucanuvem atribui CC BY-NC-ND 4.0 ao texto original, MIT ao código próprio dos exemplos e projetos e direitos reservados às capas e ilustrações próprias. Preserve as condições de terceiros. Inclua [o aviso MIT](docs/direitos/codigo-mit.txt) no projeto e em cada pacote e os links das licenças no sumário. Verifique novas autorias antes de aplicar as mesmas condições.

Antes de marcar uma obra como pública, siga a [conferência de direitos](docs/direitos/README.md). Explique no sumário a responsabilidade editorial, o papel real da IA quando utilizada, a independência em relação às marcas e o alcance dos avisos em anexos. Diferencie imagem reproduzida, tradução, adaptação e desenho novo. Verifique os termos de cada origem. Não atribua ao livro inteiro a licença de uma dependência.

## A bancada do estudante

O [roteiro de validação](docs/validacao.md) rege a reconstrução e as exceções. Para novos livros de programação, mantenha uma referência independente em `project/`. Editor, Bash e Docker com Compose bastam para o percurso principal. Explique o comando completo antes de construir o atalho `./m`. Deixe a CLI livre, ensine a investigar por dentro do contêiner, persistir, parar e retomar. Identifique qual volume será perdido antes de um descarte. Isole ensaios destrutivos. Um anexo precisa de instruções de uso e de uma prova de equivalência com o projeto. Ao planejar ou revisar o trabalho em equipe nos projetos — branches, PRs, ADRs, glossário e proteção da `main` — siga o [guia de fluxo de engenharia](docs/metodologia/fluxo-de-engenharia.md) e a skill [tucanuvem-engineering](.agents/skills/tucanuvem-engineering/SKILL.md).

Leia os [limites dos estudos de caso](docs/auditoria-estudos.md) antes de prometer esse ambiente em Balcão e Encontros. Seus roteiros históricos podem pedir ferramentas no host. Em Pátio e Travessa, separe a bancada Docker da experiência com uma máquina inteira. Uma prova no contêiner só responde pelas propriedades que ele reproduz.

## O que chega à estante

Siga o [cadastro](README.md#adicionar-um-livro). Em toda nova obra própria, use o mesmo título no primeiro `#` do sumário e no `name` da ficha. Na linha de autoria escreva literalmente `- **Autora:** Tucanuvem`. Tucanuvem é a assinatura editorial escolhida para os cartões. Preserve créditos pessoais, autoria preexistente, colaboradores e atribuições em seção própria. Ao trocar a marca, mantenha as fichas e os endereços estáveis. A assinatura dos 21 sumários foi atualizada em 19/12/2026.

O [guia de títulos](docs/titulos-e-capas.md) liga a promessa do título à cena do projeto. Consulte o [registro de espécies e fundos](docs/capas/colecao.json) e o [processo de ilustração](docs/capas/README.md). Veja a miniatura entre as vizinhas. O leitor deve distinguir o animal pela silhueta e entender o acontecimento sem texto na arte. No site, confira [produto](https://github.com/amsterdan-dev/tucanuvem/blob/main/PRODUCT.md) e [gestos](https://github.com/amsterdan-dev/tucanuvem/blob/main/DESIGN.md#gestos-das-capas). A capa parada precisa dizer tanto quanto a animada.

## Decisão de entrega

| Pergunta de revisão | Evidência para seguir | Se faltar |
| --- | --- | --- |
| A aula se sustenta sozinha? | [Parecer da edição](docs/metodologia/montagem.md#parecer-que-libera-a-entrega) com a reconstrução independente, o erro previsto e a recuperação | Corrigir a lacuna e repetir a confirmação |
| A prova mede a promessa? | Controle, caso discriminante, contagem dos efeitos, custo e limite | Mudar as entradas ou restringir a conclusão |
| O material pode circular? | Autoria, permissões, créditos e inspeção de todas as línguas e recursos | Manter privado e substituir o que for duvidoso |
| A edição funciona no leitor? | Links, mídia, navegação, celular e temas conferidos em prévia descartável | Corrigir e repetir com a revisão fixa |
| A entrega está liberada? | Pedido atual e estado do ciclo permitem publicar | Manter `draft` local e registrar a retomada |

A ficha original nasce em `draft`. O catálogo a omite. Para examinar o cartão e abrir o texto, copie o acervo para fora do Git e use `public` só na ficha dessa cópia. Aponte `BIBLIOTECA_DIR` para a pasta de categorias temporária. Tudo que o leitor aceita dentro do idioma pode ficar acessível, inclusive um anexo sem link. `project/` fica privado. Remova dados reais, históricos e credenciais dos recursos de leitura.

Registre separadamente reconstrução automática, revisão editorial e eventual leitura-piloto humana. Na entrega autorizada, siga a [operação do acervo](AGENTS.md#7-entrega-e-evidências) e guarde revisão, execução e verificação no destino. Uma prévia local é evidência de preparação. O registro de publicação exige abrir a edição entregue.
