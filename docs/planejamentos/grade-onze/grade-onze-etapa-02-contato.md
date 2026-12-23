# Grade Onze · etapa 02 · confirmação de contato

22 de dezembro de 2026 · [v017](versoes/v017.md) · [PR #9](https://github.com/caranguejo-mg/grade-onze/pull/9) · [Confirmar o contato](https://github.com/caranguejo-mg/grade-onze/blob/9b69137940902477c5ef223a0610dd5a8b2cd217/docs/vendedores.md#confirmar-o-contato)

## Entrega

02 · Duas lojas. A confecção confirma o contato pelo protocolo após enviar uma solicitação ou recarregar a página. A central continua separada dos hosts das lojas.

## Critérios

Uso único, expiração, limitação de envios e tentativas, isolamento do contato, acessibilidade a 320 px, I7 e fluxo protegido da 01.6. O e-mail confirma a posse da caixa de teste. A proposta fica pendente e a análise de titularidade continua separada da confirmação.

## Pré-requisitos

[PR #8](https://github.com/caranguejo-mg/grade-onze/pull/8) integrado em `c458320`, com [imagens verificadas](https://github.com/caranguejo-mg/grade-onze/actions/runs/51082605974/job/157734310217). A solicitação já dispõe de protocolo e um único endereço derivado do host. Nenhuma operação com dados reais.

## Resultados

Codex, 22/12/2026. Em clone limpo, a prova de origem inicialmente recebeu 404 em vez de 403 e o Chromium não encontrou a ação de confirmar o e-mail. `./dev contract` gerou as duas operações no contrato 0.4.0 e o cliente Orval. Vite+, Ruff e mypy conferidos em Docker. 48 testes rápidos Python e cinco no frontend.

`./dev restore-test` passou com 29 integrações e seis consultas I7 sem erro, máximo de 235,5 ms. A corrida pela confirmação produziu 200 e 422. A recuperação invalidou os códigos pendentes antes da reabertura. O primeiro teste do Mailpit recusou a retenção expressa em minutos. Reproduzido sem rede. Adotada uma hora na caixa descartável, preservando a expiração do código em 15 minutos.

No Playwright, duas provas visuais e as quatro jornadas específicas da central passaram. O teste anterior sobre o tamanho do armazenamento falhava após recarregar a página. Agora verifica a ausência de contato, código e protocolo nos dois armazenamentos. Conferir o Impeccable e a suíte completa antes do squash.

## Documentos

ADR 019, contrato OpenAPI, roteiro de confirmação, diário, guia de desenvolvimento e inventário visual. Telas públicas verificadas sem mensagens ou dados de contato nas capturas.

## Riscos e retorno

O Mailpit só integra o Compose local e de teste, sem retransmissão nem e-mail real. A emissão de um código é registrada antes do SMTP. Uma falha nessa janela consome uma tentativa de envio. Fora do simulador, a emissão fica fechada. Antes do uso real, reavaliar o transporte, a entrega durável, a política de privacidade, o controle de abuso e a reconciliação de contatos restaurados. Para voltar, desabilitar a central nos dois serviços, invalidar códigos pendentes, preservar `0006_contact` e usar o conjunto anterior. Aprovação, vínculo de titular e abertura da loja seguem pendentes.

## Evidências após o squash

[CI do PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51087881722) com os nove checks obrigatórios e [CI da main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51088544540) concluídas. Revisão técnica em modo individual com um único mantenedor habilitado e zero aprovações independentes. A solicitação a outro responsável de T8 depende de uma equipe elegível. Nenhuma conversa pendente no squash.

| Item | Resultado |
| --- | --- |
| SHA incorporado | `9b69137940902477c5ef223a0610dd5a8b2cd217` |
| Imagens e relatório | [Transporte 17560131130](https://github.com/caranguejo-mg/grade-onze/actions/runs/51088544540/job/157753988760) e [ensaio 17560621413](https://github.com/caranguejo-mg/grade-onze/actions/runs/51088544540/job/157754813611) |
| SHA-256 do manifesto | `287ad41b33277a91cf90eeeb820cf4bc05f6e610f48329f90badde42fba7fd91` |
| API, trabalhador e migração | `ghcr.io/caranguejo-mg/grade-onze-api@sha256:510d7ec43587ed89652ae069ff76a78df41cc6de2610a91e591f3b5090471d73` |
| Web | `ghcr.io/caranguejo-mg/grade-onze-web@sha256:ee2eb83e27928fe46984d8d9d511838f628f281a1e45b5c7d31ae79c5f61a250` |
| Contrato e Alembic | `0.4.0` e `0006_contact` |

Os quatro IDs em execução coincidiram com os IDs de configuração do manifesto das imagens atestadas. A verificação usou o ambiente isolado, sem promover produção.

A [integração do squash](https://github.com/caranguejo-mg/grade-onze/actions/runs/51088544540/job/157752123119) confirmou 29 testes de banco. No I7 houve seis leituras pela versão anterior, sem erro, com máximo de 187 ms. `./dev ui-check` conferiu 14 jornadas, incluindo retomada por protocolo e rejeição de um segundo uso do código. O Impeccable não encontrou bloqueios. As cinco telas carregaram a folha compartilhada e receberam o aviso conhecido das listras da vitrine.

O contrato 0.4.0 da estação tem o mesmo SHA-256 do manifesto. O relatório da imagem da API manteve seis ocorrências médias, duas baixas e uma de gravidade desprezível. O relatório web não indicou ocorrências. Revisar as imagens novamente antes do piloto.

O Docker de desenvolvimento preservou o banco, aplicou `0006_contact` e confirmou cinco serviços saudáveis. As 14 consultas de leitura retornaram os estados esperados. Apenas a interface HTTP da caixa está mapeada para loopback. O SMTP respondeu no interior da rede sem envio de mensagens e o ensaio do Chromium ficou na caixa descartável. Não houve ativação de loja nesta revisão.

## Continuidade

A etapa 02 segue em andamento. A confirmação só prova o controle da caixa de teste. Conferir a titularidade e ativar a loja em ambiente isolado precedem a administração da equipe, os convites, a recuperação e a moderação de lojas homônimas com acesso privilegiado. A compra fictícia chegará ao banco antes da ampliação do catálogo. A v017 permanece inalterada.
