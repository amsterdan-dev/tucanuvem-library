# Grade Onze · roteiro de capítulos e provas

**Planejamento editorial v004 · 23/12/2026 · Proposta de primeira edição**

[Plano do livro](planejamento.md) · [Índice das decisões e provas](rastreabilidade.md) · [Execução do software](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/plano.md)

[Aplicar a estratégia de PRs desde o início](planejamento.md#integracao). Consultar a [sequência executável por capítulo](montagem.md) antes de redigir. Onde o caso completo for posterior, limitar a prova atual ao marco indicado e retomá-la no capítulo de integração. Cada capítulo começa no último estado recuperado do anterior. O primeiro começa com três fichas em papel. A primeira oficina prepara o ambiente em pasta vazia. A segunda inaugura o código do produto. Leia a pergunta antes de consultar a resposta proposta. Na redação, cada item de evidência será completado com o comando, a asserção observada e o caminho do registro. O texto abaixo define o que procurar. **Nenhuma das 48 reconstruções editoriais foi executada nesta fase.**

Os links apontam para o destino técnico em `f3c154e`. Servem à autoria e à revisão. O estudante poderá chegar ao mesmo comportamento com somente as páginas, sem abrir a solução. As decisões de arquitetura são indicadas por ADR. As letras e os números localizam casos no [aceite do software](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md). O prefixo S distingue os cenários numerados. As associações principais não restringem as retomadas.

- **1. A primeira loja** · [Capítulos 1 a 9](#parte-1)
- **2. Duas lojas, uma plataforma** · [Capítulos 10 a 16](#parte-2)
- **3. Uma compra que resiste à repetição** · [Capítulos 17 a 24](#parte-3)
- **4. A encomenda do time** · [Capítulos 25 a 30](#parte-4)
- **5. Da arte ao corte** · [Capítulos 31 a 35](#parte-5)
- **6. O calção que faltou** · [Capítulos 36 a 40](#parte-6)
- **7. A loja depois de uma falha** · [Capítulos 41 a 44](#parte-7)
- **8. Aceite e mudança de regra** · [Capítulos 45 a 48](#parte-8)

<a id="parte-1"></a>

## Parte 1 · A primeira loja

**Entrega da leitora** · Editar a Aurora em duas abas, explicar por que o segundo texto ficou pendente e demonstrar que o banco preservou uma única mudança.

<a id="cap-01"></a>

### 01 · Quem ficou sem camisa?

[Estado e dependências da oficina 01](montagem.md#oficina-01)

Abra o diário da parte 1, que reunirá as provas até o capítulo 9. Compare três fichas de devolução de R$ 100. Qual delas derruba o mínimo de dez por cor?

- **Construção e evidência** · Separe peças, compromisso de produção e dinheiro em colunas. Registre as três contagens e a decisão no vocabulário do time.
- **Contraprova e recuperação** · O total de 24 admite 14/10 e 15/9. Refaça por grupo e registre o que ainda falta para autorizar o corte.
- **Sua vez** · Troque o mínimo por um lote de kits e diga que informação falta.

[dominio.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/dominio.md) · [vendas-de-time.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/vendas-de-time.md) · ADR 002, 034

<a id="cap-02"></a>

### 02 · Uma pasta vazia e um nome na vitrine

[Estado e dependências da oficina 02](montagem.md#oficina-02)

Um nome com espaços nas pontas é válido? E uma linha em branco?

- **Construção e evidência** · Inicialize Git local, confira a identidade, registre a base vazia, crie o ramo da parte 1 e marque a ficha do capítulo 01 antes da implementação. Monte a bancada mínima com Compose, Python e pytest. Faça o primeiro teste de nome público, salve o arquivo no host e rode outra vez após recriar o contêiner.
- **Contraprova e recuperação** · Uma função que só remove espaços aceita um nome vazio. Rejeite-o e mantenha o caso válido. Confira a saída e o status do processo.
- **Sua vez** · Reproduza com 80 e 81 caracteres e reconheça o erro de regra.

[store.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/src/marketplace/modules/platform/domain/store.py) · [desenvolvimento.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/desenvolvimento.md) · ADR 008 · S03

<a id="cap-03"></a>

### 03 · Duas editoras, uma revisão

[Estado e dependências da oficina 03](montagem.md#oficina-03)

Duas editoras leram a revisão 1. Quem pode gravar a seguir?

- **Construção e evidência** · Modele a loja em Python e conduza a mudança com teste, implementação mínima e refatoração. A primeira edição produz a revisão 2. A cópia anterior permanece na 1.
- **Contraprova e recuperação** · Uma atribuição direta aceita a segunda edição. Compare a etiqueta que a pessoa leu com a atual e preserve o nome vencedor.
- **Sua vez** · Mostre se a etiqueta de outra loja na revisão 1 serve.

[store.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/src/marketplace/modules/platform/domain/store.py) · [test_edit_store.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/src/marketplace/modules/platform/tests/test_edit_store.py)

<a id="cap-04"></a>

### 04 · Quem manda na transação?

[Estado e dependências da oficina 04](montagem.md#oficina-04)

A regra precisa conhecer HTTP ou SQL para impedir uma edição?

- **Construção e evidência** · Crie o caso de uso, uma porta de repositório, o limite de transação e um adaptador em memória. Troque a implementação no teste. Desenhe chamadas e dependências separadamente.
- **Contraprova e recuperação** · Faça o domínio depender da infraestrutura. O teste de arquitetura deve apontar a importação. Inverta a dependência e repita a edição.
- **Sua vez** · Justifique quando dispensaria uma interface adicional e abra um registro de decisão.

[stores.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/src/marketplace/modules/platform/application/stores.py) · [test_architecture.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_architecture.py) · ADR 011 · S01

<a id="cap-05"></a>

### 05 · O banco também conhece a loja

[Estado e dependências da oficina 05](montagem.md#oficina-05)

A mesma pessoa edita a Aurora e só consulta a Maré. Qual linha pode mudar?

- **Construção e evidência** · Crie esquema e migração com Alembic. Ligue PostgreSQL, SQLAlchemy e psycopg ao caso de uso. Inspecione linhas por loja antes, depois e em nova conexão. Gere uma primeira cópia isolada.
- **Contraprova e recuperação** · Interrompa entre a edição e o recibo. Reverta ambos, confira a Maré intacta e ensaie a restauração da cópia.
- **Sua vez** · Compare filtro de aplicação e política por linha sob a mesma consulta.

[lojas.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/lojas.md) · [postgres.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/src/marketplace/modules/platform/infrastructure/postgres.py) · ADR 003, 015

<a id="cap-06"></a>

### 06 · O contrato que atravessa a rede

[Estado e dependências da oficina 06](montagem.md#oficina-06)

O mesmo envio chegou duas vezes. E se a segunda vez trouxer outro nome?

- **Construção e evidência** · Ligue FastAPI, sessão da loja, permissão, origem e validação da entrada. Compare etiqueta de revisão e chave de repetição. Exporte OpenAPI e confira recibo e revisão com duas conexões.
- **Contraprova e recuperação** · Repita a chave com outro conteúdo e espere 409. Para edição nova com revisão antiga espere 412. Releia o estado e preserve o caso de sucesso.
- **Sua vez** · Retire a obrigatoriedade de If-Match e localize a asserção da API. Guarde o contrato válido para o capítulo 07.

[test_contract.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_contract.py) · [lojas.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/lojas.md) · ADR 007 · B5 · S04

<a id="cap-07"></a>

### 07 · Da API ao primeiro HTML

[Estado e dependências da oficina 07](montagem.md#oficina-07)

O primeiro carregamento já conhece a loja?

- **Construção e evidência** · Monte TypeScript, React, TanStack Start, Router e Query por funcionalidade. Gere o cliente com Orval. Percorra o HTML inicial e a hidratação na mesma URL, com e sem JavaScript.
- **Contraprova e recuperação** · Exercite dois hosts no mesmo QueryClient. Uma chave de consulta sem o contexto certo admite resposta antiga. Separe escopos e confira os dois hosts depois da troca.
- **Sua vez** · Retire revision da lista de campos obrigatórios numa cópia e detecte a quebra contra o contrato válido anterior. Compare com o cliente antigo, regenere e localize o consumidor afetado.

[orval.config.ts](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/orval.config.ts) · [scope.ts](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/src/api/scope.ts) · [storefront.spec.ts](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/e2e/storefront.spec.ts) · ADR 006, 012 · [contract.test.ts](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/tests/contract.test.ts)

<a id="cap-08"></a>

### 08 · O rascunho que sobrevive ao conflito

[Estado e dependências da oficina 08](montagem.md#oficina-08)

Depois de um conflito, qual texto precisa ficar na tela?

- **Construção e evidência** · Implemente o painel, tokens visuais, botão adaptado de shadcn/ui e transições com Motion. Compare captura, foco e mensagem com teclado e movimento reduzido. Confira o banco em outra sessão.
- **Contraprova e recuperação** · Recarregar tudo apaga a tentativa. Preserve o texto local e ofereça a versão atual. Repita em largura pequena com Impeccable e Playwright.
- **Sua vez** · Mostre qual sinal de estado continua visível sem animação e justifique-o no README.

[THIRD_PARTY.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/THIRD_PARTY.md) · [interface.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/interface.md) · [storefront.spec.ts](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/e2e/storefront.spec.ts) · ADR 013 · S02

<a id="cap-09"></a>

### 09 · O primeiro PR e a primeira imagem

[Estado e dependências da oficina 09](montagem.md#oficina-09)

Que evidência vale depois que o código entrou na main?

- **Construção e evidência** · Feche o único conjunto da parte 1. Instale a classificação de escopo e separe os testes paralelos sem sobrepor as jornadas. Reúna Ruff, mypy, Vite+, formatação, tipos, fronteiras e testes nos scripts. Construa a imagem, examine o CI, a identificação da entrega e as regras de PR. Compare o commit revisto e o integrado.
- **Contraprova e recuperação** · Um título inválido ou um teste pulado pode parecer verde. Exercite o classificador local, exija os resultados aplicáveis e confira a versão integrada no histórico.
- **Sua vez** · O modo individual do projeto tem zero aprovações independentes obrigatórias. Para T8, exija responsável elegível em CODEOWNERS já na base e regra de equipe ativa. Simule bloqueio sem aprovação e, com três participantes, bloqueio com aprovação somente genérica. Uma correção de título não deve apagar um E2E falho.

[entrega.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/entrega.md) · [ci.yml](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/.github/workflows/ci.yml) · [pr-title.yml](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/.github/workflows/pr-title.yml) · ADR 009, 010, 021, 027 · I1 · I2 · T8 · T9 · S05

<a id="parte-2"></a>

## Parte 2 · Duas lojas, uma plataforma

**Entrega da leitora** · Ativar uma confecção, separar permissões e vender a mesma camisa em duas lojas com preços e comprovantes próprios.

<a id="cap-10"></a>

### 10 · Uma tarefa muda de loja

[Estado e dependências da oficina 10](montagem.md#oficina-10)

A conexão que acaba de atender a Aurora pode trabalhar para a Maré?

- **Construção e evidência** · Introduza a fila transacional, o despacho e a nova autorização no consumo. Alterne duas lojas na mesma conexão e conte tarefas, recibos e gravações.
- **Contraprova e recuperação** · Suspenda a loja entre envio e execução. Retenha o efeito e confira o destino permitido após a decisão.
- **Sua vez** · Repita com a tarefa interna de exportação do perfil de quem perdeu o vínculo. A exportação de vendas vem depois.

[tarefas.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/tarefas.md) · [test_tasks_postgres.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/src/marketplace/modules/platform/tests/test_tasks_postgres.py) · ADR 014, 016, 017 · B3 · S08 · [0003_suspension.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/migrations/versions/0003_suspension.py) · [0004_membership.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/migrations/versions/0004_membership.py)

<a id="cap-11"></a>

### 11 · A confecção bate à porta

[Estado e dependências da oficina 11](montagem.md#oficina-11)

Uma solicitação com endereço informado já autoriza publicar?

- **Construção e evidência** · Implemente a entrada. Suba a caixa Mailpit local, ensine a localizar o código e só então confirme o contato e analise pela central. Acompanhe a solicitação da tela ao primeiro vínculo.
- **Contraprova e recuperação** · Tente decidir antes da confirmação. Complete a etapa pendente e confira uma única loja após repetir a decisão.
- **Sua vez** · Explique como trataria uma segunda solicitação parecida.

[vendedores.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/vendedores.md) · [sellers.spec.ts](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/e2e/sellers.spec.ts) · ADR 018, 019, 020 · [ativacao.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/ativacao.md)

<a id="cap-12"></a>

### 12 · O custo de corrigir o README

[Estado e dependências da oficina 12](montagem.md#oficina-12)

Mudar uma frase deve mobilizar todos os executores?

- **Construção e evidência** · Compare as execuções da primeira parte com a simulação de um envio a cada capítulo. Classifique diffs e histórico. Compare documentação pura, mudança mista e código revertido. Mantenha o resultado exigido na main e meça minutos acumulados e tempo de espera.
- **Contraprova e recuperação** · Apenas olhar o diff final esconde código revertido. Recuse reutilização indevida, verifique o classificador e compare a divisão das jornadas no CI.
- **Sua vez** · Proponha quando dividir PRs, mesmo que o custo aumente.

[ci-scope.bash](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/scripts/ci-scope.bash) · [test-ci.bash](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/scripts/test-ci.bash) · [entrega.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/entrega.md) · Retomada das ADRs 021, 027 e 034

<a id="cap-13"></a>

### 13 · O primeiro acesso da titular

[Estado e dependências da oficina 13](montagem.md#oficina-13)

O que um convite permite depois de usado?

- **Construção e evidência** · Implemente aceite e entrada separada. Convide uma integrante, troque o papel e recupere a conta pela caixa fictícia. Compare sessões antes e depois.
- **Contraprova e recuperação** · Reutilize um convite já encerrado no teste. Exija nova autorização e confirme que as sessões anteriores da loja foram encerradas na recuperação.
- **Sua vez** · Diferencie quem edita a vitrine de quem troca a titularidade.

[ativacao.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/ativacao.md) · [recovery.spec.ts](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/e2e/recovery.spec.ts) · ADR 022, 023, 024, 025, 026

<a id="cap-14"></a>

### 14 · Duas lojas com o mesmo nome

[Estado e dependências da oficina 14](montagem.md#oficina-14)

A lista mudou de ordem enquanto a operadora confirmava. Qual loja será suspensa?

- **Construção e evidência** · Separe prova de acesso e decisão da equipe. Exercite a chave no simulador, a intenção confirmada e a moderação com teclado, zoom e tela estreita.
- **Contraprova e recuperação** · Uma seleção pela posição atua sobre a vizinha. Fixe a identidade da loja e revise o alvo antes de agir. Verifique os dois históricos.
- **Sua vez** · Desenhe a recuperação se o vínculo mudar com o diálogo aberto.

[team-changes.spec.ts](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/e2e/team-changes.spec.ts) · [moderation.spec.ts](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/e2e/moderation.spec.ts) · ADR 028, 029, 030 · F6 · T4

<a id="cap-15"></a>

### 15 · A mesma camisa em dois recibos

[Estado e dependências da oficina 15](montagem.md#oficina-15)

Quem vende a M vista pela mesma compradora em cada host?

- **Construção e evidência** · Monte a compra simplificada. Leia R$ 149,90 na Aurora e R$ 159,90 na Maré. Faça uma compra fictícia por loja e localize os dois recibos.
- **Contraprova e recuperação** · Um histórico agrupado só por pessoa mistura lojas. Corrija a consulta e confira a ausência da outra compra na API e na tela.
- **Sua vez** · Escolha qual valor precisa ficar no pedido após uma troca de preço.

[compra.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/compra.md) · [demo-purchase.spec.ts](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/e2e/demo-purchase.spec.ts) · ADR 031

<a id="cap-16"></a>

### 16 · Publicar uma camisa

[Estado e dependências da oficina 16](montagem.md#oficina-16)

Salvar o modelo visitante já muda o que a torcida pode comprar?

- **Construção e evidência** · Implemente rascunho, publicação, grade por modelo e retenção pela central. Compare vitrine, painel e recibo antigo nos três estados.
- **Contraprova e recuperação** · Publique uma oferta retida em cópia do cenário. Corrija a regra de visibilidade e recupere o rascunho sem vender antes da liberação.
- **Sua vez** · Separe tamanho inexistente, oferta retida e estoque esgotado.

[catalogo.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/catalogo.md) · [test_catalog_postgres.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_catalog_postgres.py) · [products.spec.ts](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/e2e/products.spec.ts) · ADR 032, 033, 035

<a id="parte-3"></a>

## Parte 3 · Uma compra que resiste à repetição

**Entrega da leitora** · Disputar a última M, perder a resposta do pagamento e provar o destino de cada unidade e centavo.

<a id="cap-17"></a>

### 17 · A cor que chegou atrasada

[Estado e dependências da oficina 17](montagem.md#oficina-17)

Azul, branca e verde foram escolhidas nessa ordem. E se a imagem azul chegar por último?

- **Construção e evidência** · Construa o seletor de variantes por funcionalidade. Inspecione opção, descrição, preço e imagem durante atraso e falha controlados.
- **Contraprova e recuperação** · Mostre a associação incorreta de imagem e escolha. Descarte a resposta vencida e mantenha a identificação da peça atual.
- **Sua vez** · Repita com a opção atual indisponível e movimento reduzido.

[shop.spec.ts](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/e2e/shop.spec.ts) · [vitrine.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/vitrine.md) · F4

<a id="cap-18"></a>

### 18 · Uma M para Ana, outra para Bia

[Estado e dependências da oficina 18](montagem.md#oficina-18)

O estoque trata as duas camisas como iguais. O carrinho pode fazer o mesmo?

- **Construção e evidência** · Modele identidade da linha, variante, tamanho e personalização. Edite apenas BIA 11 e compare as regras da Aurora e da Maré.
- **Contraprova e recuperação** · Agrupar só pelo SKU perde a estampa. Preserve as linhas distintas onde a oferta permite e confira-as após recarregar.
- **Sua vez** · Explique o efeito de remover apenas a segunda linha.

[carrinho.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/carrinho.md) · [test_carts_postgres.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_carts_postgres.py) · D6

<a id="cap-19"></a>

### 19 · O preço que a torcida aceitou

[Estado e dependências da oficina 19](montagem.md#oficina-19)

A confirmação de R$ 90 pode virar uma cobrança de R$ 100 se o cupom expirar?

- **Construção e evidência** · Calcule em centavos, distribua desconto, inclua frete e grave a revisão dos termos. Compare a confirmação vigente com a vencida.
- **Contraprova e recuperação** · Expire o cupom antes do envio. Interrompa a compra, reveja o preço e confira que nada foi cobrado pelo preço novo sem aceite.
- **Sua vez** · Reparta um centavo entre cinco unidades e prove a soma.

[test_checkout_limits_postgres.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_checkout_limits_postgres.py) · [test_order.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/src/marketplace/modules/commerce/tests/test_order.py) · ADR 036 · T1

<a id="cap-20"></a>

### 20 · A última M

[Estado e dependências da oficina 20](montagem.md#oficina-20)

Duas pessoas viram uma unidade. Quantas reservas podem ser efetivadas?

- **Construção e evidência** · Sincronize duas transações em PostgreSQL. Compare a restrição, a operação condicional e o custo da trava. Conte reservas e saldo em uma terceira conexão.
- **Contraprova e recuperação** · Separe leitura e gravação no ensaio. Detecte a sobra indevida ou a dupla promessa e restaure a proteção atômica.
- **Sua vez** · Repita em lojas diferentes e explique o que pode progredir em paralelo.

[estoque.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/estoque.md) · [test_stock_postgres.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_stock_postgres.py) · ADR 037 · Preparação de S11, prova completa em 46 · [last_stock.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/last_stock.py)

<a id="cap-21"></a>

### 21 · Duas abas, uma compra

[Estado e dependências da oficina 21](montagem.md#oficina-21)

Duas chaves de envio diferentes significam duas compras?

- **Construção e evidência** · Ligue carrinho, pedido, estoque e obrigação em uma transação. Use a mesma intenção em duas abas e confira um pedido, uma reserva e a tarefa de cobrança.
- **Contraprova e recuperação** · Simule perda da resposta após gravar. Consulte a intenção original e recupere o recibo antes de reenviar.
- **Sua vez** · Troque o corpo, mantenha a chave e diga que evidência distingue a colisão.

[orders.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/src/marketplace/integrations/orders.py) · [test_checkout_limits_postgres.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_checkout_limits_postgres.py) · B1 · F2

<a id="cap-22"></a>

### 22 · O dinheiro chegou tarde

[Estado e dependências da oficina 22](montagem.md#oficina-22)

Uma captura tardia pode prometer a peça já liberada?

- **Construção e evidência** · Implemente emissão e avisos no simulador. Separe suspensão antes e depois da emissão. Concilie o movimento, a obrigação e o destino físico.
- **Contraprova e recuperação** · Reentregue o mesmo aviso e depois simule uma nova captura. Separe repetição, recebimento excedente e devolução devida.
- **Sua vez** · Decida se uma cobrança ainda na fila admite a mesma recuperação.

[test_payments_postgres.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_payments_postgres.py) · [financeiro.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/financeiro.md) · D2 · S12

<a id="cap-23"></a>

### 23 · A tela perdeu a conexão

[Estado e dependências da oficina 23](montagem.md#oficina-23)

Uma consulta vazia iniciada antes da compra pode apagar o recibo?

- **Construção e evidência** · Use a revisão conhecida, a identidade da consulta e o estado da interface para recuperar a venda. Registre o que o servidor sabe após desconectar.
- **Contraprova e recuperação** · Entregue a leitura antiga por último e reconecte. Restaure o recibo sem disparar uma nova escrita automática.
- **Sua vez** · Diferencie falha anterior ao envio de perda de resposta após gravar.

[orders.spec.ts](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/e2e/orders.spec.ts) · [pedidos.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/pedidos.md) · T5 · T6

<a id="cap-24"></a>

### 24 · Quanto ainda cabe devolver?

[Estado e dependências da oficina 24](montagem.md#oficina-24)

A última peça custou R$ 149,90. O que sobra após o abatimento de R$ 4?

- **Construção e evidência** · Calcule R$ 145,90 na venda direta. Siga o campo next_return_cents do domínio ao cliente. Compare saldo disponível, zero e ausência de proposta.
- **Contraprova e recuperação** · Recrie o erro de oferecer o preço integral. Corrija o contrato e o cálculo. Com saldo zero, prove a retirada e conte zero estornos adicionais.
- **Sua vez** · Explique ao financeiro por que aceitar um ajuste ainda exige conciliação.

[test_order.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/src/marketplace/modules/commerce/tests/test_order.py) · [pedidos.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/pedidos.md) · Retomar a ADR 048 no capítulo 45 · [test_settlements_postgres.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_settlements_postgres.py) · [test_support_postgres.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_support_postgres.py)

<a id="parte-4"></a>

## Parte 4 · A encomenda do time

**Entrega da leitora** · Montar a grade, resolver a disputa pela 10 e defender a decisão de fechar ou devolver.

<a id="cap-25"></a>

### 25 · A proposta da capitã

[Estado e dependências da oficina 25](montagem.md#oficina-25)

Quem assume o compromisso quando a capitã aceita a proposta?

- **Construção e evidência** · Crie a oferta privada, o aceite, o convite e a inscrição por pessoa. Separe capitã, atleta e pagadora. Completar a visão de pendências em 29.
- **Contraprova e recuperação** · Troque a oferta ou a conta depois da leitura. Confira a versão e a pessoa antes de continuar.
- **Sua vez** · Explique por que a capitã precisa ver uma pendência sem abrir a compra de outra atleta.

[campanhas.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/campanhas.md) · [team-access-campaign.spec.ts](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/e2e/team-access-campaign.spec.ts)

<a id="cap-26"></a>

### 26 · Duas atletas querem a 10

[Estado e dependências da oficina 26](montagem.md#oficina-26)

É possível repetir o número na camisa titular e na reserva?

- **Construção e evidência** · Desenhe a tabela de exemplos e derive a chave de unicidade. Sincronize as inscrições, conte as atribuições e escreva o ADR da regra.
- **Contraprova e recuperação** · Uma restrição por peça impede a segunda camisa da mesma atleta. Confira a normalização na tela, a rejeição de texto no HTTP e a expiração durante a espera. Corrija o escopo e preserve a disputa entre pessoas diferentes.
- **Sua vez** · Faça a 10 existir em outra campanha e prove que a primeira continua íntegra.

[elenco.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/elenco.md) · [test_roster_postgres.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_roster_postgres.py) · ADR 038 · S10 · [http.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/src/marketplace/modules/campaigns/presentation/http.py)

<a id="cap-27"></a>

### 27 · O conflito da campanha anterior

[Estado e dependências da oficina 27](montagem.md#oficina-27)

A jogadora voltou para A e já confirmou a 11. Ainda precisa ver a disputa pela 10?

- **Construção e evidência** · Controle o retorno das respostas em A, B e A. Registre foco, texto digitado e atribuição no banco para cada tentativa.
- **Contraprova e recuperação** · Identificar apenas a campanha deixa passar um erro antigo. Confirme a tentativa corrente e descarte o resultado vencido.
- **Sua vez** · Aplique o raciocínio à troca de tamanho sem repetir a escrita.

[roster.spec.ts](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/e2e/roster.spec.ts) · [elenco-web.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/elenco-web.md) · F3 · D5

<a id="cap-28"></a>

### 28 · A goleira veste dois tamanhos

[Estado e dependências da oficina 28](montagem.md#oficina-28)

Nove atletas e uma goleira de outra cor cumprem o mínimo de dez kits?

- **Construção e evidência** · Volte às fichas do início. Escreva primeiro o teste por cor e depois a oferta por kit. Separe grupo comercial, variante, posição e tamanho por peça.
- **Contraprova e recuperação** · Contar três peças como três kits aprova um lote incompleto. Reconstrua os conjuntos e prove os mínimos em cada modalidade.
- **Sua vez** · Compare camisa G e calção M com uma inscrição sem calção.

[test_grid.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/src/marketplace/modules/campaigns/tests/test_grid.py) · [dominio.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/dominio.md) · B2 · S09

<a id="cap-29"></a>

### 29 · Quando o pagamento entra na grade

[Estado e dependências da oficina 29](montagem.md#oficina-29)

A confirmação dentro do prazo basta se a captura chegar depois?

- **Construção e evidência** · Integre campanha e venda por uma porta. Prove prazo, reserva do número e captura antes de somar a peça. Reabra a revisão pelo teclado e confirme uma compra.
- **Contraprova e recuperação** · Entregue o aviso depois do fechamento. Mantenha a grade, trate a devolução devida e verifique uma só obrigação.
- **Sua vez** · Compare a tentativa já enviada com a cobrança que expirou na fila.

[team_sales.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/src/marketplace/integrations/team_sales.py) · [test_campaign_expiration_postgres.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_campaign_expiration_postgres.py) · [team-payment.spec.ts](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/e2e/team-payment.spec.ts) · [campaign-follow-up.spec.ts](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/e2e/campaign-follow-up.spec.ts)

<a id="cap-30"></a>

### 30 · Uma camisa a menos

[Estado e dependências da oficina 30](montagem.md#oficina-30)

Dois atendentes retiram a mesma branca. O que acontece se o estorno falhar?

- **Construção e evidência** · Reproduza 15/10, 14/10 e 15/9. Trave a campanha, retire uma unidade uma vez e conte separadamente obrigações, tentativas e peças.
- **Contraprova e recuperação** · Recuse o estorno. Preserve a dívida e retome o ajuste. No fechamento coletivo de R$ 200 com R$ 30 e R$ 100 comprometidos, reserve apenas R$ 70 adicionais.
- **Sua vez** · Defenda por que a política da venda direta do capítulo 24 não pode ser transplantada sem uma decisão de negócio.

[vendas-de-time.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/vendas-de-time.md) · [test_team_flow_postgres.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_team_flow_postgres.py) · ADR 039 · D1 · S13

<a id="parte-5"></a>

## Parte 5 · Da arte ao corte

**Entrega da leitora** · Trocar o patrocinador com a produção em andamento e rastrear a peça que precisa ser refeita.

<a id="cap-31"></a>

### 31 · O que foi aprovado?

[Estado e dependências da oficina 31](montagem.md#oficina-31)

A arte azul e a branca estão na revisão 3. Uma aprovação serve para ambas?

- **Construção e evidência** · Ligue cada aceite à proposta, composição e escopo. Compare aprovação por grupo e pelo conjunto. Confira a revisão salva no banco.
- **Contraprova e recuperação** · Reenvie a chave da revisão 2 após publicar a 3. Recupere o recibo original e exija uma nova decisão para a versão nova.
- **Sua vez** · Troque só a grade e diga qual evidência precisa ser revista.

[fabrica.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/fabrica.md) · [test_factory_postgres.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_factory_postgres.py) · ADR 040 · T2 · T7

<a id="cap-32"></a>

### 32 · Quem pode aprovar o uniforme?

[Estado e dependências da oficina 32](montagem.md#oficina-32)

A capitã enviou a arte. Quem revisa antes do aceite?

- **Construção e evidência** · Modele autoria e aprovação. Reproduza atraso nas costas, falha na imagem e alternativa textual. Observe qual prova habilita a ação.
- **Contraprova e recuperação** · Mostre as costas antigas com a frente atual. Bloqueie o aceite e recupere as duas vistas atuais ou descrição equivalente. Confira a separação de pessoas.
- **Sua vez** · Troque a autoria no teste de regra. Repita pelo teclado com a regra persistida na oficina 0040 do capítulo 45.

[test_art_authors_postgres.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_art_authors_postgres.py) · [artwork.spec.ts](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/e2e/artwork.spec.ts) · [art-authors.spec.ts](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/e2e/art-authors.spec.ts) · ADR 051 · F1

<a id="cap-33"></a>

### 33 · A bancada das nove

[Estado e dependências da oficina 33](montagem.md#oficina-33)

Duas reservas de seis por hora cabem numa bancada de dez, das 8 às 10 e das 9 às 11?

- **Construção e evidência** · Reserve tecido e tempo em conjunto. Compare seis mais seis com seis mais quatro. Inspecione as três horas, incluindo o saldo 4, 0 e 6 na segunda execução.
- **Contraprova e recuperação** · Introduza uma indisponibilidade no último intervalo. Reverta a reserva inteira e prove que não reteve material ou horário parcial.
- **Sua vez** · Explique por que a solução da última M precisa de mais uma dimensão.

[materiais.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/materiais.md) · [test_capacity_postgres.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_capacity_postgres.py) · ADR 041 · B6 · T3

<a id="cap-34"></a>

### 34 · Uma ordem impressa ficou velha

[Estado e dependências da oficina 34](montagem.md#oficina-34)

Como a bancada descobre que deve parar?

- **Construção e evidência** · Emita a ordem e identifique cada peça. Teste impressão, leitura e fila de trabalho por teclado. Acompanhe o foco quando restarem duas pendências.
- **Contraprova e recuperação** · Outra estação assume a peça aberta. Confira a revisão, sinalize a parada, retire a cópia antiga e retome sem segundo corte.
- **Sua vez** · Descreva o que o papel sozinho permite comprovar.

[bancada-web.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/bancada-web.md) · [factory.spec.ts](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/e2e/factory.spec.ts) · B7 · F5

<a id="cap-35"></a>

### 35 · Trocaram o patrocinador

[Estado e dependências da oficina 35](montagem.md#oficina-35)

Suspender antes do corte custa o mesmo que suspender depois?

- **Construção e evidência** · Inverta a ordem das confirmações em transações separadas. Acompanhe suspensão, nova arte, autorização e refação até o histórico da peça.
- **Contraprova e recuperação** · Reutilizar a peça antiga mascara o custo. Preserve a ligação com a original e confira o consumo de 37 unidades para 36 peças entregáveis no caso de doze kits.
- **Sua vez** · Decida o que precisa ser contado para calcular a margem da refação.

[test_factory_compensation_postgres.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_factory_compensation_postgres.py) · [fabrica.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/fabrica.md) · D3 · S14

<a id="parte-6"></a>

## Parte 6 · O calção que faltou

**Entrega da leitora** · Repor uma peça sem duplicar o envio, preservar a dívida e explicar o saldo da confecção.

<a id="cap-36"></a>

### 36 · Onze kits completos

[Estado e dependências da oficina 36](montagem.md#oficina-36)

A equipe confirmou 33 peças de onze pedidos. A capitã recebeu as últimas três e relatou um calção defeituoso. Quantos pedidos estão completos?

- **Construção e evidência** · Relacione lote, pedido, peça e confirmação. Distinga remessa, entrega e pendência no último dos doze kits. Confira a retenção de R$ 190.
- **Contraprova e recuperação** · Marcar tudo como entregue libera o saldo cedo. Conte o conjunto por pedido e reabra a pendência em cópia do ensaio.
- **Sua vez** · Troque a peça defeituosa por um meião ausente e compare as decisões.

[expedicao.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/expedicao.md) · [test_fulfillment_postgres.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_fulfillment_postgres.py) · S15 · [acceptance.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/acceptance.py)

<a id="cap-37"></a>

### 37 · Uma reposição sem resposta

[Estado e dependências da oficina 37](montagem.md#oficina-37)

A equipe perdeu a resposta ao registrar a troca. É preciso enviar outro calção?

- **Construção e evidência** · A cliente relata o defeito. Demonstre a recusa de replace para ela. A equipe registra devolução e reposição. Ligue ocorrência, linha e substituição. Interrompa o cliente após a gravação. Consulte o comprovante e conte uma reposição.
- **Contraprova e recuperação** · A mesma chave recupera a decisão. Uma chave nova com revisão antiga precisa ser recusada. Reabra o histórico antes de prosseguir.
- **Sua vez** · Mostre os indícios que distinguem troca e nova compra.

[fulfillment.spec.ts](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/e2e/fulfillment.spec.ts) · [acceptance.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/acceptance.py)

<a id="cap-38"></a>

### 38 · Atendimento com a loja suspensa

[Estado e dependências da oficina 38](montagem.md#oficina-38)

Uma compradora tem o pedido 42 em duas lojas. Qual a central pode consultar?

- **Construção e evidência** · Autorize por ocorrência. Confirme a compra anterior e a ação permitida. Faça um abatimento de R$ 30 em R$ 100 e acompanhe o estado do ajuste.
- **Contraprova e recuperação** · Perca a resposta 202. Encontre a decisão original e distinga uma segunda solicitação legítima. Confira loja, pessoa e recibo.
- **Sua vez** · Proponha a prova que faltaria se só a tela tivesse sido conferida.

[test_support_postgres.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_support_postgres.py) · [support.spec.ts](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/e2e/support.spec.ts) · ADR 042 · B4 · D4

<a id="cap-39"></a>

### 39 · O que a loja pode receber

[Estado e dependências da oficina 39](montagem.md#oficina-39)

Captura, saldo liberado e transferência representam o mesmo valor?

- **Construção e evidência** · Monte o extrato por movimento e relacione comissão, devolução e repasse. Feche R$ 2.400 em R$ 120 e R$ 2.280. Repita só o repasse de R$ 190 liberado.
- **Contraprova e recuperação** · Uma contestação válida em aberto bloqueia a confirmação. Resolva-a e confira a liberação. Em 45, após o estorno, recuse a reentrega divergente com 409 sem mudar os movimentos nem o valor positivo disponível.
- **Sua vez** · Preveja em papel o efeito de mudar o dia da confirmação da devolução. Execute a contraprova na oficina 0037 do capítulo 45.

[repasses.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/repasses.md) · [test_dispute_postgres.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_dispute_postgres.py) · [test_settlements_postgres.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_settlements_postgres.py) · ADR 043 · [0041_movement_identity.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/migrations/versions/0041_movement_identity.py)

<a id="cap-40"></a>

### 40 · O relatório e a consulta que o sustenta

[Estado e dependências da oficina 40](montagem.md#oficina-40)

O CSV ainda corresponde à prévia que a equipe aprovou?

- **Construção e evidência** · Trabalhe consultas de leitura, custo e margem no esquema 0034. Inspecione o plano SQL com dois volumes e compare índices sob a mesma carga. Confira as linhas e o montante em SQL. Defina os campos de revisão do futuro relatório.
- **Contraprova e recuperação** · Preveja em papel a invalidação do download entre prévia e exportação. Confira agora a consulta por loja. Execute a troca real de autorização na oficina 0038 do capítulo 45.
- **Sua vez** · Defenda uma mudança de índice, incluindo seu custo de escrita e a condição para removê-lo.

[relatorios.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/relatorios.md) · [test_reports_postgres.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_reports_postgres.py) · [settlements-reports.spec.ts](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/e2e/settlements-reports.spec.ts) · ADR 049

<a id="parte-7"></a>

## Parte 7 · A loja depois de uma falha

**Entrega da leitora** · Distinguir lentidão de indisponibilidade e demonstrar a recuperação sem repetir venda ou corte.

<a id="cap-41"></a>

### 41 · A vitrine demorou. Onde?

[Estado e dependências da oficina 41](montagem.md#oficina-41)

A API responde, mas as duas vitrines já estão prontas?

- **Construção e evidência** · Defina a jornada, sinais de operação e limites antes de medir. Rode carga isolada, identifique amostra, percentis, erros e fila. Compare a sonda externa com a consulta do capítulo 40.
- **Contraprova e recuperação** · Aceitar só a API encobre a falha da página. Exija as duas lojas e repita com a mesma mistura de compras. Registre a variação.
- **Sua vez** · Explique por que a carga sintética não prevê sozinha uma final de campeonato.

[carga.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/carga.md) · [operacao.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/operacao.md) · [test_alerts.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_alerts.py) · ADR 045, 046

<a id="cap-42"></a>

### 42 · Uma versão nova já gravou um pedido

[Estado e dependências da oficina 42](montagem.md#oficina-42)

É seguro voltar à imagem anterior depois da primeira escrita?

- **Construção e evidência** · Ensaie travas de migração, alternância A → B → A, identificação do par API e web e compatibilidade do consumidor. Confira o pedido e a fila antes e depois.
- **Contraprova e recuperação** · Compare localmente manifestos de exemplo e identifique o par trocado. Reserve o retorno com uma captura e o bloqueio da consumidora incompatível para T11 em 46, com o esquema 0041.
- **Sua vez** · Escreva a diferença entre reversão de código, correção adiante e restauração de dados.

[reversao.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/reversao.md) · [migration_probe.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/scripts/migration_probe.py) · [t10.sh](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/scripts/t10.sh) · [rollback.sh](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/scripts/recovery/rollback.sh) · I5 · I7 · T10 · T11 · S06 · S07

<a id="cap-43"></a>

### 43 · Quanto do passado recuperar

[Estado e dependências da oficina 43](montagem.md#oficina-43)

A Aurora perdeu uma proposta. É preciso desfazer também a compra recente da Maré?

- **Construção e evidência** · Compare reparo seletivo e restauração do PostgreSQL no tempo. Cruze registros de transações, arquivos e revisões. Prove a compra da outra loja antes e depois.
- **Contraprova e recuperação** · Retire um segmento, omita uma arte, troque os bytes entre revisões e interrompa o transporte em tentativas independentes. Para a meta simulada de 15 minutos, aceite o ponto íntegro de 12. Com perda de 16 ou 22, retenha a abertura e escale a decisão. Sem ponto comum, pare.
- **Sua vez** · Estime a perda possível e o tempo de retorno com premissas explícitas.

[archive.sh](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/scripts/recovery/archive.sh) · [selective.sh](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/scripts/recovery/selective.sh) · [restore.sh](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/scripts/restore.sh) · ADR 044 · I6 · S16 · [archive.sh](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/scripts/recovery/archive.sh)

<a id="cap-44"></a>

### 44 · O banco esqueceu um corte

[Estado e dependências da oficina 44](montagem.md#oficina-44)

A base voltou às 10h. O que fazer com o tecido cortado às 10h08?

- **Construção e evidência** · Isole a instalação anterior. Confira mudança de acesso, dinheiro, peças e despachos posteriores. Decida o que reabrir por jornada.
- **Contraprova e recuperação** · Uma fila restaurada pede uma segunda execução. Trave a retomada até reconciliar os comprovantes físicos e as revogações. Confira a repetição.
- **Sua vez** · Defina quem pode autorizar uma retomada parcial e o que deve continuar parado.

[isolamento.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/isolamento.md) · [recuperacao-acessos.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/recuperacao-acessos.md) · [recuperacao-fisica.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/recuperacao-fisica.md) · [recuperacao-financeira.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/recuperacao-financeira.md) · I3 · I4 · D7 · D8 · S17

<a id="parte-8"></a>

## Parte 8 · Aceite e mudança de regra

**Entrega da leitora** · Revisar as três áreas, enfrentar uma regressão real e defender uma mudança inédita diante de uma equipe.

<a id="cap-45"></a>

### 45 · Das coleções ao fechamento das cinco integrações

[Estado e dependências da oficina 45](montagem.md#oficina-45)

Quando uma oferta ou uma avaliação pode aparecer nas coleções?

- **Construção e evidência** · Integre busca, disponibilidade, autorização da nota e moderação. Percorra vitrine, painel e central com teclado, telas estreitas e movimento reduzido. Confira a média pública.
- **Contraprova e recuperação** · Retire a autorização e observe a média. Compare indisponibilidade da API com loja inexistente no HTML inicial e recupere a oferta sem JavaScript.
- **Sua vez** · Justifique uma animação e elimine outra cuja retirada preserve toda a informação.

[marketplace.spec.ts](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/e2e/marketplace.spec.ts) · [ratings.spec.ts](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/e2e/ratings.spec.ts) · [test-public-status.mjs](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/scripts/test-public-status.mjs) · [interface.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/interface.md) · ADR 047, 048, 050 · [test_daily_reconciliation_postgres.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_daily_reconciliation_postgres.py) · [test_dispute_postgres.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_dispute_postgres.py) · [test_art_authors_postgres.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_art_authors_postgres.py)

<a id="cap-46"></a>

### 46 · Dois recibos e uma semana de campeonato

[Estado e dependências da oficina 46](montagem.md#oficina-46)

As jornadas continuam corretas quando executadas juntas?

- **Construção e evidência** · Reproduza a venda da Maré e a campanha de doze kits da Aurora. Cruze tela, HTTP, linhas, movimentos, refação e reposição. Revise os 17 cenários e anote limites por perfil.
- **Contraprova e recuperação** · Interrompa o cliente após confirmar. Refaça a leitura por identidade, prove um efeito e preserve os tempos da primeira execução e das repetições.
- **Sua vez** · Separe o que exige uma pessoa, o que o teste de navegador observou e o que só o banco confirmou.

[acceptance.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/acceptance.py) · [aceite.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md) · [piloto.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/piloto.md) · [last_stock.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/last_stock.py)

<a id="cap-47"></a>

### 47 · O teste que também estava errado

[Estado e dependências da oficina 47](montagem.md#oficina-47)

Uma retirada sem movimento financeiro indica perda de dados?

- **Construção e evidência** · Reconstrua a regressão do PR 37 com saldo parcial e com saldo zero. Compare a decisão comercial e o verificador de restauração. Apresente o diff de correção e o motivo da falha.
- **Contraprova e recuperação** · O verificador antigo exige dinheiro até quando nada resta. Exija a retirada correta e o movimento só quando devido. Faça a prova falhar se um valor positivo desaparecer.
- **Sua vez** · Revise um PR cuja única evidência é um aumento de cobertura. Escolha um defeito que a medição deixaria passar.

[plano.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/plano.md) · [restore.sh](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/scripts/restore.sh) · [test_mutation.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_mutation.py) · [test_settlements_postgres.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_settlements_postgres.py) · [test_support_postgres.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_support_postgres.py)

<a id="cap-48"></a>

### 48 · Outra liga, outra regra

[Estado e dependências da oficina 48](montagem.md#oficina-48)

A mesma 10 pode voltar na rodada seguinte. O que muda se titular e reserva da partida precisarem compartilhar o número?

- **Construção e evidência** · Em cópia, defina o significado de titular e reserva, duas partidas, duas lojas e um pedido antigo. Proponha regra, migração, contrato, interface e teste concorrente. Defenda custo, risco e retorno.
- **Contraprova e recuperação** · Uma chave global impede a segunda partida. Uma chave ampla demais permite duas titulares na primeira. Demonstre ambos os erros e a recuperação sem alterar o pedido antigo.
- **Sua vez** · Sem roteiro de solução, decida a alocação de instrumentos por sessão numa escola de música e justifique o limite da analogia.

[elenco.md](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/elenco.md) · [test_roster_postgres.py](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_roster_postgres.py) · [openapi.json](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/contracts/openapi.json)

---

[Voltar ao planejamento](planejamento.md) · [Conferir a cobertura proposta](rastreabilidade.md)
