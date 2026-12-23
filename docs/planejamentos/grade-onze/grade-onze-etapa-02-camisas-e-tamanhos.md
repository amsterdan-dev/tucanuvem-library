# Grade Onze · etapa 02 · camisas e tamanhos

22 de dezembro de 2026 · [v017](versoes/v017.md) · [v018](versoes/v018.md) · [v019](versoes/v019.md) · [Evidências do PR](https://github.com/caranguejo-mg/grade-onze/pull/25#issuecomment-7969752415)

## Camisas e grades verificadas

Codex, 22/12/2026. O [PR #25](https://github.com/caranguejo-mg/grade-onze/pull/25) integrou a revisão `c9cfb4a5d3dc02e306383e1695f4225266be4de0` pelo squash [b49bcf6](https://github.com/caranguejo-mg/grade-onze/commit/b49bcf640bbc57aff784a964eff23b7395df7db8). A árvore da main corresponde aos três commits revisados. Scope confirmou o escopo completo. Os nove checks obrigatórios passaram e não havia conversa pendente. Revisão técnica em modo individual. A prova de T8 exige uma segunda pessoa habilitada.

No [ensaio do painel e da vitrine](https://github.com/caranguejo-mg/grade-onze/blob/b49bcf640bbc57aff784a964eff23b7395df7db8/web/e2e/products.spec.ts), o rascunho da visitante não apareceu no HTML público. A confirmação perdida foi recuperada com a mesma chave. O destaque passou a oferecer P e G. A troca de peça limpou a escolha e o recibo registrou a visitante em G por R$ 129,90. A retirada preservou a titular.

Na [integração com PostgreSQL](https://github.com/caranguejo-mg/grade-onze/blob/b49bcf640bbc57aff784a964eff23b7395df7db8/api/tests/test_products_postgres.py), duas criações concorrentes disputaram um código. A mesma chave em outra peça com a mesma revisão foi recusada. O ensaio recuperou 15 compras, duas titulares, 18 camisas adicionais e 46 decisões. Em base local povoada pela API 0.12.0, a 0.13.0 e a versão anterior conseguiram recuperar a mesma decisão após a migração.

As duas verificações passaram na primeira tentativa. Em cada uma foram 154 testes rápidos da API, 11 do frontend, 57 integrações e 35 jornadas distintas, 13 visuais e 22 funcionais. Cobertura da suíte rápida da API de 60%. A revisão humana com leitor de tela continua pendente.

| Verificação | Duração | Soma dos runners | Quality | UI | E2E |
| --- | ---: | ---: | ---: | ---: | ---: |
| [PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51182111391) | 137 s | 647 s | 103 s | 103 s | 117 s |
| [Main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51182732744) | 322 s | 936 s | 112 s | 119 s | 122 s |

Segundo `scripts/ci-timing.jq`, foram 459 s de duração combinada e 1583 s somados nos runners. A duração ficou 30,0% abaixo da referência inicial de 656 s dos PRs #13 a #16. Os trabalhos variam e a comparação exclui desenvolvimento, fila inicial, validação separada do título e intervalos entre execuções. O PR não gerou artefatos. A main registrou 123600441 bytes de transporte e 293495 bytes de relatório. Tempos e tamanhos não indicam a cobrança.

O [ensaio das imagens](https://github.com/caranguejo-mg/grade-onze/actions/runs/51182732744/job/158084248326) verificou a procedência, o contrato `0.13.0`, a revisão `0018_products` e os quatro processos pelos IDs das imagens. A varredura da API indicou seis achados médios, dois baixos e um de severidade insignificante. A varredura da web não indicou achados. Nenhuma das imagens apresentou achados altos ou críticos.

| Evidência | Referência |
| --- | --- |
| Manifesto SHA-256 | `4b65a283fe9c13481ba9e293a38a06a7175d9a46b4eeed70efcc50e664887cd1` |
| API, trabalhador e migração | `ghcr.io/caranguejo-mg/grade-onze-api@sha256:56cf5844ae0e4a6745b43ac0dcf6d04a8483f696fb85c8612117234224f576ca` |
| Web | `ghcr.io/caranguejo-mg/grade-onze-web@sha256:c406d5eee9c6dd0bb8506d2bf927752f5ca2eea645f96afd6b4f19204144c316` |

[Como cadastrar outra camisa](https://github.com/caranguejo-mg/grade-onze/blob/b49bcf640bbc57aff784a964eff23b7395df7db8/docs/catalogo.md#cadastrar-outra-camisa). Os tamanhos são opções da camisa. O laboratório não reserva estoque nem movimenta dinheiro real. Sem promoção a produção.

## Escopo da jornada

Depois da [publicação da titular](grade-onze-etapa-02-publicacao-da-oferta.md), a loja pode lançar outras camisas e vender simultaneamente em tamanhos diferentes por modelo. Código e tamanhos ficam fixos desde o cadastro. A [decisão 033](https://github.com/caranguejo-mg/grade-onze/blob/b49bcf640bbc57aff784a964eff23b7395df7db8/docs/decisoes.md#adr-033--identidade-da-camisa-e-grade-de-tamanhos) registra a escolha e o recuo. A vitrine pública recebe 12 peças adicionais por vez, em ordem de SKU. O código da última peça visível é o cursor para a leitura seguinte.

O PostgreSQL conservou o primeiro recibo em quatro consultas e escritas equivalentes. A primeira ocorreu na versão anterior. Depois da migração, a versão nova, a anterior e a nova novamente recuperaram o mesmo resultado sem duplicação, inclusive após nova carga inicial. A [migração](https://github.com/caranguejo-mg/grade-onze/blob/b49bcf640bbc57aff784a964eff23b7395df7db8/api/migrations/versions/0018_products.py) conservou as funções da titular. O ensaio I7 preservou a versão após a disputa de bloqueio. A recuperação local final levou três segundos.

## Revisão e contraprovas

- A consulta pública recebeu 404 no primeiro teste com PostgreSQL. A suíte rápida recusou a grade ausente na oferta. O teste do painel falhou antes de existir a regra de cadastro. Após a integração, Ruff, mypy, Vite+, a verificação de dependências e os sete contratos da API passaram. A reprodução do cliente Orval coincidiu com os arquivos do PR e Oasdiff não acusou quebra.
- A edição e a lista comercial exigem a sessão e a permissão da loja. O SKU pode repetir em outra loja. As provas cobrem publicação com a mesma revisão em peças diferentes, concorrência na criação, compra com tamanho fora da grade, edição posterior ao recibo e paginação durante uma inserção.
- Corrigimos o botão da vitrine para aguardar a montagem. O axe revelou que o nome acessível omitia parte do conteúdo visível. A navegação passou após conservar o texto do botão. Conferimos as referências [do cadastro](https://github.com/caranguejo-mg/grade-onze/blob/b49bcf640bbc57aff784a964eff23b7395df7db8/web/e2e/visual.spec.ts-snapshots/nova-camisa-320-linux.png), [do destaque em 320 px](https://github.com/caranguejo-mg/grade-onze/blob/b49bcf640bbc57aff784a964eff23b7395df7db8/web/e2e/visual.spec.ts-snapshots/visitante-320-linux.png) e [do destaque em 1440 px](https://github.com/caranguejo-mg/grade-onze/blob/b49bcf640bbc57aff784a964eff23b7395df7db8/web/e2e/visual.spec.ts-snapshots/visitante-linux.png). A ilustração original representa a linha visitante e ainda é compartilhada pelos modelos adicionais.
- A suíte local única passou nas 35 jornadas. O Impeccable analisou 18 estados, com o aviso conhecido das listras e nenhum outro achado. A partição de CI confere os mesmos testes sem repetição.

## Conferência final

O [título](https://github.com/caranguejo-mg/grade-onze/actions/runs/51182111157) passou. A integração foi por squash protegido e o registro de evidências no PR não disparou outra execução. Conferimos a soma do manifesto e do arquivo de somas. Os artefatos de transporte e relatório têm IDs 17600396021 e 17600676672.

O ambiente de desenvolvimento avançou preservando o volume anterior. Os cinco serviços ficaram saudáveis. As duas vitrines locais responderam com os preços iniciais da titular. O painel, o histórico, o catálogo e a sessão continuaram protegidos. O papel da API executa a função de alteração de produto sem leitura direta da tabela de decisões. O papel de revisão não recebeu esse privilégio. A conferência após a atualização não criou pedidos ou publicações.

[Painel da Aurora](http://aurora.localhost:5173/painel) · [Vitrine da Maré](http://mare.localhost:5173/)

## Tempo das seis últimas jornadas da etapa 02

Cada linha considera o PR aprovado e a verificação da integração na main. Os relatórios locais mostram o escopo de cada medição.

| PR | PR aprovado | Main | Total | Soma nos runners |
| --- | ---: | ---: | ---: | ---: |
| [#20](grade-onze-etapa-02-chave-da-titular.md) | 131 s | 313 s | 444 s | 1497 s |
| [#21](grade-onze-etapa-02-gestao-da-equipe.md) | 149 s | 316 s | 465 s | 1509 s |
| [#22](grade-onze-etapa-02-moderacao.md) | 161 s | 310 s | 471 s | 1596 s |
| [#23](grade-onze-etapa-02-compra-ficticia.md) | 150 s | 318 s | 468 s | 1486 s |
| [#24](grade-onze-etapa-02-publicacao-da-oferta.md) | 153 s | 369 s | 522 s | 1646 s |
| #25 | 137 s | 322 s | 459 s | 1583 s |

A média dos pares aprovados foi 471,5 s, redução de 28,1% em relação à referência de 656 s. Incluindo o SHA recusado no PR #21, somam-se 173 s de duração e 656 s agregados nos runners. A média com a tentativa recusada passa a 500,3 s e a redução a 23,7%. A soma de execução dos runners nesse recorte foi 9973 s.

A verificação da main respondeu por 68,9% do tempo dos pares aprovados. Ela inclui a publicação e o ensaio das imagens. A série não mede o tempo de implementação e não demonstra a meta de redução de 50% a 70% por jornada da v019. A comparação preserva os nove checks, separa a execução documental e não presume que um segundo a menos de espera represente um segundo a menos de cota.

## Continuidade da etapa 02

A próxima jornada é a moderação de catálogo. A [política de suspensão](https://github.com/caranguejo-mg/grade-onze/blob/b49bcf640bbc57aff784a964eff23b7395df7db8/docs/suspensao.md) e a [sessão de operação](https://github.com/caranguejo-mg/grade-onze/blob/b49bcf640bbc57aff784a964eff23b7395df7db8/docs/suspensao.md#moderação-na-central) já diferenciam a central do painel da loja. A permissão de suspender lojas homônimas não concede acesso comercial aos rascunhos. Registrar o fechamento do PR #25 na próxima alteração coerente do diário.

| Situação a demonstrar | Resultado a conferir |
| --- | --- |
| Mesmo SKU e revisão em duas lojas | A operadora identifica o endereço, a oferta pública e o motivo até na confirmação a 320 px. Nenhum rascunho ou dado de compra aparece na fila. |
| Preço ou publicação alterados durante a revisão | O novo estado exige uma confirmação própria. Preservar a oferta da outra loja. |
| Retirada por moderação e reenvio pela editora | Impedir que uma republicação contorne a decisão. Distinguir a retirada comercial da restrição da plataforma. |
| Confirmação repetida e restauração | Conservar responsável, motivo, revisão e recibo. Continuar recusando vendas do item retirado sem invalidar recibos anteriores. |

Esses casos ainda aguardam implementação. A venda direta completa continua na 03. Sem piloto, produção, cobrança ou aceite do software.
