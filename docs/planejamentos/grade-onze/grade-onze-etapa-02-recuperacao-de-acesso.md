# Grade Onze · etapa 02 · recuperação de acesso

22 de dezembro de 2026 · [v017](versoes/v017.md) · [v018](versoes/v018.md#economia-de-minutos-no-github-actions) · [PR #17](https://github.com/caranguejo-mg/grade-onze/pull/17) · [Roteiro local](https://github.com/caranguejo-mg/grade-onze/blob/eda19e0ef6a76cc0905808ba0d6c923cf29f1a7d/docs/recuperacao.md)

## Entrega

02 · Duas lojas. Recuperar a senha de uma titular ou integrante da equipe pelo endereço da loja, encerrar as sessões desse vínculo e exigir nova entrada com a mesma permissão. Disponível no ensaio local com Mailpit.

## Critérios

Conferir loja ativa e origem exata. Responder 202 sem identificar a conta. Enviar somente ao endereço confirmado do convite aceito. Limitar emissões por vínculo e manter um único código de uso único por até 15 minutos. Recusar código vencido, substituído, consumido, de outra loja ou de convite. A troca de senha revoga as sessões na mesma transação. A transferência invalida os códigos das duas pessoas. Preservar os consumos e invalidar as provas pendentes na restauração.

## Pré-requisitos

Base `cd9b6e3` do [PR #16](https://github.com/caranguejo-mg/grade-onze/pull/16), [imagens e revisão 0011 conferidas](https://github.com/caranguejo-mg/grade-onze/actions/runs/51124827095/job/157883753112). 01.6 e v018 em escopo completo. A revisão em equipe de T8 segue pendente.

## Resultados

Codex, 22/12/2026, clone isolado em Docker. O primeiro teste falhou por ausência do caso de uso de recuperação. Após a implementação, `./dev test api` passou com 73 testes rápidos. `./dev restore-test` passou com 39 integrações. Duas tentativas simultâneas resultaram em um 204 e um 422. Seis consultas I7 sem erro, máximo de 186,5 ms. Dez lojas, sete decisões de equipe e três recibos de edição recuperados.

`./dev contract-check`, `./dev quality` e `./dev ui-check` passaram. 21 jornadas no navegador. Revisei as quatro referências alteradas. O Impeccable conferiu dez telas, com o aviso conhecido sobre as listras da folha de estilos e sem bloqueios. A jornada em 320 px percorreu o Mailpit, a rejeição do código inválido, a saída na outra aba e a nova entrada em modo de leitura.

## Documentos

README, roteiro de recuperação, ativação, desenvolvimento, lojas, interface, execução e ADR 026. Contrato OpenAPI 0.7.0, cliente Orval e revisão 0012. O plano permanece em v017 com a política de economia da v018.

## Riscos e retorno

O envio de teste ocorre em memória após a resposta. A recuperação permanece indisponível na API de produção. Antes do uso real, tratar entrega durável, abuso por origem, comprometimento do canal e conciliação independente da identidade após restauração. Para recuar, bloquear os dois endpoints e retornar web e API juntas, mantendo a base, o histórico de consumo e as revogações.

## Evidências após o squash

[CI do PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51131292399) com os nove checks obrigatórios e [CI da main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51132472832) concluídas. Revisão técnica em modo individual com um único mantenedor habilitado e zero aprovações independentes. A solicitação a outro responsável de T8 depende de uma equipe elegível. Nenhuma conversa pendente no squash.

| Item | Resultado |
| --- | --- |
| SHA incorporado | `eda19e0ef6a76cc0905808ba0d6c923cf29f1a7d` |
| Imagens e relatório | [Transporte 17578532909](https://github.com/caranguejo-mg/grade-onze/actions/runs/51132472832/job/157910235464) e [ensaio 17578592569](https://github.com/caranguejo-mg/grade-onze/actions/runs/51132472832/job/157911227629) |
| SHA-256 do manifesto | `3915e92820089648d85e4ca39c08eeb46a71b2de40660df2172e3eb57d4c6bc7` |
| API, trabalhador e migração | `ghcr.io/caranguejo-mg/grade-onze-api@sha256:303143de47275437dcc9e314039442264af3e51487dc272706e5c59ddc6fe06e` |
| Web | `ghcr.io/caranguejo-mg/grade-onze-web@sha256:b9d5e24c1894913c5412c76010bb71416bab692bd339ed8a8ec46a929252c58a` |
| Contrato e Alembic | `0.7.0` e `0012_password_reset` |

Os quatro IDs em execução coincidiram com os IDs de configuração do manifesto das imagens atestadas. A verificação usou o ambiente isolado, sem promover produção.

Na main, 73 testes rápidos da API, cinco de frontend, 39 integrações e 21 jornadas distintas passaram. I7 registrou seis consultas sem erro e máximo de 185,8 ms. Dez lojas e três recibos recuperados. Prova pendente invalidada e consumo preservado. O inventário da API registrou seis achados médios, dois baixos e um insignificante. Nenhum alto ou crítico reportado.

O ambiente local preservou o banco e ficou com cinco serviços saudáveis. As 20 verificações HTTP, o isolamento das quatro funções e o hash do contrato coincidiram com as expectativas. SMTP restrito à rede local do projeto, sem envio para fora do laboratório.

## Economia de CI

O registro das evidências no [PR #15](https://github.com/caranguejo-mg/grade-onze/pull/15) por edição da descrição gerou [outra verificação do título](https://github.com/caranguejo-mg/grade-onze/actions/runs/51121123416) após o squash. O [procedimento atualizado](https://github.com/caranguejo-mg/grade-onze/blob/eda19e0ef6a76cc0905808ba0d6c923cf29f1a7d/docs/entrega.md#registrar-a-entrega-sem-repetir-a-validação-de-título) manteve as duas execuções originais do SHA da contribuição, sem novos jobs. Confira o [registro do ensaio](https://github.com/caranguejo-mg/grade-onze/pull/17#issuecomment-7962601174). O título e os outros oito checks permaneceram obrigatórios.

## Continuidade

A [decisão 026](https://github.com/caranguejo-mg/grade-onze/blob/eda19e0ef6a76cc0905808ba0d6c923cf29f1a7d/docs/decisoes.md#adr-026--recuperação-de-acesso) limita o envio à caixa fictícia em desenvolvimento e teste. A [jornada no navegador](https://github.com/caranguejo-mg/grade-onze/blob/eda19e0ef6a76cc0905808ba0d6c923cf29f1a7d/web/e2e/recovery.spec.ts) exige nova entrada após a recuperação. Prosseguir na etapa 02 com autenticação reforçada e gestão de equipe no painel antes de moderar lojas homônimas. As decisões do planejamento seguem na v017 e na v018.
