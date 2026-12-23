# Marketplace de uniformes de futebol

**Plano de produto e engenharia · 23 de dezembro de 2026 · Horizonte de manutenção até o fim de 2027**

**Etapa 3 de 4 · Grade Onze aprovado em f3c154e · Planejamento do livro**

Faltam três semanas para a estreia. Duas jogadoras escolheram a camisa 10, o patrocinador mudou o logotipo e a goleira precisa de camisa G e calção M. A capitã já pagou a própria parte. A confecção pode começar a cortar o tecido? Quanto custa errar essa resposta?

A proposta é vender uniformes em lojas independentes reunidas num marketplace. Uma compra avulsa pode sair do estoque. Uma compra coletiva transforma inscrições, escolhas por peça, pagamentos e aprovações em uma ordem que a fábrica consegue executar e o time consegue conferir. **O principal diferencial a testar é reduzir os erros entre a lista da capitã e as peças entregues.**

| Já escolhido | Recomendação para aprovar | Depende de validação |
| --- | --- | --- |
| Futebol, referência multi-tenant, loja pública, administração completa, TanStack Start, React, TypeScript, TanStack Query, Vite+, Python e FastAPI | Brasil como mercado inicial, confecção como loja, time como grupo comprador, um vendedor por checkout, campanhas de adultos, monólito modular e PostgreSQL | Demanda, tarifa, intermediador, termos comerciais, carga, operação, orçamento e piloto |
| Desenvolver sem assinatura obrigatória. Criar todos os recursos visuais originais na etapa do projeto | Começar com duas lojas fictícias e levar cada fluxo até o pós-venda e a recuperação de falhas | Custos reais de vender, receber, entregar, manter e atender. A versão comercial precisará de evidências |
| Integração por OpenAPI, Docker, GitHub Actions, repositório público e `main` somente por PR | Orval, scripts curtos e publicação de imagens de produção por digest | Responsáveis por revisão, nome disponível e destino de implantação |
| Clean Architecture e módulos na API. Frontend por funcionalidade, shadcn/ui, Motion e revisão com Impeccable | Módulos por contexto de negócio e identidade visual inspirada no CSS Design Awards em todo o produto | Fronteiras a validar com exemplos e direção de arte a conferir na vitrine e nos dois painéis |

**Para avaliar primeiro**, leia [o caso das 24 camisas](#vinte-e-quatro-camisas), [as entregas](#entregas) e [as decisões pendentes](#aprovação). Para a revisão técnica, comece pelo [modelo de domínio](#domínio) e acompanhe [a disputa pela 10](#dados-e-concorrência).

| Produto | Engenharia | Aprendizado e validação |
| --- | --- | --- |
| [Referência estudada](#referência) | [Domínio](#domínio) | [TDD e testes](#tdd-e-testes) |
| [Pessoas e telas](#produto) | [Arquitetura](#arquitetura) | [Decisões e documentos](#documentação) |
| [Venda e campanha](#jornadas) | [Dados e concorrência](#dados-e-concorrência) | [Sequência de prática](#aprendizado) |
| [Recursos visuais](#identidade-visual) | [Pagamentos](#pagamentos) | [Leituras gratuitas](#leituras-gratuitas) |
| [Custos](#custos) | [FastAPI e React](#fastapi-e-react) | [Aceite comercial](#aceite) |
| [Pesquisa de mercado](#mercado) | [Ferramentas e versões](#ferramentas-e-versões) | [Piloto](#piloto) |
| [Concorrentes](#concorrentes) | [Segurança e operação](#segurança-e-operação) | [Aprovação](#aprovação) |
| [Caso das 24 camisas](#vinte-e-quatro-camisas) | [Entregas](#entregas) | [Desafio de transferência](#do-exemplo-acompanhado-à-mudança-independente) |

**Revisão de engenharia** · [Backend e integridade](#revisão-técnica-do-backend) · [Frontend e experiência](#revisão-técnica-do-frontend) · [Infraestrutura e entrega](#revisão-técnica-da-infraestrutura)

**Planejamento consolidado · v023 · 23/12/2026.** A [matriz de execução por entrega](#critérios-de-execução-por-entrega) reúne os 20 critérios, as oito decisões e os onze testes. As revisões seguintes refinam os critérios existentes. A construção seguiu as oito entregas do plano aprovado. A v018 inclui a [economia de minutos do GitHub Actions](#economia-de-minutos-no-github-actions) na etapa 01.6. A v019 incorpora a [otimização da execução e da validação](#otimização-da-execução-e-da-validação) sem mudar as oito entregas. A v020 reduz o número de PRs agrupando jornadas compatíveis na mesma etapa. A v021 substitui o piloto humano desta entrega pela [simulação com agentes](#piloto). A v022 registra a [auditoria do projeto aprovado](#auditoria-antes-do-livro). A v023 registra a [aprovação após as correções](#aprovação) e abre o planejamento editorial. O diário do produto registra os testes de cada entrega.

**Histórico local.** Ao lado do arquivo de trabalho, `versoes/README.md` identifica cada alteração e a cópia integral correspondente. Registrar cada mudança do planejamento em uma versão própria. Para voltar atrás, guardar o texto recuperado em uma nova versão e preservar as posteriores à escolhida.

| Momento da decisão | Risco prioritário | Resultado que a equipe precisa demonstrar |
| --- | --- | --- |
| Primeiro PR | Uma loja recebe dados de outra ou uma gravação falha depois de a API indicar sucesso | [Transação e isolamento](#limites-de-uma-requisição) comprovados com duas lojas, troca de sessão e falha de commit |
| Primeira tela privada | Uma atualização silenciosa apaga a edição de outra pessoa | [Contrato de erros e cabeçalhos](#o-contrato-também-inclui-erros-e-cabeçalhos) preserva a revisão lida e o rascunho em conflito |
| Primeira imagem de entrega | Publicar algo diferente do que passou nos testes | O [fluxo de entrega](#continuidade-entre-os-jobs-do-github-actions) recusa o arquivo divergente e promove a imagem verificada |
| Antes de receber pagamentos | Cobrança repetida ou dois cancelamentos da mesma peça | Duas abas recuperam [a mesma tentativa ativa](#b1-uma-tentativa-ativa-por-saldo-do-pedido). A cliente consegue [retomar sem o protocolo](#f2-retomar-a-compra-sem-ter-recebido-o-protocolo) e a loja só pode [cancelar cada unidade elegível uma vez](#d1-cancelar-apenas-a-quantidade-ainda-disponível-na-linha) |
| Antes de liberar produção física | A bancada inicia o corte com uma autorização já suspensa ou duplicada | A [liberação](#a-transação-mais-importante) vincula o aceite conferido, a grade ajustada e a capacidade disponível a uma única ordem original. A bancada [revalida o início do corte](#d3-suspensão-e-início-do-corte-na-mesma-ordem) |
| Antes do piloto comercial | Concluir que uma cópia salva garante a continuidade da loja | [Restauração](#como-provar-que-a-loja-consegue-voltar-a-vender) de banco e arquivos demonstrada em ambiente isolado, com saldos conciliados, [acessos revalidados](#d7-preservar-uma-troca-de-credencial-ou-de-canal-de-recuperação), [peças conferidas](#d8-conferir-o-trabalho-físico-durante-a-janela-perdida), instalação anterior isolada e tempos registrados |

**Para revisar a estrutura e a identidade**, veja [os módulos e as funcionalidades](#módulos-da-api-e-funcionalidades-do-frontend), [a direção de arte de todas as telas](#direção-de-arte-para-o-produto-inteiro) e [o texto para o futuro README](#texto-proposto-para-o-readme-do-produto).

**Para revisar o fluxo de equipe**, siga [a ordem de construção](#sequência-obrigatória-da-primeira-entrega), [o contrato OpenAPI e TanStack](#openapi-e-tanstack), [o ambiente Docker](#docker-do-desenvolvimento-à-produção), [as convenções do time](#trabalho-em-equipe) e [as regras do GitHub Actions](#github-actions-e-proteção-da-main).

## Referência

Leitura estática de [code-with-antonio/next15-multitenant-ecommerce](https://github.com/code-with-antonio/next15-multitenant-ecommerce), branch master, revisão a9dfd37 de 23/04/2025. Os links abaixo abrem os arquivos na revisão consultada.

| Área | No repositório de referência | Na versão para futebol |
| --- | --- | --- |
| Plataforma | [Next.js 15, React e TypeScript](https://github.com/code-with-antonio/next15-multitenant-ecommerce/blob/a9dfd377cb2526070d19b78ef4db5cb118afa4c6/package.json). A [configuração](https://github.com/code-with-antonio/next15-multitenant-ecommerce/blob/a9dfd377cb2526070d19b78ef4db5cb118afa4c6/src/payload.config.ts) reúne Payload CMS, MongoDB, recursos multi-tenant e Vercel Blob. | Interface própria em React e TypeScript. Python e FastAPI no servidor. Preservar os fluxos com decisões técnicas independentes. |
| Lojas e catálogo | [Rotas e subdomínios](https://github.com/code-with-antonio/next15-multitenant-ecommerce/blob/a9dfd377cb2526070d19b78ef4db5cb118afa4c6/src/lib/utils.ts), [busca e filtros](https://github.com/code-with-antonio/next15-multitenant-ecommerce/blob/a9dfd377cb2526070d19b78ef4db5cb118afa4c6/src/modules/products/server/procedures.ts), fotos, categorias e [avaliações](https://github.com/code-with-antonio/next15-multitenant-ecommerce/blob/a9dfd377cb2526070d19b78ef4db5cb118afa4c6/src/modules/reviews/server/procedures.ts). O catálogo geral e a vitrine da loja têm papéis diferentes. | Manter a descoberta entre lojas. Adicionar guias de medida, kits, variantes, disponibilidade e campanhas privadas. |
| Conta | O [cadastro](https://github.com/code-with-antonio/next15-multitenant-ecommerce/blob/a9dfd377cb2526070d19b78ef4db5cb118afa4c6/src/modules/auth/server/procedures.ts) cria uma conta conectada na Stripe e uma loja associada ao usuário. | Permitir comprar sem abrir loja. Separar ingresso de vendedores, equipe, capitão e atleta. |
| Compra | [Carrinho por loja](https://github.com/code-with-antonio/next15-multitenant-ecommerce/blob/a9dfd377cb2526070d19b78ef4db5cb118afa4c6/src/modules/checkout/store/use-cart-store.ts). O [checkout](https://github.com/code-with-antonio/next15-multitenant-ecommerce/blob/a9dfd377cb2526070d19b78ef4db5cb118afa4c6/src/modules/checkout/server/procedures.ts) usa USD e uma unidade por produto. A [comissão](https://github.com/code-with-antonio/next15-multitenant-ecommerce/blob/a9dfd377cb2526070d19b78ef4db5cb118afa4c6/src/constants.ts) está fixada em 10%. | Carrinho por vendedor em reais, quantidades e personalizações. Comissão informada, registrada na compra e conciliada nos estornos. |
| Pós-compra | O [retorno da Stripe](https://github.com/code-with-antonio/next15-multitenant-ecommerce/blob/a9dfd377cb2526070d19b78ef4db5cb118afa4c6/src/app/%28app%29/api/stripe/webhooks/route.ts) cria [registros por item](https://github.com/code-with-antonio/next15-multitenant-ecommerce/blob/a9dfd377cb2526070d19b78ef4db5cb118afa4c6/src/collections/Orders.ts). A [biblioteca](https://github.com/code-with-antonio/next15-multitenant-ecommerce/blob/a9dfd377cb2526070d19b78ef4db5cb118afa4c6/src/modules/library/server/procedures.ts) exibe conteúdo do [produto digital](https://github.com/code-with-antonio/next15-multitenant-ecommerce/blob/a9dfd377cb2526070d19b78ef4db5cb118afa4c6/src/collections/Products.ts) após a compra. | Um pedido com linhas por peça. A área Minhas compras reúne provas de arte, entregas, ocorrências, reembolsos e avaliações. |
| Administração | O [painel do Payload](https://github.com/code-with-antonio/next15-multitenant-ecommerce/blob/a9dfd377cb2526070d19b78ef4db5cb118afa4c6/src/payload.config.ts) usa as coleções e permissões da aplicação. Não identifiquei uma suíte de testes nem um comando de teste no manifesto. | Painéis próprios de vendedor e operador. Validar tarefas, concorrência, restauração e isolamento entre lojas. |

> **Escopo e direitos**
>
> O clone foi estudado sem instalação ou execução. Não localizei licença de reutilização no repositório. Segundo o [GitHub](https://docs.github.com/pt/repositories/managing-your-repositorys-settings-and-features/customizing-your-repository/licensing-a-repository), a publicação do código por si só não concede esses direitos. Proponho criar código, identidade e recursos próprios, com crédito à referência. Reutilização direta dependeria de autorização.

## Produto

Cada confecção tem um espaço isolado na plataforma, chamado tenant. Um time é um grupo comprador dentro dessa empresa. Uma pessoa pode comprar em duas lojas sem expor uma compra à outra.

### Loja pública e área de quem compra

**Descoberta.** Vitrine geral e loja por subdomínio, coleções, busca, filtros, página do produto, fotos, disponibilidade, avaliações, preço e dados do fornecedor. Celular, teclado e leitor de tela.

**Compra.** Camisa, calção e meião com medidas próprias. Carrinho por loja, cupom, prazo, frete ou retirada, revisão, pagamento e confirmação. Histórico, rastreio, troca, devolução, reembolso e atendimento. Mesmo com a loja suspensa, a titular precisa de um [canal autenticado de pós-venda](#b4-atendimento-durante-a-suspensão-de-uma-loja).

**Pedido coletivo.** O organizador recebe a proposta, compartilha o convite, acompanha pendências e aprova a arte e a distribuição de tamanhos. Cada participante escolhe a própria peça e vê apenas o que lhe cabe.

### Administração da confecção

**Proprietário e comercial.** Configurar loja, equipe e permissões. Publicar catálogo e variações, gerir promoções, pedidos, orçamentos e campanhas. Personalizar kits de linha, de goleiro e da torcida.

**Criação e produção.** Receber e revisar arquivos, publicar provas de arte, fechar a grade, reservar materiais e agenda, emitir a ordem, apontar etapas, controlar qualidade, perdas, retrabalho e expedição por peça.

**Financeiro e suporte.** Conferir recebimentos, taxas e reembolsos. Tratar atrasos, entregas parciais e reclamações. Exportar dados para contabilidade e consultar vendas, atrasos, margem estimada e motivos de refação.

### Administração da plataforma

**Operação.** Validar vendedores, gerir subdomínios e comissões. Moderar catálogo e avaliações. Tratar contestações, falhas e suporte. Registrar acessos excepcionais, exportação, recuperação, suspensão e saída de uma loja.

> **Limite proposto**
>
> O comprador pode visitar várias lojas. Cada pagamento fecha o carrinho de um único vendedor e registra a comissão da plataforma. Um carrinho com liquidação entre vários vendedores exigiria [outra decisão sobre repasses](https://docs.stripe.com/connect/charges).

```mermaid
flowchart TB
    P["Atleta ou torcedora"] --> V["Vitrine geral e lojas"]
    C["Capitã"] --> G["Campanha privada"]
    V --> D["Venda de pronta entrega"]
    G --> E["Escolhas por atleta"]
    P --> E
    D --> F["Checkout da loja"]
    E --> F
    F --> B["Financeiro e conciliação"]
    B -->|Avulsa| S["Separação de estoque"]
    B -->|Coletiva| L["Conferência do lote"]
    L -->|Aprovações e reservas| O["Produção por peça"]
    S --> X["Entrega e pós-venda"]
    O --> X
```

**Experiência esperada.** A atleta resolve o próprio pedido pelo celular. A capitã enxerga quem precisa agir e a razão de cada bloqueio. A costureira recebe uma lista estável de peças, com uma referência legível mesmo impressa. A equipe de suporte explica a origem de um valor ou de uma mudança de arte sem consultar conversas privadas.

### Limites de acesso que a interface precisa respeitar

| Perfil | Pode fazer | Precisa de outra autorização |
| --- | --- | --- |
| Compradora ou atleta | Acompanhar as próprias peças e baixar os próprios comprovantes | Consultar dados de outra participante |
| Capitã | Convidar, conferir a grade e aprovar a prova se tiver delegação | Acessar endereços particulares, comprovantes ou detalhes financeiros de colegas |
| Criação | Publicar nova prova e responder às observações | Aceitar a própria revisão em nome do time |
| Produção | Ver personalizações liberadas e registrar o resultado da conferência | Alterar a oferta, o arquivo aprovado ou a cobrança |
| Financeiro da loja | Conciliar recebimentos e iniciar ajustes permitidos pela política da loja | Alterar o histórico de produção ou aprovar operações além do seu limite |
| Operação da plataforma | Moderar dados públicos e tratar alertas de funcionamento | Inspecionar artes ou compras privadas sem um caso de suporte autorizado |

O desenho das permissões precisa prever cadastro, entrada, recuperação de acesso, encerramento de sessão, convites revogáveis, troca de função e transferência de responsabilidade. A consulta de cada tela deve retornar apenas os campos necessários à tarefa. Em caso de múltiplos papéis, mostrar claramente qual loja está ativa e exigir confirmação para ações de maior impacto.

## Jornadas

O mesmo produto tem dois caminhos de compra. A diferença aparece antes do pagamento e precisa continuar visível no atendimento e na entrega.

### Venda imediata

A cliente compra uma camisa pronta tamanho M. A loja reserva a unidade por um prazo informado, confirma o pagamento e encaminha o pedido para separação. Se a reserva expirar e o dinheiro chegar depois, a equipe verifica a disponibilidade e oferece uma solução antes de prometer o envio.

### Campanha de uniformes

| Momento | Responsável e decisão | Evidência que deve permanecer |
| --- | --- | --- |
| 01  Proposta | A confecção fixa modelo, grupos de cor e arte, mínimo, preço, prazo e política de insucesso. | Versão da proposta aceita, validade, condições de pagamento e quem pode aprovar alterações. |
| 02  Convite | O capitão abre a campanha. Cada atleta escolhe nome, número, função e tamanho de cada peça. | Participações individuais, dados pendentes e regras de privacidade do grupo. |
| 03  Pagamento | Cada pessoa paga à loja. O financeiro distingue valores pendentes, confirmados, devolvidos e contestados. | Um recebimento conciliado por transação. A repetição do aviso não soma mais uma peça. |
| 04  Conferência | O organizador confere a grade, ou seja, quantas peças há em cada tamanho. A criação publica a arte final. | Aceite associado à versão exata da arte e da grade, com responsável e data. |
| 05  Liberação | A produção confirma matéria-prima e vaga no calendário. A loja verifica mínimo por grupo e pendências. | Ordem vinculada ao que foi aprovado e ao material reservado. Uma cópia segue para a bancada. |
| 06  Entrega | A expedição confere peça por peça. A loja resolve defeitos, trocas e [reposições](https://www.originaluniformes.com.br/termos). | Histórico da peça, entrega individual ou em lote e destino de cada ajuste financeiro. |

> **Política inicial para validar**
>
> Começar com preço fixo anunciado e um pagador por compra. A campanha declara o que acontece se faltar quantidade. Pagamento da empresa pelo time inteiro e faixas de desconto podem entrar após validar o primeiro fluxo.

## Vinte e quatro camisas

Cenário hipotético. Um time encomendou 15 camisas de jogo azuis e 9 de treino brancas. Todas foram pagas. A loja exige pelo menos 10 por cor e arte e o time quer receber o conjunto completo.

A soma de 24 supera 20. Ainda assim, o grupo branco falha. Como o time contratou uma entrega conjunta, liberar só o azul viola o acordo. Outra loja poderia permitir produção parcial se isso tivesse sido aceito antes da compra.

### O que muda quando chega mais uma camisa branca

- **A quantidade passa a atender.** Confirmar a compra da peça adicional dentro do prazo e vinculá-la à inscrição correta. O lote agora contém 15 azuis e 10 brancas.
- **A arte continua pendente.** O capitão aprovou a versão 2. O designer publicou a 3 para corrigir o patrocinador. O aceite anterior não autoriza a impressão da nova versão. A grade atualizada também precisa ser conferida.
- **A capacidade precisa ser revista.** Se havia material e tempo para apenas 24, o novo pedido exige mais uma vaga ou uma renegociação. Uma data diferente não pode ser imposta silenciosamente.
- **Depois do corte, a decisão muda.** Se uma peça apresentar defeito, a equipe registra uma reposição vinculada à original, preserva o lote aprovado e trata o custo sem gerar nova cobrança automática.

**Uma exceção que vale testar.** Em uma oferta de dez kits com um goleiro, a camisa de outra cor pode fazer parte do próprio kit. Aplicar o mínimo de dez a cada cor também nesse contrato impediria uma compra válida. A [composição comercializada](https://www.energiaesportes.com.br/futebol/vestuario/kit-camisa-calcao-meiao/kit-c-10-uniformes-camisa-calcao-meiao-personalizado-dero-sports) deve orientar a conferência.

> **Se o prazo terminar com nove brancas**
>
> Para este cenário, cancelar o conjunto e acompanhar cada devolução de valor até a confirmação. Outra condição exige decisão expressa e análise dos direitos aplicáveis. Conferir se cada devolução chegou ao destino.

```mermaid
flowchart TD
    A["15 azuis e 9 brancas pagas"] --> B{"Mínimo por grupo?"}
    B -->|Falta uma| C{"Prazo aberto?"}
    C -->|Sim| D["Aguardar uma branca"]
    C -->|Acabou| E["Conciliar e devolver"]
    D -->|Chegou outra paga| B
    B -->|Sim| F{"Arte e grade<br/>aprovadas?"}
    F -->|Não| G["Renovar aceite"]
    G --> F
    F -->|Sim| H{"Cabem 25<br/>na agenda e<br/>no estoque?"}
    H -->|Não| I["Renegociar"]
    H -->|Sim| J["Revalidar e emitir<br/>a ordem"]
```

A regra completa também considera o horário do pagamento, o estado da loja, cancelamentos e o acordo de entrega conjunta. O desenho destaca o caminho que muda quando chega a 25ª peça.

### B2. Qual camisa saiu da encomenda?

Ao entrar a décima branca, o lote chega a 15 azuis e 10 brancas. Uma das compras inclui uma azul e uma branca a R$ 100 cada. Antes do corte, a loja devolve R$ 100. O grupo precisa de dez por cor e arte, com uma única arte em cada cor. Comparar três versões independentes dessa história.

| Motivo dos R$ 100 devolvidos | Azuis a fabricar | Brancas a fabricar | Líquido da compra | Mínimo da campanha |
| --- | ---: | ---: | ---: | --- |
| Cancelamento da azul | 14 | 10 | R$ 100 | Atendido |
| Cancelamento da branca | 15 | 9 | R$ 100 | Bloqueado |
| Abatimento acordado sem retirar peças | 15 | 10 | R$ 100 | Atendido |

**Na venda direta, entrega 03.** A equipe comercial identifica o motivo, as linhas do pedido e as quantidades canceladas. O financeiro liga o ajuste ao pedido, ao movimento e às linhas afetadas. Um abatimento pode devolver valor com zero peças canceladas. Manter separadas a decisão comercial e a confirmação financeira para que o aviso do provedor não cancele outra peça.

**Na campanha, entrega 04.** Aplicar cada alteração da obrigação de fabricar uma vez, recalcular o mínimo, rever as reservas e avançar a revisão da grade se a composição mudar. Exigir nova conferência da grade alterada. Se o valor estiver pendente, manter a trava financeira cabível. Passar no mínimo ainda exige aceite, saldo conciliado, material e capacidade para liberar o lote na entrega 05.

**Prova.** Começar com os três exemplos em um teste de domínio parametrizado. Repetir cada ajuste e seu aviso na integração. Só o cancelamento da branca derruba o mínimo. Depois do início do corte, aplicar a [decisão da bancada](#b7-uma-ordem-impressa-pode-perder-a-validade) e preservar a ordem original.

#### D1. Cancelar apenas a quantidade ainda disponível na linha

Na entrega 03, dois atendentes abrem solicitações diferentes para a mesma branca de R$ 100. Os dois estornos juntos caberiam nos R$ 200 da compra. O segundo cancelamento precisa falhar porque resta apenas a azul.

- **Comercial** verifica na gravação quantas unidades da linha ainda podem ser canceladas. **Financeiro** compromete o direito de devolução correspondente e reserva o valor, observando os ajustes anteriores. Fazer as duas alterações na mesma unidade de trabalho. Se uma falhar, nenhuma delas fica gravada.
- Registrar a tarefa de devolução na mesma transação e chamar o provedor após o commit. Se a devolução falhar, tratar a pendência vinculada ao cancelamento original. A falha financeira não recoloca a peça na encomenda. Um abatimento sem cancelamento segue a regra de valor e a [identidade do ajuste](#d4-retomar-a-devolução-sem-o-primeiro-protocolo).
- Na entrega 04, propagar a mudança de quantidade à grade uma vez. Cancelar a mesma branca em duas solicitações deixa **15 azuis e 9 brancas**, com uma única unidade retirada e o mínimo bloqueado.

**Prova de concorrência.** Usar duas conexões reais, chaves distintas e uma barreira após a leitura. Condicionar a gravação ao saldo e à quantidade ainda disponíveis, com [coordenação das gravações no PostgreSQL](https://www.postgresql.org/docs/19/explicit-locking.html). Repetir com a ordem dos atendentes invertida.

| Solicitações sobre a compra de R$ 200 | Peças canceladas | Valor comprometido para devolução |
| --- | --- | ---: |
| As duas disputam a única branca | Uma branca. A azul permanece no pedido | R$ 100 |
| Uma cancela a branca e outra a azul | Uma de cada cor | R$ 200 |

**Exercício antes da integração.** Enumerar as seis ordens possíveis de duas leituras e duas gravações, mantendo cada leitura antes da respectiva gravação. Na disputa pela branca, conferir só o saldo do pedido permite duplicação nas seis. Confiar na quantidade lida permite o erro nas quatro em que os dois leem antes de qualquer gravação. A condição sobre o estado vigente deve proteger as seis. O exercício modela a regra. O teste no banco deve confirmar a transação.

**Se o provedor recusar a devolução.** Em uma compra de R$ 100, cancelar a peça de R$ 70. A tentativa falhou, mas a loja ainda deve R$ 70. O valor disponível para outros ajustes continua em R$ 30. Em ensaios separados, recusar um abatimento independente de R$ 40 e aceitar um de R$ 30. Retomar a devolução original pelo mesmo direito, com nova tentativa só depois da falha comprovada. Na confirmação, substituir o compromisso pelo movimento definitivo sem descontar o valor duas vezes. Se o resultado permanecer incerto, conciliar antes de repetir.

## Domínio

Cada área decide algo diferente. O valor de DDD está em dar nome às decisões e esclarecer quem tem autoridade para tomá-las. As fronteiras abaixo são hipóteses para confirmar com as equipes.

| Área | Pergunta que ela resolve | O que está fora da sua autoridade |
| --- | --- | --- |
| Comercial | Qual oferta a pessoa aceitou? Qual o preço da reposição? | Trocar o preço de uma compra já fechada ao editar o catálogo. |
| Campanhas | Quem pode entrar? Os grupos atingiram o mínimo antes do corte? | Declarar um pagamento recebido ou escolher outra arte. |
| Arte e aprovação | Qual versão foi aprovada por quem podia decidir? | Confundir o envio de um arquivo com aceitação do cliente. |
| Financeiro | Quanto entrou de fato? Quanto ainda deve ser devolvido? | Autorizar a fabricação só porque houve pagamento. |
| Estoque e agenda | Quais materiais e horários ainda estão livres? | Usar a mesma disponibilidade em duas promessas incompatíveis. |
| Produção | Quais peças foram liberadas, cortadas, aprovadas ou refeitas? | Apagar a versão fabricada ao receber uma correção. |
| Expedição e suporte | O que foi entregue? O que ficou pendente e como resolver? | Encerrar o pedido completo após entregar uma parte. |
| Plataforma | Qual loja está ativa e quem pode acessar cada recurso? | Expor arquivos, compras ou saldos de uma loja a outra. |

Uma mudança de vocabulário pode indicar uma fronteira de modelagem. O conceito de pedido tem sentidos diferentes para a venda, a produção e o financeiro. Veja [Bounded Context, de Martin Fowler](https://martinfowler.com/bliki/BoundedContext.html).

### Onde aprofundar DDD

O núcleo do negócio é coordenar a encomenda coletiva até uma liberação rastreável. Catalogar cores e cadastrar endereços podem continuar simples. Vamos investir na [linguagem comum e nos contextos delimitados de Eric Evans](https://www.domainlanguage.com/wp-content/uploads/2016/05/DDD_Reference_2015-03.pdf) onde uma palavra muda de sentido ou uma decisão custa dinheiro. A divisão segue [análise de domínio](https://learn.microsoft.com/pt-br/azure/architecture/microservices/model/domain-analysis) e [modelagem tática](https://learn.microsoft.com/pt-br/azure/architecture/microservices/model/tactical-domain-driven-design), com os módulos no mesmo programa.

| Palavra usada na conversa | Significado acordado | Erro que o modelo deve impedir |
| --- | --- | --- |
| Elenco | Participantes de uma escalação dentro de uma campanha | Confundir duas camisas de uma jogadora com duas pessoas |
| Grade | Quantidades por peça, tamanho, função e variante em uma revisão | Inferir que o calção é M porque a camisa é M |
| Grupo de fabricação | Conjunto contado pela política contratada de mínimo | Somar dois grupos incompatíveis ou exigir dez goleiras |
| Prova | Revisão da arte apresentada à pessoa autorizada | Tratar upload como aceite |
| Corte | Marco físico de início de fabricação. O prazo de adesão é outro instante | Reescrever a ordem de uma peça já cortada |
| Repasse | Movimento do valor devido à loja após ajustes | Confundir confirmação da compra com crédito já recebido pelo lojista |

### Agregados e contratos entre áreas

Um agregado protege regras que precisam permanecer verdadeiras a cada gravação. O modelo é uma proposta a testar com exemplos de lojas diferentes. [Modelagem em Python](https://www.cosmicpython.com/book/chapter_01_domain_model.html) e [limites de consistência](https://www.cosmicpython.com/book/chapter_07_aggregate.html) orientam a escolha.

| Raiz ou registro | Comando e restrição local | Resultado compartilhado |
| --- | --- | --- |
| Proposta comercial | Aceitar oferta dentro da validade, congelando preço, composição e política | Versão aceita pela campanha |
| Campanha | Abrir e encerrar adesões dentro da janela. Registrar revisões do conjunto | Identificador e revisão da grade para conferência |
| Inscrição e atribuição de número | Registrar escolhas de uma pessoa. Vincular o número ao elenco quando exclusivo | Linhas de peça referenciam a inscrição e a atribuição |
| Prova de arte | Aprovar a versão exibida e registrar autor, escopo e instante | Revisão aprovada que a ordem precisará citar |
| Pedido do comprador | Fechar itens de um vendedor, preservando valores e destino acordados, personalização e quantidade cancelável por linha | Identificador para cobrança e atendimento |
| Cobrança | Registrar recebimentos e devoluções, respeitando o saldo e o direito de devolução de cada ajuste | Movimentos conciliáveis e saldo da compra |
| Reserva | Comprometer quantidade ou capacidade por intervalo, com vencimento | Reserva confirmada, consumida, expirada ou liberada |
| Ordem de produção | Impor uma ordem original por lote estável, com revisão aceita, início autorizado e identidade de cada peça | Lote conferível e refações vinculadas |

A confecção publica uma proposta. Campanhas consome uma cópia versionada. Comercial e financeiro trocam identificadores e valores fixados, sem alterar as respectivas tabelas por fora. O adaptador de pagamento traduz os estados do fornecedor para o vocabulário interno. A produção recebe uma cópia estável dos dados necessários, sem acesso aos meios de pagamento. Cada módulo publica somente operações e fatos com consumidores identificados.

```mermaid
stateDiagram-v2
    state "Conferência" as Conferencia
    state "Em ajuste" as EmAjuste
    state "Compensação" as Compensacao
    state "Concluída" as Concluida
    [*] --> Rascunho
    Rascunho --> Aberta: proposta aceita
    Aberta --> Conferencia: encerrar adesões
    Conferencia --> Conferencia: renovar aceite
    Conferencia --> EmAjuste: capacidade insuficiente
    EmAjuste --> Conferencia: novo acordo registrado
    Conferencia --> Compensacao: mínimo inviável após conciliação
    EmAjuste --> Compensacao: cancelamento acordado
    Compensacao --> Cancelada: devoluções resolvidas
    Conferencia --> Liberada: todas as condições satisfeitas
    Liberada --> Compensacao: cancelamento conjunto antes do corte
    Liberada --> Concluida: peças e pendências resolvidas
    Cancelada --> [*]
    Concluida --> [*]
```

Este é o ciclo da campanha. A cobrança pode estar em contestação e uma peça pode estar em retrabalho sem inventar um estado de campanha para cada combinação. Um problema posterior à conclusão abre um caso de suporte ligado à compra. O histórico continua íntegro.


## Arquitetura

**Recomendo começar com um monólito modular em Python.** A API e o processo de tarefas usam a mesma versão dos módulos e o mesmo PostgreSQL. Podem ser executados e dimensionados separadamente. Isso permite fechar um lote em uma transação local, depurar um pedido inteiro e operar com poucos serviços. O custo é disciplinar os limites dos módulos e coordenar as implantações. [Monolith First](https://martinfowler.com/bliki/MonolithFirst.html) apresenta a motivação e as ressalvas.

```mermaid
flowchart TB
    UI["TanStack Start e React<br/>lojas e painéis"] -->|HTTP e OpenAPI| API["FastAPI<br/>sessão e contratos"]
    API --> APP["Casos de uso dos módulos"]
    JOB["Processo de tarefas<br/>mesma versão da API"] --> APP
    APP --> DB[("PostgreSQL<br/>dados e tarefas duráveis")]
    APP --> FS["Arquivos públicos e privados"]
    JOB -->|Operações externas| PSP["Provedor de pagamentos"]
    PSP -->|Avisos assinados| API
    JOB --> MAIL["Entrega de notificações"]
    API -.-> OBS["Métricas, traces e logs"]
    JOB -.-> OBS
```

### Como a regra chega à tela

O desenho anterior apresenta chamadas em execução. O próximo descreve **dependências do código**. Uma seta significa que o componente de origem importa o de destino. Repare na direção da seta do adaptador de banco. [Clean Architecture](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html), [portas e adaptadores](https://alistair.cockburn.us/hexagonal-architecture/) e [injeção de dependências em Python](https://www.cosmicpython.com/book/chapter_13_dependency_injection.html) se complementam aqui.

```mermaid
flowchart TB
    H["Rota FastAPI"] --> U["Caso de uso<br/>Liberar lote"]
    W["Tarefa agendada"] --> U
    U --> D["Domínio<br/>políticas e valores"]
    U --> P["Portas da aplicação<br/>reservas e unidade de trabalho"]
    SQL["Adaptador SQLAlchemy"] --> P
    MEM["Substituto de teste"] --> P
    B["Composição na inicialização"] --> SQL
    B --> H
    B --> W
```

1. A borda reconhece a loja e a sessão, valida o formato e traduz a requisição em uma intenção de negócio. O caso de uso abre a unidade de trabalho, estabelece o contexto da loja e verifica a permissão no recurso antes de agir.
2. O domínio recebe os fatos necessários e devolve impedimentos específicos, por exemplo `faltam_pecas` com a quantidade por grupo. Não consulta relógio global, HTTP ou banco. A política é a da proposta aceita.
3. O caso de uso revalida os dados sujeitos a concorrência e confirma ordem, consumo de reservas, auditoria e aviso pendente juntos. Em uma falha antes da confirmação, desfaz o conjunto.
4. A rota converte o resultado em resposta. A tela mostra o impedimento e a próxima ação permitida. O processo de tarefas entrega avisos após a confirmação.
5. Um teste das dependências proíbe importações de FastAPI, ORM e SDK financeiro no domínio e acesso aos detalhes privados de outro módulo. Exercitar uma violação intencional numa cópia temporária. [Contratos de importação](https://import-linter.readthedocs.io/en/stable/contract_types/).

**Critério para adicionar uma abstração.** Um protocolo tem que separar uma decisão relevante de um detalhe que muda, permitir uma substituição útil ou proteger um recurso. Uma busca paginada de categorias pode usar consulta SQL e um modelo de leitura direto. Uma mudança na política da campanha precisa de exemplos próprios. Uma interface para cada classe criaria manutenção sem resolver esses problemas. [Abstrações e acoplamento](https://www.cosmicpython.com/book/chapter_03_abstractions.html) e [cuidados com CQRS](https://martinfowler.com/bliki/CQRS.html).

**Quando crescer a infraestrutura.** Medir primeiro. Se a fila comprometer o tempo de checkout, separar recursos e ajustar consultas. Se um módulo mantiver carga independente, fronteira estável, responsável e necessidade de implantação separada, comparar extraí-lo com manter o processo atual. Fila externa, cache compartilhado, mecanismo de busca dedicado, event sourcing e orquestração de clusters ficam condicionados a problemas demonstrados.

### Revisão técnica do backend

**Manter** o monólito modular, o PostgreSQL, a divisão por contexto, os casos de uso síncronos e o processo de tarefas duráveis. **Comprovar antes da primeira venda** a confirmação das gravações, o isolamento e a recuperação de cobranças. Antes de liberar um lote, provar a concorrência na reserva de capacidade e a validade dos aceites. **Retirar** a revisão da chave que identifica o lote e a obrigação de criar repositórios genéricos ou classes vazias para consultas simples. O número de módulos é um mapa de responsabilidades, sem obrigação de gerar oito estruturas no primeiro PR.

| Decisão | Risco encontrado | Evidência obrigatória na construção |
| --- | --- | --- |
| Confirmar antes de responder | O encerramento de uma dependência FastAPI com `yield` pode ocorrer depois do envio da resposta | Forçar falha no commit e comprovar que nenhum `2xx` é enviado e nenhum aviso da operação chega à fila |
| Isolar também o caminho de entrada | Um usuário pode participar de várias lojas. Identificar uma sessão sem verificar o vínculo com o recurso deixa uma brecha | Alternar lojas no mesmo pool, revogar o papel durante o uso e verificar leitura, escrita, listagem, exportação e tarefa |
| Identificar o lote independentemente da revisão | Duas revisões do mesmo lote poderiam produzir duas ordens originais | Concorrer com duas chaves de operação e revisões distintas. Deve existir uma ordem original e um único consumo de material |
| Reservar também o valor em devolução | Dois reembolsos simultâneos podem ultrapassar o recebido enquanto o provedor ainda processa o primeiro | Em R$ 100 capturados, reservar R$ 70 e recusar R$ 40. Após falha definitiva da tentativa, os R$ 70 continuam comprometidos se ainda forem devidos. Liberar o valor para outro ajuste apenas se a obrigação for encerrada sem pagamento, com motivo registrado |
| Registrar tentativa e efeito separadamente | O aviso pode chegar com atraso, repetido ou antes da resposta ao pedido de cobrança | Simular perda da resposta, dois eventos distintos para o mesmo movimento e uma confirmação tardia. Verificar o saldo, a ordem e a conversa de suporte |

#### Limites de uma requisição

1. Resolver a loja por um cadastro restrito de hosts ativos. Uma rota global pode ler a projeção pública de vendedores. Uma rota de loja desconhecida ou suspensa falha sem recorrer a uma loja padrão. Para ações privadas, verificar a sessão e as permissões no recurso a cada chamada. [Autorização por requisição](https://cheatsheetseries.owasp.org/cheatsheets/Authorization_Cheat_Sheet.html).
2. Para o primeiro lançamento, propor sessão opaca, revogável no servidor e cookie restrito ao host. Rotacionar a sessão no login e na mudança de privilégio. Definir tempos ocioso e absoluto, revogar no logout e após recuperação de conta. O mesmo cadastro pode entrar em duas lojas, com sessões próprias. Começar exigindo autenticação no host de destino quando ela faltar. Não enviar identificadores de sessão pela URL nem compartilhar cookie entre subdomínios. [Gestão de sessões da OWASP](https://cheatsheetseries.owasp.org/cheatsheets/Session_Management_Cheat_Sheet.html).
3. Na unidade de trabalho, estabelecer o contexto da loja com escopo de transação antes da primeira consulta privada. Aplicar políticas de leitura e escrita, inclusive `WITH CHECK`, às tabelas de tenant. Usar papéis distintos para migração e execução. A ausência de contexto deve negar operações privadas. [RLS](https://www.postgresql.org/docs/19/ddl-rowsecurity.html) e [SET LOCAL](https://www.postgresql.org/docs/19/sql-set.html).
4. Para comandos próprios, rejeitar atributos inesperados como `tenant_id`, comissão ou papel enviados em operações que não os aceitam. Separar entrada, saída e registros de persistência. Conferir se cada perfil recebe apenas campos permitidos, inclusive nas mensagens de erro. A política de campos extras de eventos externos precisa tolerar extensões compatíveis do provedor. [Pydantic](https://docs.pydantic.dev/latest/api/config/) e [modelos de resposta](https://fastapi.tiangolo.com/tutorial/response-model/).
5. O caso de uso externo controla a [transação SQLAlchemy](https://docs.sqlalchemy.org/en/21/orm/session_transaction.html). Preparar um resultado de saída independente da sessão e concluir o commit antes de devolver sucesso. Reservar o encerramento da [dependência FastAPI](https://fastapi.tiangolo.com/tutorial/dependencies/dependencies-with-yield/) para limpeza. Se a conexão cair durante o commit, consultar a chave da operação em nova conexão antes de decidir repetir. Se o resultado for incerto, a API não pode inventar sucesso nem falha definitiva.

#### B3. Isolamento das tarefas por loja

Antes do primeiro consumidor que atende várias lojas, distinguir duas permissões no processo de tarefas.

1. O despachante assume a tarefa em uma operação restrita. Ele só recebe os identificadores da loja e da tarefa e os dados mínimos da posse, incluindo geração e vencimento. Usar o vínculo gravado pelo produtor autorizado. Um campo enviado pelo navegador ou no corpo de um aviso externo não determina a loja.
2. O executor abre outra transação, estabelece o contexto local dessa loja e então carrega a tarefa sob as [políticas de linha](https://www.postgresql.org/docs/19/ddl-rowsecurity.html). Verificar o vínculo com a loja e a posse atual. Uma tarefa sem origem confiável fica retida para investigação.
3. Para uma ação delegada, revalidar a permissão da pessoa no momento da execução. Para uma obrigação da plataforma, como conciliar uma captura já recebida, usar a autorização limitada do processo responsável. [Isolamento entre clientes na OWASP](https://cheatsheetseries.owasp.org/cheatsheets/Multi_Tenant_Security_Cheat_Sheet.html).

**Prova.** Alternar lojas A e B na mesma conexão, inclusive após uma transação desfeita. Revogar o papel que autoriza uma exportação antes de processá-la. Nenhum arquivo pode sair. A conciliação da venda continua na loja certa. Tentar ler o conteúdo privado com o papel de despacho e comprovar a recusa.

#### B4. Atendimento durante a suspensão de uma loja

Definir a política de suspensão na entrega 02. Aplicar as regras de venda na 03 e completar o atendimento e a devolução na 06. Identificar na decisão se o motivo é comercial ou de segurança. A rota de uma loja suspensa continua fechada. O canal de atendimento usa o host do marketplace, com sessão própria e autorização por pedido.

| Operação | Durante suspensão comercial |
| --- | --- |
| Descoberta e venda nova | Retirar da busca, invalidar listagens e prévias e recusar novos pedidos, inclusive de carrinhos abertos |
| Compra anterior | A titular autenticada consulta estado e dados mínimos da própria compra e abre uma ocorrência. Outra conta não pode descobrir o pedido |
| Atendimento e estorno | O responsável designado atende por caso, registra o acesso e processa ajustes autorizados com os controles financeiros habituais |
| Avisos e conciliação | Continuar recebendo avisos autenticados do provedor e conciliar obrigações existentes pela conta vinculada, sem depender da vitrine |

Se houver incidente de segurança, restringir os acessos comprometidos e oferecer atendimento com verificação de identidade pelo responsável designado. Antes do piloto, suspender uma loja entre o pagamento e o aviso. Reenviar o aviso, conferir um único lançamento, testar os dois perfis de cliente e concluir o atendimento sem reabrir a venda.

**Prova do canal central na entrega 06.** A mesma compradora tem o pedido 42 em duas lojas. Suspender uma delas e abrir uma ocorrência na compra dessa loja. Resolver a identidade pelo par loja e pedido e conferir a autorização da titular. O histórico, o atendimento e qualquer ajuste alcançam somente a compra escolhida. A outra loja continua ativa.

#### D2. Pagamento pendente durante a suspensão

A loja pode ser suspensa depois da criação do pedido e antes de a cliente pagar. Fechar a política com a operação na entrega 02. Como ponto de partida, em suspensão comercial reter a cobrança até decisão registrada sobre os pedidos anteriores. Em incidente de segurança, bloquear emissão e reapresentação dos links afetados e pedir sua invalidação quando disponível. Só retomar após liberação do responsável pelo incidente e nova conferência do pedido.

| Estado ao suspender | Ação da plataforma |
| --- | --- |
| Tarefa pendente de execução | Revalidar a situação da loja antes de emitir a cobrança. Reter a tarefa se não houver autorização, registrar motivo e respeitar a validade da reserva |
| Link enviado à cliente | Parar de reapresentá-lo. Quando a política exigir, pedir expiração ao provedor e consultar o estado efetivo. Se a invalidação for incerta ou indisponível, manter a tentativa em conciliação |
| Dinheiro recebido antes da expiração efetiva | Registrar a captura uma vez, verificar a reserva e abrir resolução quando a entrega estiver impedida. Manter o canal da titular disponível conforme B4 |

Ocultar o botão não desativa um link que já saiu da plataforma. A [expiração de sessões abertas no Stripe Checkout](https://docs.stripe.com/api/checkout/sessions/expire) é uma possibilidade a conferir no adaptador contratado.

**Entrega 03.** No simulador, suspender antes da execução da tarefa e depois da emissão do link. Inverter a ordem da captura e da expiração, inclusive com aviso atrasado. Se a sessão expirar sem captura, comprovar saldo inalterado e a liberação da reserva conforme a oferta. Se a captura vencer, conciliar o recebimento e a disponibilidade antes de decidir. **Entrega 06.** Demonstrar a resolução com a titular, sem expor dados privados de terceiros nem iniciar uma segunda cobrança.

#### Concorrência que atravessa os módulos

A campanha controla a revisão usada na conferência. O lote possui identidade estável desde o planejamento da produção. A revisão registra o conteúdo aceito. Esses três conceitos devem ter campos e testes distintos. Na oferta de entrega conjunta, o plano inicial prevê um lote original por campanha. Um parcelamento futuro dependerá de oferta própria e alocação explícita de peças entre lotes.

Para cada transição, documentar os estados de origem permitidos, autorização, versão esperada, efeito financeiro e resultado de uma repetição. A mesma inscrição que pede a camisa reserva reutiliza sua atribuição. Uma tentativa de outra pessoa encontra conflito. Guardar o número normalizado e o texto aprovado para impressão. A política da campanha decide, antes da abertura, se `01` e `1` ocupam a mesma vaga.

**Regra de recuperação.** Em caso de serialização frustrada ou impasse, repetir a transação inteira com limite de tentativas, intervalo variável e a mesma chave da intenção. Tratar separadamente a violação de uma restrição de negócio e a falha operacional. Após esgotar as tentativas, registrar o identificador de correlação e devolver erro temporário sem expor SQL. [Códigos de erro](https://www.postgresql.org/docs/19/errcodes-appendix.html) e [ordem dos bloqueios](https://www.postgresql.org/docs/19/explicit-locking.html).

## Módulos da API e funcionalidades do frontend

**A primeira pergunta ao procurar um arquivo será “qual parte do negócio está mudando?”** Se uma jogadora puder usar a 10 tanto na camisa de jogo quanto na reserva, a regra pertence ao elenco da campanha. A desenvolvedora deve encontrar o cálculo da exclusividade, o caso de uso, a rota, o acesso ao banco e os testes a partir de `campaigns`. No frontend, a entrada é `reserve-shirt-number`.

O [ADR 0002 da Loja Ágil](https://github.com/aluiziodeveloper/api-loja-agil/blob/9e263cba3db199e3f9faad919591ef9e66c02385/docs/adr/0002-modular-architecture-by-bounded-context.md) organiza o backend por contexto de negócio e mantém as camadas dentro de cada contexto. Vamos adaptar essa ideia ao Python. Na interface, a unidade de organização é uma ação da pessoa usuária. Um módulo da API pode atender várias funcionalidades da interface. O contrato OpenAPI permite que os dois lados evoluam com estruturas diferentes.

### API por contexto de negócio

O mapa inicial orienta a propriedade das regras e das gravações. Criar cada módulo quando chegar sua primeira entrega. Manter juntos os casos que usam o mesmo vocabulário e precisam preservar as mesmas regras.

| Módulo em `api/src/marketplace/modules/` | O que controla | Exemplos de operações |
| --- | --- | --- |
| `platform` | Lojas, identidade, vínculos, papéis e suspensão | Editar nome da loja, revogar acesso |
| `commerce` | Catálogo, variantes, preços, propostas e pedidos de compra | Publicar uniforme, aceitar proposta, confirmar carrinho, cancelar unidade |
| `campaigns` | Inscrições, elenco, política de numeração, grade e mínimos | Reservar a 10, fechar adesões, avaliar o mínimo |
| `artwork` | Provas de arte e aceites por revisão | Substituir patrocinador, aprovar revisão |
| `payments` | Cobranças, movimentações, comissões e estornos | Conciliar recebimento, estornar uma peça |
| `inventory` | Estoque, materiais, agenda e reservas de capacidade | Reservar tecido, consumir uma vaga |
| `production` | Liberação, ordem de produção, conferência e refação | Liberar lote, autorizar ou suspender corte, vincular reposição à peça |
| `fulfillment` | Expedição, entrega, devolução e atendimento | Confirmar entrega parcial, abrir ocorrência |

**Estrutura proposta para a entrega 04.** Os nomes abaixo indicam os caminhos esperados para a reserva de número. A primeira entrega começa com a consulta e a edição de loja em `platform`, usando a mesma regra de organização.

```text
api/src/marketplace/
├── bootstrap/                      composição da API e do trabalhador
├── integrations/                   adaptadores entre módulos
└── modules/
    └── campaigns/
        ├── public.py               operações e tipos oferecidos a outros módulos
        ├── domain/
        │   ├── roster.py           quem ocupa cada número
        │   └── shirt_number.py     valor e regras de numeração
        ├── application/
        │   ├── reserve_number/
        │   │   ├── command.py      intenção de reservar
        │   │   └── handler.py      autorização e coordenação da reserva
        │   └── ports.py            contratos de persistência necessários
        ├── presentation/
        │   └── http/
        │       └── reserve_number.py   entrada, saída e erros HTTP
        ├── infrastructure/
        │   └── postgres/
        │       └── roster.py       persistência das atribuições
        └── tests/
            ├── test_roster.py
            ├── test_reserve_number.py
            └── test_number_conflict_postgres.py
```

Criar apenas as camadas necessárias a cada operação. Uma consulta simples pode ter um arquivo por camada. Abrir a pasta do caso de uso quando comando, resultado e coordenação justificarem a divisão. Conservar o modelo de elenco dentro de `campaigns/domain` se ele atender também à troca e à liberação do número. Cada regra terá uma única implementação.

### O que distingue as quatro camadas

| Camada | Pergunta que responde | Dependências permitidas | Exemplo de erro de projeto |
| --- | --- | --- | --- |
| Domínio, `domain` | Esta pessoa pode usar a 10 em duas camisas? | Modelo do próprio domínio e biblioteca padrão. Recebe valores e fatos explícitos | Consultar o banco ou lançar `HTTPException` para explicar a regra |
| Aplicação, `application` | Quem solicitou a reserva e quais mudanças precisam ser confirmadas juntas? | Domínio local e contratos de entrada e saída definidos pela aplicação | Importar uma sessão SQLAlchemy ou decidir status HTTP |
| Apresentação, `presentation` | Como um pedido HTTP se converte em intenção e como o resultado volta à tela? | Contratos de aplicação, FastAPI e esquemas de transporte | Selecionar uma tabela, calcular o mínimo ou reservar diretamente pela rota |
| Infraestrutura, `infrastructure` | Como cumprir uma porta técnica com PostgreSQL ou outro sistema? | Portas da aplicação, tipos de domínio necessários ao mapeamento e bibliotecas externas | Decidir que o kit de goleira vale por dez ou devolver uma resposta HTTP |

A **composição** fica em `bootstrap`. É o ponto que conecta o repositório PostgreSQL à porta de persistência, injeta o caso de uso na rota e registra o [APIRouter do módulo](https://fastapi.tiangolo.com/tutorial/bigger-applications/). Os adaptadores de entrada e saída permanecem independentes. Um teste pode executar a aplicação com um relógio controlado e um repositório em memória. Uma prova de concorrência continua exigindo o banco real.

### Como os módulos conversam

Para liberar o lote, `production/application` declara as informações que precisa obter por portas. Adaptadores em `integrations` implementam essas portas consumindo somente a superfície pública dos módulos fornecedores. A composição injeta os adaptadores. Uma chamada local não exige HTTP interno.

- **Campanhas** fornece a revisão da grade, a situação das adesões e o resultado da política de mínimo. **Arte** informa o aceite correspondente. **Financeiro** confirma a situação conciliada. **Estoque** confirma as reservas.
- **Produção** coordena a liberação na unidade de trabalho descrita em [Dados e concorrência](#dados-e-concorrência). A infraestrutura oferece a mesma transação local aos participantes. Cada módulo grava exclusivamente seus próprios dados. A operação coordenadora controla o commit. Evitar um commit separado por repositório.
- **Efeitos posteriores**, como enviar o aviso de liberação, saem pela outbox após a confirmação. Um atraso de notificação não altera a decisão de fabricar. Registrar a falha para nova tentativa.

A interface pública de um módulo expõe intenções e resultados estáveis. Entidades mutáveis, sessões, tabelas e implementações de repositório ficam privadas. A verificação de imports detecta dependências de código. Revisar à parte acessos por SQL, inclusive consultas de relatório. Manter as migrações em uma sequência do Alembic para o banco compartilhado, identificando o módulo dono de cada alteração.

### Frontend por funcionalidade

Cada funcionalidade reúne a interface, seu estado local, o acesso à API e os testes. As [rotas por arquivo do TanStack Router](https://tanstack.com/router/latest/docs/framework/react/routing/file-based-routing) montam a página e validam parâmetros. Uma tela com várias ações compõe as funcionalidades pelas suas [interfaces públicas](https://feature-sliced.design/docs/reference/public-api).

```text
web/src/
├── routes/                         URL, parâmetros, loader e composição
├── api/
│   ├── generated/                  saída do Orval
│   └── transport.ts                sessão, cancelamento e erros HTTP
├── features/
│   ├── edit-store-name/
│   ├── reserve-shirt-number/
│   │   ├── index.ts                interface pública da funcionalidade
│   │   ├── api/
│   │   │   ├── options.ts          consulta de números por loja e elenco
│   │   │   └── reserve.ts          mutação e invalidação da consulta
│   │   ├── model/
│   │   │   └── draft.ts            rascunho preservado após conflito
│   │   └── ui/
│   │       ├── number-picker.tsx
│   │       └── number-picker.test.tsx
│   └── approve-artwork/
└── shared/
    └── ui/                         componentes visuais sem regra de loja
```

- A rota privada importa o seletor e a função de opções por `features/reserve-shirt-number/index.ts` e dispara a consulta apenas no navegador autenticado. Assim o loader e o componente compartilham a chave do TanStack Query. O loader não executa hooks React.
- A pasta `api` da funcionalidade usa o cliente gerado pelo Orval. Ela adapta a consulta à loja e ao elenco, trata o resultado da mutação e invalida apenas o que mudou. A camada de transporte independe de telas e da política de numeração.
- `model` trata o rascunho e os estados da interação. A autoridade sobre a disponibilidade da camisa continua em `campaigns/domain`. O servidor resolve conflitos mesmo quando a tela exibe uma disponibilidade antiga.
- Uma funcionalidade não importa outra diretamente. A rota compõe ambas e transmite o identificador ou o resultado necessário. Se duas funcionalidades precisarem de uma mesma consulta de elenco, extrair um recurso de leitura com dono e contrato explícitos após comprovar o uso comum. Reservar `shared` para peças estáveis sem conhecimento de campanhas, pedidos ou pagamentos.

### A mesma mudança da tela ao banco

O diagrama mostra o fluxo em execução. Para conferir quem pode importar cada pacote, consulte o [diagrama de dependências](#como-a-regra-chega-à-tela).

```mermaid
flowchart TD
    S["Seletor de número"] --> F["Funcionalidade de reserva"]
    F --> O["Cliente Orval e TanStack Query"]
    O -->|HTTP conforme OpenAPI| H["Apresentação do módulo campaigns"]
    H --> C["Aplicação coordena a reserva"]
    C --> D{"Domínio permite?"}
    D -->|Sim| P["Porta de persistência"]
    P --> B{"PostgreSQL confirmou?"}
    B -->|Sim| R["201 e grade atualizada"]
    B -->|Disputa pela 10| X["409 e opções atuais"]
    D -->|Outra pessoa já usa a 10| X
    X --> T["Preservar tamanhos e nome"]
```

Se a confirmação falhar por indisponibilidade do banco, a API informa falha operacional. Apenas a violação da restrição específica de número ocupado vira o mesmo conflito de negócio. O adaptador reconhece essa restrição, a aplicação desfaz a transação e a apresentação traduz o resultado em `409`. O frontend atualiza a lista e preserva o rascunho.

### Verificação automática das fronteiras

Executar `./dev arch` no Docker e incluir a mesma tarefa em `./dev check` e no job obrigatório `Quality`. A referência possui [regras de dependências](https://github.com/aluiziodeveloper/api-loja-agil/blob/9e263cba3db199e3f9faad919591ef9e66c02385/.dependency-cruiser.cjs). No projeto, os testes devem demonstrar que as regras funcionam para Python e TypeScript.

| Verificação | Deve aceitar | Deve bloquear |
| --- | --- | --- |
| API com [Import Linter](https://import-linter.readthedocs.io/en/stable/contract_types/) | Aplicação usando seu domínio. Infraestrutura implementando portas. Integração usando a interface pública | Domínio importando FastAPI, aplicação importando infraestrutura, apresentação importando o ORM, um módulo importando outro diretamente |
| Frontend com [dependency-cruiser](https://github.com/sverweij/dependency-cruiser/blob/main/doc/rules-reference.md) no contêiner web | Rota usando a entrada pública da funcionalidade. Adaptador da funcionalidade usando Orval | Importar arquivos internos de outra funcionalidade, dependência de `shared` para `features`, ciclo ou cliente gerado chamado pela rota |
| Contraprova de integração | Identificar a atribuição correta com duas conexões e perda de resposta | Aprovar a 10 para duas pessoas, confundir erro de conexão com conflito ou vazar dados entre lojas |

Verificar imports relativos e [aliases do TypeScript](https://github.com/sverweij/dependency-cruiser/blob/main/doc/options-reference.md), incluindo dependências de tipos. Manter um exemplo mínimo válido e outro deliberadamente inválido em testes isolados das regras. O segundo deve gerar a violação esperada. Vite+ permanece responsável por formatação, lint, tipos, testes do frontend e build. O verificador de dependências cuida exclusivamente da estrutura de imports.

## Dados e concorrência

### Quem ficou com a 10?

Num elenco com numeração exclusiva, a jogadora pode usar a mesma 10 em dois uniformes. Outra pessoa do mesmo elenco não pode reservá-la. Uma loja vizinha e outro elenco podem usar a 10. Uma coleção de camisas de torcida pode permitir repetições. Por isso a exclusividade fica na **atribuição ao elenco**, separada das peças fabricadas.

```mermaid
sequenceDiagram
    participant A as Ana
    participant B as Bia
    participant S as Aplicação
    participant P as PostgreSQL
    A->>S: Reservar a 10
    B->>S: Reservar a 10
    S->>P: Transação A<br/>Atribuir a Ana
    S->>P: Transação B<br/>Atribuir a Bia
    Note over S,P: Mesmo elenco e número exclusivo
    P-->>S: A confirmada
    S-->>A: Número reservado
    P-->>S: Conflito em B
    S-->>B: 409 e alternativas disponíveis
    A->>S: Adicionar a camisa reserva
    S->>P: Vincular nova peça<br/>à atribuição de Ana
    S-->>A: Duas camisas com o mesmo número
```

Ana vence apenas nesta execução ilustrativa. O teste exige uma vencedora e uma resposta de conflito, independentemente da ordem. Uma consulta prévia pode sugerir números livres. O banco arbitra a disputa na gravação. Se A abortar, B ainda pode vencer. Essa contraprova impede aceitar um teste que simplesmente priorize Ana.

### Padrões de persistência que merecem uma prova

| Problema | Escolha e limite | Como falsificar uma implementação errada |
| --- | --- | --- |
| Um pedido aponta para um recurso de outra loja | Chave única ou primária composta por loja e identificador, chaves estrangeiras incluindo a loja e colunas obrigatórias. [Constraints](https://www.postgresql.org/docs/19/ddl-constraints.html) | Inserir pela camada de dados um item da loja B em pedido da A. A gravação deve falhar |
| Duas pessoas escolhem a 10 | [Índice único parcial](https://www.postgresql.org/docs/19/indexes-partial.html) por loja, elenco e número normalizado para atribuições exclusivas ativas. A política vem do elenco. Expiração é transição explícita | Usar duas conexões e uma barreira. Repetir com desfazimento, expiração e política de torcida |
| Duas vendas disputam a última M | Atualização condicional com saldo suficiente e conferência do número de linhas alteradas. Reverter tudo se qualquer peça do kit falhar | Tentar comprar dois kits com um único calção disponível. Conferir saldo, reservas e movimentos depois |
| Edição antiga apaga um novo aceite | Revisão esperada na gravação. [Versionamento do ORM](https://docs.sqlalchemy.org/en/21/orm/versioning.html) durante o flush. Escritas em massa precisam de predicado próprio | Abrir em duas abas, trocar patrocinador e tentar aprovar a revisão antiga na segunda |
| Uma falha deixa metade da operação salva | [Repository](https://www.cosmicpython.com/book/chapter_02_repository.html) para carregar o agregado e [Unit of Work](https://www.cosmicpython.com/book/chapter_06_uow.html) para controlar a transação. [Data Mapper](https://docs.sqlalchemy.org/en/21/orm/mapping_styles.html) quando o formato relacional divergir do domínio | Provocar falha entre criação da ordem e gravação do aviso. Verificar ausência dos dois em nova conexão |
| A vitrine demora com o catálogo cheio | Projeção paginada, ordenação estável, índice conforme o filtro. Investigar consultas N+1 com [estratégias de carga](https://docs.sqlalchemy.org/en/21/orm/queryguide/relationships.html) e [EXPLAIN](https://www.postgresql.org/docs/19/using-explain.html) | Comparar consultas, tempo e plano para 10 e 100 produtos. Conferir se o índice atende ao filtro real |
| Uma mudança no catálogo altera o passado | Cópia imutável dos termos, preço, arredondamento e revisões na compra e na ordem. Ajustes por novos movimentos | Editar preço e descontinuar o SKU. Conferir o comprovante e o reembolso antigos |
| Uma alteração de esquema quebra uma versão ainda em uso | Expandir, preencher em lotes retomáveis, comparar, trocar leitura e só depois retirar o formato antigo. [Parallel Change](https://www.martinfowler.com/bliki/ParallelChange.html) | Atualizar uma base da versão anterior com gravações simultâneas, interromper o preenchimento e retomá-lo |

### A transação mais importante

**Fechar o lote** requer uma resposta correta mesmo quando a 25ª pessoa paga durante a conferência. Proposta a validar com os vendedores.

1. Usar o instante confirmado pelo provedor como referência para o prazo comercial. Encerrar adesões, conciliar as tentativas ainda pendentes e distinguir aviso atrasado de pagamento tardio. Impedir decisão irreversível enquanto houver dúvida. Prever limite de espera, alerta e resolução humana com registro.
2. Com as adesões encerradas, marcar uma tentativa de conferência com a revisão esperada. Conciliar fora dos bloqueios. Para aplicar uma inclusão, saída, alteração de quantidade por ajuste, revisão de arte ou confirmação financeira que altere o fechamento, bloquear primeiro a campanha e avançar a revisão. O consumidor de avisos segue o mesmo protocolo. Se houver nova pendência conhecida ou mudança desde a leitura conciliada, recomeçar a conferência.
3. Em transação curta, bloquear a campanha. Ler os fatos atuais pelas interfaces dos módulos, conferir revisão, mínimo por grupo, grade vigente, aceite das revisões exatas da arte e da grade, pagamento, pendências e prazo. Reservar ou consumir os recursos em ordem estável. Atualizar a campanha apenas se o estado e a versão ainda permitirem a transição. Proibir chamadas externas enquanto os bloqueios estiverem retidos. Um provedor externo não participa da transação local. Um fato desconhecido descoberto depois segue a regra de compensação.
4. Impor uma única ordem original por loja e identificador estável do lote. Conferir também o estado da campanha e a revisão esperada. Gravar a revisão aprovada, a ordem, o consumo das reservas, a resposta idempotente e o evento de saída na mesma transação. Repetir a intenção autorizada recupera o resultado. Uma segunda chave para o mesmo lote não cria outra ordem. Refação é uma operação nova vinculada à peça original.
5. Se uma contestação ou correção chegar depois, registrar o fato e decidir sobre suspensão, ajuste ou refação. A atualização tardia não pode alterar o conteúdo de uma peça já produzida.

A primeira escolha é usar o nível Read Committed com bloqueios explícitos e escritas condicionais. Em invariantes que dependam de conjuntos sem uma linha comum, avaliar isolamento serializável e repetição **da operação inteira**, limitada e segura. Observar tempo de espera, impasses e tentativas esgotadas. [Isolamento](https://www.postgresql.org/docs/19/transaction-iso.html), [bloqueios](https://www.postgresql.org/docs/19/explicit-locking.html) e [transações com SQLAlchemy](https://docs.sqlalchemy.org/en/21/orm/session_transaction.html).

#### B6. Duas campanhas disputam a mesma bancada

Na entrega 05, a confecção define o recurso, a unidade de capacidade, o fuso e os limites do intervalo. Contar o início e excluir o fim. Duas campanhas têm bloqueios distintos. Para protegê-las de uma disputa pelo mesmo recurso, o módulo `inventory` deve arbitrar as vagas compartilhadas na transação de liberação. Reservar os intervalos necessários em ordem estável e desfazer a reserva inteira se um deles falhar.

**Prova em PostgreSQL.** A bancada comporta dez unidades por hora. Cada lote exige seis por hora. Um vai das 8h às 10h e o outro das 9h às 11h. Entre 9h e 10h, a demanda chega a 12. Disparar as duas liberações em conexões distintas, com uma barreira. Sem remanejamento, apenas um lote consegue a reserva completa. O recusado não retém material nem vagas. Repetir do zero, com o segundo lote das 10h às 12h. Ambos devem caber.

#### T3. Preencher exatamente a capacidade

Na entrega 05, repetir a sobreposição de B6 com seis unidades por hora no primeiro lote e quatro no segundo. Entre 9h e 10h, a demanda é exatamente dez. Aceitar ambos e comprovar saldo zero nesse intervalo. As outras horas conservam a capacidade não utilizada. O trio de provas distingue excesso, ocupação exata e intervalos adjacentes.

#### B7. Uma ordem impressa pode perder a validade

Antes do primeiro corte, o operador confere o lote, a revisão impressa e a autorização vigente na fila da confecção. Se a revisão estiver suspensa ou não houver como confirmar a autorização, interromper a preparação e chamar o responsável. Registrar quem comunica a suspensão, quem retira a cópia antiga e quem autoriza retomar. Validar esse procedimento com a confecção, sem exigir automação da máquina.

**Prova na bancada.** Imprimir a revisão 2, suspendê-la e observar o operador identificar o bloqueio antes de cortar. Repetir com uma peça cujo corte já começou. Preservar sua revisão de origem e registrar a decisão, o custo e o responsável pelo reaproveitamento ou pela refação. Conferir a ordem também em preto e branco.

#### D3. Suspensão e início do corte na mesma ordem

Na entrega 05, a consulta da fila orienta a bancada. Ao registrar o início, verificar de novo, na mesma transação da gravação, a revisão e a autorização vigentes da ordem e a pendência de cada peça identificada. Registrar a passagem de pendente para iniciada somente se todas as peças solicitadas ainda forem elegíveis. Fazer a suspensão e o início disputarem a mesma ordem. A bancada aguarda a confirmação do início antes de cortar. Uma cópia impressa antiga não autoriza retomar.

```mermaid
flowchart TD
    A["Ordem emitida e revisão conferida"] --> B{"Qual mudança foi confirmada primeiro?"}
    B -->|Suspensão| C["Recusar início na revisão antiga"]
    B -->|Início| D["Parar as peças afetadas e conferir a bancada"]
    C --> E{"Grade revista e mínimo atendido?"}
    E -->|Não| F["Reter o lote e aplicar o acordo da campanha"]
    E -->|Sim| G["Conferir aceite e ajustar recursos uma vez"]
    G --> H["Reautorizar a mesma ordem na revisão vigente"]
    D --> I["Preservar a origem e decidir por peça"]
```

**Se a suspensão vencer**, bloquear o início na revisão anterior. Com uma azul cancelada, conferir de novo 14 azuis e 10 brancas, recolher o aceite correspondente e ajustar só a diferença de material e de capacidade que a realidade da bancada permite liberar. Registrar a nova autorização na ordem original e manter o histórico. Com 15 azuis e 9 brancas, o mínimo impede a retomada. Se ainda houver prazo ou alternativa acordada, manter a ordem suspensa até uma nova decisão.

**Cancelamento conjunto após a emissão.** Se o mínimo se tornar inviável e o acordo exigir cancelamento conjunto, confirmar na bancada que nenhuma peça foi cortada e que não há início em disputa. Bloquear novos inícios, preservar a ordem suspensa e mover a campanha de Liberada para Compensação. Liberar ou ajustar uma vez os recursos recuperáveis. Calcular o que falta devolver por compra, abatendo o que já foi devolvido e retomando os compromissos pendentes sem duplicá-los. Só passar a Cancelada após a conciliação. Repetir a transição e conferir que materiais, vagas e valores permanecem iguais. Havendo corte ou dúvida sobre o estado físico, seguir a conferência por peça antes de decidir.

**Se o registro de início vencer**, parar o restante afetado e verificar o que foi efetivamente cortado. Registrar por peça o que ainda aguarda corte e o que exige reaproveitamento ou refação. O apontamento digital sozinho não prova a transformação física.

**Prova.** Forçar os dois resultados em conexões distintas. Repetir a solicitação de ajuste e conferir uma única ordem original, uma única alteração de consumo e nenhuma devolução duplicada. Guardar a identificação da ordem, revisão, peça, instante e responsável para [reconciliar a bancada após restauração](#d8-conferir-o-trabalho-físico-durante-a-janela-perdida).

**Duas estações, uma peça.** Na entrega 05, dois operadores tentam iniciar a mesma peça da mesma ordem e revisão com chaves distintas. Só um pode registrar o início e receber autorização. O outro vê que a peça já foi iniciada e não recebe ordem de corte. Se a primeira resposta se perder, repetir a mesma intenção autorizada recupera o registro original e informa o estado atual. A recuperação do registro não autoriza novo corte. Como controle, iniciar duas peças pendentes distintas.

## Pagamentos

**Posição inicial.** Um provedor por implantação e um vendedor por checkout. Começar localmente com simulador determinístico e depois homologar um adaptador real em ambiente de testes. Os detalhes abaixo usam o [Stripe Connect](https://docs.stripe.com/connect/charges) como referência. Conferir no provedor contratado quem recebe, retém tarifas, disputa e financia cada estorno. Essa escolha afeta o contrato comercial.

```mermaid
sequenceDiagram
    participant C as Cliente
    participant A as API
    participant D as Banco
    participant T as Tarefas
    participant G as Provedor
    C->>A: Confirmar intenção<br/>com chave de operação
    A->>D: Vincular pedido, reserva,<br/>tentativa e tarefa
    A-->>C: 202 e protocolo
    T->>D: Assumir tarefa<br/>por prazo
    T->>G: Criar cobrança<br/>com chave
    G-->>T: Referência e URL
    T->>D: Vincular ao pedido
    C->>A: Consultar por intenção<br/>ou pelo pedido
    A-->>C: Link de pagamento
    C->>G: Pagar em ambiente hospedado
    G->>A: Aviso assinado
    A->>D: Salvar entrada<br/>única e durável
    A-->>G: Confirmar recebimento
    T->>D: Gravar movimento<br/>e saída
    C->>A: Consultar estado
    A-->>C: Exibir resultado
```

| Momento da falha | Comportamento exigido |
| --- | --- |
| O navegador reenvia o pedido | Vincular a chave à loja, pessoa e operação, guardar impressão dos parâmetros e resposta. A mesma intenção recupera o pedido, inclusive após perder a primeira resposta. Dados diferentes com a mesma chave geram conflito |
| A resposta do provedor se perde | Manter a tentativa como incerta, consultar o provedor e repetir com a mesma chave dentro da janela suportada. Escalar ambiguidades antes de tentar outra cobrança. [Idempotência](https://docs.stripe.com/api/idempotent_requests) |
| O aviso chega repetido ou antes da associação local | Confirmar o recebimento somente após a gravação durável. Conciliar a conta e deduplicar o efeito pela identidade financeira. Ver [tratamento dos avisos](#cobrança-reserva-e-devolução) |
| O cliente fecha a aba ou retorna pela URL de sucesso | A tela consulta o pedido. O servidor confere conta, moeda, total, referência e situação pelo canal confiável. [Confirmação de pagamento](https://docs.stripe.com/checkout/fulfillment) |
| O processo cai após gravar a compra | Salvar junto a mensagem de saída, chamada outbox. Um trabalhador retoma tarefas com prazo de posse, repetição limitada e quarentena observável. Entrega pode repetir. Consumidor deduplica. [Transactional outbox](https://docs.aws.amazon.com/prescriptive-guidance/latest/cloud-design-patterns/transactional-outbox.html) |
| Um estorno parcial fica pendente | Separar solicitado, confirmado e falho. Verificar o saldo e a [quantidade da linha](#d1-cancelar-apenas-a-quantidade-ainda-disponível-na-linha). Se a primeira resposta se perder, [localizar o ajuste original](#d4-retomar-a-devolução-sem-o-primeiro-protocolo). Conciliar devolução, reversão de comissão e repasse conforme contrato. [Reembolsos](https://docs.stripe.com/refunds) |

Usar [SKIP LOCKED](https://www.postgresql.org/docs/19/sql-select.html) para distribuir tarefas elegíveis, evitando usá-lo para inferir saldos ou disponibilidade. Preservar a ordem necessária por operação e conferir o estado remoto em eventos fora de sequência. A equipe de suporte deve distinguir tarefa sem tentativa, em repetição, falha definitiva e resolução manual.

**Fechamento financeiro diário.** Conferir cada compra com os movimentos do provedor, depois agrupar por vendedor, moeda e dia de liquidação. Manter lançamentos imutáveis e ajustes vinculados. Uma diferença de um centavo, recebimento sem pedido ou repasse ausente abre uma pendência com responsável. No rateio de R$ 10,00 em três devoluções iguais, registrar R$ 3,33, R$ 3,33 e R$ 3,34 em ordem determinística. A soma precisa voltar a R$ 10,00.


### Cobrança, reserva e devolução

**Entrada idempotente.** A chave da operação pertence à loja, pessoa e ação. Revalidar autorização antes de consultar ou devolver o resultado. Um registro único precisa distinguir operação em andamento, concluída ou de resultado incerto. A mesma chave com parâmetros divergentes retorna `409`. Em execução simultânea, devolver o resultado ou o protocolo existente à segunda solicitação equivalente. Mesmo com chaves distintas, proteger a obrigação financeira enquanto estiver pendente e depois da quitação. Manter a identidade e o histórico financeiro da operação mesmo depois de expirar o cache de respostas e a [janela do intermediador](https://docs.stripe.com/api/idempotent_requests).

**Avisos do provedor.** Conferir assinatura e ambiente antes de aceitar a entrada. Resolver o vendedor pela conta do provedor e pela tentativa local. Deduplicar a entrega por ambiente, provedor, conta e identificador do evento. Deduplicar o lançamento pela identidade do movimento financeiro, incluindo a referência específica de cada reembolso parcial. Preservar uma entrada sem correspondência em área restrita para conciliação, sem atribuí-la a uma loja pelo corpo recebido. Só responder sucesso ao webhook quando a entrada estiver persistida ou a duplicata tiver sido reconhecida. [Eventos de contas conectadas](https://docs.stripe.com/connect/webhooks) e [ordem de entrega](https://docs.stripe.com/webhooks).

| Condição | Decisão da aplicação |
| --- | --- |
| Pagamento em processamento ao vencer a reserva | Liberar a reserva conforme a oferta. Manter a cobrança pendente de resolução, inclusive se o método levar mais tempo. Não prometer uma peça ainda indisponível |
| Dinheiro confirmado após a liberação do estoque | Tentar nova reserva atômica se a oferta permitir. Sem saldo ou fora do prazo, abrir resolução e rastrear a devolução. Nunca subtrair estoque duas vezes |
| Contestação ou estorno em curso | Bloquear o montante comprometido contra nova devolução voluntária. Conferir a sobreposição entre disputa e estorno com o provedor antes de calcular o saldo |
| Reembolso confirmado, negado ou incerto | Na confirmação, trocar a reserva de valor pelo lançamento definitivo. Na falha comprovada, encerrar só a tentativa. O valor devido continua comprometido na obrigação original e a retomada não cria outra reserva. Não reabrir a quantidade da linha. Em timeout, manter o valor comprometido e consultar o estado remoto |
| Processo de tarefas perde o prazo de posse | Identificar o dono e a geração da tentativa. Só a posse atual pode marcar a tarefa concluída. Uma segunda execução usa também idempotência externa e deduplicação local |

Para métodos assíncronos, seguir o [ciclo da cobrança](https://docs.stripe.com/payments/paymentintents/lifecycle) e as [situações de devolução](https://docs.stripe.com/refunds) da modalidade contratada. No primeiro adaptador, escolher um fluxo de cobrança compatível com a reserva e um pagador por pedido. Demonstrar o fluxo completo com o simulador antes de habilitar outra modalidade.

#### B1. Uma tentativa ativa por saldo do pedido

Na entrega 03, distinguir a intenção de compra compartilhada entre abas, a chave de cada operação HTTP e a tentativa de cobrança no provedor. A intenção vincula a versão do carrinho, as personalizações e as condições econômicas apresentadas, inclusive desconto, frete, total, moeda e validade. Uma compra deliberadamente nova recebe outra intenção. Não deduzir a identidade da compra pelo preço ou pelos produtos.

1. Vincular a intenção a um único pedido da pessoa naquela loja. Na transação que cria a tentativa e sua tarefa de saída, serializar a decisão pelo pedido e proteger a unicidade de uma tentativa ativa por obrigação, por exemplo com um [índice único parcial](https://www.postgresql.org/docs/19/indexes-partial.html). Nenhuma chamada ao provedor ocorre dentro da transação.
2. Se houver tentativa em curso ou incerta, retornar seu protocolo à pessoa autorizada, mesmo com outra chave para a mesma intenção. Recusar mudanças incompatíveis da intenção. Se já houve quitação, recuperar o resultado. Uma nova tentativa só cabe com saldo em aberto e falha ou cancelamento comprovado da anterior.
3. Aplicar a [política de suspensão](#d2-pagamento-pendente-durante-a-suspensão) antes de emitir ou reapresentar o link. Usar a referência persistida para reconciliar e, quando o provedor permitir, [reutilizar a intenção de pagamento](https://docs.stripe.com/payments/payment-intents). A [idempotência externa](https://docs.stripe.com/api/idempotent_requests) complementa a proteção local. Uma nova chave do navegador nunca reinicia o trabalho financeiro em andamento.

**Duas provas com consequências diferentes.** Enviar duas chaves em conexões simultâneas para os mesmos R$ 100. Exigir um pedido, uma tentativa ativa, uma tarefa inicial e uma cobrança no simulador. Em seguida, em outro ensaio, entregar duas capturas simuladas, cada uma de R$ 100 com identidade financeira distinta para uma dívida de R$ 100. Registrar os R$ 200 recebidos, separar uma única compra para entrega e abrir uma ocorrência financeira pelos R$ 100 excedentes. Combinar com o responsável o procedimento de resolução e conferir a conciliação. Repetir os avisos não muda esses totais.

#### T1. O cupom vence durante a confirmação

Na entrega 03, mostrar a camisa de R$ 100 com R$ 10 de desconto. Avançar o relógio entre a revisão de R$ 90 e o envio da compra. O servidor compara a oferta revista com a aceita antes de criar a cobrança.

- Se a oferta garantir o total apresentado, manter os R$ 90 durante a vigência acordada.
- Se o desconto já não for válido e o preço não estiver garantido, devolver a revisão atualizada, explicar a diferença e exigir [nova confirmação dos dados relevantes](https://cheatsheetseries.owasp.org/cheatsheets/Transaction_Authorization_Cheat_Sheet.html) antes de cobrar R$ 100.
- Se a compra já tiver sido registrada por R$ 90 e apenas a resposta se perder, recuperar o pedido com esse total. O vencimento posterior do cupom não altera a compra.

Verificar no simulador que nenhuma cobrança excede o total confirmado e que a repetição da intenção anterior não cria outro pedido.

## FastAPI e React

### Python que vale estudar a fundo

| Necessidade | Recurso proposto | Demonstração |
| --- | --- | --- |
| Valores com significado | [Dataclasses](https://docs.python.org/3.15/library/dataclasses.html) imutáveis com validação e coleções internas também imutáveis | Comparar dinheiro por valor e moeda. Duas inscrições distintas continuam diferentes mesmo quando os tamanhos coincidem |
| Precisão | Centavos inteiros no contrato e no banco. [Decimal](https://docs.python.org/3.15/library/decimal.html) para cálculos proporcionais, com política explícita de arredondamento | Verificar desconto, frete, comissão e reembolso de centavos sem usar ponto flutuante binário para dinheiro |
| Tempo | [Datas com fuso](https://docs.python.org/3.15/library/datetime.html), [zoneinfo](https://docs.python.org/pt-br/3/library/zoneinfo.html), instante UTC e zona comercial da loja. Relógio substituível | Testar o último instante válido e o primeiro inválido sem esperar o tempo passar |
| Dependências | [Protocol](https://docs.python.org/3.15/library/typing.html) para portas pequenas, composição explícita e [gerenciadores de contexto](https://docs.python.org/3.15/library/contextlib.html) para recursos | Substituir o relógio por um controlável e verificar o encerramento da transação após erro |
| Fronteiras | [Pydantic com validação estrita onde necessário](https://docs.pydantic.dev/latest/concepts/strict_mode/) nos contratos. Exceções e resultados de domínio independentes de HTTP | Diferenciar dado malformado, regra violada e indisponibilidade operacional |
| Concorrência de I/O | Começar com rotas síncronas e driver síncrono para os casos transacionais. Medir antes de converter um trajeto inteiro para assíncrono | Mostrar saturação do pool, limitar espera e usar uma [sessão por unidade de trabalho](https://docs.sqlalchemy.org/en/21/orm/session_basics.html). Em código assíncrono, uma sessão por tarefa |

Organizar as rotas por capacidade usando [APIRouter](https://fastapi.tiangolo.com/tutorial/bigger-applications/). Compor dependências na borda e usar [substituições controladas nos testes](https://fastapi.tiangolo.com/advanced/testing-dependencies/). Separar preparação de imagem e tarefas duráveis do processo HTTP. Evitar I/O bloqueante no laço de eventos. [Guia de concorrência do FastAPI](https://fastapi.tiangolo.com/async/).

### Contrato entre as duas linguagens

A API expõe o [contrato OpenAPI que alimenta o frontend](#openapi-e-tanstack). Datas incluem fuso, dinheiro inclui moeda e totais são recalculados no servidor. A primeira versão deve documentar inclusive as respostas de erro usadas nas telas.

| Ação | Resposta que a tela precisa tratar | Detalhe que evita perda de trabalho |
| --- | --- | --- |
| Escolher número | `201` para nova atribuição ou `409` com código de conflito | Preservar nome e tamanhos, atualizar disponíveis, reposicionar o foco sem revelar o nome de outra pessoa |
| Acrescentar a camisa reserva à mesma inscrição | `201` para a nova peça. Exemplo de resposta com `{"peca_id":"p2","atribuicao_id":"a1","numero":"10"}` | A nova peça usa a atribuição existente. Outra inscrição disputando o número exclusivo recebe `409` |
| Confirmar e recuperar a compra | `202` com protocolo quando aceita para processamento. Se a oferta mudou, devolver as condições para [nova conferência do total](#t1-o-cupom-vence-durante-a-confirmação). Consulta autenticada por intenção ou histórico devolve pedido e estado da tentativa existente | Distinguir ausência confirmada, processamento, conclusão e indisponibilidade. Aplicar [a retomada no checkout](#f2-retomar-a-compra-sem-ter-recebido-o-protocolo) |
| Aprovar a arte e a grade | Referência da prova e `If-Match` da representação conferida. A representação versionada da prova identifica as revisões de arte e grade, os grupos e as quantidades abrangidos | Em `412`, mostrar diferenças, preservar comentário e solicitar nova conferência. Vincular a ação ao [conteúdo efetivamente apresentado](#f1-conferir-a-arte-antes-de-aprovar) |
| Pedir fechamento | `409` se faltarem peças, com os grupos bloqueados. `201` ao emitir a ordem | Impedir duplo envio e recuperar o resultado por chave de operação |
| Registrar início de corte | Enviar ordem, peças, revisão e chave da operação. Uma disputa pela mesma peça já iniciada na revisão vigente devolve `409` | Mostrar o estado da peça solicitada. Se a resposta se perder, consultar o registro antes de agir na bancada |
| Solicitar e recuperar estorno | `202` com protocolo enquanto processa. A consulta autenticada pela referência do ajuste ou pelo histórico autorizado retorna motivo, montante, saldo disponível e estados separados da obrigação e da tentativa | Exibir pendência até conciliação. Se a primeira resposta se perder, [recuperar a solicitação](#d4-retomar-a-devolução-sem-o-primeiro-protocolo) antes de oferecer outra |

**Precondições nas edições.** A consulta da representação editável retorna um ETag forte. Exigir `If-Match` nas mudanças protegidas. Se faltar a precondição, responder [428](https://www.rfc-editor.org/rfc/rfc6585). Se a revisão apresentada já venceu, responder `412` conforme a [semântica de If-Match](https://www.rfc-editor.org/rfc/rfc9110). Em uma edição nova com revisão em dia, usar `409` para conflito de negócio. Uma chave já utilizada com parâmetros divergentes também gera `409`, com código de erro próprio. Declarar os cabeçalhos e as respostas em OpenAPI. A chave idempotente de uma repetição comprovada recupera o resultado autorizado antes de tratar o pedido como nova edição.

Usar erros estruturados com código estável, identificador de correlação e campos permitidos. O servidor omite rastros internos e dados alheios. Ver [RFC 9457](https://www.rfc-editor.org/rfc/rfc9457) e [semântica HTTP](https://www.rfc-editor.org/rfc/rfc9110).

#### B5. Uma revisão por confirmação

Na entrega 01, validar o contrato com a edição do nome da loja. Na 05, aplicá-lo também à aprovação da prova. A [semântica HTTP de If-Match](https://www.rfc-editor.org/rfc/rfc9110.html#section-13.1.1) admite curinga para existência e listas de etiquetas. Para ações que exigem a conferência de uma única revisão, limitar o contrato da aplicação a uma etiqueta forte. Declarar o requisito, os exemplos e as respostas no OpenAPI. O uso de `400` para os formatos fora desse contrato é uma decisão proposta para a API do marketplace.

| Entrada em uma nova operação autorizada, com corpo válido | Resultado esperado |
| --- | --- |
| Cabeçalho ausente | [428](https://www.rfc-editor.org/rfc/rfc6585.html#section-3) indicando qual precondição falta |
| Curinga ou lista de etiquetas, mesmo que contenha a atual | `400` com código específico de formato não aceito pela operação |
| Etiqueta fraca ou etiqueta forte de revisão antiga | `412`. A comparação forte falhou. Preservar o rascunho |
| Uma etiqueta forte atual | Prosseguir com as regras de negócio. Somente este caso pode gravar |

Exercitar as seis entradas com a API real e o cliente gerado, incluindo o cabeçalho devolvido na leitura. Verificar ausência de escrita nos casos recusados. Tratar o cabeçalho ausente especificamente, preservando os [demais erros de validação do FastAPI](https://fastapi.tiangolo.com/tutorial/handling-errors/). Testar separadamente uma repetição idempotente comprovada e a tentativa de repetir após perder a autorização.

#### T2. A mesma chave com outra revisão

Iniciar na entrega 01 com a edição do nome da loja. Na entrega 05, repetir na aprovação da arte. Incluir na comparação da intenção a ação, o recurso, o corpo, a prova quando aplicável e a revisão enviada em `If-Match`. Revalidar a autorização antes de recuperar um resultado. Usar o contrato OpenAPI e o cliente gerado para distinguir estas situações.

| Sequência após perder a resposta da revisão 2 | Resultado esperado |
| --- | --- |
| Mesma chave, alvo, revisão e conteúdo | Recuperar o resultado autorizado da revisão 2, sem nova gravação. Ele não representa o aceite da revisão 3 |
| Mesma chave e mesmo comentário, mudando apenas `If-Match` para a revisão 3 | `409` por divergência da intenção. Não aprovar a 3 nem sugerir que ela foi aceita |
| Nova chave com a revisão 2 já vencida | `412`. Preservar o rascunho e pedir nova conferência |
| Nova chave e revisão 3 atual, conferida e autorizada | Aplicar uma vez a decisão sobre a revisão 3 se os demais requisitos forem atendidos |

### Frontend com profundidade própria

- **Vitrines.** TanStack Start sobre React e TypeScript, com o [TanStack Router integrado](https://tanstack.com/start/latest/docs/framework/react/overview). Renderizar páginas públicas no servidor. Usar navegação no cliente e carregamento autenticado para dados privados dos painéis. Entregar título, metadados, URL canônica, filtros reproduzíveis, imagens responsivas e tratamento de produto removido.
- **Estado.** A URL guarda busca e filtros públicos não sensíveis. Manter documentos, dados pessoais e segredos de convites fora de parâmetros persistidos ou registrados em telemetria. O servidor é a fonte de estoque, preço e status. O formulário guarda a edição local. Totais de exibição são derivados. Chaves de consulta incluem loja, perfil e recurso. Limpar dados privados ao sair ou trocar de loja. [Estrutura do estado](https://react.dev/learn/choosing-the-state-structure) e [uso criterioso de efeitos](https://react.dev/learn/you-might-not-need-an-effect).
- **Telas difíceis.** Na escalação, permitir tamanhos independentes, rascunho e retomada depois de falha. Na aprovação, comparar frente, costas e patrocinador com uma alternativa textual. Na produção, separar peças pendentes, aceitas e rejeitadas. No financeiro, mostrar bruto, descontos, tarifa, comissão e saldo por período.
- **Acessibilidade.** Almejar [WCAG 2.2 AA](https://www.w3.org/TR/WCAG22/). Testar por teclado, leitor de tela, zoom e celular. A tabela de medidas deve continuar legível sem rolagem impossível. Anunciar erros e mudanças de estado. Identificar cores e situações também por texto. Conferir foco de retorno dos diálogos e impressão em preto e branco.

## OpenAPI e TanStack

**Decisão proposta.** Usar [TanStack Start para React](https://tanstack.com/start/latest/docs/framework/react/overview) com o TanStack Router integrado, TanStack Query e Vite+. FastAPI é responsável pela API de negócio. O contrato OpenAPI publicado pelo backend é a única interface de integração de dados entre as duas aplicações. Recomendo **Orval** para gerar, a partir desse contrato, os tipos de transporte, as funções HTTP e os recursos de consulta e mutação do TanStack Query.

### Como o contrato chega à página de uma campanha

```mermaid
flowchart TD
    A["FastAPI e modelos de entrada e saída"] --> B["Exportar OpenAPI no contêiner da API"]
    B --> C["contracts/openapi.json"]
    C --> D["Comparar com a base do PR"]
    D -->|Compatível| E["Orval no contêiner web"]
    D -->|Quebra| X["Bloquear e planejar a transição"]
    E --> F["Tipos, operações e opções de consulta"]
    F --> G["TanStack Query e adaptadores da tela"]
    G --> H["Rotas do TanStack Start"]
    H --> I["Testar SSR, hidratação e ações no navegador"]
```

1. **Descrever primeiro o comportamento.** Exemplo para a operação `reserveShirtNumber`. Registrar antes do código quem pode solicitar a 10, os dados enviados, a resposta de sucesso e o conflito `409`. A equipe revisa o formato no PR. Esse exemplo orienta um teste que inicialmente falha.
2. **Manter uma única origem editável.** Declarar na API os identificadores únicos e estáveis, tipos de entrada e saída, permissões documentadas, cabeçalhos, erros, formatos, nulabilidade, paginação e exemplos. Exportar o esquema de FastAPI de forma determinística em contêiner, sem consultar banco, iniciar servidor ou depender de credenciais. O arquivo `contracts/openapi.json` é a referência versionada para consumidores. [Geração de SDKs no FastAPI](https://fastapi.tiangolo.com/advanced/generate-clients/).
3. **Distinguir duas comparações.** Comparar o esquema do PR com o da base atualizada usando [oasdiff](https://www.oasdiff.com/docs/getting-started) em contêiner para detectar incompatibilidades. Separadamente, regenerar esquema e cliente em diretório limpo e comparar a árvore completa com o que foi versionado, incluindo arquivos novos e removidos. Rodar duas vezes deve produzir os mesmos bytes. O primeiro contrato cria a linha de base revisada. A CI falha se, depois disso, a base esperada estiver ausente.
4. **Gerar para o frontend.** Usar `web/orval.config.ts` com o cliente `react-query`, transporte Fetch e saída isolada em `web/src/api/generated/`. Fixar versões e manter esquema, saída, configuração e lockfiles no mesmo PR. Os arquivos gerados entram na compilação e nos testes. Toda alteração manual neles será perdida e deve ser rejeitada pela CI.
5. **Verificar os dois lados.** Executar testes da API contra o esquema, compilar o frontend e testar o cliente gerado contra a FastAPI com PostgreSQL real. Validar o conteúdo das respostas de sucesso e erro. A presença de tipos TypeScript por si só não comprova o que o servidor envia.
6. **Evoluir sem quebrar uma aba aberta.** Introduzir o novo campo de forma compatível, migrar leitores, acompanhar uso da versão anterior e só retirar o formato antigo após a janela acordada. Se a quebra for inevitável, oferecer operação versionada em paralelo, registrar o plano de transição e exigir revisão dos consumidores. Verificar também mudanças de significado que escapam ao diff, como trocar centavos por reais.

### Por que Orval

| Alternativa pesquisada | Adequação à equipe | Custo a controlar |
| --- | --- | --- |
| [Orval para React Query](https://orval.dev/docs/guides/react-query/) | Gera os hooks que a equipe quer usar nos componentes e permite configurar consultas, mutações e transporte. As rotas podem reutilizar as funções e opções tipadas fora de componentes | Conferir os [ajustes de geração](https://orval.dev/docs/reference/configuration/output/) e o comportamento de [Fetch](https://orval.dev/docs/guides/fetch-client/) em erros HTTP, chamadas no servidor e chaves com contexto de loja |
| [Hey API com plugin TanStack Query](https://heyapi.dev/docs/openapi/typescript/plugins/tanstack-query) | Produz funções de opções de consulta, chaves e opções de mutação que podem ser usadas diretamente pelas rotas e pelos hooks da biblioteca | A equipe compõe os hooks na aplicação. É a alternativa se o ensaio com Orval exigir duplicar chamadas ou alterar arquivos gerados |

Adotar **um único gerador**. A prova inicial deve cobrir uma leitura pública em SSR e uma edição autenticada de loja com conflito de revisão, usando a mesma configuração para ambas. Se falhar, registrar no ADR o exemplo mínimo, comparar as duas opções com os mesmos testes e atualizar o plano antes de ampliar o catálogo. Nunca executar geração apontando para um esquema remoto arbitrário enviado no PR.

### Quem decide o quê no frontend

| Parte | Responsabilidade | Limite prático |
| --- | --- | --- |
| Start e Router | Rotas tipadas, validação da busca, carregamento, SSR público, metadados e limites de erro | Usar a API contratada inclusive no servidor. Sem acesso direto ao PostgreSQL ou cópia das regras em funções do Start |
| Cliente gerado | Tipos de requisição e resposta, funções HTTP, opções tipadas e hooks de Query e Mutation | Evitar DTOs manuais paralelos. Não parametrizar globalmente todo GET como mutação |
| Adaptador HTTP próprio | URL base confiável, sessão, proteção CSRF, idempotência, cancelamento e conversão de erros | Tratar status HTTP fora do sucesso como erro tipado, inclusive RFC 9457. Preservar status, cabeçalhos, corpo vazio e identificador de correlação |
| TanStack Query | Cache, carregamento, repetição permitida e invalidação após mutação | A rota e a tela compartilham as mesmas opções e [chaves de consulta](https://tanstack.com/query/latest/docs/framework/react/guides/query-keys). Nunca chamar um hook React em um loader |
| Componentes React | Acessibilidade, rascunho, foco, apresentação dos impedimentos e recuperação | Um formulário pode prever um total. Só a API confirma valor, permissão, pagamento ou reserva |

**Servidor e navegador.** No browser, encaminhar `/api` pela mesma origem da loja. Na renderização pública, o servidor do Start usa um endereço interno configurado para a API, resolve o host da loja em uma lista conhecida e envia apenas o contexto necessário. Não montar destinos a partir de uma URL recebida do cliente. O backend revalida loja e autorização em toda operação. Começar com dados privados carregados no navegador após autenticação. Não serializar credenciais, erros internos ou dados de outro usuário no HTML.

**Cache.** Criar um `QueryClient` por instância de roteador de cada requisição SSR, conforme a [integração Start e Query](https://tanstack.com/start/latest/docs/framework/react/guide/tanstack-query). Hidratar somente os dados públicos previstos. No navegador, manter o cliente estável enquanto durar o contexto. Centralizar a composição das chaves de Orval com loja, escopo de acesso, identidade opaca quando necessária, recurso e parâmetros normalizados. Nunca colocar senha ou token na chave. Na saída ou troca de loja, cancelar requisições antigas, descartar o cache privado e impedir que uma resposta atrasada reapareça na conta nova.

**Exemplo que a equipe precisa demonstrar.** A rota privada carrega a grade no navegador pela API contratada, depois da confirmação da sessão e do vínculo com o time. O componente lê a mesma consulta sem novo pedido enquanto ela estiver válida. Ana reserva a 10. A mutação atualiza a atribuição confirmada e invalida a grade da loja e do elenco envolvidos. Bia recebe `409`, mantém nome e tamanhos, vê opções atuais e escolhe outra camisa. A tela da loja vizinha não muda. Escritas financeiras exigem uma decisão explícita sobre repetição segura.

**Ensaio de aceitação.** Renderizar simultaneamente duas lojas com o mesmo identificador de produto e nomes diferentes. Verificar HTML, estado hidratado e cache após navegar. Fazer uma resposta antiga chegar após o logout. Alterar no esquema de teste um campo obrigatório, um `operationId` e o formato do erro. Exigir falhas identificáveis no diff, na geração, na compilação ou nos testes de consumidor, conforme a alteração.

### Revisão técnica do frontend

**Manter** TanStack Start, Router, Query, Orval, Vite+, shadcn/ui e Motion. **Retirar** a pré-carga privada indiscriminada, o cache duplicado entre rota e consulta e as tentativas automáticas para erros definitivos. **Acrescentar** testes de contrato do transporte, isolamento entre navegações e metas de experiência para loja e administração. Não há demanda demonstrada para outro gerenciador global de estado.

#### O que pode ser carregado em cada momento

| Superfície | Decisão de carregamento | Como provar |
| --- | --- | --- |
| Vitrine de uma loja | SSR com catálogo público, imagens dimensionadas e tema resolvido pelo host. Preço e disponibilidade na página são informativos até nova validação do servidor | Abrir duas lojas com o mesmo SKU e temas diferentes em paralelo. Conferir HTML antes de executar JavaScript e ausência de avisos de hidratação |
| Convite, escalação, conta e painéis | [SSR seletivo do Start](https://tanstack.com/start/latest/docs/framework/react/guide/selective-ssr) com `ssr: false` na árvore privada. Manter dados pessoais fora dos loaders ancestrais, do HTML e da prévia de compartilhamento. Adiar consultas privadas até confirmar a sessão e a loja | Abrir a URL privada diretamente, inclusive por pré-carregamento de link. Antes de autenticar, nenhum dado da equipe pode aparecer em HTML, estado serializado ou requisições de consulta |
| Estoque e dados financeiros | O TanStack Query controla atualização e invalidação. O loader usa as opções compartilhadas e a página lê o mesmo resultado. O roteador guarda a navegação, sem outra cópia independente dos saldos | Testar retorno por histórico, retomada da janela, troca de permissão e duas abas. Uma tela desatualizada sinaliza quando a última confirmação ocorreu |
| Troca de loja, saída ou sessão revogada | Interromper consultas da sessão anterior, descartar dados privados de Query, Router, formulários e caches persistentes, invalidar a navegação e criar novo contexto. Ignorar callbacks pertencentes à sessão anterior | Retardar uma consulta e uma mutação de A, trocar para B e só então entregar os resultados. Nenhuma notificação, dado ou redirecionamento de A alcança B |

Usar as [proteções de importação do Start](https://tanstack.com/start/latest/docs/framework/react/guide/import-protection) para restringir módulos do servidor. Conferir o artefato do cliente em busca de referências ao endereço interno e configurações privadas. O tema e os valores iniciais do navegador devem reproduzir o documento do servidor. Tratar qualquer [divergência de hidratação](https://react.dev/reference/react-dom/client/hydrateRoot) como defeito a investigar. Em toda consulta cancelável, encaminhar o [AbortSignal](https://tanstack.com/query/latest/docs/framework/react/guides/query-cancellation) até o transporte. Abortar a espera no navegador não desfaz uma operação já recebida pelo backend.

#### O contrato também inclui erros e cabeçalhos

O [Fetch](https://developer.mozilla.org/en-US/docs/Web/API/Fetch_API/Using_Fetch) pode resolver a promessa ao receber uma resposta HTTP de erro. Na integração com o [transporte do Orval](https://orval.dev/docs/reference/configuration/output/), testar a função gerada e o adaptador juntos. O adaptador preserva status e cabeçalhos úteis e rejeita erros antes que o TanStack Query os considere sucesso. Um erro de formato preserva o diagnóstico e não vira uma lista vazia.

| Cenário real | Comportamento de interface obrigatório |
| --- | --- |
| Consulta da loja retorna ETag e edição exige `If-Match` | Associar a revisão ao rascunho original. Uma atualização em segundo plano não pode substituir a versão que a pessoa leu. Em `400` por formato não aceito, preservar a edição e registrar falha do cliente. Em `412`, mostrar diferenças, preservar o rascunho e solicitar nova decisão. Em `428`, recuperar a referência ausente e sinalizar a falha do cliente |
| Resposta `204` ou `202` | Não interpretar corpo vazio como JSON. Mostrar o protocolo de uma operação aceita e acompanhar até estado terminal, com intervalo de consulta limitado e forma de retomar |
| Erros `401`, `403`, `409` ou `422` | Reautenticar uma vez quando necessário, retirar o acesso revogado, mostrar alternativas para o conflito ou ligar os erros aos campos correspondentes. Nenhuma repetição automática nesses casos |
| Queda de rede, `429` ou indisponibilidade temporária | Limitar as [repetições de leitura](https://tanstack.com/query/latest/docs/framework/react/guides/important-defaults), respeitar `Retry-After` quando presente e oferecer nova tentativa. Em pagamentos, consultar o protocolo ou [localizar a intenção original](#f2-retomar-a-compra-sem-ter-recebido-o-protocolo) se a resposta inicial se perdeu. Impedir reenvio automático e [primeira execução financeira adiada](#t6-reconectar-sem-disparar-uma-escrita-financeira) ao reconectar |
| Imagem ou tema da loja não carrega | Reservar dimensões da imagem e aplicar uma alternativa acessível. Usar tokens CSS validados e classes estáticas. [Tailwind](https://tailwindcss.com/docs/detecting-classes-in-source-files) precisa encontrar as classes completas durante o build |

**Exemplo de regressão obrigatória.** A pessoa edita o nome da loja na revisão 7. Uma consulta em segundo plano recebe a revisão 8, que outra pessoa salvou. O envio do formulário antigo continua levando a revisão 7. A API responde `412` e o texto digitado continua disponível para comparação. Testar a sequência com a API real e o cliente gerado.

#### F2. Retomar a compra sem ter recebido o protocolo

Antes da primeira confirmação, vincular ao carrinho uma referência opaca emitida pelo servidor, recuperável pela conta na loja. O contrato deve permitir localizar a intenção após recarregar, inclusive quando a resposta à confirmação nunca chegou. O servidor verifica titularidade, loja e permissão a cada consulta. A referência sozinha não autoriza acesso. Não pôr dados financeiros, credenciais ou segredos na URL.

| Interrupção simulada no checkout | O que a cliente encontra ao voltar |
| --- | --- |
| A confirmação não chegou à API | Após revalidar a intenção e confirmar que não existe pedido associado, oferecer nova tentativa consciente com a mesma intenção |
| O pedido foi gravado e a resposta se perdeu | Depois da autenticação, mostrar o pedido, o protocolo existente e o estado atual. Nenhuma cobrança nova |
| A consulta de recuperação ficou indisponível | Exibir a pendência e o caminho de atendimento. Manter a intenção e aguardar confirmação antes de qualquer nova tentativa |
| Outra conta usou o mesmo navegador | Descartar dados privados da conta anterior. A outra conta não pode consultar a operação |

Na entrega 03, executar os casos com recarga completa e com duas abas. Conferir no banco e no simulador a [unicidade da tentativa ativa](#b1-uma-tentativa-ativa-por-saldo-do-pedido). Uma compra concluída gera um pedido, uma obrigação e uma entrega. A reconexão nunca reenvia a escrita automaticamente.

#### T5. A consulta antiga chega depois da confirmação

Na entrega 03, atrasar o envio da aba A. Na aba B, consultar a intenção antes da gravação e reter a resposta de ausência. Confirmar a compra em A e depois liberar a resposta antiga para B. Ao retomar B, revalidar a mesma intenção antes de oferecer nova tentativa. Se a aba já conhece o sucesso, descartar a resposta anterior. Se não houver confirmação segura, mostrar pendência e atendimento. Verificar que existe um só pedido mesmo sem sincronização imediata entre abas.

#### D4. Retomar a devolução sem o primeiro protocolo

Na entrega 03, dar a cada solicitação de ajuste uma referência recuperável no histórico autorizado do pedido. Registrar o motivo, a linha quando aplicável, o montante e a situação. A referência pertence à solicitação e não concede acesso. Duas devoluções legítimas podem ter o mesmo valor. Revalidar conta, papel e loja antes da consulta ou repetição.

**Prova.** Solicitar um abatimento de R$ 30 em compra de R$ 100, sem cancelar peças. Aceitar na API e perder a resposta `202`. Recarregar o extrato, localizar o ajuste por teclado e leitor de tela e acompanhar seu resultado. A mesma intenção deve comprometer R$ 30 uma vez e gerar um único reembolso no simulador. Só apresentar a opção de novo ajuste após mostrar o estado do anterior.

**Quando a tentativa falha.** Reproduzir o caso de D1 com R$ 70 devidos em uma compra de R$ 100. No extrato, apontar a falha da tentativa, a devolução pendente de R$ 70 e os R$ 30 disponíveis para outros ajustes. Conferir as três informações pelo teclado e com leitor de tela. A ação de retomar deve usar a obrigação original. Após o pagamento, atualizar a situação sem gerar outra devolução.

Na entrega 06, repetir pelo atendimento. Solicitar deliberadamente outro abatimento autorizado de R$ 30 com referência própria. Conferir dois lançamentos distintos, total devolvido de R$ 60 e saldo líquido de R$ 40. O histórico deve permitir explicar a diferença entre repetição e nova decisão.

#### T6. Reconectar sem disparar uma escrita financeira

A partir da entrega 03, não enfileirar uma confirmação financeira para primeira execução automática quando a tela já está sem rede. Informar que a ação não foi enviada e exigir confirmação consciente ao voltar. Configurar e provar o comportamento no transporte e nas mutações. [Modo de rede e repetição no TanStack Query](https://tanstack.com/query/latest/docs/framework/react/reference/useMutation) são controles separados. Definir somente `retry: false` não demonstra a regra.

| Falha provocada | Prova ao reconectar |
| --- | --- |
| Solicitar estorno já desconectado | Zero escritas até nova confirmação. A mera reconexão não inicia a primeira execução |
| A requisição saiu e a conexão caiu | Consultar a referência de D4 antes de qualquer nova decisão. Se houver dúvida, preservar a pendência e impedir novo envio automático |

#### F3. Uma resposta tardia pertence à campanha de origem

Na entrega 04, identificar as consultas, os rascunhos e os efeitos de uma mutação pela loja, conta, campanha e inscrição de origem. Manter o vínculo quando a pessoa muda de página. Revalidar a consulta afetada mesmo que a tela já tenha mudado. Antes de apresentar um erro, alterar o formulário ou mover o foco, confirmar que o contexto, a tentativa e a versão do rascunho continuam ativos. Ver [chaves do TanStack Query](https://tanstack.com/query/latest/docs/framework/react/guides/query-keys) e [identidade do estado no React](https://react.dev/learn/preserving-and-resetting-state).

**Prova.** Pedir a camisa 10 na campanha A, navegar para a campanha B da mesma loja e digitar um nome. Entregar só então o `409` de A. O rascunho, a mensagem e o foco de B permanecem intactos. Repetir ficando em A e exigir o aviso com as alternativas disponíveis, preservando nome e tamanhos.

#### D5. Voltar à campanha depois de escolher outro número

Na entrega 04, manter a identidade da tentativa que pode alterar as mensagens, o foco e o rascunho. O retorno à mesma campanha recompõe loja, conta, campanha e inscrição. Esses quatro dados podem coincidir mesmo quando a pessoa já fez outra escolha.

1. Pedir a 10 na campanha A. O servidor recusa a disputa, mas o teste retém o `409`.
2. Navegar para B, voltar a A, escolher a 11 e receber a confirmação.
3. Entregar o `409` da tentativa pela 10. Permitir a revalidação dos dados de A sem substituir a 11 confirmada, alterar o foco, apagar campos ou anunciar um conflito superado.
4. Repetir sem nova tentativa, com o mesmo rascunho ativo. O conflito pertinente deve ser anunciado com as alternativas atuais.

#### F1. Conferir a arte antes de aprovar

Na entrega 05, a mesa de criação e a tela da capitã associam a identidade da prova, as revisões da arte e da grade, os arquivos de frente e costas, a descrição acessível e o ETag da leitura. Ao mudar a revisão, retirar a indicação de que a prova está pronta e identificar o que está carregando. Em uma comparação, indicar por texto qual versão será aprovada.

Habilitar o aceite apenas quando a representação escolhida estiver completa e vinculada à revisão indicada. Na forma visual, conferir o [carregamento das imagens](https://developer.mozilla.org/en-US/docs/Web/API/HTMLImageElement/decode). Na alternativa acessível, oferecer descrição equivalente da revisão atual, inclusive do patrocinador, e a grade correspondente. A pessoa deve poder conferir e confirmar pelo teclado e leitor de tela. No envio, o servidor valida a [precondição da revisão](#b5-uma-revisão-por-confirmação) e a autorização. [Conferência dos dados de uma transação](https://cheatsheetseries.owasp.org/cheatsheets/Transaction_Authorization_Cheat_Sheet.html).

**Prova.** Mostrar a frente da revisão 3, atrasar as costas, entregar fora de ordem uma resposta da revisão 2 e depois falhar ao carregar a nova imagem. Impedir que o conteúdo da 2 autorize a 3, ainda que o ETag já seja da 3. Repetir com a descrição desatualizada, depois com a alternativa correta. Uma nova mudança de grade durante a conferência também invalida a confirmação anterior.

#### T7. Duas provas com o mesmo número de revisão

Na entrega 05, criar provas distintas para as 15 azuis e as 10 brancas, ambas na revisão 3. Mostrar junto à confirmação e na alternativa textual a identidade da prova, os grupos, as quantidades e as revisões de arte e grade abrangidas. O servidor confere o mesmo escopo e o registra no aceite.

- Se a oferta prevê aceite por grupo, aprovar as 15 azuis deixa as dez brancas pendentes.
- Se exige aceite conjunto, mostrar os dois grupos e recusar confirmação incompleta, inclusive por chamada direta à API.

Conferir o escopo novamente na liberação da ordem. A política de aceite da arte e o acordo de entrega conjunta são decisões independentes.

#### Qualidade visual mensurável

Avaliar as três áreas com conteúdo representativo. No marketplace, medir a foto principal e a busca. Na confecção, medir a mudança de filtro e a conferência de uma peça. Na plataforma, medir a abertura de um extrato extenso. Carregar o código de painéis e editores por rota e manter imagens ampliadas fora do caminho inicial da vitrine. Conferir o que o navegador realmente baixou.

Usar como objetivos iniciais de campo os [Core Web Vitals](https://web.dev/articles/vitals) no percentil 75, separados por área e por dispositivo. A meta é LCP até 2,5 s para o conteúdo principal, INP até 200 ms para a resposta às interações e CLS até 0,1 para estabilidade visual. Antes de existir tráfego suficiente, comparar execuções repetidas em laboratório com aparelho, massa de dados e conexão documentados. Registrar as diferenças de JavaScript, imagens e tempo de interação por PR. Não declarar uma meta de campo atingida com uma única simulação.

**Revisão de acessibilidade.** Somar ao Impeccable os [testes de acessibilidade no Playwright](https://playwright.dev/docs/accessibility-testing) com axe-core, verificações manuais de teclado, zoom e leitor de tela. Conferir abertura e retorno de foco, erro por campo e [anúncio de mudanças de estado](https://www.w3.org/WAI/WCAG22/Understanding/status-messages.html) sem mover o foco da pessoa a cada atualização. A homologação inclui a camisa 10, a mesa de produção e um estorno em movimento normal e reduzido. As capturas devem usar navegador, fontes e dados controlados. Um relatório automatizado sem achados não comprova sozinho conformidade com WCAG.

## Ferramentas e versões

### Candidatas pesquisadas em 22/12/2026

As fontes confirmam publicações individuais. Ainda falta executar a combinação no sistema de destino. Na etapa de construção, gravar as versões exatas que passarem juntas, incluindo versões transitivas, imagens e ferramentas. A data de corte permite revisar o que mudou quando o projeto ou o futuro livro avançarem.

| Parte | Base candidata e fonte consultada | O que verificar antes de fixar |
| --- | --- | --- |
| Python | [CPython 3.15.3](https://www.python.org/doc/versions/) na distribuição padrão e [ciclo de suporte](https://devguide.python.org/versions/) | Pacotes binários, depuração, tipos e testes no sistema alvo. Considerar 3.14 suportado se houver incompatibilidade comprovada |
| API | [FastAPI 0.168.4](https://pypi.org/project/fastapi/0.168.4/) e [Pydantic 2.14.4](https://pypi.org/project/pydantic/2.14.4/) | OpenAPI, autenticação, validação, serialização e compatibilidade do cliente gerado. Seguir a [orientação de versões](https://fastapi.tiangolo.com/deployment/versions/) |
| Dados | [PostgreSQL 19](https://www.postgresql.org/support/versioning/), [SQLAlchemy 2.1.10](https://pypi.org/project/SQLAlchemy/2.1.10/), [Psycopg 3.3.10](https://pypi.org/project/psycopg/3.3.10/), [Alembic 1.20.1](https://pypi.org/project/alembic/1.20.1/) | Confirmar suporte do [driver](https://www.psycopg.org/psycopg3/docs/basic/install.html) e das extensões, migração, concorrência, restauração e desempenho. PostgreSQL 18 suportado é a alternativa a ensaiar |
| Interface | [React 19.3](https://react.dev/versions), [TypeScript 7.1](https://devblogs.microsoft.com/typescript/announcing-typescript-7-1/) com [strict](https://www.typescriptlang.org/tsconfig/strict.html), [Node.js 26 LTS](https://github.com/nodejs/Release) | Renderização, hidratação, formulários, inferência dos contratos e comportamento nos navegadores atendidos |
| Ferramentas do frontend | [Vite+ 1.11.1](https://github.com/voidzero-dev/vite-plus/releases/tag/v1.11.1) como referência da pesquisa, com [CLI local](https://viteplus.dev/guide/local-cli) e lockfile | Verificar a versão efetiva do executável local, integrar o roteador e provar que lint, tipos e formatação bloqueiam erros |
| Framework e estado remoto | [TanStack Start v1](https://tanstack.com/start/latest/docs/framework/react/build-from-scratch), Router, [Query v5](https://tanstack.com/query/latest/docs/framework/react/guides/query-keys) e [integração SSR](https://tanstack.com/start/latest/docs/framework/react/guide/tanstack-query) | Fixar patches e pacotes de integração compatíveis após verificar renderização simultânea, hidratação, navegação e expiração de sessão |
| Direção visual | [shadcn/ui para Start](https://ui.shadcn.com/docs/installation/tanstack), Tailwind CSS, [Motion para React](https://motion.dev/docs/react) e [Impeccable](https://impeccable.style/docs/cli/) | Validar tema por loja, hidratação, teclado, movimento reduzido e revisão visual dos painéis. Fixar as versões no contêiner web |
| Geração | [Orval](https://orval.dev/docs/guides/react-query/), Fetch, cliente React Query e [oasdiff](https://www.oasdiff.com/docs/getting-started) | Fixar a versão que produzir a mesma saída duas vezes em contêiner e passar nos testes de consumidor |

### Vite+ em todo o frontend

**Todos os comandos desta seção rodam nos contêineres do projeto**, inclusive no GitHub Actions. Na máquina, usar os [comandos curtos](#docker-do-desenvolvimento-à-produção).

**Sem ESLint e sem Prettier.** Centralizar a configuração no `vite.config.ts`. Habilitar explicitamente `lint.options.typeAware` e `lint.options.typeCheck` para o caminho de tipos do [vp check](https://viteplus.dev/guide/check). Manter o bloco `fmt` e as regras de lint no mesmo local. A equipe revisará apenas as exceções necessárias para arquivos gerados.

| Atividade | Fluxo que o projeto deverá oferecer |
| --- | --- |
| Instalação reproduzível | [`vp install --frozen-lockfile`](https://viteplus.dev/guide/install) com a versão do gerenciador registrada |
| Desenvolvimento | [`vp dev`](https://viteplus.dev/guide/dev) com o [plugin Vite do TanStack Start antes do plugin React](https://tanstack.com/start/latest/docs/framework/react/build-from-scratch). Validar atualização a quente no contêiner |
| Formatar e diagnosticar | [`vp fmt` com Oxfmt](https://www.viteplus.dev/guide/fmt), [`vp lint` com Oxlint](https://viteplus.dev/guide/lint) e `vp check --fix` para correções locais revisáveis |
| Conferência sem edição | `vp check --continue-on-error` em CI. Confirmar falha com um arquivo mal formatado, uma infração inequívoca de lint e uma atribuição de tipo inválido, separadamente |
| Comportamento | [`vp test` com Vitest](https://viteplus.dev/guide/test) em modo de execução única na CI, Testing Library para interações e Playwright para jornadas no navegador |
| Entrega | [`vp build`](https://viteplus.dev/guide/build) para cliente e servidor. Validar o [destino Node do Start com Nitro](https://tanstack.com/start/latest/docs/framework/react/guide/hosting) e servir o resultado na imagem final. Se o adaptador exigir tarefa adicional, registrá-la em `vp run build` |

### Python e integração contínua

- [uv](https://docs.astral.sh/uv/concepts/projects/sync/) mantém ambiente e lockfile revisados. A integração rejeita lockfile desatualizado com `uv sync --locked` e executa as verificações no ambiente sincronizado.
- [Ruff](https://docs.astral.sh/ruff/linter/) faz lint com `ruff check` e [formatação](https://docs.astral.sh/ruff/formatter/) com `ruff format --check`. Aplicar correções localmente e inspecionar o diff. [mypy](https://mypy.readthedocs.io/en/stable/existing_code.html) em modo estrito no código próprio. Toda exceção precisa de escopo e motivo.
- Executar pytest, contratos de importação, PostgreSQL real em serviço descartável do Compose, migrações, geração OpenAPI, verificações de frontend, build e jornadas críticas. As mesmas verificações precisam funcionar em máquina local sem depender de minutos pagos de CI.
- A cada mudança, revisar permissões do fluxo, versões das ações e exposição de segredos. Usar privilégio mínimo e separar validação de implantação. [Segurança de automações](https://docs.github.com/pt/actions/reference/security/secure-use) e [CI com Vite+](https://viteplus.dev/guide/ci).

### Como chegar a 2027 sem congelar a stack

1. Na aprovação do projeto técnico, conferir as [versões de Python](https://devguide.python.org/versions/), o [calendário de Node](https://github.com/nodejs/Release), a [política do PostgreSQL](https://www.postgresql.org/support/versioning/) e as [notas do Vite+](https://github.com/voidzero-dev/vite-plus/releases). Gravar combinação validada, data, sistema e comandos reproduzíveis.
2. Acompanhar avisos de segurança continuamente. Mensalmente, revisar dependências em mudanças pequenas. A cada trimestre, testar a próxima combinação em ambiente descartável, incluindo uma atualização a partir da versão anterior.
3. O [PEP 826](https://peps.python.org/pep-0826/) prevê Python 3.16 para outubro de 2027. Reavaliar quando houver versão estável e suporte das dependências. Verificar também a transição de manutenção do Node 26. Uma versão futura não entra como pré-requisito do produto.
4. Antes do piloto, da aprovação do software e da redação do livro, refazer a instalação limpa e a restauração. Registrar o que foi mantido ou atualizado e por quê. A edição futura precisa remeter a uma revisão reproduzível.


## Docker do desenvolvimento à produção

**Pré-requisitos da máquina de desenvolvimento.** Git e Docker com o comando `docker compose` e BuildKit, além dos componentes que o sistema operacional exigir. Verificar recursos e versões suportadas de [Compose](https://docs.docker.com/compose/intro/history/) pelo diagnóstico do projeto. Em Linux, prever [Docker Engine e plugin Compose](https://docs.docker.com/compose/install/linux/). Em outros sistemas, documentar a opção suportada e suas condições de uso, inclusive as [regras do Docker Desktop para empresas](https://docs.docker.com/subscription-billing/desktop-license/). A pessoa pode usar o editor de sua preferência. A instalação do projeto não exigirá Node.js, npm, Python, uv, PostgreSQL, Make, just, jq ou navegadores de teste no computador.

### O primeiro dia de uma pessoa nova

Depois de clonar e entrar na pasta, a pessoa roda `./dev up` ou, no Windows, `.\dev.cmd up`. O comando confere o Docker, constrói as imagens necessárias, [sincroniza as dependências da revisão ativa](#t10-alternar-branches-sem-perder-o-trabalho-local), prepara a configuração local ignorada pelo Git, aguarda o banco, aplica as migrações, insere dados fictícios idempotentes e informa os endereços da vitrine, do painel, da API e da caixa postal de testes. Repeti-lo preserva o trabalho local. Na primeira execução, é preciso acesso aos registros de imagens e pacotes. Para os subdomínios de demonstração, testar nomes sob `localhost` e documentar a resolução local quando o sistema exigir.

**Por que scripts curtos.** Um pequeno lançador POSIX e outro para o shell nativo do Windows repassam a operação ao Docker Compose e ao Git. As tarefas do projeto rodam em serviços ou imagens de ferramentas. Manter uma lista comum de comandos e conferir a equivalência dos lançadores. Se houver um Makefile interno, ele roda dentro da imagem. Nada de instalar dependências por fora, montar o socket do Docker no contêiner da aplicação ou exigir uma configuração de IDE para conseguir trabalhar.

| Comando proposto | O que executa no ambiente Docker |
| --- | --- |
| `./dev help` e `./dev doctor` | Listar operações e verificar Engine, Compose, permissões, arquitetura, espaço, resolução local e portas. Diagnóstico sem imprimir segredos |
| `./dev up` e `./dev down` | Iniciar o ambiente completo ou parar os serviços sem apagar os dados locais |
| `./dev logs api` e `./dev logs web` | Acompanhar o serviço escolhido com filtragem de informações sensíveis |
| `./dev fmt` e `./dev lint` | Formatar código próprio com Ruff e Vite+ ou conferir formatação, lint, tipos e arquitetura sem editar arquivos |
| `./dev test` e `./dev test web` | Executar os testes rápidos de ambos os lados ou selecionar uma área. Permitir também `api` |
| `./dev integration` e `./dev e2e` | Criar banco e serviços isolados por execução, migrar, iniciar navegadores em contêiner e devolver o código de saída real |
| `./dev contract` e `./dev contract-check` | Gerar OpenAPI e cliente ou verificar diferenças e compatibilidade sem modificar o diretório de trabalho |
| `./dev migration nome` e `./dev migrate` | Preparar uma revisão do Alembic para inspeção e aplicar as migrações no ambiente local |
| `./dev arch` | Conferir dependências de módulos e camadas em Python, fronteiras de funcionalidades e ciclos de importação em TypeScript |
| `./dev ui-check` | Executar o detector do Impeccable e as verificações de componentes, acessibilidade e regressão visual em ambiente controlado |
| `./dev check` | Executar os mesmos critérios obrigatórios de qualidade da CI para o código, incluindo arquitetura, verificação visual automatizada, contrato, testes e construção das imagens |
| `./dev smoke` | Subir imagens finais em ambiente descartável e verificar migração, prontidão, SSR, tarefa e encerramento |
| `./dev restore-test` | Restaurar uma cópia fictícia em ambiente auxiliar, verificar integridade e medir a recuperação |

O lançador deve funcionar a partir de um clone limpo, repassar argumentos sem interpretá-los como comandos arbitrários e devolver falha se uma etapa falhar. A CI usa as mesmas tarefas separadamente para mostrar qual delas falhou. A limpeza automática fica restrita aos recursos descartáveis da execução identificada. Nenhum comando rotineiro deve remover os volumes de desenvolvimento ou aceitar a configuração de produção.

### Como separar os ambientes

| Arquivo ou imagem | Finalidade e restrições |
| --- | --- |
| `compose.yaml` | Serviços, redes, dependências, volumes e verificações de saúde comuns. Sem bind mounts de desenvolvimento ou segredos padrão aproveitáveis em produção |
| `compose.dev.yaml` | Edição do código com atualização em tempo real, dependências em volumes Linux, ferramentas, e-mail local e provedor fictício. Expor à máquina apenas o necessário em loopback |
| `compose.ci.yaml` | Projeto Compose único por execução e job, banco PostgreSQL e armazenamento descartáveis. Evitar portas fixas, nomes de contêiner globais e acesso a volumes de desenvolvimento |
| `compose.prod.yaml` | Imagens identificadas por digest, configuração externa, limites, reinício controlado e rede privada. Sem montagem do código-fonte, depurador, dados fictícios ou simuladores |
| `api/Dockerfile` | Estágios para dependências, desenvolvimento, testes e execução mínima. API e trabalhador usam a mesma imagem com comandos diferentes. Migração como processo único e versionado |
| `web/Dockerfile` | Instalação bloqueada, construção com Vite+ e estágio de execução do servidor SSR do Start em Node. Incluir somente a saída e as dependências necessárias para servir o build |
| Imagens auxiliares | Orval, comparador de contratos, navegadores Playwright e utilitários nas imagens apropriadas. Uso descartável em desenvolvimento e CI |

Aplicar explicitamente o arquivo base e apenas o complemento do ambiente escolhido. Inspecionar a configuração resolvida sem expor valores sensíveis. A escolha segue o guia de [Compose em produção](https://docs.docker.com/compose/how-tos/production/) e a [construção em múltiplos estágios](https://docs.docker.com/build/building/multi-stage). O primeiro destino é um servidor Docker com operação e capacidade demonstradas. Alta disponibilidade entre máquinas exige outra decisão e orçamento.

```mermaid
flowchart TD
    B["PostgreSQL pronto"] --> M["Migração única"]
    M -->|Sucesso| A["FastAPI"]
    M -->|Sucesso| W["Trabalhador"]
    M -->|Falha| F["Bloquear a nova versão"]
    A --> R["Verificar prontidão"]
    W --> R
    S["Servidor SSR do Start"] --> R
    R --> T["Testar loja e tarefa"]
    T -->|Aprovado| L["Liberar tráfego"]
```

A ordem de subida usa [healthchecks e condições de dependência](https://docs.docker.com/compose/how-tos/startup-order/). Esperar o banco saudável, exigir conclusão bem-sucedida da migração e verificar prontidão dos consumidores. Após o início, prever reconexão com limite de espera e encerramento gracioso. O processo de tarefas precisa parar de assumir trabalho novo antes de encerrar. O banco persiste em volume protegido, com cópias externas e restauração ensaiada.

**Condições para confiar nas imagens.** Executar como usuário sem privilégios nos serviços da aplicação, fixar imagens de base por digest com atualização revisada e usar [.dockerignore e boas práticas de build](https://docs.docker.com/build/building/best-practices/). Separar dependências de desenvolvimento, não embutir credenciais em argumentos, camadas, frontend ou cache. Entregar [segredos por serviço](https://docs.docker.com/compose/how-tos/use-secrets/) por um mecanismo autorizado no destino. Os arquivos de origem desses segredos também precisam de proteção.

**Prova de portabilidade.** Em máquinas limpas de Linux e Windows com Docker para contêineres Linux, executar a entrada rápida, editar nos dois lados, gerar o cliente, testar, parar e reiniciar. Conferir proprietário dos arquivos em Linux, finais de linha, caminhos com espaço e persistência. Repetir em macOS e ARM64 antes de declarar suporte a essas combinações. Um guia de instalação que peça uma ferramenta do projeto no host falha nesse teste.

#### T10. Alternar branches sem perder o trabalho local

Na fundação, a equipe precisa conseguir trocar de revisão no mesmo clone usando apenas Git e Docker. Um [volume de dependências já preenchido](https://docs.docker.com/engine/storage/volumes/#mounting-a-volume-over-existing-data) pode ocultar o conteúdo instalado na imagem nova. Antes de subir os processos, `./dev up` e o equivalente no Windows devem sincronizar as dependências Python e frontend com os lockfiles ativos. Se houver necessidade de reconstruir volumes, renovar somente os de dependências. Preservar banco, arquivos e trabalho local.

**Prova.** Em 01.2, preparar duas revisões de ensaio A e B com lockfiles diferentes e esquema de dados compatível. Alternar A → B → A. A cada troca, rodar o comando de entrada e conferir as versões efetivas nos contêineres. Em 01.4, repetir com um registro persistente da loja, regenerar o contrato e o cliente e comparar com os artefatos da revisão ativa. Confirmar que o registro foi preservado. Na entrega 03, repetir com um pedido fictício.

### Revisão técnica da infraestrutura

**Manter** Git, Docker e Compose como base de desenvolvimento. Manter GitHub Actions, imagens imutáveis, entrega por PR e um servidor inicial enquanto os ensaios de recuperação e capacidade sustentarem essa escolha. **Retirar** qualquer dependência de serviços de desenvolvimento em produção, o segundo build do mesmo SHA para publicação e a suposição de que Compose oferece troca de versão sem interrupção. **Acrescentar** os controles a seguir antes da primeira homologação externa.

#### Persistência, rede e limites

| Recurso | Decisão de operação | Ensaio que precisa passar |
| --- | --- | --- |
| PostgreSQL 19 ou 18 | Para a [imagem oficial a partir da versão 18](https://github.com/docker-library/docs/blob/master/postgres/README.md), montar o volume nomeado em `/var/lib/postgresql` e preservar o diretório de dados específico da versão. Confirmar a localização efetiva da instância. Uma troca de versão principal exige migração ensaiada | Criar um pedido, recriar o contêiner com o mesmo volume, conferir o pedido e depois restaurar uma cópia em outro volume isolado. Uma simples reinicialização é insuficiente para essa prova |
| Entrada HTTP | Usar um proxy com TLS e hosts cadastrados. A entrada pública serve Start e encaminha `/api` à FastAPI. Aceitar [cabeçalhos encaminhados](https://fastapi.tiangolo.com/advanced/behind-a-proxy/) somente do proxy confiável e substituir os recebidos de clientes externos | Testar domínios de duas lojas, host desconhecido, redirecionamento e geração de URLs. Nenhuma porta de banco ou ferramenta administrativa publicada na internet |
| Rede interna | Resolver os serviços pelos [nomes do Compose](https://docs.docker.com/compose/how-tos/networking/). Separar a rede de entrada da rede de dados. Somente API, trabalhador e processos autorizados de migração e recuperação alcançam o banco | Recriar um serviço com novo endereço e demonstrar reconexão limitada. O processo do frontend não recebe a credencial PostgreSQL |
| Saúde e capacidade | Separar processo vivo, prontidão para atender e saúde de dependências externas. Aplicar [limites de recursos](https://docs.docker.com/engine/containers/resource_constraints/), prazo máximo de requisição, fila limitada e contrapressão para tarefas | Simular saturação do pool, atraso de um provedor e queda de um trabalhador. Registrar espera e erros sem iniciar uma sequência de reinicializações |
| Disco e relatórios | Aplicar [rotação de logs](https://docs.docker.com/engine/logging/configure/), limitar temporários, acompanhar arquivos, volumes e crescimento do WAL. Reservar espaço para restauração. Expurgar somente dados cobertos pela política de retenção | Encher de forma controlada um volume descartável, receber alerta e demonstrar a retomada. Conferir que logs e relatórios não contêm sessões, endereços ou artes privadas |
| Segredos | Usar [montagens de segredo durante o build](https://docs.docker.com/build/building/secrets/) quando indispensáveis, segredos por serviço na execução e credenciais diferentes por ambiente. Rotacionar sem reconstruir imagens | Inspecionar imagem, histórico, bundle, configuração e logs em busca de marcadores fictícios. Nenhum segredo real participa do teste |

**Orçamento de conexões.** Somar, por instância do banco, os limites de todos os [pools de conexão](https://docs.sqlalchemy.org/en/21/core/pooling.html) por processo, incluindo estouro permitido. Acrescentar migração, tarefas administrativas e a eventual convivência de duas versões. O total deve caber nas [conexões disponíveis do PostgreSQL](https://www.postgresql.org/docs/19/runtime-config-connection.html), preservando margem de operação e os slots reservados. Exemplo de ensaio com dois processos de API de oito conexões cada, um trabalhador de quatro e quatro conexões operacionais. O consumo máximo planejado é 24. Com duas versões completas de aplicação e a mesma reserva operacional, sobe para 44. Ajustar pelos resultados medidos.

#### Como atualizar sem prometer disponibilidade inexistente

Uma atualização comum do [Docker Compose em um servidor](https://docs.docker.com/compose/how-tos/production/) pode recriar contêineres e interromper requisições. O destino inicial admite uma janela controlada e medida, sujeita à aprovação do operador. Se a janela exceder o orçamento de disponibilidade, ensaiar duas versões lado a lado com troca pelo proxy e capacidade comprovada antes de assumir essa meta. Duas versões na mesma máquina continuam vulneráveis à perda do servidor.

1. Identificar o ambiente e obter uma trava de implantação também no destino. Comparar a versão atual com a esperada, conferir espaço, cópia recuperável e compatibilidade do esquema. Em divergência, interromper e investigar. Validar a [composição exata do manifesto](#i5-promover-a-versão-homologada-como-um-conjunto) antes de permitir a migração.
2. Aplicar migração aditiva uma vez pela imagem aprovada, com [espera e execução limitadas](#i7-migração-aditiva-sob-disputa). Verificar a revisão real e preservar a leitura pela versão anterior. Nunca executar reversão destrutiva automática de banco. Uma mudança incompatível pede plano de transição próprio.
3. Drenar os trabalhos antigos e suspender a captura de novas tarefas pelo trabalhador substituído. Testar a versão candidata sem permitir que o ensaio dispare e-mails ou pagamentos reais. Conferir a compatibilidade das mensagens que já estão na fila.
4. Liberar tráfego e consumo das tarefas apenas depois da prontidão, registrar duração e observar erro, latência, fila e saldos. Se a versão falhar, reativar os digests anteriores somente após confirmar [compatibilidade com as escritas e mensagens da candidata](#t11-reverter-depois-da-primeira-escrita-da-versão-nova). Se a reversão do código for insegura, manter contenção e aplicar o procedimento de recuperação aprovado.
5. Guardar o resultado da implantação com identificador, ambiente, versões antes e depois, revisão de banco, responsável e sinais observados. Um workflow verde sem confirmação no destino não encerra o procedimento.

#### I7. Migração aditiva sob disputa

Mesmo uma mudança compatível pode precisar de um [bloqueio exclusivo na tabela](https://www.postgresql.org/docs/19/sql-altertable.html). Ajustar `lock_timeout` e `statement_timeout` na [sessão da migração](https://www.postgresql.org/docs/19/runtime-config-client.html) conforme a janela autorizada, com espera pelo bloqueio menor que o limite de execução. Controlar também o tempo da operação inteira. A trava de implantação só serializa implantações.

**Prova.** Em ambiente isolado, manter aberta uma transação que impeça a alteração da tabela. Enquanto a migração espera, medir requisições, latência e erros da versão anterior. Ao atingir o limite, exigir interrupção controlada, nenhum tráfego na candidata e serviço anterior dentro da janela acordada. Liberar a transação, conferir a revisão do Alembic e repetir. A alteração deve ser aplicada uma única vez. Exercitar com a primeira migração que altere uma tabela existente e repetir no ensaio da entrega 07.

#### T11. Reverter depois da primeira escrita da versão nova

Na entrega 07, complementar a falha de migração com uma falha posterior à abertura do tráfego. Em ambiente isolado, promover a versão B sobre a A, deixar B gravar um estado de pedido e uma mensagem de saída e então provocar uma indisponibilidade. Conter o tráfego e a captura de tarefas até decidir o destino.

| Capacidade de A sobre os dados de B | Resultado exigido antes da retomada |
| --- | --- |
| A não entende o estado ou a mensagem | Impedir que A receba tráfego ou consuma a fila. Preservar os registros, ensaiar uma versão corretiva pelo fluxo protegido e conferir a recuperação antes de reabrir |
| A consegue ler, alterar o estado e processar a mensagem | Reativar os digests compatíveis. Conferir no destino a leitura, a próxima alteração do pedido e um único efeito da tarefa, inclusive após repetição |

Registrar versão de banco, identidade das imagens, mensagens pendentes, saldos e decisão do operador. Uma versão anterior pode iniciar corretamente e ainda ser incapaz de interpretar uma mensagem gravada pela nova.

## Trabalho em equipe

### O conjunto mínimo que deve acompanhar o repositório

Manter API, frontend e contratos no mesmo repositório público do produto, separado do leitor Tucanuvem e do acervo. Assim uma única revisão pode atualizar a API, o cliente gerado, as telas, as migrações e as provas de compatibilidade. A documentação desse repositório conterá instruções técnicas e dados fictícios próprios. O texto do futuro livro e as informações privadas de operação permanecem separados.

| Artefato versionado | Responsabilidade |
| --- | --- |
| `README.md` e `CONTRIBUTING.md` | Entrada rápida, comandos curtos, mapa dos módulos, como reproduzir uma falha, abrir uma branch, pedir revisão e atualizar o contrato |
| `.editorconfig` e `.gitattributes` | UTF-8, espaços e newline final, LF para scripts POSIX e regra explícita para lançadores Windows. Manter o bit executável dos scripts no Git |
| `.gitignore`, `.dockerignore` e `.env.example` | Manter fora do Git e dos builds as credenciais, caches, volumes, dados locais e relatórios. Usar apenas nomes e valores fictícios seguros no exemplo |
| `api/pyproject.toml` e `api/uv.lock` | Dependências, grupos de teste, Ruff, tipos, pytest, cobertura e contratos de importação com escopo coerente |
| `web/package.json`, lockfile único, `tsconfig.json` e `vite.config.ts` | Versão do gerenciador, scripts internos, TypeScript estrito, Vite+, Oxfmt, Oxlint e Vitest |
| `contracts/`, `web/orval.config.ts` e saída gerada | Contrato revisável, geração determinística e mudanças rastreáveis entre API e cliente |
| `PRODUCT.md`, `DESIGN.md` e `docs/interface.md` | Registrar tarefas, identidade visual, movimento, referências, critérios e evidências por tela. O README público explica a intenção e mostra os resultados nas três áreas |
| `.github/` | Modelo de PR, responsáveis por área, regras de proteção reproduzíveis, workflows e atualização assistida de dependências |
| `docs/` | Plano de execução, decisões, glossário, comandos, migrações, procedimentos de entrega e recuperação. Manter uma versão canônica de cada instrução |

### Como duas pessoas trabalham na mesma funcionalidade

1. Descrever em uma issue o comportamento, exemplos aceitos e recusados, os efeitos em outras lojas e como reverter. Delimitar uma mudança pequena. Abrir branch curta a partir da `main` atual e um PR em rascunho.
2. Para uma alteração de API, revisar primeiro o contrato proposto. A interface pode usar dados fictícios correspondentes aos exemplos. A equipe da API escreve primeiro os testes de comportamento. A versão pronta deve demonstrar cliente e servidor reais juntos.
3. Rodar as verificações nos contêineres e apresentar no PR motivação, issue, evidência dos testes, telas quando aplicável, diferenças de contrato, migração, riscos, observabilidade, recuperação e documentos afetados. Para cada regra nova ou corrigida, registrar o exemplo que falhou antes da mudança e o resultado depois, com o identificador do critério correspondente quando houver.
4. Designar responsáveis por contratos, módulos financeiros, plataforma, imagens e workflows com [CODEOWNERS](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/customizing-your-repository/about-code-owners) e revisão do próprio arquivo. O revisor tenta invalidar pelo menos uma hipótese de negócio. Endereçar comentários e testar novamente antes do merge.
5. Atualizar ferramentas e bases junto às mudanças compatíveis da etapa, preservando a possibilidade de recuo. Agrupar apenas versões compatíveis, testar a atualização dos lockfiles e conferir a geração do contrato. Um robô de dependências passa pelas mesmas proteções que um colaborador.

**Exercício de equipe.** Uma pessoa altera a API de reserva. Outra, usando apenas o contrato e os exemplos, prepara a tela de conflito. Na revisão, trocar os papéis e reproduzir a jornada a partir de um clone limpo. Verificar se a descrição do PR contém informação suficiente para diagnosticar e desfazer o problema sem chamar o autor.

## GitHub Actions e proteção da main

**Regra de entrega. Toda mudança na `main` passa por pull request.** Inclui documentação, dependências, arquivos gerados, correções urgentes, reversões de código e os próprios workflows. A regra precisa estar ativa no servidor GitHub antes de admitir código do projeto. A integração contínua (CI) informa o resultado dos testes. A entrega contínua (CD) prepara a versão para promoção. O ruleset do repositório é quem recusa um push direto.

### O que aproveitar da Loja Ágil

A referência de equipe é [aluiziodeveloper/api-loja-agil](https://github.com/aluiziodeveloper/api-loja-agil), revisão `9e263cba3db199e3f9faad919591ef9e66c02385`, de 12/11/2026. A leitura dos arquivos permite verificar a intenção do projeto. A configuração efetivamente ativa no GitHub do autor não foi auditada.

| Evidência na revisão consultada | Adaptação ao marketplace |
| --- | --- |
| [ADR 0007](https://github.com/aluiziodeveloper/api-loja-agil/blob/9e263cba3db199e3f9faad919591ef9e66c02385/docs/adr/0007-pull-request-workflow.md), [modelo de PR](https://github.com/aluiziodeveloper/api-loja-agil/blob/9e263cba3db199e3f9faad919591ef9e66c02385/.github/pull_request_template.md) e [título convencional](https://github.com/aluiziodeveloper/api-loja-agil/blob/9e263cba3db199e3f9faad919591ef9e66c02385/.github/workflows/pr-title.yml) | Mudanças pequenas, PR vinculado ao plano, título que descreve o resultado e squash merge com histórico legível |
| [Ruleset da main](https://github.com/aluiziodeveloper/api-loja-agil/blob/9e263cba3db199e3f9faad919591ef9e66c02385/.github/ruleset-main.json) | A referência exige PR e aceita zero aprovações humanas. Propomos uma revisão independente para equipe com pelo menos um revisor elegível além do autor, mantendo um modo individual explícito |
| [CI](https://github.com/aluiziodeveloper/api-loja-agil/blob/9e263cba3db199e3f9faad919591ef9e66c02385/.github/workflows/ci.yml) | Separar formatação, lint, tipos, arquitetura, testes, integração, E2E e build. O arquivo de ruleset da referência não inclui o job E2E entre os obrigatórios. Aqui ele e o contrato serão exigidos |
| [Compose](https://github.com/aluiziodeveloper/api-loja-agil/blob/9e263cba3db199e3f9faad919591ef9e66c02385/compose.yaml) e [CD](https://github.com/aluiziodeveloper/api-loja-agil/blob/9e263cba3db199e3f9faad919591ef9e66c02385/.github/workflows/cd.yml) | Banco saudável, migração antes da aplicação, ensaio da imagem final, validação do encerramento e publicação no GHCR. Usar imagens de API e frontend, com testes dos dois lados e do trabalhador |
| [Mutações](https://github.com/aluiziodeveloper/api-loja-agil/blob/9e263cba3db199e3f9faad919591ef9e66c02385/.github/workflows/mutation.yml) e [atualizações](https://github.com/aluiziodeveloper/api-loja-agil/blob/9e263cba3db199e3f9faad919591ef9e66c02385/.github/dependabot.yml) | Rotina semanal e sob demanda para operações caras, atualização de dependências por PR. Regressão crítica conhecida bloqueia promoção até correção |

A referência instala Node no runner, emprega Prisma e oferece implantação opcional em Render. O marketplace executará as ferramentas da aplicação em Docker também no GitHub Actions. Adotar a organização observada com arquivos próprios adequados a Python, PostgreSQL, Vite+ e TanStack.

### Ativar e comprovar a proteção

1. **Repositório público autorizado.** Depois da aprovação do planejamento, na etapa 01.1, usar a CLI `gh` fornecida pelo mise para [criar o repositório público](https://cli.github.com/manual/gh_repo_create) do produto na conta de destino. Conferir conta autenticada, nome livre e destino, sem exibir credenciais. A criação pode usar `mise exec -- gh repo create DONO/NOME --public`, substituindo os marcadores. O [GitHub Free permite rulesets em repositórios públicos](https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-rulesets/about-rulesets). O mise e o gh são ferramentas de administração usadas pelo responsável por essa etapa. Não são pré-requisitos para quem clona e desenvolve com Git e Docker.
2. **Fundação.** Inicializar a referência `main` com um commit vazio, sem arquivos do projeto. Aplicar o ruleset pela [API de regras do GitHub](https://docs.github.com/en/rest/repos/rules) com `gh api` e conferir as regras efetivas antes de abrir o primeiro PR. Nele, versionar os workflows, scripts e `.github/ruleset-main.json`. Seguir o [procedimento de ativação](#i1-proteger-o-primeiro-pr-a-partir-da-base-vazia) antes de mesclar. A configuração versionada e a ativa precisam corresponder. Enviar somente código e material público autorizado do produto. Excluir o acervo, o futuro manuscrito, dados reais, chaves, arquivos privados e histórico de outros clones.
3. **Configuração.** Aplicar [Require a pull request before merging](https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-rulesets/available-rules-for-rulesets) com proteção ativa, sem atores de bypass, inclusive para administradores e automações. Impedir exclusão e force push, exigir resolução de conversas, branch atualizada com a base e apenas squash merge. Proteger alterações em workflows e scripts de entrega por revisão especializada. Limitar quem pode alterar as próprias regras e conferir periodicamente se continuam ativas.
4. **Revisão.** Em equipe, exigir uma aprovação de outra pessoa, dispensar aprovações antigas após alterações e exigir a aprovação do responsável elegível nos caminhos protegidos por [revisão especializada](#t8-comprovar-a-aprovação-do-responsável-pelo-arquivo). Se houver somente uma pessoa disponível no repositório, registrar explicitamente o modo individual de zero aprovações humanas com PR e todos os checks obrigatórios, como na referência. Não contabilizar revisão da própria autoria como revisão independente.
5. **Evidência.** Em repositório descartável autorizado com configuração equivalente, testar que push comum é recusado, que um PR com contrato quebrado ou E2E vermelho não permite merge e que o PR corrigido entra por squash. No remoto do produto, conferir regras ativas, proteção contra exceções, checks e PR associado ao commit. Nunca testar um desvio de proteção diretamente na `main` do produto.

#### I1. Proteger o primeiro PR a partir da base vazia

- **01.1 e 01.2.** Conferir a proteção de `main` e abrir o PR de fundação em rascunho. Incluir `CODEOWNERS` e proteger o próprio arquivo. O [GitHub consulta a versão que está na base](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/customizing-your-repository/about-code-owners). Em equipe, solicitar manualmente a revisão especializada do primeiro PR, inclusive dos workflows e dos scripts de entrega. Registrar quem revisou a versão final. No modo individual, documentar zero aprovações independentes.
- **01.3 a 01.5.** Executar o fluxo inteiro sobre a primeira funcionalidade real. Para configurar cada check obrigatório, obter [sucesso no repositório nos últimos sete dias](https://docs.github.com/en/pull-requests/how-tos/merge-and-close-pull-requests/troubleshooting-required-status-checks). Conferir nomes únicos, [aplicação de origem](https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-rulesets/available-rules-for-rulesets) e regras efetivas. Retirar o rascunho para a revisão final. Antes do squash, conferir o SHA atual, os resultados, as conversas resolvidas e as aprovações aplicáveis.
- **Contraprova.** Na cópia descartável autorizada, repetir desde a base vazia. Depois de vincular os checks, introduzir uma revisão com E2E vermelho e exigir bloqueio. Corrigir a revisão e concluir pelo caminho protegido. No segundo PR elegível da equipe, já fora de rascunho, alterar arquivo coberto e conferir a solicitação automática de revisão. Não exigir esse segundo PR para encerrar o primeiro.

#### T8. Comprovar a aprovação do responsável pelo arquivo

Na entrega 01, manter a revisão manual de I1 para a base vazia. Em equipe, após a entrada de `CODEOWNERS` na base, configurar a [aprovação obrigatória do responsável](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/customizing-your-repository/about-code-owners#codeowners-and-branch-protection) para workflows, scripts de entrega e o próprio arquivo de responsáveis. Garantir um revisor elegível além do autor. Preservar o modo individual explicitamente documentado quando só houver uma pessoa.

**Prova em equipe.** Após o primeiro merge, abrir o PR posterior elegível em repositório descartável autorizado e alterar um workflow protegido. Conferir solicitação automática, regra efetiva e revisão corrente. Com os demais requisitos atendidos e nenhuma aprovação, verificar que o merge segue bloqueado.

- **Com dois participantes**, o responsável elegível, diferente do autor, aprova a revisão atual. Conferir a liberação. Registrar que esse ensaio, isoladamente, não distingue a exigência especializada de uma aprovação genérica.
- **Com um terceiro participante habilitado a revisar, mas sem responsabilidade pelo arquivo**, antes da aprovação especializada obter apenas a aprovação dele. Comprovar que o merge permanece bloqueado. Então o responsável elegível aprova e a equipe verifica a liberação.

Registrar as evidências do cenário disponível. A falta de um terceiro participante não autoriza retirar a exigência de aprovação especializada em equipe.

### O que bloqueia o merge

Manter as entradas em `.github/workflows/`. O arquivo `pr-title.yml` valida o título, `ci.yml` coordena verificações e chama o fluxo reutilizável `cd.yml` somente no caminho autorizado da `main`. O arquivo `mutation.yml` roda por agenda ou solicitação. Os nomes dos checks publicados devem corresponder aos nomes exigidos no ruleset. Mudanças de nome precisam de transição coordenada para não travar a fila de PRs.

```mermaid
flowchart TD
    P["Branch curta e PR para main"] --> C{"Quality compara o diff completo"}
    C -->|Só documentação permitida| L["Validar texto, links e decisões"]
    C -->|Demais casos| Q["Qualidade, testes, contrato e imagens"]
    L --> G
    Q --> G{"Checks e revisão aprovados?"}
    G -->|Não| R["Corrigir código e documentação"]
    R --> C
    G -->|Sim| M["Squash merge protegido"]
    M --> S{"Reclassificar e validar o SHA de main"}
    S -->|Escopo completo aprovado| I["Construir e ensaiar imagens finais"]
    S -->|Só documentação aprovada| V
    I --> H["Publicar por digest no GHCR"]
    H --> A["Homologar a mesma versão"]
    A --> D{"Promoção autorizada?"}
    D -->|Sim| F["Migrar, implantar e verificar"]
    D -->|Não| V["Manter a versão atual"]
```

| Verificação obrigatória | Evidência que precisa produzir |
| --- | --- |
| `PR title` | Título convencional legível, por exemplo `feat(campanhas): reservar número por elenco`. Revalidar ao editar o título e exigir [resultado explícito da validação](#i2-o-título-exige-validação-explícita) |
| `Quality` | Classificar o diff e registrar o escopo. Em documentação isolada, validar o Markdown local. No fluxo completo, Ruff, mypy, Vite+ com formatação, lint e tipos, `./dev arch`, scripts e documentação, sem edições automáticas |
| `Unit` | Domínio, aplicação, componentes, propriedades e relatório de ramos. Nenhum teste crítico desabilitado sem justificativa |
| `Contract` | Esquema válido e compatível, artefatos reproduzíveis, compilação dos consumidores e execução contra a API |
| `Integration` | PostgreSQL isolado, migração de base vazia e anterior, permissões, concorrência, deduplicação e efeitos financeiros |
| `UI` | `./dev ui-check`, axe-core, comparação visual e evidências de teclado, foco e movimento reduzido. A crítica visual e a auditoria do Impeccable são registradas no PR de interface |
| `E2E` | Navegadores em contêiner, duas lojas, SSR e hidratação, fluxo crítico disponível na etapa e recuperação de erros |
| `Build and smoke` | Construção das imagens finais, inicialização, migração única, disponibilidade do frontend e API, trabalhador, compra sintética quando disponível e desligamento limpo |

Definir nomes estáveis e únicos, com origem esperada no GitHub Actions. Rodar a validação em `pull_request` para `main` e novamente no SHA realmente incorporado com `push` para `main`. A verificação de título pertence ao PR e é exigida diretamente pelo ruleset. O agregador da CI verifica os demais jobs do seu próprio workflow. Registrar `PR title`, os jobs obrigatórios e `CI required` no ruleset com a origem esperada. Os jobs de CD exigem escopo completo, build e agregador aprovados no SHA de main. Eles não são pré-requisitos do PR. No início, os testes cobrem a primeira funcionalidade real e crescem com cada entrega. Um check vazio, pulado ou com erro ignorado nunca comprova execução. A única dispensa planejada é a de seis jobs fora do escopo documental descrito abaixo. Prever uma verificação final `CI required` que examine os resultados dos jobs exigidos mesmo após falha ou cancelamento. Evitar filtros de caminho que deixem verificações obrigatórias sem resultado. [Comportamento dos checks no GitHub](https://docs.github.com/en/pull-requests/how-tos/merge-and-close-pull-requests/troubleshooting-required-status-checks).

#### Economia de minutos no GitHub Actions

**Objetivo de 01.6.** Em um repositório privado, inclusive em plano pago, consultar a [franquia da conta](https://docs.github.com/en/billing/concepts/product-billing/github-actions) para runners hospedados pelo GitHub e o consumo de armazenamento. Os runners padrão do projeto público têm tratamento diferente. Aplicar a mesma disciplina de economia nos dois ambientes. Evitar depender de preços ou quantidades fixas.

| Mudança efetiva | Validação no PR e no push para `main` | Resultado de entrega |
| --- | --- | --- |
| Só o `README.md` da raiz ou arquivos Markdown simples diretamente em `docs/`, criados ou editados como arquivos comuns | `Quality` valida o diff, os links locais e os registros de decisão. `CI required` confere essa execução e a dispensa exata de Unit, Contract, Integration, UI, E2E e Build and smoke. No PR, `PR title` continua obrigatório | Sem imagens, varredura de imagens, upload, atestação ou CD. Preservar os digests da última entrega verificada |
| Código, teste, contrato, infraestrutura, workflow, scripts, dependências, outro caminho ou mudança mista | Fluxo completo com evidência de execução dos sete jobs, agregador e título no PR | Somente o push protegido e validado pode entregar as imagens daquele SHA |
| Comparação inconclusiva, base ausente, diff vazio, exclusão, mudança de modo, link simbólico ou caminho incomum | Executar o fluxo completo. Se a classificação falhar, bloquear o merge e a entrega | Nenhuma dispensa por suposição |

Comparar a base do PR à árvore de integração em teste. Na `main`, comparar `before` ao SHA efetivo, incluindo todos os commits do push. Examinar o diff do Git sem limite de arquivos, delimitado por NUL, com renomes separados em saída e entrada. Verificar que os documentos elegíveis continuam fora das imagens e não alimentam a aplicação. Ao mudar essa premissa, retirar a dispensa correspondente no mesmo PR.

Manter os nove checks do ruleset. [Filtrar o workflow obrigatório por caminho](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/skip-workflow-runs) pode deixar uma verificação pendente. Aplicar [condições nos jobs](https://docs.github.com/en/actions/how-tos/write-workflows/choose-when-workflows-run/control-jobs-with-conditions) e manter o agregador sempre ativo. Exigir escopo reconhecido, classificação e validação bem-sucedidas. Resultados inesperados, ausentes, cancelados ou pulados fora da lista impedem a aprovação. Nunca selecionar o escopo por título, rótulo ou mensagem de commit.

**Controle do consumo.** Cancelar execuções substituídas no mesmo PR, evitar disparos duplicados e manter verificações periódicas fora de cada contribuição. Limitar duração e retenção. O mantenedor confere semanalmente o uso da conta, os jobs mais caros e a projeção até a renovação. Configurar [alertas de orçamento](https://docs.github.com/en/billing/how-tos/set-up-budgets) quando autorizado, distinguir minutos incluídos de gastos adicionais e revisar repetições antes de ampliar a cota. Em caso de esgotamento, manter a proteção, reproduzir a falha localmente e aguardar capacidade para os checks necessários. Não autorizar cobrança automática.

**Prova.** Testar README isolado, README com código, alteração de workflow, renomeação, base ausente, falha da documentação e job obrigatório omitido. Verificar em PR real o título e a liberação dos checks e conferir na `main` a ausência de artefatos e de CD no caminho documental. Comparar jobs e tempo de runner com uma execução completa. A fatura depende do relatório da conta.

#### Otimização da execução e da validação

**Revisão v019 da 01.6.** A sequência 01 a 08 e os critérios de saída continuam obrigatórios. Sem data limite, sem redução de escopo e sem antecipar o aceite. A meta inicial de reduzir de 50% a 70% o tempo por jornada é uma hipótese a medir. Nenhuma economia permite relaxar isolamento, cobertura, qualidade visual, segurança, recuperação, documentação, revisão humana aplicável ou proteção da main.

**Revisão v020 da 01.6 · Menos PRs por entrega.** A pedido do responsável pelo projeto, adotamos o menor número possível de PRs para acelerar a entrega. A meta é reunir em um único PR todo o trabalho compatível que restar da etapa atual. Um PR grande não é a escolha ideal para a revisão. Aumenta a quantidade de código que precisa ser entendida de uma vez, pode ocultar regressões entre alterações e amplia o impacto de um recuo. Aceitamos essa desvantagem para reduzir as esperas repetidas pela CI do PR e pela verificação das imagens após cada squash.

**Quando agrupar.** Antes de abrir um PR, listar as jornadas, critérios, dependências e limites da etapa. Implementar em ordem, com testes que falham antes da correção, commits pequenos, verificações locais por mudança e registro por jornada. Reunir domínio, persistência, API, contrato, interface, assets, recuperação e documentação que possam ser verificados e revertidos juntos. Não abrir PRs só para registrar a decisão, encerrar o diário ou separar camadas. Consolidar o envio após a revisão local. Cada correção necessária à revisão segue no PR existente.

**Quando separar.** Dividir somente se houver dependência de uma prova anterior na main, autorização ou risco que exija implantação ou reversão independente, ou se a mudança não pertencer ao conjunto em revisão. Registrar o motivo da divisão. Um teste local pode comprovar um pré-requisito interno do conjunto quando o plano não exige a main. Preservar as oito etapas e validar a saída de cada uma antes de iniciar a próxima. As provas de 01.6 e da compra fictícia anterior à expansão do catálogo permanecem no histórico.

**Como conferir.** O PR descreve as jornadas, os commits relevantes, as evidências e o procedimento de retorno. Conferir o conjunto integrado no clone limpo e os nove checks obrigatórios. Após o squash, comparar a árvore, a CI e os artefatos da main antes de avançar. A v018 continua valendo para documentação isolada. Qualquer lote com código exige escopo completo. Medir jornadas por PR, esperas, novas tentativas e soma dos tempos dos runners. Comparar o tempo de entrega de conjuntos equivalentes, sem prometer uma economia proporcional ao número de PRs evitados.

**Coordenação.** A pessoa ou agente responsável pela integração lê o diário, Git, PR e jobs em andamento, define uma única base e distribui somente trabalho independente. Combinar vocabulário, exemplos de aceitação, interfaces e contrato antes de repartir uma jornada. Um agente pode cuidar de domínio, persistência e testes, outro do frontend e acessibilidade, outro da automação, provas e documentação. Atribuir arquivos ou cópias isoladas sem disputa por portas, volumes ou redes. O integrador coordena migrações, exporta OpenAPI, regenera o cliente Orval, revisa o diff conjunto e consolida as jornadas compatíveis no mesmo PR. Em caso de divergência, reconciliar o contrato e repetir os testes afetados. A revisão por agente não conta como aprovação humana em T8.

**Testes e espera.** Durante a implementação, começar pelo teste que falha e executar o menor conjunto que demonstra a correção. Ao reunir as partes, verificar integrações, limites entre módulos, contrato, banco e interface afetados. Antes de integrar, exigir a suíte completa da 01.6 para código e o fluxo documental da v018 para documentos elegíveis. Conservar a reprodução integral local via Docker. Enquanto um job estiver em execução, adiantar revisão, documentação, exemplos, estudo visual e preparação de testes independentes. Não iniciar implementação dependente sem a evidência de saída anterior. Ao retomar, reaproveitar a execução existente e conferir o SHA antes de qualquer nova ação.

**CI em paralelo.** Separar a classificação rápida do diff em `Scope`. Com escopo completo, `Quality` e os outros seis jobs têm a mesma dependência inicial. Com documentação elegível, somente `Quality` realiza a validação do conteúdo. Manter os nove checks obrigatórios, o título independente, as seis dispensas exatas e o agregador que recusa classificação, prova ou job ausente, inválido, cancelado ou pulado indevidamente. O trabalho de classificação é auxiliar. Falhas continuam a impedir a integração e a entrega. Ver [dependências entre jobs](https://docs.github.com/en/actions/how-tos/write-workflows/choose-what-workflows-do/use-jobs).

`UI` confere as referências visuais e o Impeccable. `E2E` executa as demais jornadas do navegador, incluindo as provas de acessibilidade associadas. Verificar que a união dos dois inventários coincide com a suíte completa e que não há interseção. Conservar a prova específica do contrato nos dois lados. Manter os comandos locais completos. Repetir a validação documental em um PR real que só altere documentação permitida e comparar com o fluxo completo.

**Reutilização segura.** Aproveitar [camadas e caches locais do Docker](https://docs.docker.com/build/cache/optimize/) para dependências fixadas. Distinguir plataforma, ferramenta, imagem, lockfile e nível de confiança. Uma ausência ou invalidação de cache deve permitir recompilação limpa. Não compartilhar entre contribuições e jobs privilegiados conteúdo gravável, dados de lojas, sessões, credenciais ou resultados de testes. A política de [acesso aos caches](https://docs.github.com/en/actions/reference/workflows-and-actions/dependency-caching) precisa ser conferida antes de habilitar armazenamento remoto. Reutilizar os artefatos conferidos do mesmo SHA e execução, com identidade, integridade e procedência I5. Nunca promover a imagem do PR como entrega da main. Manter bancos descartáveis, as contraprovas de restauração e a validação pós-squash.

**Evidências e medição.** Automatizar a preparação do PR, a coleta de resultados, a atualização do diário e a conferência após o squash com operações repetíveis, sem envios duplicados. Vincular cada resultado a SHA, execução e escopo. Verificar jobs, artefatos e ensaio isolado antes de marcar a jornada. Em revisão documental, provar a ausência de artefatos e CD e manter a última imagem verificada. Separar tempo decorrido, segundos de execução somados dos runners, custo de armazenamento, tentativas, cobertura e defeitos. No piloto de otimização, comparar o PR e a main com a medição inicial dos quatro PRs de código #13 a #16, com média de 10 min 56 s de verificação combinada. Distinguir escopos, tamanho da jornada e trabalho em paralelo. Repetir em uma série comparável antes de atribuir o ganho ao processo. Em caso de regressão, manter a validação integral e corrigir o fluxo em PR protegido.

#### I2. O título exige validação explícita

O [GitHub pode aceitar um job pulado por condição](https://docs.github.com/en/actions/how-tos/write-workflows/choose-when-workflows-run/control-jobs-with-conditions) como sucesso. Em `pr-title.yml`, executar a validação ao abrir, reabrir, sincronizar ou editar o PR. No mesmo workflow, usar um job final obrigatório chamado `PR title`, sem filtros que o dispensem nesses eventos. Ele deve avaliar o resultado da validação mesmo após falha ou cancelamento e aprovar apenas o sucesso explícito. Resultado ausente, pulado, cancelado ou falho impede aprovação. O `CI required` continua responsável pelos jobs de `ci.yml`.

**Prova antes do primeiro merge.** Em repositório descartável, simular a validação interna pulada e exigir que `PR title` falhe. Repor a validação, obter sucesso e depois editar apenas o título para um valor inválido, sem novo commit. Comprovar o bloqueio nos dois casos. Corrigir o título e confirmar a liberação quando as demais condições estiverem satisfeitas.

#### T9. Editar o título durante os testes de ponta a ponta

Na entrega 01, separar os [grupos de concorrência](https://docs.github.com/en/actions/how-tos/write-workflows/choose-when-workflows-run/control-workflow-concurrency) por workflow e número do PR ao cancelar execuções obsoletas. Uma mudança de título pode substituir a validação de título anterior sem cancelar a CI do código. A serialização de implantação continua por ambiente.

**Prova.** Enquanto o E2E roda, editar apenas o título para um valor inválido e observar o bloqueio. Corrigir o título sem novo commit. Verificar que os testes do mesmo SHA chegam ao fim, que `PR title` corresponde à última edição e que `CI required` registra o resultado da CI. Repetir com E2E vermelho para provar que corrigir o título sozinho não libera o merge.

### Da branch protegida à produção

- **PR.** Permissões mínimas de leitura, sem segredos de produção nem escrita no registro de imagens. Não executar código da contribuição em contexto privilegiado de `pull_request_target`. Fixar ações externas em SHA revisado, evitar interpolar texto do PR em comandos e limitar retenção de relatórios. [Segurança de Actions](https://docs.github.com/en/actions/reference/security/secure-use).
- **Após merge com escopo completo.** Usar jobs dependentes da CI do mesmo SHA confiável em `main`. O job de publicação reutiliza as imagens aprovadas pelo `Build and smoke` da própria execução de main, conforme o [procedimento entre jobs](#continuidade-entre-os-jobs-do-github-actions). O acesso `packages: write` fica restrito ao job de publicação. Declarar a permissão no chamador confiável e restringir seu uso no workflow reutilizável. Não consumir artefatos de PR como código de uma execução privilegiada. [Docker Build no Actions](https://docs.docker.com/build/ci/github-actions/) e [publicação de imagens](https://docs.github.com/en/actions/tutorials/publish-packages/publish-docker-images).
- **Manifesto de versão.** Registrar SHA, digest das imagens web e API, relação com o trabalhador, revisão do Alembic, versão do contrato e resultados de testes. Promover esses digests de homologação a produção sem recompilar ou usar `latest` como identidade. O manifesto é artefato de entrega. Atualizações versionadas no repositório continuam passando por PR.
- **Promoção.** Em ambiente autorizado, ensaiar migração e jornada sintética em homologação. Produção exige aprovação operacional, referência protegida e manifesto aprovado. Usar [environments e revisores](https://docs.github.com/en/actions/how-tos/deploy/configure-and-manage-deployments/manage-environments) quando disponíveis. Se a conta não oferecer barreira de aprovação adequada, manter o deploy de produção separado e sob controle do operador autorizado. Um botão de execução manual não deve aceitar código arbitrário nem pular o CI.
- **Concorrência e incidentes.** Cancelar apenas execuções obsoletas do mesmo workflow e PR. Serializar implantação por ambiente e revalidar a versão desejada antes de promover. Não pressupor ordem de entrega pela [concorrência de Actions](https://docs.github.com/en/actions/concepts/workflows-and-actions/concurrency). Em falha, conter o tráfego, manter ou reativar os digests anteriores compatíveis com o esquema, os dados gravados e as mensagens pendentes. Conferir saldos e tarefas. Mudanças destrutivas precisam de recuperação ensaiada. A correção de código volta por PR.
- **Custos.** Planejar dentro da [franquia de Actions](https://docs.github.com/en/billing/concepts/product-billing/github-actions), controlar retenção, tamanho das imagens, minutos e limites de gastos. Usar tarefas locais idênticas para reproduzir falhas. Não tratar runners maiores, repositórios privados e armazenamento ilimitado como recursos sempre gratuitos.

#### Continuidade entre os jobs do GitHub Actions

**O que muda por ser um projeto público.** Executar contribuições em runners descartáveis hospedados pelo GitHub, isolados de produção. Usar somente dados fictícios e token de leitura no PR. A [orientação de segurança do GitHub](https://docs.github.com/en/actions/reference/security/secure-use) é especialmente relevante para runners próprios ligados a repositórios públicos. Tratar logs, capturas, vídeos e [artefatos baixáveis](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/download-workflow-artifacts) como públicos. Nunca gravar arquivos de sessão dos testes ou configuração resolvida com credenciais nesses relatórios.

| Etapa | Permissões e entrada | Saída que autoriza avançar |
| --- | --- | --- |
| PR | `pull_request` com leitura, sem segredos de entrega. O título é validado ao abrir, reabrir, sincronizar ou editar o PR | O resultado de `PR title` foi verificado no fluxo de título e `CI required` conferiu os demais jobs da CI. Registrar as dispensas documentais separadamente. Uma etapa exigida no escopo e ignorada bloqueia o merge |
| Documentação na main | Reclassificar o diff e validar os documentos após o squash | Agregador aprovado sem transporte nem publicação. Registrar o último SHA com imagens verificadas |
| Construção na main com escopo completo | Após o squash, validar o SHA efetivo. O job `Build and smoke` constrói os artefatos da arquitetura alvo e testa as imagens exportadas e recarregadas | Arquivos de imagem do mesmo SHA, identidade local das imagens, soma de integridade de cada arquivo, plataforma, relatórios e inventário de componentes |
| Publicação | Job confiável do mesmo fluxo após `CI required`. Permitir escrita em pacotes apenas nesse caminho. Baixar exclusivamente os arquivos daquela execução e conferir as somas e a identidade das imagens antes de publicar | Sem reconstrução. Registrar digest do registro para cada imagem publicada e sua ligação com o arquivo ensaiado. Uma divergência interrompe a entrega |
| Homologação e produção | Baixar as imagens pelos digests do mesmo manifesto imutável e validar o conjunto. Conferir procedência, arquitetura, autorização do ambiente e resultado de homologação antes de promover | Verificação no destino com a referência efetivamente executada. Promoção de produção exige autorização própria e não decorre da simples criação do repositório |

Os [jobs usam runners isolados](https://docs.docker.com/build/ci/github-actions/share-image-jobs/). A imagem no Docker de um job não está automaticamente disponível no próximo. A verificação padrão de [artefatos do Actions](https://docs.github.com/en/actions/tutorials/store-and-share-data) pode apenas registrar um aviso em caso de divergência. Por isso a publicação compara um valor esperado entregue pela saída do job confiável e falha explicitamente se a soma ou a identidade mudar. A soma do arquivo exportado e o digest do manifesto no registro identificam objetos diferentes. Reter os arquivos de transporte pelo menor prazo útil. As imagens necessárias à reversão ficam no registro com política própria.

Na mesma revisão da entrega, gerar um [inventário de componentes da imagem](https://docs.docker.com/build/metadata/attestations/sbom/), examinar dependências e registrar como tratar achados relevantes. Associar a [evidência de procedência](https://docs.github.com/en/actions/how-tos/secure-your-work/use-artifact-attestations/use-artifact-attestations) ao digest efetivamente publicado e verificar a origem antes da promoção. Restringir permissões de atestação e identidade ao job que as utiliza. Um resultado crítico sem tratamento e impacto no produto bloqueia a promoção. Qualquer exceção precisa de motivo, responsável e prazo.

**Contraprovas.** Em ambiente descartável, omitir uma verificação exigida, substituir um arquivo de imagem por outro da mesma aplicação, pedir promoção de um SHA obsoleto e interromper uma migração. Cada tentativa deve parar antes de mudar o tráfego. Registrar também uma execução autorizada que complete o percurso. Isso comprova que o fluxo consegue entregar e recusar.

#### I5. Promover a versão homologada como um conjunto

Vincular o resultado da homologação e a aprovação operacional à identidade imutável do mesmo manifesto. Antes de qualquer migração, o destino confere a combinação de digests web, API e trabalhador, o contrato e a revisão de banco esperados para aquele ambiente. Verificar a procedência de cada imagem contra o repositório, a referência protegida, o SHA de origem e o workflow assinante esperado. Quando o assinante for um workflow reutilizável, validar [a identidade desse workflow](https://cli.github.com/manual/gh_attestation_verify).

**Prova.** Após o primeiro squash, ensaiar em ambiente isolado o transporte e a validação do conjunto íntegro. Assim que houver duas versões legítimas, combinar a API da A com a web da B e tentar promovê-las com o manifesto de A. Recusar antes da migração e da troca de tráfego. Trocar o manifesto por outro que não recebeu a aprovação também deve falhar. Repetir com a combinação autorizada e conferir os digests em execução. Refazer na entrega 07, sempre sem promover produção durante o ensaio.

## TDD e testes

### O primeiro ciclo de uma regra difícil

Trabalhar com exemplos que mudam **uma condição por vez**. A primeira entrada para o desenvolvimento é uma pergunta de negócio. [TDD de Martin Fowler](https://martinfowler.com/bliki/TestDrivenDevelopment.html), [escolha da granularidade](https://www.cosmicpython.com/book/chapter_05_high_gear_low_gear.html) e [testes de comportamento](https://testing.googleblog.com/2014/04/testing-on-toilet-test-behaviors-not.html) dão o método.

| Ciclo | Exemplo e falha que queremos ver | Mudança mínima e revisão |
| --- | --- | --- |
| 1 | Com arte aceita, capacidade e pagamento em dia, 15 azuis e 9 brancas devem bloquear. O cálculo pelo total libera indevidamente | Contar por grupo contratado e devolver a falta de uma branca. Conferir o motivo exato |
| 2 | Com 15 azuis e 10 brancas, respeitadas as demais condições, a liberação deve ser possível | Descartar a falsa solução de bloquear sempre. Testar exatamente o limite |
| 3 | Nove atletas de linha e uma goleira completam o kit contratado. A regra uniforme por cor falha | Dar nome à política de composição de kit e separá-la da política por grupo |
| 4 | A arte muda da versão 2 para a 3 depois do aceite. O mesmo lote deixa de ser elegível | Comparar revisões. Mostrar a pendência correta e aceitar novamente a versão 3 |
| 5 | Duas pessoas tentam liberar o mesmo lote em paralelo, inclusive com revisões diferentes | Provar em PostgreSQL que só uma ordem original consome materiais. Uma refação posterior preserva a origem |
| 6 | O servidor confirma, mas o navegador perde a resposta | Repetir a intenção e recuperar a ordem existente. Conferir tela e trilha de auditoria |

Em cada ciclo, observar primeiro a falha pelo motivo esperado. Se o novo exemplo já passar, registrar que ele caracteriza o comportamento atual. Com os testes verdes, extrair nomes e eliminar duplicação que represente a mesma regra. Como contraprova, trocar temporariamente o cálculo por grupo pela soma geral em uma cópia de teste. A suíte tem que detectar a mudança.

### Que prova cabe em cada nível?

| Nível e ferramenta | Pergunta respondida | Limite da prova |
| --- | --- | --- |
| Domínio com [pytest parametrizado](https://docs.pytest.org/en/stable/how-to/parametrize.html) | A combinação de kit, tamanhos, prazo, aceite e pagamento permite avançar? | Rápido e determinístico. Não prova o isolamento do banco |
| Propriedades com [Hypothesis](https://hypothesis.readthedocs.io/en/latest/stateful.html) | Em sequências de reservar, pagar, cancelar e repetir, a disponibilidade permanece válida e o total devolvido nunca excede o recebido? | Salvar sequências mínimas que revelaram erros como regressões legíveis |
| Aplicação com [fixtures](https://docs.pytest.org/en/stable/how-to/fixtures.html) e relógio controlável | O caso de uso recusa uma pessoa sem papel e evita efeitos depois da falha? | Substitutos devem obedecer aos contratos dos adaptadores reais |
| Persistência e migração | Uma restrição segura duas transações com conexões diferentes? Uma base antiga mantém vendas após a atualização? | Rodar no mesmo banco e com o papel restrito da aplicação. Sem sincronização baseada em pausas arbitrárias |
| API e integrações | O esquema, erros, autorização, assinatura, duplicação e recuperação de falhas seguem o contrato? | Simulador local em cada alteração. Ambiente de [testes do provedor](https://docs.stripe.com/testing) antes de homologar |
| Componente com [Testing Library](https://testing-library.com/docs/guiding-principles/) | A compradora corrige o conflito pelo teclado sem redigitar o formulário? | Interagir por papel e nome acessível. Evitar testes presos à estrutura privada do componente |
| Jornada com [Playwright](https://playwright.dev/docs/best-practices) | Duas sessões conseguem comprar, aprovar, despachar e solicitar correção em lojas distintas? | Contextos de navegador isolados, artefatos de falha sem dados sensíveis e verificações de tela pequena |
| Operação | O produto se recupera de perda do processo, lentidão do provedor, backup antigo e falha de implantação? | Registrar tempo, dados recuperados e divergências. Repetir após correções |

**Qualidade do código em revisão.** A pessoa revisora deve conseguir ler uma regra em voz alta com os nomes usados pela confecção. Separar cálculo de efeitos, explicar unidades, evitar estados impossíveis e tratar erros com intenção. Se a função cobrar, salvar, enviar e decidir ao mesmo tempo, separar as responsabilidades sob testes. Aplicar [PEP 8](https://peps.python.org/pep-0008/), [projeto de software](https://engsoftmoderna.info/cap5.html) e [refatoração](https://engsoftmoderna.info/cap9.html) com critério, sem metas arbitrárias de linhas por método.

**Critério de confiança.** Cada regra crítica precisa de caso autorizado, caso recusado e fronteira relevante. Toda correção de defeito deve incluir uma regressão que reproduza a causa. Inspecionar [cobertura de ramos](https://coverage.readthedocs.io/en/latest/branch.html), sobretudo em estornos e isolamento. Executar mutações seletivas nas regras críticas, manualmente ou com [mutmut](https://mutmut.readthedocs.io/en/latest/) se compatível. Classificar sobreviventes, corrigir lacunas e investigar testes instáveis. A porcentagem isolada não autoriza uma venda.

**Como testar os critérios por entrega.** Começar por uma regra que falha e registrar o resultado antes e depois da mudança. Usar a tabela de devoluções de B2 sem FastAPI. Exercitar B1, B3, B6, D1 e D3 com PostgreSQL real, papéis de execução e conexões independentes. Provar o contrato de B5, T1, T2 e D4 no OpenAPI, no cliente Orval e na FastAPI. Percorrer F1 a F6, D4 a D6 e T4 a T7 no navegador, injetando atrasos ou inversão de respostas quando aplicável e conferindo as alternativas acessíveis. Conferir T3 na agenda compartilhada. Simular D2 antes de usar o adaptador real. Validar I1 a I7, D7, D8 e T8 a T11 em ambientes de ensaio autorizados. Distribuir esses testes conforme os [marcos de aceite](#critérios-de-execução-por-entrega).

## Documentação

A sigla é **ADR**, de *Architecture Decision Record*, ou registro de decisão arquitetural. O valor está em explicar o problema, alternativas, custo e evidência que faria a equipe mudar de ideia. Usar o [modelo de Michael Nygard](https://cognitect.com/blog/2011/11/15/documenting-architecture-decisions) e o [guia em português](https://docs.aws.amazon.com/pt_br/prescriptive-guidance/latest/architectural-decision-records/welcome.html). Uma mudança de decisão preserva o registro antigo e indica o sucessor.

### ADR 001 — Numerar por elenco ou por produto?

| Campo | Proposta inicial |
| --- | --- |
| Estado | Proposto, sujeito à validação com as lojas |
| Contexto | Duas atletas não podem usar a 10 no mesmo elenco exclusivo. Uma delas precisa de uniforme titular e reserva. A torcida pode repetir a 10 |
| Alternativas | Unicidade por SKU deixa duas pessoas comprarem a 10 em cores diferentes. Unicidade global por loja impede outros times. Verificação apenas pela tela falha com compras simultâneas |
| Decisão proposta | Uma atribuição ativa por número exclusivo no elenco, possuída pela inscrição. Cada camisa referencia a atribuição. Registrar a política de normalização de números da campanha |
| Consequências | Razão do conflito explicável e histórico preservado. É preciso definir expiração, transferência, liberação e uso dos números com zero à esquerda |
| Evidência | Testes com duas conexões, segunda peça da mesma atleta, outro elenco, promoção de torcida e tentativa de usar inscrição de outra loja |
| Revisão | Reabrir se houver torneios com numeração independente por partida ou se a escalação abranger mais de uma campanha |

### Demais registros previstos

| Documento | Pergunta que precisa responder | Quando atualizar |
| --- | --- | --- |
| Glossário e mapa de contextos | Qual área decide a regra e quais exemplos a contradizem? | Mudança de vocabulário ou política |
| ADRs 002 a 006 | Por que monólito modular, isolamento compartilhado, transação de fechamento, desenho financeiro e renderização pública? | Antes do custo de reversão crescer e quando surgir nova evidência |
| ADRs 007 a 010 | Como gerar o cliente, isolar ambientes com Docker, proteger a main e promover imagens pelo GitHub Actions? | Na fundação, antes de ampliar a vitrine |
| ADRs 011 e 012 | Quais são as fronteiras de módulos, camadas e funcionalidades? Como conferir sua direção de dependência? | Na fundação e a cada mudança de propriedade de uma regra |
| ADR 013 | Como a identidade visual, o movimento e as revisões com Impeccable orientam também os painéis administrativos? | Ao definir os primeiros exemplos das três áreas e revisar o sistema visual |
| ADR 014 | Como o despachante descobre a loja, quais dados ele pode ler e quando o executor revalida a autorização? | Antes do primeiro consumidor de tarefas de várias lojas (B3) |
| ADR 015 | Como provar a recuperação conjunta, isolar a instalação anterior, revalidar os acessos e reconciliar o trabalho físico se houver perda de histórico? | Iniciar com o primeiro ensaio de restauração e revisar na entrega 07 (I3, I4, I6, D7 e D8) |
| Exemplos de negócio e responsáveis | Como distinguir cancelamento e abatimento, resolver excedentes, tratar links de uma loja suspensa e autorizar a retomada do corte? | Validar com comercial, financeiro, suporte e confecção nas entregas correspondentes (B1, B2, B4, B7 e D1 a D4) |
| Diagramas [C4](https://c4model.com/diagrams), sequências e estados em Mermaid | Como executar e onde uma falha pode interromper a compra? | Mudança de fronteira, comunicação ou ciclo de vida |
| OpenAPI e dicionário de eventos | Quem produz e consome, qual a versão, o prazo e a regra de repetição? | Na mesma revisão que muda o contrato |
| Dicionário de dados, migrações e privacidade | Quem pode ver cada campo, por quanto tempo, como corrigir, exportar e recuperar? | Campo novo, mudança de política ou migração |
| Guias da capitã, do vendedor e do suporte | O que fazer quando falta uma peça ou um recebimento? | Ao alterar uma jornada, com validação por uma pessoa que não a implementou |
| Procedimentos operacionais | Como conter falha, reprocessar, restaurar e demonstrar que voltou ao normal? | Após ensaio, incidente ou mudança operacional |

Organizar explicações, tutoriais, referências e instruções de tarefa segundo [Diátaxis](https://diataxis.fr/). Um guia para recuperar uma cobrança começa pela identificação segura do pedido e termina pela conciliação. A justificativa da arquitetura fica no ADR vinculado.

## Segurança e operação

### Isolamento verificável entre lojas

| Superfície | Controle proposto | Verificação na entrega |
| --- | --- | --- |
| Acesso | Resolver domínio cadastrado, sessão e vínculo ativo. Autorizar pessoa, ação, loja e recurso no servidor. Autenticação reforçada para funções privilegiadas e ações financeiras | Exercitar acesso revogado, troca de loja, convite vencido, recuperação de conta e comprador que também é vendedor |
| Banco | Usar [Row-Level Security](https://www.postgresql.org/docs/19/ddl-rowsecurity.html) junto com as chaves compostas. Papel de aplicação sem propriedade das tabelas, privilégios de superusuário ou `BYPASSRLS`. Contexto local à transação e falha fechada sem loja | Alternar A e B na mesma conexão do pool. Repetir em leitura, gravação, exportação e tarefa em segundo plano. Testar com o papel real |
| Marketplace | Projeção pública somente com campos publicados de vendedores ativos. Retirada e suspensão invalidam listagens e cache | Despublicar item, suspender loja e verificar busca, URL direta e prévia compartilhada |
| Sessões e cache | Cookies de sessão restritos ao host, Secure e HttpOnly, política SameSite adequada, validação de origem e proteção CSRF. Evitar cache compartilhado de resposta privada | Trocar de conta e voltar no navegador. Verificar sessão expirada, SSR, downloads e consultas antigas |
| Artes privadas | Limites de envio, validação real do formato, quarentena, nomes gerados e acesso temporário após autorização. [Orientação OWASP para uploads](https://cheatsheetseries.owasp.org/cheatsheets/File_Upload_Cheat_Sheet.html) | Arquivo pendente jamais aparece na vitrine. Link expirado exige nova autorização. A imagem publicada deriva de material liberado |
| Suporte da plataforma | Privilégio mínimo, motivo, autorização temporária, registro de ações e revisão de acesso extraordinário | Um agente sem autorização específica vê apenas o necessário para localizar a ocorrência |

Para operações públicas entre lojas, definir consultas e permissões próprias. Evitar um papel administrativo universal na API. Rever o modelo de ameaças a cada fluxo novo conforme o [guia multi-tenant da OWASP](https://cheatsheetseries.owasp.org/cheatsheets/Multi_Tenant_Security_Cheat_Sheet.html) e converter os controles aplicáveis do [ASVS](https://owasp.org/www-project-application-security-verification-standard/) em casos de aceite rastreáveis. Usar bibliotecas mantidas para autenticação, segredos fora do repositório, rotação testada e checkout hospedado. Não guardar dados de cartão.

### Metas iniciais para negociação

Valores de ensaio propostos, ainda sem medição ou garantia contratual. Antes de aprová-los, estimar picos perto de campeonatos, custo por hora parada e orçamento da confecção. [SLOs no material gratuito de SRE](https://sre.google/workbook/implementing-slos/).

| Sinal | Alvo provisório | Como medir e reagir |
| --- | --- | --- |
| Disponibilidade da compra | 99,9% em 30 dias para tentativas válidas | Medir respostas corretas por tentativas elegíveis. Separar recusas comerciais previstas de erros. Mostrar impacto do provedor no fluxo completo |
| Desempenho | p95 da API de catálogo até 400 ms e da criação local de pedido até 900 ms | Ensaio de 30 min com 100 sessões ativas, 10 lojas e 10 mil SKUs no total. Registrar máquina, mistura de tráfego, vazão e tempo externo separadamente |
| Trabalho pendente | 99% dos avisos válidos aplicados em até 2 min após o recebimento durável | Medir idade da fila e tempo até aplicação. Alertar por atraso, repetição esgotada e divergência |
| Recuperação | RPO de 15 min e RTO de 2 h para perda da instalação | Medir a perda até o último ponto comum de banco e arquivos. Incluir isolamento, revalidação de acessos e verificação do serviço no tempo de retomada. Conciliar pagamentos independentemente da janela |
| Integridade | Nenhuma exposição cruzada, ordem indevida, venda sem disponibilidade ou duplicação financeira tolerada | Bloquear a entrega se a falha for reproduzível. Em operação, conter o fluxo e reconciliar os efeitos antes da retomada |

Instrumentar API, trabalhador e integração com [OpenTelemetry](https://opentelemetry.io/docs/languages/python/). Correlacionar tentativas e tarefas sem registrar corpos com dados pessoais, arquivos, cookies ou segredos. Controlar o volume de rótulos nas métricas. Cada alerta identifica impacto, responsável e instrução de diagnóstico.

### Como provar que a loja consegue voltar a vender

1. Gerar artefatos versionados, executar migração revisada uma vez, verificar prontidão e rodar uma compra sintética sem cobrança real. Preservar a versão anterior compatível para reversão. [FastAPI em implantação](https://fastapi.tiangolo.com/deployment/concepts/) e [evolução de bancos](https://martinfowler.com/articles/evodb.html).
2. Guardar cópias protegidas fora da instalação. Combinar cópia base, arquivamento contínuo do PostgreSQL, versões dos arquivos e inventário de configurações. Definir retenção, acesso, monitoramento e recuperação das chaves. Medir a idade do [último ponto comum recuperável](#i6-até-que-instante-os-dados-podem-voltar-juntos) no armazenamento externo. Em baixo volume de gravação, considerar `archive_timeout` e medir a margem necessária para transferência, verificação e alerta. Ensaiar a perda imediatamente antes de um segmento ser arquivado. A meta vale também para os arquivos privados associados ao pedido. [Backup](https://www.postgresql.org/docs/19/backup.html) e [recuperação pontual](https://www.postgresql.org/docs/19/continuous-archiving.html).
3. Ensaiar uma perda total em ambiente isolado, incluindo um período de baixo tráfego e interrupção do arquivamento externo. Manter desativados o tráfego de clientes, o envio externo e o consumo de tarefas durante a restauração. Conferir contagens, vínculos, revisões, arquivos e saldos com os registros de referência.
4. Para [recuperar uma só loja](https://learn.microsoft.com/pt-br/azure/architecture/guide/multitenant/approaches/storage-data), restaurar a base em ambiente auxiliar. Identificar diferenças daquele tenant, preservar vendas posteriores, revisar dependências e aplicar reparo seletivo auditável. Uma restauração integral sobre o ambiente ativo afetaria os demais vendedores.
5. Antes de reabrir a instalação substituta, comprovar o [isolamento da instalação anterior](#i4-impedir-duas-instalações-ativas), [revalidar os acessos](#i3-preservar-as-revogações-após-restaurar), conferir [meios de autenticação e recuperação](#d7-preservar-uma-troca-de-credencial-ou-de-canal-de-recuperação), conciliar com o provedor, verificar a deduplicação das filas e [reconciliar os lotes com a bancada e a expedição](#d8-conferir-o-trabalho-físico-durante-a-janela-perdida). O operador autorizado registra a decisão. Liberar gradualmente, demonstrar as jornadas de recuperação acordadas antes do ensaio e comparar o tempo medido à meta. Repetir trimestralmente e após mudança relevante.

#### I6. Até que instante os dados podem voltar juntos?

A partir dos primeiros dados persistidos, ensaiar a restauração da cópia-base e verificar a [continuidade do diário de transações do PostgreSQL, o WAL](https://www.postgresql.org/docs/19/continuous-archiving.html). Ao integrar o armazenamento de arquivos, exigir também a versão exata de cada arquivo referenciado no ponto recuperado. Na entrega 07, medir a distância entre a perda simulada e o instante mais recente em que todos esses requisitos são atendidos.

**Duas falhas independentes.** Em cópias descartáveis, omitir um segmento intermediário do WAL mantendo os posteriores. Em outro ensaio, retirar apenas a versão de uma arte aprovada, mantendo outra versão do mesmo arquivo. Recusar em cada caso o ponto inconsistente, buscar o último ponto completo comprovável e alertar se a perda exceder 15 minutos ou se nenhum ponto puder ser comprovado. A data do arquivo mais recente, sozinha, não mede recuperação.

#### D8. Conferir o trabalho físico durante a janela perdida

O banco pode voltar com a arte correta e ainda mandar cortar uma peça que já saiu da bancada. Preparar as evidências nas entregas de fábrica e pós-venda. Verificar a recuperação na entrega 07.

| Entrega | Registro ou ação | Verificação |
| --- | --- | --- |
| 05 · Fábrica | Identificar cada peça na ordem, na revisão e na bancada. Registrar início, resultado, instante e responsável | Conseguir relacionar a peça física à ordem mesmo se o apontamento recente estiver ausente da cópia |
| 06 · Pós-venda | Vincular a peça à remessa e ao comprovante de entrega à transportadora ou retirada | Localizar a expedição por uma evidência disponível fora dos dados perdidos |
| 07 · Operação | Antes de liberar os lotes afetados, comparar a fila restaurada com ordens em uso, peças presentes, expedições e comprovantes | Reter a peça ou o lote duvidoso, com motivo e responsável. Registrar a reconciliação e a autorização para prosseguir |

**Prova.** Às 10h00, uma peça aguarda corte e outra aguarda despacho. Às 10h08, a primeira é cortada e a segunda sai com a transportadora. Simular a perda às 10h12 e restaurar o ponto das 10h00. Corrigir a fila sem segundo corte, segundo envio ou novo consumo do mesmo material. Uma nova fabricação exige decisão explícita de refação vinculada à original.

Repetir retirando um comprovante do ensaio. Manter a peça em dúvida bloqueada até resolução e demonstrar quais operações independentes podem retomar com segurança. Incluir a conferência física na medição do tempo de recuperação.

#### I4. Impedir duas instalações ativas

Antes de habilitar escrita, consumo ou envios no destino recuperado, comprovar por um controle externo à máquina perdida que a instalação antiga está impedida de voltar a operar. Manter o host anterior desligado com retorno bloqueado ou isolá-lo de clientes, armazenamento, filas e provedores. Substituir os acessos antigos se necessário. Enquanto não houver evidência de isolamento, manter a retomada bloqueada.

A trava de implantação e a posse local de uma tarefa não coordenam duas cópias independentes do banco. Trocar apenas a rota da vitrine deixa o trabalhador antigo capaz de enviar mensagens. Considerar as [políticas de reinício do Docker](https://docs.docker.com/engine/containers/start-containers-automatically/) e o [risco de retorno do servidor anterior](https://www.postgresql.org/docs/19/warm-standby-failover.html).

**Prova em rede de ensaio.** Reconectar o servidor antigo com uma tarefa pendente. Registrar as tentativas por origem e conferir que apenas a instalação escolhida recebe gravações e alcança os simuladores de pagamento e e-mail. Verificar a origem mesmo se o simulador deduplicar o efeito.

#### I3. Preservar as revogações após restaurar

Na perda total com histórico incompleto, um ponto dentro do RPO pode conter permissões já revogadas. A recuperação seletiva de uma loja usa o ambiente auxiliar e preserva o estado de acesso atual das outras lojas.

| Hora | Ensaio da entrega 07 | Verificação |
| --- | --- | --- |
| 10h00 | Cópia recuperável com uma sessão, um convite e um vínculo administrativo válidos | Registrar as três referências de teste e uma conta de controle |
| 10h08 | Revogar os três e, em uma variação, suspender a loja | Guardar a evidência de referência fora dos dados que serão restaurados |
| 10h12 | Simular perda da máquina e restaurar o ponto das 10h00 | A perda de 12 minutos está dentro dos 15 propostos. A reabertura depende das provas de autorização |

1. Invalidar no servidor as [sessões restauradas](https://cheatsheetseries.owasp.org/cheatsheets/Session_Management_Cheat_Sheet.html), os convites e os links de recuperação restabelecidos pela cópia. Exigir nova autenticação.
2. Reconciliar mudanças de privilégios, suspensões e alterações dos meios de acesso do intervalo perdido com uma fonte confiável independente. Se ela faltar ou estiver incompleta, bloquear acessos e reativações duvidosos até confirmação por responsável autorizado. Um novo login sozinho não corrige um vínculo desatualizado.
3. Exigir três recusas. O cookie antigo falha, o convite não pode ser utilizado e a pessoa removida continua sem poder administrar mesmo depois de entrar novamente. Uma administradora reconfirmada consegue acessar a loja ativa. Na variação com suspensão, a vitrine continua fechada.

Medir o tempo desde a indisponibilidade até verificar todas as jornadas acordadas para a recuperação, incluindo a espera pelo operador, o isolamento, a revalidação dos acessos, a conciliação financeira e a conferência física. Se as duas horas propostas forem excedidas, registrar o desvio e repetir após correção. A meta de tempo não autoriza reabrir sem os controles.

**Quando parar o cronômetro.** Antes do ensaio, registrar com o operador e a confecção as jornadas essenciais, a evidência de cada uma e quais restrições residuais são aceitáveis. Medir em separado a primeira reabertura parcial, a recuperação dessas jornadas e a normalização das pendências. Uma venda avulsa bem-sucedida não comprova por si só a recuperação da bancada. Se uma jornada essencial continuar bloqueada, a medição do RTO continua. No encerramento, listar as operações liberadas, as peças retidas, o motivo e o responsável pela resolução.

#### D7. Preservar uma troca de credencial ou de canal de recuperação

Na entrega 07, repetir I3 mantendo válido o papel da titular. Distinguir os dados de autenticação que voltam com a cópia dos que pertencem a uma autoridade externa. Para os primeiros, reconciliar mudanças de credenciais, fatores e destinatários de recuperação com evidência confiável independente do período perdido. Se a situação for incerta, reter o acesso e a recuperação duvidosos até reconfirmar a identidade por um meio independente. Não usar como comprovação o próprio canal sob suspeita.

**Prova.** Preservar o ponto das 10h00. Às 10h08, a titular substitui uma credencial e o canal de recuperação sem mudar de função. Às 10h12, simular a perda, restaurar o ponto das 10h00 e invalidar as sessões. Exigir recusa da credencial anterior, nenhum novo link enviado ao antigo destinatário e recuperação bem-sucedida pelo canal reconfirmado. Se houver autoridade de identidade externa, comprovar que prevalece a decisão atual dela.

Registrar o resultado sem armazenar segredos ou links ativos na evidência. Usar as orientações da OWASP para [substituição de fatores](https://cheatsheetseries.owasp.org/cheatsheets/Multifactor_Authentication_Cheat_Sheet.html) e [recuperação de contas](https://cheatsheetseries.owasp.org/cheatsheets/Forgot_Password_Cheat_Sheet.html).


**Critério para aceitar as metas.** A meta de 99,9% é por tentativa válida de compra. Em 10 mil tentativas, o orçamento é de dez falhas. O RTO de duas horas descreve a recuperação de um desastre e pode consumir esse orçamento muito antes de o serviço voltar. Medir também a indisponibilidade por uma sonda externa, inclusive nas janelas sem tráfego. Confrontar o resultado de um ensaio de perda do servidor com a curva de pedidos prevista. Se os dois compromissos forem incompatíveis, ajustar a arquitetura e o custo ou renegociar as metas antes de oferecê-las.

## Entregas

Depois da aprovação, seguir as oito entregas na ordem abaixo. Cada entrega atravessa a interface e a operação da loja. O objetivo final inclui pós-venda, suporte e implantação. Os ensaios de instalação e entrega começam no primeiro PR. A primeira promoção real depende de autorização operacional e das provas do produto completo.

| Entrega | O que já deve funcionar | Demonstração para encerrar |
| --- | --- | --- |
| 01  Descoberta e fundação | Entender papéis, oferta e kits. Preparar equipe, Docker, contrato, CI/CD e a primeira página da vitrine integrada à API. | Reconstituir um pedido anonimizado com autorização ou marcar o exemplo como fictício. Comprovar a entrada da equipe e o primeiro PR protegido conforme a sequência abaixo. |
| 02  Duas lojas | Entrada de vendedores, equipes, papéis, identidade, subdomínios, catálogo e moderação da plataforma. | Duas lojas demonstráveis, com conteúdo público e privado. O vendedor troca de contexto sem misturar dados. |
| 03  Venda direta | Vitrine, filtros, guia de medidas, carrinho, cupom, frete, pagamento, comissão e histórico do cliente. | Concluir uma compra por loja. Simular timeout, aviso repetido, reserva expirada e dois estornos simultâneos. Reconciliar o saldo. |
| 04  Time | Proposta, convite, escalação, escolha por peça, pagamentos individuais, prazo e condições de fechamento. | Mostrar uma disputa pela camisa 10 e uma campanha abaixo do mínimo. Resolver ambas com histórico. |
| 05  Fábrica | Prova de arte, aprovação, material, capacidade, ordem, conferência e controle por peça. | Trocar um patrocinador e acompanhar uma refação sem alterar o que já foi produzido. |
| 06  Pós-venda | Expedição, entrega, atendimento, devolução, reposição, avaliação de compra, repasse e contestação. | Resolver uma entrega incompleta e verificar os saldos dos envolvidos. |
| 07  Operação | Instalação reproduzível, monitoramento, alertas, cópias de segurança, restauração, atualização, reversão e suporte. | Ensaiar queda do provedor, perda da máquina, restauração seletiva e reversão. Comparar o resultado com RPO, RTO, disponibilidade e carga acordados. |
| 08  Piloto e aceite | Executar a simulação com agentes, corrigir problemas, validar material visual e preparar guias de operação. | Entregar versão identificada, evidências, custos e pendências. Aguardar aprovação explícita do software. |

**Fora da proposta inicial.** Carrinho compartilhado entre vendedores, aplicativo nativo, licenciamento de clubes reais, folha de pagamento e automação industrial de corte. A loja web responsiva e a ordem de produção conferível integram a entrega.

### Sequência obrigatória da primeira entrega

A construção futura seguirá a ordem registrada. A entrega 01 inclui a infraestrutura de equipe e uma primeira funcionalidade de ponta a ponta. A entrega 07 verifica a operação do conjunto completo. A validação começa no primeiro PR.

| Ordem | Mudança planejada | Evidência antes de avançar |
| --- | --- | --- |
| 01.1 | Confirmar vocabulário e responsabilidades. Criar o repositório público autorizado via gh do mise e proteger a main | Destino separado, base vazia protegida e PR obrigatório (I1). Nenhum arquivo do produto entra por push direto na main |
| 01.2 | Abrir o PR de fundação em rascunho e designar a revisão de I1. Preparar Docker, scripts, lockfiles, regras de arquitetura, lint e testes. Definir PRODUCT.md e DESIGN.md com estudos da vitrine e dos dois painéis | O clone inicia sem runtimes locais. Iniciar T10 conferindo dependências ao trocar de branch. As contraprovas de importação falham pelo motivo esperado. Conferir as três propostas visuais antes da primeira vitrine |
| 01.3 | No módulo `platform`, especificar a leitura pública e a edição autenticada da loja, testar sucesso, acesso negado e conflito de revisão. Implementar domínio, aplicação e adaptadores | FastAPI usa PostgreSQL com isolamento e exporta OpenAPI. Os testes da regra independem do framework. Iniciar B5 e T2 na edição da loja e ensaiar restauração com os primeiros dados (I6) |
| 01.4 | Gerar com Orval, montar Start, Router e Query. Implementar a primeira vitrine e a edição em `features/edit-store-name`, com shadcn/ui e Motion | Conferir SSR público, hidratação e cache de duas lojas. Testar as seis entradas de B5 e a distinção entre 412 e 409 de T2. Repetir T10 com o contrato, o cliente gerado e os dados da loja. Rodar as revisões com Impeccable e registrar o resultado. A reserva da 10 e o conflito de número entram na entrega 04 |
| 01.5 | Fechar o primeiro PR com os workflows, imagens finais e todos os checks ativos. Documentar como reproduzir cada falha | Exigir revisão aplicável, checks reais e título comprovado mesmo durante E2E (I1, I2 e T9). Após o squash protegido, conferir a CI do SHA e o conjunto de imagens transferido sem reconstrução (I5), em ambiente isolado e sem promover produção |
| 01.6 | Aplicar o mesmo fluxo e a [otimização das versões v019 e v020](#otimização-da-execução-e-da-validação) a toda mudança posterior | Classificar e comprovar o [escopo da CI](#economia-de-minutos-no-github-actions) no PR e na main. Cada PR indica a entrega, os critérios aplicáveis, pré-requisitos, resultados e documentos alterados. No próximo PR elegível, conferir a solicitação automática e o bloqueio até aprovação especializada em equipe (I1 e T8). O próximo item começa quando as dependências estiverem verificadas |

**Regra para corrigir o plano durante a execução.** Marcar cada item como pendente, em andamento, bloqueado ou verificado. Registrar em `docs/plano.md` a revisão, o comando curto e a evidência. Ao descobrir que a instrução não funciona, reproduzir a falha, criar o teste quando aplicável, corrigir implementação e documentação no mesmo PR, repetir o procedimento em ambiente limpo e só então marcar o item como verificado. Uma mudança relevante de decisão recebe um ADR. Se alterar premissas aprovadas de produto, custo, privacidade ou escopo, registrar o impacto e submeter a decisão antes de seguir pela nova direção.

**Exemplo de correção.** Se o build do Start funcionar no desenvolvimento e falhar ao iniciar a imagem final, interromper o avanço do catálogo. Reproduzir com `./dev smoke`, corrigir o empacotamento, acrescentar o teste de SSR da imagem e revisar o guia de execução. Registrar o erro observado e a nova prova de funcionamento, preservando o histórico da decisão.

### Critérios de execução por entrega

Seguir as oito entregas na ordem acima. Usar os códigos nos PRs e testes. **B** identifica backend, **F** frontend e **I** infraestrutura. **D1 a D8** detalham decisões da terceira avaliação. **T1 a T11** identificam os testes adicionais. A numeração dos códigos não determina a ordem de implementação. Um código repetido indica uma prova que ganha outra condição quando a funcionalidade seguinte entra no produto.

| Entrega | Responsáveis pela decisão | Evidência que acompanha a entrega |
| --- | --- | --- |
| **01 · Fundação** | Mantenedores, API e frontend | Proteger a base e revisar o primeiro PR ([I1](#i1-proteger-o-primeiro-pr-a-partir-da-base-vazia)). Alternar branches com volumes existentes ([T10](#t10-alternar-branches-sem-perder-o-trabalho-local)). Editar a loja por revisão e chave ([B5](#b5-uma-revisão-por-confirmação), [T2](#t2-a-mesma-chave-com-outra-revisão)). Iniciar a restauração ([I6](#i6-até-que-instante-os-dados-podem-voltar-juntos)). Conferir título e CI independentes ([I2](#i2-o-título-exige-validação-explícita), [T9](#t9-editar-o-título-durante-os-testes-de-ponta-a-ponta)). Validar as imagens após o squash ([I5](#i5-promover-a-versão-homologada-como-um-conjunto)). No PR posterior elegível, provar o bloqueio por responsável em equipe ([T8](#t8-comprovar-a-aprovação-do-responsável-pelo-arquivo)) |
| **02 · Duas lojas** | Plataforma e produto | Isolar o primeiro consumidor de tarefas multilojas ([B3](#b3-isolamento-das-tarefas-por-loja)). Definir suspensão, retirada pública e destino das cobranças pendentes ([B4](#b4-atendimento-durante-a-suspensão-de-uma-loja), [D2](#d2-pagamento-pendente-durante-a-suspensão)). Confirmar a loja certa entre homônimas a 320 px ([F6](#f6-suspender-a-loja-certa-em-tela-estreita), [T4](#t4-confirmar-a-loja-certa-entre-duas-homônimas)) |
| **03 · Venda direta** | Comercial, financeiro e checkout | Conferir SKU, estampa e total ([F4](#f4-cor-escolhida-e-imagem-atrasada), [D6](#d6-duas-camisas-do-mesmo-sku-com-estampas-diferentes), [T1](#t1-o-cupom-vence-durante-a-confirmação)). Testar cobrança única, excedente, suspensão e retorno em duas abas ([B1](#b1-uma-tentativa-ativa-por-saldo-do-pedido), [D2](#d2-pagamento-pendente-durante-a-suspensão), [F2](#f2-retomar-a-compra-sem-ter-recebido-o-protocolo), [T5](#t5-a-consulta-antiga-chega-depois-da-confirmação)). Distinguir ajustes e impedir cancelamento duplicado ([B2](#b2-qual-camisa-saiu-da-encomenda), [D1](#d1-cancelar-apenas-a-quantidade-ainda-disponível-na-linha)). Retomar o estorno sem envio automático ([D4](#d4-retomar-a-devolução-sem-o-primeiro-protocolo), [T6](#t6-reconectar-sem-disparar-uma-escrita-financeira)). Alternar branches com pedido local ([T10](#t10-alternar-branches-sem-perder-o-trabalho-local)) |
| **04 · Time** | Campanhas e responsável pelo elenco | Recalcular o mínimo sem descontar a mesma peça duas vezes ([B2](#b2-qual-camisa-saiu-da-encomenda), [D1](#d1-cancelar-apenas-a-quantidade-ainda-disponível-na-linha)). Preservar o rascunho ao mudar de campanha e ignorar o erro antigo ao voltar ([F3](#f3-uma-resposta-tardia-pertence-à-campanha-de-origem), [D5](#d5-voltar-à-campanha-depois-de-escolher-outro-número)). Verificar a segunda camisa sem duplicar a atribuição |
| **05 · Fábrica** | Criação, capitã e confecção | Aprovar apenas a prova, a grade e os grupos conferidos ([F1](#f1-conferir-a-arte-antes-de-aprovar), [B5](#b5-uma-revisão-por-confirmação), [T2](#t2-a-mesma-chave-com-outra-revisão), [T7](#t7-duas-provas-com-o-mesmo-número-de-revisão)). Testar excesso e ocupação exata ([B6](#b6-duas-campanhas-disputam-a-mesma-bancada), [T3](#t3-preencher-exatamente-a-capacidade)). Arbitrar suspensão e início do corte ([B7](#b7-uma-ordem-impressa-pode-perder-a-validade), [D3](#d3-suspensão-e-início-do-corte-na-mesma-ordem)). Conferir a última peça pelo teclado ([F5](#f5-a-última-peça-sai-da-fila)). Preparar a identificação física de [D8](#d8-conferir-o-trabalho-físico-durante-a-janela-perdida) |
| **06 · Pós-venda** | Atendimento e financeiro | Atender a titular da loja suspensa e conciliar o pagamento tardio ([B4](#b4-atendimento-durante-a-suspensão-de-uma-loja), [D2](#d2-pagamento-pendente-durante-a-suspensão)). Resolver cancelamentos e abatimentos sem duplicar devoluções ([B2](#b2-qual-camisa-saiu-da-encomenda), [D1](#d1-cancelar-apenas-a-quantidade-ainda-disponível-na-linha), [D4](#d4-retomar-a-devolução-sem-o-primeiro-protocolo)). Identificar a remessa e o comprovante para [D8](#d8-conferir-o-trabalho-físico-durante-a-janela-perdida) |
| **07 · Operação** | Operador e plataforma | Recusar imagens de versões distintas ([I5](#i5-promover-a-versão-homologada-como-um-conjunto)), limitar a migração bloqueada ([I7](#i7-migração-aditiva-sob-disputa)) e testar a reversão após a primeira escrita ([T11](#t11-reverter-depois-da-primeira-escrita-da-versão-nova)). Provar o ponto comum dos dados ([I6](#i6-até-que-instante-os-dados-podem-voltar-juntos)), isolar a instalação antiga ([I4](#i4-impedir-duas-instalações-ativas)), revalidar os acessos ([I3](#i3-preservar-as-revogações-após-restaurar), [D7](#d7-preservar-uma-troca-de-credencial-ou-de-canal-de-recuperação)) e reconciliar as peças e remessas ([D8](#d8-conferir-o-trabalho-físico-durante-a-janela-perdida)). Medir perda e tempo de recuperação |
| **08 · Piloto e aceite** | Produto e operador | Consolidar as evidências dos 20 critérios, oito decisões e onze testes. Registrar data, versão, responsável, custos e pendências. Confirmar as condições de segurança do [aceite](#aceite) antes da simulação e anexar o resultado, os limites e os riscos à avaliação final |

As proteções entram junto com o risco. Na fundação, testar o isolamento do processo com os dados disponíveis. Comprovar B3 antes de o primeiro consumidor processar tarefas de várias lojas. Aplicar I7 na primeira alteração de tabela e a contraprova completa de I5 ao dispor de duas versões. A entrega 07 repete esses ensaios no conjunto completo. Se o repositório operar em modo individual, registrar por que a aprovação de equipe de T8 não se aplica e manter os demais controles.

### O que fecha cada entrega

- [ ] Identificar o módulo e a funcionalidade responsáveis, testar as dependências e registrar mudanças de fronteira. Incluir testes próximos à regra.
- [ ] Em toda mudança visual, atualizar o inventário, conferir os dois painéis quando afetados, revisar com Impeccable, registrar evidências e documentar no README os resultados representativos do produto inteiro.
- [ ] O PR está ligado à etapa do plano, inclui as mudanças de documentação e foi verificado em clone limpo pelos scripts de contêiner. O merge passa pela proteção da `main`.
- [ ] O OpenAPI exportado e o cliente Orval estão sincronizados. Chaves, erros, cache e compatibilidade de consumidores foram conferidos quando afetados.
- [ ] Quem usa o recurso consegue concluir a tarefa no celular ou no posto de trabalho correspondente. Os casos vazio, em andamento, falho e recuperado foram demonstrados.
- [ ] Há exemplos de aceitação para o caminho normal, seus limites e uma falha relevante. A suíte cobre a regressão mais cara que essa entrega pode causar.
- [ ] Uma segunda loja, uma pessoa sem a permissão necessária e uma tentativa repetida foram consideradas. Dados sensíveis estão protegidos em tela, arquivo, cache e registro.
- [ ] Contratos, alterações de dados, acessibilidade, textos, imagens e autorização de uso foram revisados. Toda migração tem estratégia de compatibilidade e recuperação.
- [ ] A equipe consegue instalar, observar a falha, corrigi-la e confirmar que o estado ficou consistente. Revisões de código e de decisões acompanham a evidência da entrega.
- [ ] A revisão do software, versões, comandos e resultados estão identificados. Vincular a cada critério aplicável a situação inicial, o resultado esperado, o observado, a data, a pessoa responsável e a evidência. Registrar limitações e o que permanece simulado.

### Riscos que precisam aparecer cedo

Antes de expandir o catálogo, a segunda entrega deve provar renderização pública, troca segura de loja, contratos TypeScript e uma compra fictícia mínima que chegue ao banco. A terceira precisa testar o provedor em ambiente de homologação quando houver acesso autorizado. A quarta deve demonstrar concorrência em PostgreSQL. A quinta precisa de uma ordem que a confecção consiga conferir peça por peça. O primeiro ensaio de restauração deve acontecer assim que existirem dados persistidos. A entrega operacional repete o ensaio no produto completo.

## Aprendizado

**Objetivo de autonomia.** Ao final, a desenvolvedora deve conseguir receber uma mudança de regra de uma confecção, descobrir a quem ela pertence, prever os efeitos em dados e telas, escrever um teste que revele a lacuna, entregar a mudança e demonstrar como recuperá-la. O tamanho do repositório, sozinho, não mede esse progresso.

### Do exemplo acompanhado à mudança independente

Usar o interesse por futebol para começar por decisões reconhecíveis. Antes de aumentar a dificuldade, observar se ela já sabe depurar uma requisição, consultar o banco, escrever um teste pequeno e explicar a diferença entre erro de tipo e regra de negócio. Usar as leituras de base somente onde surgir uma lacuna.

| Momento | Tarefa de engenharia | O que ela precisa conseguir explicar ou fazer sozinha |
| --- | --- | --- |
| 01 · Fundação | Reproduzir o ambiente em Docker, explicar a oferta e seguir o primeiro PR da API à vitrine | Corrigir um contrato desatualizado, distinguir CI de CD e explicar por que a proteção da branch pertence ao servidor |
| 01 · Organização do código | Localizar a regra de edição, trocar o adaptador em um teste e seguir o fluxo da tela até o banco | Explicar as quatro camadas e mostrar o erro detectado ao furar a fronteira de uma funcionalidade |
| 02 · Direção visual | Comparar a página de produto, o painel da confecção e o de plataforma nos dois modos de movimento | Explicar o que cada transição comunica, registrar a revisão com Impeccable e corrigir um problema de foco ou contraste |
| 02 · Duas lojas | Seguir uma publicação de produto do React ao banco. Trocar a loja ativa | Localizar uma falha de isolamento no servidor mesmo quando a tela parece correta |
| 03 · Venda direta | Trabalhar o preço de uma peça, depois cupom, frete e última unidade | Prever o saldo após duas tentativas, conferir o SQL e corrigir a condição de corrida |
| 04 · Campanha | Começar com o mínimo por grupo, depois receber o requisito dos nove kits de linha e uma goleira | Descobrir o limite da generalização e refatorar sob testes sem quebrar as lojas anteriores |
| 04 · Elenco | Comparar duas inscrições simultâneas e uma segunda camisa da mesma pessoa | Defender uma chave de unicidade com uma contraprova e escrever o ADR |
| 05 · Aprovação | Reproduzir duas abas com versões diferentes da prova de arte | Resolver concorrência otimista, atualizar o contrato HTTP e manter o rascunho na tela |
| 05 · Produção | Aplicar uma alteração antes e depois do corte | Preservar o histórico, separar correção de refação e mostrar sua consequência na margem |
| 06 · Pós-venda | Conciliar uma entrega incompleta, um reembolso e um aviso repetido | Encontrar o primeiro efeito incorreto pela trilha de eventos e provar a recuperação |
| 07 · Operação | Ajustar uma consulta lenta, evoluir o esquema e restaurar uma campanha | Produzir medições antes e depois, reconhecer a limitação do teste e reverter uma mudança |
| 08 · Aceite | Receber uma regra inédita de uma segunda confecção | Descobrir casos, defender a menor mudança segura e demonstrar o produto a quem vai operá-lo |

**Ritmo de prática proposto.** Primeiro prever o resultado de uma situação, executar, investigar onde a decisão aconteceu, modificar uma condição e criar outro caso. Em uma entrega posterior, retomar a mesma ideia sem a solução à vista. A reserva de estoque volta como reserva de capacidade, e a repetição de uma compra volta como duplicação de um reembolso. Essa adaptação usa [PRIMM](https://www.raspberrypi.org/blog/primm-talk-in-programming-lessons-research-seminar/) como referência didática e as orientações do [Institute of Education Sciences](https://ies.ed.gov/ncee/WWC/PracticeGuide/1/Published) sobre exemplos, retomada espaçada e recuperação ativa. São referências para escolher práticas. O progresso individual precisa ser observado.

**Revisão de cada tarefa.** Distinguir quatro níveis de autonomia. Primeiro ela explica uma solução pronta. Depois reproduz com apoio, resolve uma variação sozinha e, por fim, consegue justificar uma alternativa e diagnosticar uma falha. Registrar um exemplo de evidência e uma dúvida por competência. Quando a explicação estiver frágil, retomar com um caso menor, antes de introduzir outra ferramenta.

**Desafio de transferência.** Uma liga passa a aceitar o mesmo número em rodadas diferentes, mas exige que titular e reserva da mesma partida compartilhem a numeração. Antes de programar, pedir uma tabela de exemplos com duas partidas, duas lojas e um pedido antigo. A solução precisa preservar o histórico, prever o efeito no índice e definir a mudança de contrato. O desafio avalia raciocínio sobre um requisito novo. Sua inclusão no produto depende de uma necessidade real.

**Material a preservar para o futuro livro.** Guardar exemplos de negócio anonimizados, decisões, revisões executáveis, testes de regressão, diferenças de contrato e evidências de restauração. Nenhum capítulo será escrito antes da aprovação do software. Uma mudança feita para explicar um conceito deve continuar justificável no produto que o cliente recebe.

## Leituras gratuitas

A ordem acompanha os problemas do projeto. É possível consultar os materiais abaixo sem comprar livros ou contratar assinaturas. Referências em inglês entram onde detalham uma técnica usada diretamente. Os exemplos do projeto serão próprios, inclusive quando o texto de apoio tiver licença restritiva para adaptação.

| Quando consultar | Material | Pergunta para trazer de volta ao projeto |
| --- | --- | --- |
| Ao nivelar Python | [Tutorial oficial em português](https://docs.python.org/pt-br/3/tutorial/), [FastAPI do Zero](https://fastapidozero.dunossauro.com/estavel/) e [tutorial oficial do FastAPI](https://fastapi.tiangolo.com/pt/tutorial/) | O que a ferramenta valida sozinha e qual decisão de negócio continua sendo nossa? |
| Ao iniciar a suíte | [pytest do Zero](https://pytestdozero.dunossauro.com/), [testes em Engenharia de Software Moderna](https://engsoftmoderna.info/cap8.html) e [Obey the Testing Goat](https://www.obeythetestinggoat.com/) | Qual é o menor teste que revela o defeito? Adaptar o raciocínio do material em Django à aplicação FastAPI |
| Antes das fronteiras | [Arquitetura em Engenharia de Software Moderna](https://engsoftmoderna.info/cap7.html), [DDD Reference](https://www.domainlanguage.com/wp-content/uploads/2016/05/DDD_Reference_2015-03.pdf) e [Bounded Context](https://martinfowler.com/bliki/BoundedContext.html) | Quais pessoas dão significados diferentes à palavra pedido? |
| Ao modelar o primeiro lote | [Architecture Patterns with Python, edição online](https://www.cosmicpython.com/), capítulos de [domínio](https://www.cosmicpython.com/book/chapter_01_domain_model.html), [repositório](https://www.cosmicpython.com/book/chapter_02_repository.html), [serviços](https://www.cosmicpython.com/book/chapter_04_service_layer.html) e [TDD](https://www.cosmicpython.com/book/chapter_05_high_gear_low_gear.html) | Como manter o teste de uma regra independente de framework e banco? |
| Ao reservar a última unidade | [Unidade de trabalho](https://www.cosmicpython.com/book/chapter_06_uow.html), [agregados](https://www.cosmicpython.com/book/chapter_07_aggregate.html), [sessões do SQLAlchemy](https://docs.sqlalchemy.org/en/21/orm/session_basics.html) e [isolamento no PostgreSQL](https://www.postgresql.org/docs/19/transaction-iso.html) | Qual fato concorrente torna o teste em memória insuficiente? |
| Ao fechar uma campanha | [Eventos](https://www.cosmicpython.com/book/chapter_08_events_and_message_bus.html), [modelos de leitura](https://www.cosmicpython.com/book/chapter_12_cqrs.html) e [composição](https://www.cosmicpython.com/book/chapter_13_dependency_injection.html) | Qual efeito exige a mesma transação e qual pode esperar? |
| Ao trabalhar com outra pessoa | [Proteções no GitHub](https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-rulesets/available-rules-for-rulesets), [Compose](https://docs.docker.com/compose/how-tos/production/), [cliente FastAPI](https://fastapi.tiangolo.com/advanced/generate-clients/), [Orval](https://orval.dev/docs/guides/react-query/) e [TanStack Start com Query](https://tanstack.com/start/latest/docs/framework/react/guide/tanstack-query) | Qual etapa detecta que um PR quebra um consumidor? Como outra pessoa reproduz a falha sem instalar runtimes? |
| Ao revisar a interface | [Estado no React](https://react.dev/learn/choosing-the-state-structure), [Testing Library](https://testing-library.com/docs/guiding-principles/), [Vite+](https://viteplus.dev/guide/) e [Playwright](https://playwright.dev/docs/best-practices) | O que a atleta ainda precisa ver e editar depois que uma operação falha? |
| Ao amadurecer o código | [Refatoração em português](https://engsoftmoderna.info/cap9.html), [Extract Function](https://refactoring.com/catalog/extractFunction.html) e [pirâmide prática de testes](https://martinfowler.com/articles/practical-test-pyramid.html) | Qual teste permite extrair uma política sem prender o código à estrutura atual? |
| Ao implantar e operar | [DevOps em português](https://engsoftmoderna.info/cap10.html), [Alembic e limites da geração automática](https://alembic.sqlalchemy.org/en/latest/autogenerate.html), [SRE](https://sre.google/workbook/implementing-slos/) e [OpenTelemetry para Python](https://opentelemetry.io/docs/languages/python/) | Como descobrir a falha antes da reclamação e comprovar que a recuperação funcionou? |

**Cuidado com a idade dos exemplos.** Estudar os princípios de *Architecture Patterns with Python* e dos textos clássicos de arquitetura. Confirmar APIs e ferramentas nas páginas oficiais atuais. Reproduzir na stack aprovada apenas o comportamento que passar pelos testes do projeto.

## Direção de arte para o produto inteiro

**A ambição visual vale para todas as telas.** Quem passa da loja da torcida para a conferência dos kits ou para a conciliação do caixa deve reconhecer o mesmo produto. A proposta combina a tipografia dos números de camisa, o desenho de uma súmula de jogo, fotografia de tecido e ilustrações originais dos clubes fictícios. A quantidade de movimento acompanha a tarefa. A qualidade de composição, acabamento e resposta à interação é a mesma em todas as áreas.

### O que observar no CSS Design Awards

Estas referências do [CSS Design Awards](https://www.cssdesignawards.com/sites/no-football-colors/49377/) orientam decisões diferentes. Cada aplicação na última coluna é uma proposta original para o marketplace. As fichas oferecem referências de direção de arte. Validaremos a experiência com as telas reais e as pessoas que as usam.

| Referência | O que motivou a escolha | Como traduzir para o projeto |
| --- | --- | --- |
| [No Football Colors](https://www.cssdesignawards.com/sites/no-football-colors/49377/) | Futebol como cultura, publicação editorial e comércio | Contar a história de uma coleção e mostrar a peça com o mesmo cuidado na loja e no editor de catálogo |
| [Professional Goalkeeper Gloves](https://www.cssdesignawards.com/sites/professional-goalkeeper-gloves/48550/) | Produto esportivo em destaque, tipografia e resposta à interação | Fotografar ou ilustrar o detalhe do tecido e a aplicação do número na prévia, na prova da arte e na conferência de fábrica |
| [Interactive 3D Locker Room](https://cssdesignawards.com/sites/interactive-3d-locker-room/50499/) e [GoalCard](https://www.cssdesignawards.com/sites/goalcard/50387/) | Camisas, ilustrações e identidade individual dos atletas | Criar uma apresentação própria da escalação e do convite. Abrir a ficha da atleta a partir da camisa, com uma lista textual equivalente |
| [MLB Live Scorebug](https://cssdesignawards.com/sites/mlb-live-scorebug/48948/) | Acompanhamento de partidas e consulta de estatísticas | Compor o painel de produção como um placar legível de lotes, progresso e atrasos. Cada número permite abrir as peças que o compõem |
| [Grassfeld](https://www.cssdesignawards.com/sites/grassfeld-financial-management/49852/) | Leitura de informações financeiras complexas | Dar ao extrato, à conciliação e aos repasses hierarquia editorial, visualizações legíveis e detalhe de cada movimento |
| [Fencing Visualized Data Archive](https://cssdesignawards.com/sites/fencing-visualized-data-archive/44731/) e [He110, this is Inter](https://www.cssdesignawards.com/sites/he110-this-is-inter/32571/) | Exploração de dados esportivos e narrativa com símbolos | Mostrar a trajetória de uma peça ou ocorrência com marcos ilustrados. Conservar datas, autoria e uma versão em texto |

### Uma identidade que acompanha a camisa 10

**Proposta para a primeira revisão visual.** Usar títulos condensados inspirados na numeração esportiva, texto de leitura com boa distinção entre caracteres e algarismos tabulares para quantidades e dinheiro. Combinar fundos de papel claro e azul profundo com uma cor de destaque da loja. Reservar cores semânticas para atenção, erro e confirmação, sempre com texto ou símbolo. Explorar costuras, escudos inéditos e marcas de campo em divisórias e ilustrações, longe dos valores e das letras pequenas.

A mesma peça aparece em três escalas. Na loja, a camisa ocupa a fotografia principal e revela detalhes do tecido. Na escalação, a silhueta e o número ajudam a encontrar a atleta. Na fábrica, uma miniatura com revisão, tamanho e acabamento permite conferir a peça ao lado da ordem. A forma visual se repete porque o trabalho precisa reconhecer o mesmo objeto.

**Personalização por loja.** Cada confecção terá identidade própria dentro de um sistema comum. Permitir marca, cores, destaques e imagens autorizados. Aplicar limites de contraste e alternativas seguras. Identificar a loja ativa nos painéis e nas ações financeiras até quando duas confecções usam cores parecidas. Não depender de cor para saber em qual empresa se está trabalhando.

### Critérios por área

| Área que precisa de direção de arte | Composição e interação próprias | O que demonstrar na revisão |
| --- | --- | --- |
| Entrada, login, recuperação e convites | Na entrada pública, mostrar a identidade da loja e reservar espaço ao formulário. Exibir escudo, camisa, nome do time, prazo e ação de adesão somente após validar sessão, loja e convite | Testar sem sessão, com convite vencido e com convite válido. Só o último caso autenticado identifica a equipe e permite aderir. Recuperar o acesso pelo teclado |
| Marketplace, vitrines, busca e páginas institucionais | Ensaio editorial das coleções, capas de temporadas e recortes originais. Ao filtrar, manter a peça escolhida como referência visual | Encontrar produto e preço no celular, voltar à posição anterior e navegar sem depender de hover |
| Produto, medidas e personalização | Frente e costas coordenadas, ampliação da costura, régua com medidas e prévia da estampa | Comparar dois tamanhos, editar nome, [trocar a cor](#f4-cor-escolhida-e-imagem-atrasada) e [editar uma estampa sem alterar outra peça](#d6-duas-camisas-do-mesmo-sku-com-estampas-diferentes) |
| Carrinho, checkout, pagamento e comprovante | Resumo inspirado no ingresso de jogo com tipografia clara para total, frete e prazo. Cada etapa concluída deixa um registro visível | [Rever o total após desconto](#t1-o-cupom-vence-durante-a-confirmação), [retomar após perda da primeira resposta](#f2-retomar-a-compra-sem-ter-recebido-o-protocolo) e distinguir pedido recebido de valor confirmado |
| Conta, escalação e campanhas | Grade de camisas com alternativa em lista, prazo de adesão e resumo de pendências por posição ou peça | [Corrigir a disputa pela 10](#f3-uma-resposta-tardia-pertence-à-campanha-de-origem) sem perder escolhas e sem expor informações privadas de colegas |
| Administração da confecção | Painel com a programação do dia, a encomenda mais urgente, ilustração própria do lote e quantidades por fase. A seleção de uma fase abre a fila correspondente | Achar o primeiro atraso e agir sem procurar em vários gráficos. Preservar filtro, foco e posição ao voltar |
| Catálogo, ofertas e criação | Mesa de edição com amostras de cor, prévia da vitrine e comparação de arte lado a lado. Cada revisão mostra autor e data | [Identificar o patrocinador alterado e a revisão que perdeu o aceite](#f1-conferir-a-arte-antes-de-aprovar). A comparação também funciona sem arrastar |
| Estoque, calendário, produção e expedição | Grade por peça e tamanho, agenda visual de capacidade, fila de corte e etiquetas consistentes com a tela. O avanço de uma peça destaca a etapa que mudou | Localizar o calção pendente e [conferir a última peça](#f5-a-última-peça-sai-da-fila). Conferir impressão monocromática e uso em tela pequena |
| Financeiro, relatórios e repasses | Colunas estáveis, extrato com valores alinhados e visualização da composição do saldo ligada às linhas de origem | Reconstruir o valor líquido e [retomar um estorno parcial por teclado](#d4-retomar-a-devolução-sem-o-primeiro-protocolo). Oferecer tabela equivalente ao gráfico |
| Administração da plataforma | Diretório de lojas com marcas, fila de moderação com contexto e histórico de acessos. Identidade do operador e loja afetada permanecem à vista | [Distinguir lojas homônimas](#t4-confirmar-a-loja-certa-entre-duas-homônimas) antes de uma suspensão e compreender o alcance da ação no [diálogo de confirmação em tela estreita](#f6-suspender-a-loja-certa-em-tela-estreita) |
| Suporte, devoluções e auditoria | Linha do tempo da peça com prova, ocorrências e responsáveis. O detalhe abre junto à etapa selecionada | Explicar uma refação sem perder a conversa anterior e sem depender de ícones sem rótulo |
| Carregamento, lista vazia, erro, permissão negada, página ausente e sessão expirada | Ilustrações próprias, texto específico e uma ação de recuperação. Reservar o espaço final do conteúdo durante a espera | Entender o que ocorreu e retomar a tarefa com os dados permitidos. Testar também imagem ausente, rede lenta e texto longo |

**Cobertura do produto.** Incluir no inventário cada rota, diálogo, painel lateral, mensagem transacional e estado assíncrono. O job `UI` compara a lista de rotas de página do TanStack Router com os identificadores do inventário. Uma página nova sem responsável, tarefa principal e cenário visual bloqueia o PR. Para rotas dinâmicas, associar dados fictícios representativos de cada perfil. Rotas técnicas e redirecionamentos puros precisam de uma justificativa de exclusão. Diálogos, erros e outros estados dentro da mesma rota entram como cenários de componente ou de jornada, com revisão explícita no PR.

**Serviços externos.** Em conteúdo hospedado por terceiros, documentar o trecho fora do nosso controle e personalizar apenas os elementos permitidos. A ida ao provedor e a volta ao marketplace precisam ser reconhecíveis.

### shadcn/ui, Motion e organização por funcionalidades

Adotar [shadcn/ui com TanStack Start](https://ui.shadcn.com/docs/installation/tanstack) e Tailwind CSS. Revisar o código dos componentes incorporados, inclusive sua semântica, composição, foco, variantes e dependências. Definir [variáveis semânticas de tema](https://ui.shadcn.com/docs/theming) em `web/src/shared/styles/` e manter a configuração em `web/components.json`. A instalação e a atualização dos componentes ocorrem na imagem web, sob revisão de diff.

| Onde fica | O que pertence ali |
| --- | --- |
| `shared/ui/` | Componentes adaptados de shadcn/ui, como botões, diálogos, menus, abas, campos e tabelas. Documentar estados, contraste e navegação de teclado |
| `shared/motion/` | Durações, curvas, regras de interrupção e política de movimento reduzido com [Motion para React](https://motion.dev/docs/react) |
| `features/reserve-shirt-number/ui/` | Seletor de camisa, feedback após confirmação, tratamento de conflito e respectiva versão estática |
| `features/monitor-production/ui/` | Painel de lotes, indicação da peça recém-conferida e navegação para a fila filtrada |
| `features/reconcile-payments/ui/` | Composição visual do repasse e expansão do lançamento que o originou |

**Ritmo proposto para os primeiros ensaios.** Respostas curtas de 120 a 180 ms para seleção e foco visual. Transições de 200 a 320 ms para relacionar uma ficha ao seu detalhe. Reservar uma apresentação um pouco mais longa para uma coleção aberta pela pessoa. Não atrasar foco, envio, leitura, navegação ou liberação de controles para aguardar uma animação.

- **Na compra**, trocar imediatamente a variante disponível, a seleção e o nome acessível da cor. Se a nova foto demorar, anunciar a prévia pendente e retirar a foto anterior da área de confirmação. Manter a cor escolhida por texto mesmo se a imagem falhar.
- **Na confecção**, destacar a peça conferida e atualizar o total. Preservar o filtro. Quando a linha sair da fila, levar o foco à próxima tarefa ou ao resumo de conclusão.
- **Na plataforma**, ao investigar um repasse, abrir a composição do saldo junto ao total que a originou. Preservar a posição no extrato. Um valor pendente nunca anima como se estivesse pago.
- **Em qualquer tela**, permitir interrupção e respeitar [movimento reduzido](https://motion.dev/docs/react-accessibility) com `MotionConfig` com `reducedMotion="user"` e `useReducedMotion`. Desligar deslocamentos, rotação e efeitos decorativos quando solicitado. Verificar também opacidade, CSS, vídeos e transições fora do Motion, que exigem tratamento próprio. Fornecer o estado final por texto e forma. Conferir a apresentação antes da hidratação e com os efeitos desligados.

#### F4. Cor escolhida e imagem atrasada

Na vitrine da entrega 03, selecionar três cores rapidamente, atrasar as imagens, inverter a ordem de chegada e provocar a falha da última. Repetir a inclusão no carrinho durante a espera e depois da falha. A opção marcada, o nome anunciado e o SKU enviado precisam coincidir com a última escolha disponível. Uma variante indisponível deve estar sinalizada e não pode ser incluída. Não esperar a animação para aceitar uma escolha inequívoca.

#### D6. Duas camisas do mesmo SKU com estampas diferentes

Na entrega 03, declarar na oferta se a compra admite estampas distintas para a mesma variante. Para as lojas de demonstração, exercitar as duas políticas. Quando permitido, cada personalização tem uma linha própria com identidade estável, quantidade, texto e prévia. Vincular a edição, a imagem carregada e a confirmação à linha e à revisão da personalização. Conservar a escolha na passagem do carrinho para o pedido e para o comprovante.

**Prova.** Incluir duas camisas azuis M com o mesmo SKU, uma “ANA 10” e outra “BIA 11”. Mudar a segunda para “BIA 12” e inverter a ordem de chegada das prévias. Recarregar o carrinho, conferir as quantidades, fechar a compra e verificar o comprovante. “ANA 10” permanece intacta. Em nova execução, remover apenas a segunda linha. Na oferta que restringe essa combinação, explicar a restrição antes de adicionar a segunda peça e manter a primeira sem alteração.

#### F5. A última peça sai da fila

Na confecção da entrega 05, confirmar por teclado a penúltima peça com o filtro de pendências ativo e, depois, a última. Se o botão que abriu o diálogo desapareceu, focar a próxima linha elegível ou, ao esvaziar a fila, seu título ou resumo. Conservar o filtro e anunciar cada resultado uma única vez. Repetir com leitor de tela, movimento completo e movimento reduzido. [Retorno do foco em diálogos](https://www.w3.org/WAI/ARIA/apg/patterns/dialog-modal/).

**A fila muda com o diálogo aberto.** Fixar a referência da ordem, da peça e da revisão que a pessoa viu ao abrir a confirmação. Enquanto a peça 12 aguarda confirmação, outra estação a inicia e a 13 assume sua posição na lista. Revalidar a referência original no servidor conforme D3. Interromper e anunciar a mudança quando a 12 deixar de ser elegível. Atualizar a fila e verificar que a 13 continua pendente. Mover o foco até a próxima peça não executa a ação sobre ela.

#### F6. Suspender a loja certa em tela estreita

Na administração da plataforma da entrega 02, abrir a confirmação a 320 px CSS de largura e repetir em 1280 px com zoom de 400%. Conferir nome e subdomínio da loja, consequências da suspensão, botões de cancelar e confirmar, leitura e foco visível. Fechar sem alterações e depois confirmar na loja de teste. Avaliar à parte tabelas que realmente exijam duas dimensões. A exceção da tabela não se estende ao diálogo. [Refluxo do conteúdo](https://www.w3.org/WAI/WCAG22/Understanding/reflow.html) e [foco desobstruído](https://www.w3.org/WAI/WCAG22/Understanding/focus-not-obscured-minimum.html).

#### T4. Confirmar a loja certa entre duas homônimas

Na entrega 02, usar duas lojas de teste com o mesmo nome comercial. Exibir o subdomínio ou outra referência inequívoca na lista e no diálogo, inclusive no anúncio do leitor de tela. Ao abrir a confirmação, vincular a ação ao identificador estável da loja apresentada. Se o alvo não puder ser validado, interromper a ação.

**Prova.** A 320 px, abrir a suspensão pelo teclado e reordenar a fila em segundo plano. Confirmar e verificar o estado das duas lojas, incluindo as respectivas vitrines. Somente a loja indicada no diálogo pode ser suspensa.

### Como validar com Impeccable

O repositório do produto terá seu próprio `PRODUCT.md` com público, tarefas e limites, um `DESIGN.md` com identidade, exemplos, tokens e movimento e um inventário de telas em `docs/interface.md`. Para cada entrada, registrar rota ou componente, perfil, loja de teste, estados cobertos, referência visual, responsável, evidência, problemas encontrados e revisão que os resolveu.

1. **Antes da primeira vitrine**, apresentar conjuntamente a tela de produto, a mesa de produção e a administração da plataforma com dados fictícios. Usar esse trio para revisar a identidade. A aprovação de uma página isolada não fecha a direção visual.
2. **A cada PR de interface**, executar `./dev ui-check`. O comando usará o [detector do Impeccable](https://impeccable.style/docs/cli/) em versão fixada, em contêiner, além de testes de componentes e verificações visuais em navegador. Registrar os achados e validar as opções reais da versão escolhida na fundação. Proibir o envio de dados operacionais a ferramentas de revisão.
3. **Durante a revisão de design**, usar `$impeccable critique` no Codex para avaliar hierarquia, clareza, caráter e adequação da interação. Usar `$impeccable audit` para revisar acessibilidade, responsividade, temas, desempenho e robustez. [Critique](https://impeccable.style/docs/critique/) e [audit](https://impeccable.style/docs/audit/) são revisões guiadas. O detector de código e os testes automatizados têm funções distintas. A CI não depende de uma assinatura de IA.
4. **Conferir a interface renderizada**, em larguras iniciais de 320, 360, 768 e 1440 px, nas duas lojas fictícias, com teclado, toque, zoom, leitor de tela e movimento reduzido. Repetir as tarefas com conteúdo extenso, dados vazios e configurações de contraste difíceis. Usar capturas estáveis para regressões visuais e uma execução separada com movimento ativo para testar cancelamento e foco.
5. **Fechar a revisão**, corrigindo bloqueios de uso, erros de identificação da loja, problemas de foco, vazamento de dados e falhas de leitura antes do merge. Documentar os demais achados com prioridade e responsável. Repetir os testes, revisar as diferenças visuais e atualizar o inventário. Uma nova captura de referência exige explicação da mudança.

### Texto proposto para o README do produto

> **Por que o futebol aparece até no painel de produção?**
>
> Para quem joga, escolher a camisa 10 pode ser a parte mais esperada da encomenda. Para quem fabrica, essa mesma camisa precisa chegar com o nome certo, no tamanho certo e com a arte que o time aprovou. Desenhamos o produto para que as duas pessoas reconheçam a mesma peça, desde a primeira escolha até a entrega.
>
> Na vitrine, a camisa ganha espaço para mostrar o tecido e a estampa. Na confecção, sua miniatura acompanha a ordem e ajuda a encontrar a peça que falta. No painel financeiro, cada valor pode ser seguido até a compra que lhe deu origem. Quem passa o dia trabalhando nessas telas merece o mesmo cuidado visual de quem visita a loja pela primeira vez.
>
> Usamos shadcn/ui como base dos componentes e Motion para mostrar o que mudou. A numeração, as cores dos times e os detalhes de costura dão identidade ao conjunto. Cada tarefa continua disponível com as animações desligadas.

Na construção, adaptar o trecho ao que tiver sido demonstrado. No README público, colocar lado a lado imagens reais da vitrine, do painel da confecção e da plataforma, com texto alternativo e dados fictícios. Mostrar uma interação curta acompanhada de imagem estática. Vincular o guia visual, os créditos, as referências e a evidência de revisão com Impeccable.

## Identidade visual

Após a aprovação do plano, o assistente criará e aplicará os materiais nas telas. As lojas, equipes e marcas de demonstração serão fictícias.

| Conjunto | O que será preparado | Como conferir |
| --- | --- | --- |
| Identidade | Nome de trabalho, marca original, símbolo, ícone do site, tipografia, paleta, ícones e padrões gráficos. | Marca legível em telas pequenas e em fundo claro ou escuro. Entregar versões vetoriais dos símbolos. |
| Marketplace | Capas de campanha, destaques de categorias, imagens para vitrine, compartilhamento e páginas institucionais. | Enquadramento para celular e computador, ponto de interesse preservado, chamada legível e sem texto fictício de preenchimento. |
| Lojas e equipes | Duas lojas de demonstração com identidades próprias. Escudos, patrocinadores fictícios, uniformes de linha, goleiro, reserva e torcida. | A pessoa reconhece a loja em toda a jornada e o time nas etapas autorizadas, inclusive nos comprovantes. Nenhum clube real é usado sem autorização. |
| Catálogo | Imagens ilustrativas originais de estilo fotográfico, frente e costas, detalhes de tecido, variações de cor, calções, meiões e guias de medidas. | Mostrar as mesmas peças em todas as vistas. Marcar o que é ilustrativo. Uma oferta real exige validação do fornecedor contra a peça que será entregue. |
| Personalização | Bases para prévia de nome, número, escudo e patrocinador, com áreas de aplicação, cores e identificação da revisão. | Prova visual consistente com o pedido. Distinguir prévia de venda e arquivo industrial homologado pela fábrica. |
| Painéis e suporte | Ilustrações para telas vazias e erros, ícones de situação, modelos de e-mail, comprovantes, etiquetas, lista de separação e ordem de produção. | Verificar uso com teclado, tamanho de impressão, leitura em preto e branco e estados sem depender só de cor. |

### Como os materiais acompanham o projeto

Prever originais editáveis quando cabível, imagens otimizadas, textos alternativos e inventário de origem e permissão de uso. Incluir dados de demonstração coerentes para navegar da vitrine ao painel. Conferir as telas com o conjunto final.

> **Uso comercial**
>
> Para cada vendedor real, confirmar direitos de uso de marcas, fotos e patrocínios com o responsável. Não reaproveitar imagens do clone como catálogo. Manter a arte privada de cada equipe fora da busca pública.

## Custos

A proposta permite desenvolver, testar e demonstrar a jornada localmente sem contratar software por assinatura. A loja pública precisa de um responsável pela operação e pelos respectivos custos.

| Camada | Decisão recomendada | Limite a considerar |
| --- | --- | --- |
| Desenvolvimento | [TypeScript](https://github.com/microsoft/TypeScript/blob/main/LICENSE.txt), [React](https://github.com/facebook/react/blob/main/LICENSE), [Python](https://docs.python.org/3/license.html) e [FastAPI](https://github.com/fastapi/fastapi/blob/master/LICENSE). Para os testes, usar dados fictícios e serviços locais. [PostgreSQL](https://www.postgresql.org/about/licence/) é o banco proposto. | Revisar licenças das dependências e ferramentas. [Docker Desktop](https://docs.docker.com/subscription-billing/desktop-license/) tem condições específicas de uso comercial. |
| Hospedagem | Aceitar uma infraestrutura já disponível e autorizada. O operador cuida de servidor, rede, armazenamento, domínio e recuperação. | Para referência, o [Lightsail](https://aws.amazon.com/pt/lightsail/pricing/) anuncia Linux com IPv4 e 2 GB por US$ 12 ao mês. É um exemplo de custo de servidor, sem garantia de capacidade. |
| Endereços e dados | Subdomínios sob domínio controlado pelo operador. [Let’s Encrypt](https://letsencrypt.org/docs/faq/) disponibiliza certificados gratuitos. Manter cópia recuperável em outro local. | Domínio, suporte, cópias externas, mensagens, monitoramento e tempo de operação entram no orçamento. |
| Pagamentos | Avaliar [Stripe Connect](https://stripe.com/br/connect/pricing), como na referência. Ensaiar em [ambiente de testes](https://docs.stripe.com/testing). Comparar com [Mercado Pago para marketplace](https://www.mercadopago.com.br/developers/pt/docs/checkout-pro-preferences/how-tos/integrate-marketplace) no Brasil. | O preço depende de quem controla as tarifas, do tipo de conta e de cada meio. Uma cobrança real exige verificar elegibilidade e contrato. |
| Venda e entrega | Propor comissão sobre vendas concluídas, sem assinatura da loja. Admitir retirada e tabela de frete do lojista. | Validar margem, devoluções, repasses e custo de suporte. Conferir emissão fiscal com o lojista e a contabilidade. |

### Uma venda de R$ 1.000 para simular a conversa

Se repetíssemos os [10% do clone](https://github.com/code-with-antonio/next15-multitenant-ecommerce/blob/a9dfd377cb2526070d19b78ef4db5cb118afa4c6/src/constants.ts) sobre R$ 1.000 de mercadoria sem frete, a comissão bruta seria R$ 100. Restariam R$ 900 antes das tarifas e demais custos do vendedor. Um reembolso de R$ 200 com reversão proporcional reduziria a comissão para R$ 80 e o valor bruto do vendedor para R$ 720. É uma simulação. O percentual e a regra de reversão estão abertos.

> **Dois atalhos que eu evitaria**
>
> Os termos do [Vercel Hobby](https://vercel.com/legal/terms) limitam o plano ao uso pessoal ou não comercial. A [Render](https://render.com/docs/free) desaconselha instâncias gratuitas em produção. O [Mercado Pago](https://www.mercadopago.com.br/ferramentas-para-vender/check-out) anuncia checkout sem mensalidade e com cobrança por venda. Verificar as condições da modalidade escolhida.

**Ambiente sem assinatura.** Planejar PostgreSQL, API, trabalhador, frontend, armazenamento local de arquivos, caixa de e-mail de teste e simulador de pagamentos na máquina do projeto. Executar todos esses serviços em contêineres na rede local do Compose. Verificar as condições da distribuição do Docker. Aplicar a proteção de branch disponível no repositório público. Fornecer dados fictícios e um roteiro para zerar apenas o ambiente descartável de testes. Ensaiar a compra inteira sem credenciais externas.

**Conta comercial a validar.** Para a plataforma, subtrair da comissão efetivamente retida os custos variáveis de pagamento que ela assume, atendimento, disputas e infraestrutura. Para a confecção, considerar valor líquido, material, mão de obra, frete subsidiado, tributos e refações. Calcular o ponto de equilíbrio dividindo os custos fixos mensais pela contribuição positiva média por pedido. Se a contribuição for negativa, o aumento do volume amplia a perda.

## Mercado

Há sinais de procura por partes do produto. Eles ajudam a identificar quem entrevistar e quais tarefas observar. A pesquisa ainda não mede demanda pelo conjunto.

O [MDIC](https://www.gov.br/mdic/pt-br/assuntos/noticias/2025/junho/vendas-de-pequenas-empresas-pela-internet-crescem-1-200-desde-a-pandemia-mostra-painel-do-mdic) informa R$ 67 bilhões em vendas eletrônicas de micro e pequenas empresas brasileiras em 2024. É um dado amplo de comércio eletrônico. Usá-lo para estimar o mercado de software para uniformes inflaria a oportunidade.

### Quatro pedidos públicos de desenvolvimento

| Data e fonte | O que o comprador pediu ou relatou | O que investigar |
| --- | --- | --- |
| [09 jun. 2025](https://www.workana.com/job/desenvolvimento-de-plataforma-saas-de-e-commerce-estilo-nuvemshop) | Plataforma para o lojista criar a própria loja, com painel, pedidos, produtos e personalização. | Quem configura a primeira loja e até onde ela deve ser personalizável? |
| [07 jul. 2026](https://www.workana.com/pt/job/desenvolvimento-de-sistema-de-ordem-de-servico-personalizado-para-fabrica-de-personalizacao) | Uma fábrica de personalizados relatou erros ao organizar ordens no CorelDraw. Pediu arte, técnica, posição, prazo, saldo e ordem em PDF. | Que informação se perde entre a venda e a bancada? Qual foi o custo da última falha? |
| [12 ago. 2026](https://www.workana.com/pt/job/desenvolvimento-de-aplicativo-sistema-para-gestao-de-empresa-de-estamparia) | Uma estamparia buscou gestão de clientes, fornecedores, materiais, produtos acabados e andamento da fabricação. | Quem atualiza a quantidade física e em que momento ela fica comprometida? |
| [02 set. 2026](https://www.workana.com/job/desenvolvimento-de-e-commerce-para-venda-de-camisetas-personalizadas) | Loja online de camisetas com escolha de modelo, cor, estampa e texto, carrinho, pagamentos e administração. | O que o cliente consegue decidir sozinho? Quais pedidos ainda dependem do vendedor? |

Os quatro anúncios da Workana descrevem intenções. Não verifiquei contratação, orçamento efetivo, entrega, satisfação ou representatividade. São compradores diferentes.

### O que muda no futebol

A [Asa Sports](https://asasports.com.br/pages/uniformes-futebol) descreve cor de goleiro e numeração. A [Dry Sports](https://usedrysports.com.br/futebol/) diferencia o mínimo de conjuntos e de camisas. A [Energia Esportes](https://www.energiaesportes.com.br/futebol/vestuario/kit-camisa-calcao-meiao/kit-c-10-uniformes-camisa-calcao-meiao-personalizado-dero-sports) lista um kit com nove camisas de linha, uma de goleiro, dez calções e dez meiões. A [Palosa](https://palosauniformes.com.br/perguntas-frequentes/) usa mínimo por cor e personalização.

> **Leitura para o projeto**
>
> Essas políticas variam. O plano prevê regras por loja e registros do que foi combinado em cada compra. Um fornecedor não decide a política dos demais.

## Concorrentes

Preços anunciados nas páginas consultadas em 22/12/2026. Os pacotes têm escopos diferentes. A comparação serve para orientar entrevistas e pode mudar sem aviso.

| Produto e fonte | Oferta observada | Consequência para a proposta |
| --- | --- | --- |
| [Nuvemshop](https://www.nuvemshop.com.br/planos-e-precos) | Plano Começo gratuito. O [Nuvem Pago](https://atendimento.nuvemshop.com.br/pt_BR/minha-conta-nuvem-pago/quais-sao-as-taxas-e-tarifas-do-nuvem-pago) indica 0,99% para Pix. | Uma vitrine com checkout já tem alternativa sem mensalidade de plataforma. |
| [Yampi](https://help.yampi.com.br/pt-BR/articles/8843537-quais-os-planos-e-taxas-da-yampi) | Basic sem mensalidade e taxa de 2,5% por venda confirmada. | Separar cobrança da plataforma e tarifa do provedor de pagamentos. |
| [Pedido Personalizado](https://www.nuvemshop.com.br/loja-aplicativos-nuvem/pedido-personalizado) | Aplicativo da Nuvemshop. Basic a R$ 49,90 por mês e Pro a R$ 139,90. | Campos, anexos e prévia já são vendidos como extensão de uma loja. |
| [Brinderoz](https://www.brinderoz.com.br/planos/) | Gestão a partir de R$ 39,90 por mês. Loja como adicional. [Recursos](https://www.brinderoz.com.br/funcionalidades/) incluem grade e aprovação de arte conforme o plano. | Conferir se a ligação entre adesão individual, arte e lote evita trabalho que o cliente ainda faz à mão. |
| [Imprima Store](https://www.imprimastore.com/planos) | Bronze com valor equivalente a R$ 124 por mês no anual, total de R$ 1.488. | Outra referência de loja ligada à gestão de pedidos para produção gráfica. |
| [Pedido Junto](https://pedidojunto.com.br/) | Anuncia piloto por R$ 49 para cinco empresas e R$ 99 por campanha depois. | Um organizador de pedidos coletivos pode resolver parte da necessidade por campanha. |
| [Beevix](https://beevix.com.br/segmentos/confeccoes-de-uniformes-esportivos) | O fornecedor descreve grade por time e arquivo aprovado. Informa lançamento pela confecção e conferência manual dos números. | Testar se vale deixar cada atleta preencher seus dados e sinalizar conflito antes do corte. |

Fora do Brasil, a [Custom Ink](https://www.customink.com/help_center/gof-how-can-i-collect-money-from-my-group) permite colher tamanhos com ou sem pagamento individual. O [fechamento](https://www.customink.com/help_center/gof-how-do-i-place-my-group-order-form-order) exige ação do organizador e prevê cancelamento e reembolso em uma situação específica. É uma referência de fluxo, sem importar suas condições para o Brasil.

> **Hipótese de diferenciação**
>
> Demonstrar um lote rastreável, desde cada compra até a peça entregue. A defesa comercial depende de reduzir retrabalho e erros o suficiente para compensar a troca de ferramenta.

## Piloto

**Decisão de 23/12/2026 · v021.** O responsável pelo produto cancelou o piloto com pessoas por indisponibilidade de voluntários. Nesta entrega, a prova prática será uma simulação automatizada com agentes. O roteiro de entrevistas e as metas humanas abaixo ficam reservados para uma validação comercial futura, caso seja autorizada. Não recrutar, enviar convites externos, operar com dinheiro real ou publicar o serviço.

### Simulação da entrega 08

Partir da revisão identificada na main. Conferir a instalação em clone limpo e a recuperação em Docker. Usar dados inventados, contas de teste e ambientes descartáveis. Distribuir as tarefas entre agentes e separar os resultados por loja, sessão e função.

| Papel | Exercício | Evidência esperada |
| --- | --- | --- |
| Compradora | Testar as duas vitrines em cinco sessões com telas móveis, personalizar, pagar no simulador e reencontrar o pedido após interrupção | Conta e loja corretas, uma compra por intenção, recibo recuperável e falhas registradas |
| Capitã e atleta | Testar duas campanhas com regras distintas, resolver a disputa da 10, conferir os tamanhos do kit e recuperar o pagamento | Número exclusivo, escolhas preservadas, acesso restrito e valor conferido |
| Operadora | Conferir catálogo, revisão de arte, trabalho por peça, entrega parcial, reposição e saldo | Histórico preservado e nenhuma duplicação após retomada |
| Integração | Cruzar o resultado dos papéis com as provas de aceite e restauração | Identificar as jornadas contínuas, os testes independentes e os pontos sem comprovação |

Registrar versão, data, cenário inicial, resultado esperado e observado, falha induzida, recuperação, repetição e limitações. Distinguir o navegador com API e banco do teste com respostas substituídas. Defeitos de isolamento, cobrança duplicada, divergência de saldo ou execução incorreta exigem interrupção, correção e nova prova. Manter as oito entregas, os 39 itens, os 17 cenários, as regras de CI e o aceite explícito do software.

Uma sessão automática mede o comportamento do sistema. Permanecem sem medição a autonomia de pessoas, a economia de tempo em uma confecção, a satisfação, o interesse comercial e o uso de aparelhos físicos. Não atribuir aos agentes uma decisão humana. A aprovação técnica pelo responsável pelo produto continua separada da liberação comercial.

### Validação humana futura

O roteiro a seguir só se aplica se o responsável pelo produto voltar a autorizar um piloto com pessoas.

### Primeira rodada de descoberta

Conversar com duas confecções, dois capitães e dois atletas adultos. É uma amostra inicial para encontrar problemas e testar tarefas, sem pretensão de representar o setor. Referências de [planejamento de entrevistas](https://www.gov.uk/service-manual/user-research/plan-user-research-for-your-service) e [observação de tarefas](https://www.gov.uk/service-manual/user-research/using-moderated-usability-testing).
- **Confecção.** Reconstitua o último pedido que precisou de correção. Onde a informação mudou? Quem percebeu? Quanto tempo, material e transporte foram perdidos?
- **Capitão.** Mostre, com dados anonimizados, como fechou a última lista. O que fez quando duas pessoas pediram o mesmo número ou alguém desistiu depois de pagar?
- **Atleta.** Como conferiu o tamanho de cada peça? Qual foi a última informação que precisou cobrar ao organizador? Como soube que seu pagamento foi reconhecido?

### O que medir em duas campanhas completas

| Medida | Como registrar | Meta inicial a negociar |
| --- | --- | --- |
| Conferência | Cronometrar da última resposta à lista pronta. Comparar pedidos de tamanho e composição semelhantes. | Redução de 30% no tempo de conferência, sem aumentar correções. |
| Uso independente | Pedir a cinco compradores que escolham kit, preencham os dados e localizem o pedido pelo celular. | Pelo menos quatro concluem as três tarefas sem intervenção. Repetir após ajustes. |
| Integridade | Contar personalizações erradas, dinheiro sem conciliação, exposições de dados e conflitos pendentes. | Nenhuma divergência crítica aberta. Pausar o piloto se houver falha de isolamento. |
| Interesse real | Apresentar comissão, tarifas e suporte. Comparar com a solução já usada. | Obter a decisão de ao menos uma loja de continuar em condições comerciais expressas. |

> **Critério de revisão**
>
> Se o fechamento já for rápido e o custo do retrabalho for baixo, reavaliar o diferencial antes de ampliar a solução. Uma declaração de satisfação não substitui a decisão de uso e a verificação das tarefas.

## Aceite

Critérios propostos para demonstrar na etapa do produto. Usar também as provas detalhadas nos [critérios, decisões e testes por entrega](#critérios-de-execução-por-entrega). Cada cenário deve registrar a situação inicial, a decisão esperada, o resultado observado e a recuperação. Conferir a execução pelos registros da revisão avaliada.

| Teste | Situação provocada | Resultado exigido |
| --- | --- | --- |
| Fronteiras | Testar violações deliberadas de importação e o caminho legítimo para reservar a 10 | As violações são detectadas no job Quality. A tela chega ao domínio pelo contrato e a persistência respeita a exclusividade |
| Experiência visual | Comparar a vitrine, os dois painéis e cada tela auxiliar no inventário, com captura, teclado e movimento reduzido | Revisões do Impeccable e testes documentados. Cada perfil reconhece o contexto, conclui a tarefa e sabe como se recuperar de erro |
| Entrada no projeto | Clonar em ambiente com Git e Docker, sem Python, Node, PostgreSQL ou Make instalados | Subir, gerar, testar e parar com os comandos curtos. Alternar A → B → A e provar versões corretas sem perda de dados locais |
| Contrato | Alterar uma resposta obrigatória e deixar um arquivo gerado antigo | A CI aponta a quebra e a divergência de geração. O consumidor real volta a passar após correção compatível |
| Processo de equipe | Tentar merge com E2E vermelho, título editado para valor inválido ou validação do título pulada | Cada tentativa fica bloqueada. Em repositório descartável autorizado, comprovar revisão do primeiro PR, recusa de envio direto e regras ativas. Incluir título durante o E2E (T9) e aprovação especializada em equipe (T8) |
| Entrega | Interromper a migração ou falhar na prontidão do frontend | A nova versão não recebe tráfego. A anterior segue disponível ou é recuperada com dados consistentes |
| Reversão após tráfego | A candidata gravou um pedido e uma tarefa antes de falhar | A versão anterior só volta se puder tratar os dados e a tarefa de forma segura. Na incompatibilidade, conter e provar a correção (T11) |
| Isolamento | Duas lojas têm um produto com o mesmo nome. Um comprador frequenta ambas. | Só entram na vitrine geral itens publicados. Arquivos, saldos, relatórios e dados das equipes ficam na loja correta. |
| Kit de futebol | Nove atletas de linha e um goleiro. A décima camisa muda de cor por regra do kit. | Dez conjuntos completos. Contar calções e meiões por tamanho. O kit não exige dez goleiros. |
| Concorrência | Dois atletas escolhem a 10 ao mesmo tempo. Um deles também compra a reserva de outra cor. | Só um atleta fica com a 10 no elenco, quando houver exclusividade. O mesmo atleta pode repetir a 10 no uniforme reserva. |
| Venda direta | Uma única camisa M está disponível. Duas pessoas tentam comprá-la juntas. | Uma unidade comprometida. Pagamento tardio entra em tratamento, sem prometer outra peça inexistente. |
| Dinheiro | Duas abas, resposta inicial perdida, aviso repetido e ajuste parcial. Em outro ensaio, duas capturas distintas | Um único atendimento da compra. Registrar cada captura distinta e resolver o excedente. Rastrear a linha ajustada e conciliar provedor, vendedor e plataforma |
| Cancelamento e abatimento | Dois atendentes disputam a mesma unidade. Separadamente, perder o protocolo de um abatimento | Só uma unidade cancelada e um direito de devolução. Distinguir recuperação de ajuste e segundo abatimento autorizado (D1 e D4) |
| Mudança de arte | O patrocinador muda após o aceite. Uma peça do lote anterior já saiu da prensa. | A versão nova espera aprovação. A peça existente mantém a origem e entra em decisão de reaproveitamento ou refação. |
| Entrega parcial | Chegam 11 kits de 12. O calção do último está errado. | Somente 11 entregues. A pendência identifica a peça e o responsável. A correção preserva o pedido original. |
| Recuperação | Uma loja precisa recuperar a campanha enquanto a outra recebe vendas. | Conferir arquivos, acessos, saldos e contagens. Preservar vendas posteriores e não repetir mensagens ou cobranças. |
| Perda da instalação | Recuperar um ponto anterior à troca de credencial, ao corte de uma peça e à expedição de outra | Recusar meios de acesso antigos. Não repetir corte, consumo ou envio. Documentar a resolução das divergências antes da retomada (D7 e D8) |

Referências para as provas de [isolamento](https://docs.aws.amazon.com/pt_br/whitepapers/latest/saas-architecture-fundamentals/tenant-isolation.html), [restauração por loja](https://learn.microsoft.com/pt-br/azure/architecture/guide/multitenant/approaches/storage-data) e [confirmação de pagamento](https://docs.stripe.com/checkout/fulfillment). A autorização de publicar ou cobrar por uma operação real é separada do ensaio.

**Demonstração final proposta.** Duas confecções fictícias usam políticas diferentes. Uma atleta compra uma peça avulsa em uma loja e participa da campanha na outra. A capitã corrige o conflito da 10, a arte muda, o lote fica bloqueado e depois é liberado. Um pagamento reaparece, uma peça volta com defeito e um processo cai durante a correção. A equipe demonstra os saldos, recupera a operação e identifica a história de cada peça. Na simulação, o agente da operação repete a jornada essencial. A repetição por uma pessoa da loja sem ajuda da equipe de desenvolvimento fica reservada à validação humana.

**Antes de expor clientes reais**, impedir o avanço se houver risco sem controle de cobrança duplicada, divergência financeira, acesso indevido, fabricação incorreta ou retomada insegura. Corrigir e repetir a prova afetada. Quem responde pelo produto e quem opera o ambiente registram a decisão de prosseguir ou interromper.

Para considerar a versão comercialmente pronta, anexar a identificação da versão ensaiada, cobertura das jornadas, resultados de carga e restauração, riscos residuais com responsável, custos mensais e por pedido, documentação de suporte e resultado de um futuro piloto autorizado com pessoas. A simulação da entrega 08, por si só, não comprova prontidão comercial.

## Auditoria antes do livro

**Decisão de 23/12/2026 · v022.** Preservar a aprovação de [aa5aee8](https://github.com/caranguejo-mg/grade-onze/commit/aa5aee8697093a558381a2ec7251829b62564dec). Executar uma revisão adicional do software antes da redação. A revisão não altera as oito entregas, os 39 critérios, decisões e testes, nem os 17 cenários de aceite. O aceite continua restrito à base do livro.

Usar o checklist de 72 verificações em `auditoria-grade-onze-v022/checklist.md`, junto ao planejamento de trabalho em três rodadas. Cada rodada tem três agentes com pareceres independentes sobre a mesma base.

1. Revisar domínio e arquitetura da API, arquitetura do frontend e contrato, persistência e concorrência.
2. Conferir os controles defensivos, a qualidade dos testes e a operação em Docker e no GitHub.
3. Reavaliar as regras de negócio, a experiência de uso e a adequação didática das decisões.

Registrar evidência, gravidade, impacto, limitações e contraprova. Consolidar o relatório Markdown antes de editar o software. Confirmar achados por revisão cruzada. Corrigir defeitos demonstrados com teste de regressão, repetir as provas afetadas e preservar o diário. Recomendações de preferência ficam separadas. Aplicar as regras das versões v018 a v020, com revisão do conjunto, proteção da main e verificação do squash. Registrar a referência corrigida sem substituir a aprovação original por uma aprovação presumida. Não iniciar o livro ou operação comercial.

## Aprovação

**23/12/2026 · v023.** Após a auditoria v022 e as correções do [PR 37](https://github.com/caranguejo-mg/grade-onze/pull/37), o autor confirmou a referência do livro.

> Aprovo a versão f3c154e como base do livro. Agora vamos começar o planejamento do livro.

A revisão técnica é [f3c154eccfc90185f6447f68099c81029f7f4c8e](https://github.com/caranguejo-mg/grade-onze/commit/f3c154eccfc90185f6447f68099c81029f7f4c8e), árvore `42731a154d817442850fddb870ff0080b820bcff`. A referência anterior, `aa5aee8`, continua no histórico. O [diário](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/plano.md) registra o estado até a implementação. Esta decisão posterior identifica a base vigente. A conferência de HEAD e da main remota coincidiu com ela.

Preservar os limites da simulação automatizada e o registro local em `auditoria-grade-onze-v022/correcoes.md`. As oito entregas do produto permanecem concluídas. O plano do livro tem numeração independente a partir da v001, em `livro-grade-onze/planejamento.md`, ao lado do planejamento de trabalho. O pedido atual cobre esse planejamento. A redação, a aprovação da obra, sua publicação e a abertura de vendas reais têm escopos distintos.

| Etapa | Entrega e limite |
| --- | --- |
| 1  Planejamento | Avaliar o marketplace de futebol, as regras, os limites de custo e os testes de aceite. Aguardar aprovação explícita antes de construir o projeto. |
| 2  Projeto | Após a primeira aprovação, desenvolver e validar o software. Apresentar produto, resultados, limitações e operação. Aguardar aprovação do projeto antes de iniciar o livro. |
| 3  Livro | Somente com o projeto aprovado, escrever o livro a partir da versão aceita, conferir a reconstrução e entregar a obra para avaliação. |
| 4  Aprovação final | O autor revisa e aprova o livro. Publicação, ativação comercial e movimentações de dinheiro permanecem decisões separadas. |

### Histórico do que conferir para aprovar o planejamento

- **Quem vende e quem compra.** Loja por confecção, marketplace público, campanhas de futebol amador adulto, venda avulsa e acesso privado do time.
- **Dinheiro e responsabilidade.** Um vendedor por checkout, recebimento do lojista, comissão por venda e conciliação dos estornos. Percentual e provedor dependem de validação comercial.
- **Operação.** Desenvolvimento sem assinatura obrigatória. Comprovar a proteção efetiva da main no repositório público. Um operador assume infraestrutura e suporte. Usar os ensaios para negociar as metas de disponibilidade e recuperação antes do piloto.

### Condições para lançamento comercial

Revisar a oferta, a identificação dos fornecedores, os prazos, a correção de erros, o atendimento e o exercício de direitos conforme o [Decreto 7.962/2013](https://www2.camara.leg.br/legin/fed/decret/2013/decreto-7962-15-marco-2013-775557-publicacaooriginal-139266-pe.html). Avaliar o enquadramento da campanha no art. 3º. Separar mínimo de peças de mínimo de compradores. Conferir termos de garantia e publicidade pelo [CDC](https://www.planalto.gov.br/ccivil_03/leis/l8078compilado.htm) quando aplicável. A aprovação de arte não elimina direitos.

Conferir responsabilidades e retenção de dados sob a [LGPD](https://planalto.gov.br/ccivil_03/_ato2015-2018/2018/lei/l13709compilado.htm), cópias e segurança com a [ANPD](https://www.gov.br/anpd/pt-br/centrais-de-conteudo/checklist-vf.pdf/%40%40display-file/file#page=1), critérios do [OWASP ASVS](https://asvs.owasp.org/) e acessibilidade pelas [WCAG 2.2](https://www.w3.org/Translations/WCAG22-pt-BR-20250327/). Verificar direitos de uso de escudos, fotos e [marcas](https://www.gov.br/inpi/pt-br/servicos/contratos-de-tecnologia-e-de-franquia/tipos-de-contratos) e combinar tratamento de reclamações. Validar contratos e obrigações fiscais com profissionais responsáveis antes da venda.

Sem promessa de satisfação universal. Medir resultados e prever um canal para corrigir problemas, atender reclamações e devolver valores quando cabível.

### Lista original para a decisão sobre o projeto

- [ ] Aprovar ou ajustar a proposta de venda avulsa e campanhas privadas, a separação de papéis e as responsabilidades do vendedor e da plataforma.
- [ ] Aprovar ou ajustar o monólito modular, PostgreSQL, regras de consistência, ferramentas e estratégia de atualização. A integração das versões será comprovada na construção.
- [x] Repositório público definido. Criação autorizada quando chegar a etapa de construção, via gh do mise. Toda mudança do produto passa por PR.
- [ ] Na construção, registrar a evidência da proteção da main, o modo de revisão, o operador e as condições de promoção.
- [ ] Aprovar ou ajustar as oito entregas, o inventário visual e os [critérios, decisões e testes de aceite](#critérios-de-execução-por-entrega).
- [ ] Manter explícitos os pontos em aberto para validação com clientes e operadores, incluindo comissão, provedor, metas de serviço, garantias e custos reais. Validar as regras de personalização, validade de preço, estorno, recebimento excedente, suspensão de cobranças e interrupção do corte. Designar responsáveis pelo atendimento durante suspensão e pela autorização de retomada.

**Estado atual.** O autor aprovou o plano de engenharia e a base corrigida do software. A lista acima preserva as questões originais. A próxima decisão é sobre o percurso do livro. Pagamentos e entregas continuam simulados.

