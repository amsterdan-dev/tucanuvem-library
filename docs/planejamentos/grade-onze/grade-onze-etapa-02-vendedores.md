# Grade Onze · etapa 02 · entrada de vendedores

22 de dezembro de 2026 · [v017](versoes/v017.md) · [PR #8](https://github.com/caranguejo-mg/grade-onze/pull/8) · [Solicitação de loja](https://github.com/caranguejo-mg/grade-onze/blob/c458320384413a1cd122d1c0c1d07553a304b637/docs/vendedores.md)

## Entrega

02 · Duas lojas. Uma confecção apresenta uma solicitação na central, corrige o endereço se ele estiver ocupado e recupera o protocolo se o retorno se perder.

## Critérios

Isolamento entre hosts, privacidade do contato, contrato OpenAPI, repetição segura, I7 e fluxo da 01.6. O cadastro permanece pendente. Duas tentativas simultâneas com a mesma chave devolvem um protocolo. O host de uma loja suspensa continua indisponível. A central funciona por teclado a 320 px.

## Pré-requisitos

[PR #7](https://github.com/caranguejo-mg/grade-onze/pull/7) em `0c94f8e`. [Verificação do conjunto](https://github.com/caranguejo-mg/grade-onze/actions/runs/51075080398/job/157708333086) concluída. I7 já validado na primeira mudança estrutural. O contrato 0.3.0 acrescenta a consulta pública e a solicitação de loja.

## Resultados

Codex, 22/12/2026. Em clone limpo com dados fictícios, duas falhas de integração antes das rotas e HTTP 404 no Chromium antes do formulário. `./dev contract` gerou o contrato e o cliente Orval. `./dev unit` passou com 46 testes Python e cinco no frontend. `./dev restore-test` passou com 25 testes de integração. A versão anterior respondeu a seis consultas sem erro, máximo de 193,3 ms. A restauração conferiu a base, WAL, três lojas, três recibos e revogação de sessões.

`./dev quality` e `./dev contract-check` conferiram as fronteiras, documentação, tipos, Vite+, Ruff, mypy e a regeneração do cliente. `./dev ui-check` cobriu 11 jornadas, inclusive endereço ocupado, perda da resposta depois da gravação, mesmo protocolo na conferência, teclado, axe e as referências a 1360 e 320 px. A [primeira CI](https://github.com/caranguejo-mg/grade-onze/actions/runs/51080402487) foi bloqueada por `cramped-padding`. Reproduzimos o aviso em Docker e ajustamos a margem do molde em `8883000`. A [nova UI](https://github.com/caranguejo-mg/grade-onze/actions/runs/51081990577/job/157729268824) passou mantendo as referências e o detector. O Impeccable voltou a indicar apenas as listras da folha compartilhada.

## Documentos

README, `docs/vendedores.md`, ADR 018, diário, guia de desenvolvimento e inventário visual. A primeira revisão do desenho em SVG e do formulário revelou uma quebra indevida do sufixo do endereço nas duas larguras. Corrigida antes de registrar as imagens.

## Riscos e retorno

O protocolo não dá acesso. O e-mail é validado sintaticamente. Confirmar contato e titularidade, ativar a loja e proteger a entrada contra abuso em volume e retenção excessiva seguem pendentes. Não houve envio de e-mail, operação real ou promoção em produção. Para fechar a entrada, retirar `MARKETPLACE_HOST` da configuração dos serviços finais e recriar o conjunto. Preservar os protocolos de `0005_sellers` ao voltar para as imagens anteriores.

## Evidências após o squash

[CI do PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51081990577) com os nove checks obrigatórios e [CI da main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51082605974) concluídas. Revisão técnica em modo individual com um único mantenedor habilitado e zero aprovações independentes. A solicitação a outro responsável de T8 depende de uma equipe elegível. Nenhuma conversa pendente no squash.

| Item | Resultado |
| --- | --- |
| SHA incorporado | `c458320384413a1cd122d1c0c1d07553a304b637` |
| Imagens e relatório | [Transporte 17556603105](https://github.com/caranguejo-mg/grade-onze/actions/runs/51082605974/job/157733493235) e [ensaio 17558030686](https://github.com/caranguejo-mg/grade-onze/actions/runs/51082605974/job/157734310217) |
| SHA-256 do manifesto | `b2dbb12aa0a645616257008a33b682cbe35aa35698a47b5f1839f079c15746fe` |
| API, trabalhador e migração | `ghcr.io/caranguejo-mg/grade-onze-api@sha256:a75c3635243128ea0af6dea8ff2e0a04a03493c72654111e2a531ec87b777d30` |
| Web | `ghcr.io/caranguejo-mg/grade-onze-web@sha256:9b06e2e365a752359143a843c91554723c742d5444f13030e84e74d78fff1f4b` |
| Contrato e Alembic | `0.3.0` e `0005_sellers` |

Os quatro IDs em execução coincidiram com os IDs de configuração do manifesto das imagens atestadas. A verificação usou o ambiente isolado, sem promover produção.

Na [integração da main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51082605974/job/157731423501), 25 testes passaram. I7 registrou seis consultas sem erro com máximo de 183,4 ms. A restauração conferiu base, WAL e revogação das sessões. O ensaio das imagens confirmou HTTP 200 na página e na consulta do sufixo da central. O SHA-256 do contrato local coincide com o informado no manifesto. A varredura da web não listou ocorrências. Para a imagem da API, o relatório registrou seis ocorrências médias, duas baixas e uma de gravidade desprezível em Python e SQLite. A revisão das imagens continua antes de uma entrada em produção.

Em desenvolvimento, `./dev up` manteve o mesmo banco, aplicou `0005_sellers` e confirmou os quatro serviços saudáveis. Nas 14 consultas de leitura, a central entregou o formulário por SSR, as duas lojas recusaram a consulta de cadastro e o host central recusou a consulta de vitrine. A ativação de novas lojas permanece pendente.

## Continuidade

A etapa 02 segue em andamento. O protocolo identifica uma solicitação pendente. Confirmar o contato, conferir a titularidade e ativar a loja em ambiente isolado precedem a administração da equipe, os convites, a recuperação e a moderação de lojas homônimas com acesso privilegiado. A compra fictícia chegará ao banco antes da ampliação do catálogo. A v017 permanece inalterada.
