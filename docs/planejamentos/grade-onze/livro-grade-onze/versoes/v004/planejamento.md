# Arquitetura de um marketplace com FastAPI e React

**Grade Onze · Planejamento do livro · v004 · 23 de dezembro de 2026**

**Proposta para revisão** · Tucanuvem · 1ª edição em português brasileiro · Arquitetura · Um livro em oito partes e 48 capítulos propostos

[Percurso dos 48 capítulos](roteiro.md) · [Mapa de decisões, testes e cenários](rastreabilidade.md) · [Código aprovado](https://github.com/caranguejo-mg/grade-onze/tree/f3c154eccfc90185f6447f68099c81029f7f4c8e)

[Como reunir as entregas desde o capítulo 1](#integracao)

[Ordem de montagem, dados e transições](montagem.md) · [Inventário completo de referência](inventario.md)

## A pergunta que abre o livro

Faltam três semanas para a estreia. A confecção só produz uma cor se houver pelo menos dez camisas daquela cor e arte. A capitã reuniu quinze azuis e dez brancas. Uma atleta que comprou uma de cada recebe R$ 100 de volta. A capitã quer saber se já pode confirmar o lote.

**Que pergunta você faria antes de responder?**

No primeiro encontro a leitora recebe três fichas. Em cada uma, volta ao mesmo ponto de partida. O valor devolvido é igual. A decisão da loja muda.

| O que a loja registrou | Azuis | Brancas | Passou do mínimo ou chegou a ele? |
| --- | ---: | ---: | --- |
| Cancelou a azul | 14 | 10 | Sim |
| Cancelou a branca | 15 | 9 | Não |
| Concedeu um abatimento e manteve a entrega | 15 | 10 | Sim |

As duas primeiras fichas somam 24 peças. Só uma delas permite avançar. A soma em reais e o total de camisas escondem a distinção que a fábrica precisa fazer. Mesmo com o mínimo alcançado, faltam a aprovação da arte, o material e uma vaga de produção. O primeiro objetivo é saber até onde os dados permitem responder.

Esse caso vem da [regra de venda coletiva](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/vendas-de-time.md) e do [teste de grade](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/src/marketplace/modules/campaigns/tests/test_grid.py). Ele dá à leitora uma primeira vitória no papel. Na parte 4, ela voltará às fichas com uma aplicação capaz de testar as três decisões. Na parte 6, explicará por que um saldo pendente pode coexistir com uma peça retirada.

## O que ela será capaz de fazer

Ao receber uma regra nova de uma confecção, descobrir quais exemplos faltam, localizar quem decide, testar o caso que distingue duas soluções, implementar a mudança da tela ao banco e demonstrar que outra loja e os pedidos anteriores continuam corretos. Em revisão, defender o custo de sua escolha e dizer quando a abandonaria.

**Perfil de partida proposto.** Uma desenvolvedora que já lê funções em Python e TypeScript e reconhece um componente React. Antes do primeiro uso de cada habilidade, distribuir quatro diagnósticos curtos com caminhos de recuperação. Seguir uma requisição em duas funções, diferenciar uma falha de tipo de uma regra recusada, escrever uma asserção e ler uma consulta com duas linhas. Cada lacuna leva a um exemplo resolvido no próprio livro. A experiência com a stack da empresa não pressupõe domínio de arquitetura, concorrência, SQL, acessibilidade ou operação.

**Título recomendado.** “Arquitetura de um marketplace com FastAPI e React” identifica o sistema, a competência e as duas tecnologias que a leitora vai conectar. “Grade Onze” identifica o projeto no cartão. A alternativa “DDD para lojas de uniformes” dá menos visibilidade à construção da interface e à operação. A proposta complementa Balcão, que acompanha a compra, e Encontros, que trabalha o monólito modular. Aqui a mesma regra atravessa lojas independentes, pagamento, decisão de fábrica e tela de atendimento. O livro é independente das duas obras.

**Recorte.** Um livro permite que o pedido iniciado na vitrine reapareça no extrato e na recuperação. Cada parte termina com uma demonstração e instruções para parar e retomar. A divisão é didática. Um capítulo pode ter várias oficinas curtas com pontos de parada testáveis. Se a leitura exigir saltar um passo, dividir a aula e versionar o plano. Evitar metas artificiais de páginas ou minutos.

<a id="integracao"></a>

## Uma revisão por parte desde a primeira ficha

**Aplicar imediatamente a [ADR 034](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L223).** A unidade de aprendizado é o capítulo. A unidade de integração é o conjunto compatível de uma parte. Abrir o diário da parte 1 no capítulo 1. No capítulo 2 criar a base Git local, configurar a identidade apenas no repositório, definir exclusões e criar a branch `codex/parte-01` antes da primeira implementação. O capítulo 9 fecha o primeiro conjunto. O capítulo 12 mede uma prática que já está em uso.

| Parte | Capítulos reunidos | Antes de fechar o conjunto, demonstrar |
| --- | --- | --- |
| 1 | 01–09 | Edição concorrente em dois hosts, cliente gerado e primeira imagem |
| 2 | 10–16 | Tarefas isoladas, titular, moderação, duas compras simples e catálogo |
| 3 | 17–24 | Última M, repetição de compra e cancelamento direto |
| 4 | 25–30 | Campanha, número exclusivo, grade e saldo pendente |
| 5 | 31–35 | Arte, capacidade, ordem impressa, parada e refação |
| 6 | 36–40 | Reposição, atendimento, extrato e leitura de custos |
| 7 | 41–44 | Medição, migração, retorno e restauração por jornada |
| 8 | 45–48 | Regressões, equivalência da referência e desafio em cópia separada |

1. **Planejar uma vez.** Abrir uma ficha por parte com objetivo, dependências, ordem, critérios, riscos, base, pessoa revisora e plano de retorno. Em cada capítulo, registrar no mesmo diário o que falhava, como corrigir e como conferir. Commits locais pequenos por comportamento reúnem regra, contrato, tela, testes e documentação aplicáveis. Conservar as revisões dos estados intermediários antes de qualquer squash.
2. **Validar a cada mudança.** Executar o teste discriminante, o controle e as regressões atingidas. Validar o conjunto disponível em cópia limpa antes de enviá-lo. Paralelizar tarefas independentes em ambientes isolados. Não avançar à próxima parte sem confirmar a anterior. Um teste por capítulo não implica push por capítulo.
3. **Agrupar o envio.** Na prática individual, fazer oito revisões locais, sem exigir GitHub ou remotos. Na aplicação desse método em equipe, a meta é um PR por parte compatível, oito se não houver exceções. Concentrar os pushes depois da validação local. Usar um PR em rascunho por conjunto, corrigir no mesmo PR e reunir as provas na descrição. A [CI](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/.github/workflows/ci.yml) também responde a eventos de um PR em rascunho. Contar envios e execuções, além da quantidade de PRs.
4. **Proteger a integração.** No servidor, código entra na `main` somente por PR, com base atual, título, checks exigidos do SHA e origem certos, conversas resolvidas e aprovações aplicáveis. Conferir o SHA integrado depois do squash, o resultado na `main` e as imagens quando aplicável. No exercício local, comparar o diff, simular a decisão e validar o estado aceito em nova pasta. Identificar expressamente quais controles do servidor ficaram sem prova.
5. **Dividir por exceção.** Registrar o motivo se uma prova anterior na `main` for obrigatória, houver autorização distinta, o risco exigir implantação ou reversão independente ou o trabalho for alheio à parte. PRs grandes dificultam a revisão e o retorno parcial. Aceitamos esse custo para reduzir esperas repetidas. A ficha por comportamento e a prova de retorno do conjunto ajudam a localizar regressões.

**Economia sem dispensar verificações.** Desde o primeiro PR, usar a [política do projeto](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/entrega.md#L46). Um diff só de criação ou edição comum de `README.md` da raiz ou `docs/nome.md` simples pode seguir a validação leve com classificação, qualidade documental, agregador e título. Código, escopo misto, exclusão e dúvida pedem o conjunto completo. Diferenciar o classificador de diff da checagem `release`. Código revertido pode sumir do diff final, mas impede reutilizar evidência no modo histórico. Testar os dois com [casos locais](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/scripts/test-ci.bash). Medir jornadas por PR, tempo de espera e de revisão, tentativas, minutos de execução somados e regressões, em cargas comparáveis. Não prometer percentuais a partir da contagem de PRs.

**Depois do squash.** No fluxo de equipe autorizado, verificar se já há registro do SHA integrado. Se faltar, usar um único comentário técnico com SHA completo e execução vinculada. Alterar a descrição reativa a conferência de título no fluxo estudado. Conferir se a lista das execuções do SHA original ficou igual após o comentário. Medir fila inicial, evento do título e soma dos tempos de executores em separado. O relatório de uma execução isolada não representa toda a espera. No livro, simular esse registro sem enviar mensagens ao GitHub.

**Alcance.** Usar o agrupamento desde o início também no trabalho de autoria autorizado. Planejar uma única revisão por parte compatível, sem PR por exercício ou correção de texto. Uma revisão editorial local pode acumular todas as partes até a autorização de envio. Seguir o fluxo do repositório de destino. Um capítulo Markdown pode mudar o programa reconstruído. O filtro de documentação do produto não dispensa testes do acervo. Esta revisão do planejamento é local, sem envio.

## Como a aplicação vai nascer

A apresentação explica quem compra, quem fabrica e por que errar uma única peça importa. A preparação apresenta a bancada só quando for necessária. A primeira decisão do capítulo 1 pode ser resolvida sem computador. A oficina que a acompanha prepara a bancada. No capítulo 2, a primeira função executável valida o nome de uma loja. No capítulo 8, a leitora já edita a vitrine em duas abas. No capítulo 15, compara os recibos da Aurora e da Maré.

Construir por funcionalidade completa. Dentro dela, começar pela decisão de negócio, implementar o comportamento observável, definir a troca pela rede e chegar à interface. Introduzir a persistência ou uma fila quando o próximo problema exigir. Reabrir a mesma funcionalidade ao descobrir o custo de um erro.

```mermaid
flowchart TD
  A["A capitã faz uma pergunta"] --> B["Prever o resultado e escolher um contraexemplo"]
  B --> C["Escrever um teste que detecte o erro"]
  C --> D["Implementar a regra e conferir o que ficou gravado"]
  D --> E["Publicar a mudança no contrato OpenAPI"]
  E --> F["Gerar o cliente e conferir a interface"]
  F --> G["Perder a resposta, repetir e contar efeitos"]
  G --> H["Revisar a decisão, o código e o custo"]
  H --> I["Resolver uma variação sem o roteiro"]
```

As setas mostram a sequência de investigação de uma mudança completa. Em uma refatoração interna, a aula pode comprovar que o contrato permaneceu igual. Os desenhos de execução e de dependências de código serão separados. Cada figura terá uma leitura em texto, com um exemplo percorrido e uma previsão que a leitora possa conferir.

## Sumário de trabalho

| Parte e capítulos | Problema que a leitora resolve ao final |
| --- | --- |
| [1 · A primeira loja](roteiro.md#parte-1) · 01–09 | Editar a Aurora em duas abas, explicar por que o segundo texto ficou pendente e demonstrar que o banco preservou uma única mudança. |
| [2 · Duas lojas, uma plataforma](roteiro.md#parte-2) · 10–16 | Ativar uma confecção, separar permissões e vender a mesma camisa em duas lojas com preços e comprovantes próprios. |
| [3 · Uma compra que resiste à repetição](roteiro.md#parte-3) · 17–24 | Disputar a última M, perder a resposta do pagamento e provar o destino de cada unidade e centavo. |
| [4 · A encomenda do time](roteiro.md#parte-4) · 25–30 | Montar a grade, resolver a disputa pela 10 e defender a decisão de fechar ou devolver. |
| [5 · Da arte ao corte](roteiro.md#parte-5) · 31–35 | Trocar o patrocinador com a produção em andamento e rastrear a peça que precisa ser refeita. |
| [6 · O calção que faltou](roteiro.md#parte-6) · 36–40 | Repor uma peça sem duplicar o envio, preservar a dívida e explicar o saldo da confecção. |
| [7 · A loja depois de uma falha](roteiro.md#parte-7) · 41–44 | Distinguir lentidão de indisponibilidade e demonstrar a recuperação sem repetir venda ou corte. |
| [8 · Aceite e mudança de regra](roteiro.md#parte-8) · 45–48 | Revisar as três áreas, enfrentar uma regressão real e defender uma mudança inédita diante de uma equipe. |

O [roteiro detalhado](roteiro.md) reserva para cada capítulo uma pergunta, uma mudança verificável, uma falha plausível, a recuperação, um exercício e referências exatas do projeto. O [índice das provas](rastreabilidade.md) associa os 39 itens técnicos, os 17 cenários e os 48 registros de decisão ao capítulo principal.

## Quando cada conceito ganha um nome

| Primeira dificuldade | O que ensinar e comparar | Como saber se a ideia foi compreendida |
| --- | --- | --- |
| Um reembolso altera o dinheiro e pode preservar a quantidade | Design orientado ao domínio (DDD), vocabulário comum e limites de contexto. Retomar com objeto de valor, entidade, agregado e invariantes onde a identidade ou a transação exigirem | Dizer quem decide a baixa da peça, quem guarda o dinheiro devido e que regra não cabe em um objeto genérico de pedido |
| A regra de edição precisa rodar sem FastAPI | Clean Architecture. Módulos por contexto, com domínio, aplicação, infraestrutura e apresentação. Comparar uma função direta e o caso de uso com porta e adaptador | Trocar a persistência sem importar SQL no domínio e demonstrar a fronteira com um teste que falha pelo import indevido |
| A edição terminou pela metade | Padrões de banco. Repositório, unidade de trabalho, migração, chave composta, isolamento por linha, leitura específica para relatório, restrição e concorrência otimista | Observar a transação revertida em uma conexão independente e explicar por que uma consulta de relatório pode ter outra forma |
| A mensagem sobrevive ao processo que a criou | Gravação transacional de trabalho pendente, repetição segura e conciliação. Comparar chamada imediata e despacho posterior | Identificar o que já foi gravado no instante da queda e impedir uma segunda captura |
| O contrato evoluiu e a tela ficou para trás | FastAPI, validação, OpenAPI, Orval, TypeScript estrito, TanStack Start, Router e Query. Fluxo por funcionalidade, renderização no servidor, hidratação, chaves de consulta e invalidação | Localizar a quebra no cliente gerado e separar estado da tela, resposta da API e estado persistido |
| Uma animação escondeu a decisão | React, componentes compartilhados, shadcn/ui, Motion, foco, legibilidade, estados vazios, erro, teclado, tela estreita e movimento reduzido | A tarefa pode ser concluída e o resultado reconhecido mesmo sem movimento e com imagens atrasadas |
| Duas implementações parecem corretas | TDD, nomes do domínio, funções pequenas, responsabilidades e refatoração com comportamento preservado. Testes unitários, propriedades, integração, contrato, mutação, navegador e regressão visual | Escolher a prova mais barata que distingue as soluções e mostrar o defeito que um teste mais fraco deixaria passar |
| Um PR passa e a entrega falha | Automação, revisão de código, histórico, CI/CD, migração e recuperação. Comparar tempo de espera com minutos cobrados dos executores | Reconstituir o que entrou na main, qual imagem foi ensaiada e que escrita precisa sobreviver à reversão |

**Mapa do sistema.** A primeira leitura coloca em cena plataforma, comercial, campanhas, criação, pagamento, estoque, produção, expedição e suporte. Na implementação, abrir [os nove módulos](https://github.com/caranguejo-mg/grade-onze/tree/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/src/marketplace/modules), localizar integrações e comparar com as [19 funcionalidades da web](https://github.com/caranguejo-mg/grade-onze/tree/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/src/features). Uma tela pode coordenar leituras de mais de um contexto. A decisão sobre quantas camisas estão devidas continua com a regra que a garante.

## Como será uma aula exigente

**Exemplo para calibrar o capítulo 26 · a camisa 10.** A leitora já sabe montar uma inscrição e consultar as peças. Recebe a proposta de impedir números repetidos. Antes de propor um índice, deve explicar o que o número identifica.

| Entrada no ensaio | Previsão | O que inspecionar depois |
| --- | --- | --- |
| Ana escolhe 010 e Bia escolhe 10 no mesmo elenco exclusivo | A tela normaliza 010 para o inteiro 10. A API recusa texto. Só uma inscrição pode confirmar | Uma atribuição ativa e um conflito na outra inscrição |
| Ana pede azul e branca com a 10 | As duas peças pertencem à mesma inscrição | Duas escolhas de cor em `campaign_members.choices` e uma atribuição em 0025. As duas linhas comerciais virão em 0026 |
| Bia usa a 10 em outra campanha | A primeira campanha não consome o número da segunda | Duas atribuições com campanhas diferentes |
| Ana desiste da gravação antes de confirmar e Bia aguarda | Depois da reversão, Bia pode concluir | Uma atribuição de Bia e nenhuma confirmação de Ana |

1. **Prever.** Desenhar as duas transações antes de dar nome ao índice. Questionar uma consulta seguida de inserção e uma restrição por peça.
2. **Testar primeiro.** Fazer o controle com números diferentes. Usar duas conexões e sincronização explícita para disputar a 10. Guardar o resultado de cada transação, incluindo a que aguardou.
3. **Implementar.** Ir do valor normalizado à inscrição e à [migração de elenco](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/migrations/versions/0025_roster.py). Explicar quais campos delimitam a regra e o que acontece quando uma transação desiste. Repetir a prova em uma terceira conexão.
4. **Chegar à tela.** Seguir a resposta tipada até o formulário. A atleta perdedora conserva tamanho e nome, escolhe outra numeração e confirma. No capítulo seguinte, atrasar o conflito e trocar de campanha.
5. **Revisar.** Escrever um registro de decisão arquitetural (ADR) curto com contexto, alternativas, evidências, consequências e motivo para mudar. Comparar com a [decisão de elenco](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/elenco.md) só após a tentativa.

O roteiro futuro vai distinguir explicação de código, arquivo completo, alteração pontual e trecho ilustrativo. Cada comando terá pasta, terminal, serviço, finalidade, saída relevante, código de retorno e forma de interromper ou recomeçar. Cada trecho importante será percorrido com valores de entrada, chamadas, resultado e consequência observável.

## Dificuldade e avaliação

- **Partes 1 e 2.** Resolver um caso em voz alta. Pedir uma previsão, uma alteração pequena e uma explicação do efeito. A cada ferramenta nova, mostrar primeiro o comando completo.
- **Partes 3 e 4.** Entregar o requisito e uma amostra. Oferecer pistas progressivas depois da tentativa. A leitora escolhe o teste e os dados que distinguem as alternativas.
- **Partes 5 e 6.** Entregar um incidente, uma restrição e um PR para revisar. Pedir uma correção e uma justificativa. Retomar a reserva de estoque como reserva de capacidade e a repetição de compra como repetição de reposição.
- **Partes 7 e 8.** Entregar registros parciais e duas hipóteses plausíveis. Pedir a primeira observação que as separa, a ordem de recuperação e o limite do que foi demonstrado.

Ao fechar cada parte, guardar uma evidência e uma dúvida por competência. A escala começa em explicar com um exemplo, passa a reproduzir com apoio e resolver uma variação sozinha, e termina em diagnosticar e defender uma alternativa. Toda solução comentada vem depois da tentativa, com um erro plausível e critérios para aceitar outra resposta.

**Prova final em duas situações.** Uma liga passa a permitir a mesma numeração em rodadas diferentes e exige que titular e reserva da partida compartilhem a numeração. Primeiro esclarecer se a regra fala de pessoas ou uniformes. Formular exemplos e contraexemplos, proteger compras antigas e defender a menor mudança em um PR de laboratório. Depois, numa escola de música, dois alunos podem reservar o mesmo instrumento em sessões consecutivas, mas duas telas da agenda parecem indicar uma reserva dupla. Distinguir conflito persistido e leitura antiga, decidir qual evidência permite emprestar o instrumento e explicar o que muda quando as sessões se sobrepõem. Entregar um diagrama, uma tabela de exemplos, um teste discriminante e um parecer de revisão. O exercício preserva a aplicação aprovada.

## Bancada, qualidade e trabalho em equipe

**Ambiente da leitora.** Editor, terminal com Bash, Git no host ou na imagem de apoio, Docker com Compose e um navegador para acompanhar as telas. Explicar os requisitos do sistema e o download inicial. Python, Node.js, PostgreSQL, gerenciadores de pacotes, gerador de cliente e ferramentas de qualidade rodam em contêineres. Usar dados fictícios, redes e volumes separados, incluindo uma base exclusiva para testes. Ensinar inspeção, depuração, parada, retomada e os riscos de perder o volume. O percurso principal dispensa serviço pago, publicação remota e credenciais reais.

**Do comando ao atalho.** Mostrar a invocação completa no terminal correto e só depois incorporar uma operação ao `./m` editorial, desde a oficina do capítulo 1. Incluir ajuda, shell e acesso às CLIs. Evoluir o lançador real `./dev` e apresentar `dev.cmd` no Windows. Quando uma operação do produto existir, o atalho editorial poderá delegar a ela. Validar argumentos, erros e caminhos com espaços sem manter duas implementações da mesma rotina. A diferença editorial deve constar do inventário. A plataforma de referência ensaiada no produto é Linux x86-64. Outras plataformas pedem prova própria.

**Como lidar com 1.058 arquivos.** O inventário do Git contém 344 caminhos em `api/`, 599 em `web/` e outros 115 no restante. Há 280 em `web/src/api/generated/`. Antes de redigir cada oficina, vincular cada caminho afetado a um bloco de origem e ao seu estado anterior. Ensinar em texto as regras, decisões, integrações e arquivos de configuração necessários. Gerar o cliente e a árvore de rotas com as ferramentas da versão fixada. Usar recursos próprios para ilustrações, dados e referências visuais. Conferir na reconstrução os nomes, modos e conteúdo relevante. Comparar o resultado com a referência completa e registrar exceções como provas históricas, metadados de entrega e adaptações editoriais. Nenhum pacote com o projeto montado será pré-requisito de uma aula.

| Quando | Conferência prevista |
| --- | --- |
| Ao criar uma regra | Teste específico, falha pelo motivo previsto, implementação mínima, refatoração e repetição. Um banco ausente não demonstra erro de domínio |
| Ao integrar um módulo | Testes de portas, PostgreSQL real em Docker, migração, concorrência quando aplicável e verificação de imports. Conferir também a loja de controle |
| Ao atravessar a rede | Exportar OpenAPI, gerar em pasta temporária, comparar contrato, tipos e comportamento. Usar Vitest, Playwright e inspeção do HTML quando couber |
| Ao revisar a entrega | Exercitar Ruff, mypy e Vite+ com os scripts. Manter a escolha de não usar ESLint. Comparar `./dev fmt`, `./dev lint`, `./dev arch`, `./dev contract-check`, `./dev integration` e `./dev check` com a [receita da versão](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/desenvolvimento.md) |
| Ao integrar na main | Ensinar GitHub Actions, PR obrigatório, revisão, identificação do commit, imagens por digest e verificação pós-integração. Para uma mudança só de README, manter a validação leve. Para diff misto, usar a suíte completa. Na reutilização histórica, examinar também os commits intermediários |
| Ao encerrar a parte | Recuperar a montagem em outra pasta. Na parte 8, separar `./dev acceptance`, restauração, ensaio de compatibilidade e verificações que exigem atestações remotas. A reconstrução local não pode depender do histórico privado, de uma conta externa ou de um envio real |

Resumir as decisões de integração na [ficha da parte](#integracao).

## Identidade e materiais

A linguagem visual vai acompanhar a ação de cada pessoa. Na vitrine, comparar as variantes e identificar de qual loja é a oferta. No painel, perceber se uma mudança foi apenas salva ou publicada. Na central, manter o alvo visível antes de suspender uma loja. Na bancada, reconhecer uma ordem interrompida mesmo no papel. Cobrir as onze rotas do [inventário de interface](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/interface.md), incluindo acesso, recuperação, expedição e repasses.

- Preparar fichas das três devoluções, uma grade por peça, cartões de revisão da arte, extrato comentado e linha do tempo da recuperação. Usar dados e escudos fictícios. Identificar imagens e alternativas em texto.
- Planejar diagramas Mermaid de dependências, sequência, estados e tempo. Descrever a imagem em palavras e separar o que o usuário vê do que foi gravado.
- Comparar os estudos do [DESIGN.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/DESIGN.md) inspirados no CSS Design Awards com as telas do produto. Anotar no README a finalidade da direção de arte e de cada movimento importante. Usar Impeccable como apoio e revisar as tarefas com teclado, zoom, movimento reduzido, 320 px, telas maiores e carregamento lento.
- Propor capa autoral na fase de ilustração. Conferir animal e fundo inéditos no inventário, silhueta em miniatura, cena sem texto ou marca e leitura em repouso. Preservar créditos de componentes e terceiros, inclusive o [aviso da adaptação do botão](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/THIRD_PARTY.md).

## Base técnica e fontes de preparação

A aprovação vale para [`f3c154eccfc90185f6447f68099c81029f7f4c8e`](https://github.com/caranguejo-mg/grade-onze/commit/f3c154eccfc90185f6447f68099c81029f7f4c8e), árvore `42731a154d817442850fddb870ff0080b820bcff`. Fixar o código pelo identificador completo. A aprovação inicial de `aa5aee8` continua como registro histórico. As correções do [PR 37](https://github.com/caranguejo-mg/grade-onze/pull/37) entram na base. O capítulo 47 revisita a falha anterior em uma cópia descartável.

| Conferir antes de redigir | Referência do software aprovado |
| --- | --- |
| Backend | [Imagem Python 3.15.3](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/Dockerfile), [FastAPI 0.168.4, SQLAlchemy 2.1.10 e Alembic 1.20.1](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/pyproject.toml), [trava do uv](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/uv.lock) |
| Persistência | [PostgreSQL 19](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/compose.yaml), 41 arquivos de migração até [0041](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/migrations/versions/0041_movement_identity.py) |
| Integração | [OpenAPI 3.1.0, contrato da aplicação 0.20.1](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/contracts/openapi.json) e [configuração do Orval](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/orval.config.ts) |
| Frontend | [Node 26.15.1](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/Dockerfile), [React 19.3.1, TypeScript 7.1.2, Start 1.170.1, Router 1.171.0, Query 5.108.9, Orval 8.55.0 e Vite+ 1.11.1](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/package.json), [trava do npm](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/package-lock.json) |

Esses valores descrevem os arquivos da revisão. Na redação, registrar o ambiente efetivo, reavaliar suporte, avisos e compatibilidade, inclusive dependências em pré-lançamento como Nitro. Para 2027, prever uma oficina de atualização que compare uma versão por vez e reverta em caso de regressão. Registrar qualquer mudança da referência com decisão e nova versão do plano.

**Leituras gratuitas selecionadas em 23/12/2026.** Os capítulos devem ligar cada afirmação à fonte pertinente, guardar a versão consultada e confrontar a interpretação com um ensaio da edição.

- Para decidir onde termina a regra, usar [Bounded Context](https://martinfowler.com/bliki/BoundedContext.html), [Unit of Work em Python](https://www.cosmicpython.com/book/chapter_06_uow.html) e [Test Driven Development](https://martinfowler.com/bliki/TestDrivenDevelopment.html). Comparar a abordagem dos autores com a transação da loja.
- Para a edição concorrente, consultar [If-Match na RFC 9110](https://www.rfc-editor.org/rfc/rfc9110.html#section-13.1.1), [OpenAPI 3.1.0](https://spec.openapis.org/oas/v3.1.0.html) e [políticas por linha no PostgreSQL](https://www.postgresql.org/docs/19/ddl-rowsecurity.html). Separar semântica da rede, autorização e consistência.
- Para a mudança da API à tela, consultar [clientes do FastAPI](https://fastapi.tiangolo.com/advanced/generate-clients/), [Orval com React Query](https://orval.dev/docs/guides/react-query/) e [chaves de consulta do TanStack Query](https://tanstack.com/query/latest/docs/framework/react/guides/query-keys).
- Para a bancada e os PRs, conferir [inicialização no Compose](https://docs.docker.com/compose/how-tos/startup-order/) e [sintaxe dos workflows do GitHub Actions](https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax). Verificar na prática a diferença entre prontidão da API e prontidão da jornada.

## Como produzir e validar a edição

**Situação atual · A · planejamento local.** O autor aprovou a revisão do software e pediu o planejamento do livro. O título, a divisão e a avaliação são propostas. O software utiliza pagamentos fictícios. O piloto foi uma simulação automatizada. A validação de uso com pessoas, a abertura de vendas e a publicação são decisões separadas.

| Ordem | Próximo trabalho | Evidência para seguir |
| --- | --- | --- |
| 1 | Revisar o título, os pré-requisitos e a progressão do sumário | Decisão do autor sobre o plano e a passagem à escrita |
| 2 | Ensaiar em cópia descartável a entrada na categoria Arquitetura. Adaptar a seleção e os validadores do acervo antes de depender deles | Uma alteração no livro seleciona o laboratório correto. Um defeito na aula falha na etapa certa. Uma edição C# já existente continua selecionada corretamente |
| 3 | Preparar `margem-library/books/architecture/grade-onze/` em `draft`, com `book.json`, `pt-br/Sumário.md`, primeira aula e referência independente em `project/` | Título da ficha e H1 iguais, assinatura Tucanuvem, créditos, aviso de uso de IA, recursos e direitos conferidos. Data de publicação definida na ocasião adequada |
| 4 | Construir e testar cada estado junto da redação. Começar pelas fichas, pelo nome da loja e pela primeira edição concorrente | Reconstrução do zero, teste que falha pelo motivo certo, correção e resultado observado. Atualizar o mapa antes de avançar |
| 5 | Conferir cada parte e repetir a integração das anteriores | Relatório de diferenças, demonstração da leitora, erros e repetições preservados. Registrar desvios do planejamento em uma nova versão |
| 6 | Reconstruir a obra completa em duas rodadas independentes de três agentes estudantes | Cada estudante percorre a obra inteira só com as páginas, editor, Bash e Docker Compose em pasta vazia, sem anexos. Comparar entregas e corrigir lacunas. Três novos agentes confirmam a revisão sem acesso à solução ou ao histórico da primeira rodada |
| 7 | Revisar didática, direitos, anexos, capa e prévia local nos dois temas e no celular. Entregar ao autor para avaliação | Parecer de reconstrução, navegação e limites verificados. Manter a edição privada até a decisão sobre entrega |

**Dependência encontrada no acervo.** Na conferência, o leitor `77e6885` já reconhece `architecture` em `src/library/model.ts`. O acervo `ba6c601` aponta o leitor `f5b809f` no workflow. A seleção de laboratórios, `.github/validar-livro.sh` e o percurso de `.github/editorial.mjs` usam `books/csharp`. Incluir a outra categoria nos testes de seleção, montagem, direitos, capa e validação editorial conforme a inspeção de cada ferramenta. Conferir a revisão fixada e o leitor de trabalho separadamente. Um catálogo visível por si só não prova que o laboratório foi executado.

**Próxima decisão sugerida.** Avaliar o livro único e o nível de autonomia desejado no final. Se o percurso estiver aprovado, a primeira amostra reunirá as fichas de negócio e a bancada mínima. A prioridade será verificar se a leitora entende a situação, prevê um resultado e consegue produzir uma mudança antes de enfrentar a integração completa.

**Versionamento.** O planejamento de engenharia registra esta transição na v023. Este plano editorial começa na v004. Cada alteração lógica do plano, do roteiro ou do mapa terá uma cópia integral com número novo e motivo próprio. Restaurar uma versão cria outra entrada e preserva as anteriores.
