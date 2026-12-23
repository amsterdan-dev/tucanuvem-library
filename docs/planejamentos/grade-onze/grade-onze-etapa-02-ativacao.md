# Grade Onze · etapa 02 · ativação de loja

22 de dezembro de 2026 · [v017](versoes/v017.md) · [PR #10](https://github.com/caranguejo-mg/grade-onze/pull/10) · [Análise local de titularidade](https://github.com/caranguejo-mg/grade-onze/blob/72034166d8c9c23503d2563b886eb8c86862241a/docs/ativacao.md)

## Entrega

02 · Duas lojas. Analisar uma solicitação confirmada, registrar o parecer fictício e abrir uma vitrine sem conceder acesso à titular antes da aceitação do convite.

## Critérios

A análise exige o protocolo confirmado e o endereço completo. Duas propostas concorrentes para o mesmo host só podem gerar uma loja. Repetir o resultado idêntico deve recuperar a mesma decisão. A recusa, o rollback e o vínculo inativo precisam manter o acesso fechado. A segunda Aurora deve ter identidade inequívoca em tela estreita. A moderação do painel em F6 e T4 continua pendente.

## Pré-requisitos

[PR #9](https://github.com/caranguejo-mg/grade-onze/pull/9) incorporado em `9b69137` com [imagens verificadas](https://github.com/caranguejo-mg/grade-onze/actions/runs/51088544540/job/157754813611). A emissão e o consumo do código de contato foram comprovados na caixa de teste. O fluxo protegido da 01.6 permanece obrigatório. Contrato público 0.4.0 preservado.

## Resultados

Codex, 22/12/2026, clone limpo em Docker. O teste inicial falhou por falta da regra de decisão. A vitrine nova devolvia 404. `./dev test api` passou com 49 testes rápidos. Ruff, mypy, Vite+ e conferência de tipos passaram. `./dev restore-test` passou com 33 integrações, seis consultas I7 sem erro e máximo de 187,8 ms. A recuperação conferiu quatro lojas, a titular inativa e a invalidação dos códigos e das sessões.

Em outro projeto Compose descartável, `./dev migrate` e `./dev review` abriram a União do Vale após um parecer fictício e a verificação do vínculo inativo. As referências em 1360 e 320 px foram inspecionadas no Chromium. A primeira conferência do retorno à Aurora encontrou dois textos idênticos. O teste agora confere a legenda e a imagem separadamente. Conferir a bateria completa e o Impeccable antes do squash.

## Documentos

ADR 020, `docs/ativacao.md`, guia local, diário, roteiro de cadastro e inventário de interface. A prancheta tática é um desenho original. O SSR mantém o endereço em destaque e exclui a imagem comercial da outra Aurora.

## Riscos e retorno

O comando local aceita uma referência fictícia para simular a análise. A autorização do banco é concedida somente no provisionamento de desenvolvimento e teste. O painel com identidade individual e autenticação reforçada, as credenciais da titular e a conferência de documentação real ainda estão pendentes. A produção não recebe o comando. Para voltar, parar a análise, preservar a revisão 0007 e conter novas vitrines na entrada antes de retornar ao conjunto anterior. Nenhuma operação com pessoas ou serviços reais.

## Evidências após o squash

[CI do PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51092534195) com os nove checks obrigatórios e [CI da main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51093132076) concluídas. Revisão técnica em modo individual com um único mantenedor habilitado e zero aprovações independentes. A solicitação a outro responsável de T8 depende de uma equipe elegível. Nenhuma conversa pendente no squash.

| Item | Resultado |
| --- | --- |
| SHA incorporado | `72034166d8c9c23503d2563b886eb8c86862241a` |
| Imagens e relatório | [Transporte 17561342410](https://github.com/caranguejo-mg/grade-onze/actions/runs/51093132076/job/157770659880) e [ensaio 17561314545](https://github.com/caranguejo-mg/grade-onze/actions/runs/51093132076/job/157771735465) |
| SHA-256 do manifesto | `df2ab1c059e53bdf5c0e307eb1c3bae2c0fa2788c180a00f69896ce5d9f4911b` |
| API, trabalhador e migração | `ghcr.io/caranguejo-mg/grade-onze-api@sha256:9800c1f214223f11b71f85be700ae0804edbc4741da9df1d1058def040d10fc2` |
| Web | `ghcr.io/caranguejo-mg/grade-onze-web@sha256:1181dbd631fd5a154d14c35a3f5b67f9eae6851eb5b28bed135bb696c4b6f5f3` |
| Contrato e Alembic | `0.4.0` e `0007_review` |

Os quatro IDs em execução coincidiram com os IDs de configuração do manifesto das imagens atestadas. A verificação usou o ambiente isolado, sem promover produção.

Na [integração do squash](https://github.com/caranguejo-mg/grade-onze/actions/runs/51093132076/job/157768138133) 33 testes de banco passaram. I7 conferiu seis leituras sem erro com máximo de 185,6 ms, a cópia restaurada preservou quatro lojas e a titular inativa. A CI do PR e da main validou os cinco testes do frontend. `./dev ui-check` passou com 16 jornadas. O Impeccable não encontrou bloqueios nas seis telas. Permaneceu em todas o aviso das listras da folha compartilhada. No ambiente local os cinco serviços estão saudáveis em 0007_review. As 16 leituras HTTP passaram, inclusive os dois hosts reservados com 404. Apenas grade_review recebeu as permissões de análise, sem BYPASSRLS. Contrato 0.4.0, varredura web sem achados, API com seis médios, dois baixos e um desprezível. Sem ativação em produção ou dados reais.

## Continuidade

A etapa 02 segue em andamento. O primeiro vínculo da titular permanece inativo até a preparação do convite e da aceitação segura. A administração de equipe, a recuperação de acesso, a autenticação reforçada e a moderação de lojas homônimas seguem pendentes. A compra fictícia chegará ao banco antes da ampliação do catálogo. A v017 permanece inalterada.
