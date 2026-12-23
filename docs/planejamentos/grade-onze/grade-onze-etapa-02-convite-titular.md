# Grade Onze · etapa 02 · convite da titular

22 de dezembro de 2026 · [v017](versoes/v017.md) · [v018](versoes/v018.md#economia-de-minutos-no-github-actions) · [PR #13](https://github.com/caranguejo-mg/grade-onze/pull/13) · [Roteiro local](https://github.com/caranguejo-mg/grade-onze/blob/b08801d0a961f193679f37f10339bd04c48d1aeb/docs/ativacao.md#convite-da-titular)

## Entrega

02 · Duas lojas. Emitir, substituir e revogar o convite da titular fictícia depois da aprovação. A conta permanece inativa e sem permissão de edição. A etapa seguinte trata do aceite e das credenciais.

## Critérios

Somente o operador local pode iniciar a emissão. O protocolo aprovado e o endereço completo precisam identificar a mesma loja e o mesmo vínculo. A emissão usa o contato confirmado. Uma corrida entre dois envios deve produzir um único convite pendente. Revogação, troca de identidade, suspensão e recuperação devem invalidar a prova. Falha SMTP compensada pela identificação do envio, sem afetar uma emissão posterior.

## Pré-requisitos

[PR #10](https://github.com/caranguejo-mg/grade-onze/pull/10) comprovou a análise. [PR #11](https://github.com/caranguejo-mg/grade-onze/pull/11) entregou as [imagens ensaiadas](https://github.com/caranguejo-mg/grade-onze/actions/runs/51097865009/job/157789802001) de `237a4a9`. Base `e4aa3d5` do [PR #12](https://github.com/caranguejo-mg/grade-onze/pull/12), com as seis dispensas corretas, título verificado e main sem artefatos. Este PR exige escopo completo da 01.6. A revisão em equipe de T8 segue pendente.

## Resultados

Codex, 22/12/2026, clone limpo e Docker. Faltava o caso de uso no primeiro teste. Em seguida, três testes de banco falharam sem a migração. `./dev test api` passou com 52 testes rápidos e `./dev restore-test` com 35 integrações e seis leituras de I7 sem falha, máximo de 191,9 ms. A restauração isolada recuperou seis lojas e três recibos e invalidou convite, códigos e sessões. Ruff e mypy conferiram os arquivos Python.

Um primeiro ensaio da caixa encontrou uma faixa de rede local ocupada. Em uma faixa livre, `./dev migrate`, `./dev review` e `./dev invite` aprovaram a União do Vale, enviaram um convite ao Mailpit e o revogaram. Conferidos o destinatário fictício, o host e um código sem URL. O PostgreSQL registrou a revogação com prova removida e vínculo ainda inativo, sem permissão de edição. Nenhum envio externo.

## Documentos

ADR 022, diário de execução e roteiros de ativação e desenvolvimento. Migração 0008. Contrato HTTP 0.4.0 preservado.

## Riscos e retorno

A simulação usa um papel técnico local. O aceite, a criação das credenciais, a autenticação reforçada e a identidade individual do operador não fazem parte deste passo. Em caso de incerteza, interromper a emissão, revogar os convites pendentes e conservar a migração e o histórico. A composição de produção não inclui o comando de análise ou envio.

## Evidências após o squash

[CI do PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51102999920) com os nove checks obrigatórios e [CI da main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51104007471) concluídas. Revisão técnica em modo individual com um único mantenedor habilitado e zero aprovações independentes. A solicitação a outro responsável de T8 depende de uma equipe elegível. Nenhuma conversa pendente no squash.

| Item | Resultado |
| --- | --- |
| SHA incorporado | `b08801d0a961f193679f37f10339bd04c48d1aeb` |
| Imagens e relatório | [Transporte 17566871293](https://github.com/caranguejo-mg/grade-onze/actions/runs/51104007471/job/157810295484) e [ensaio 17565673664](https://github.com/caranguejo-mg/grade-onze/actions/runs/51104007471/job/157811054613) |
| SHA-256 do manifesto | `f007340b5bfe5baa860f97b355cec056a0aff20c5ece2ab5e8ad7694bac2f80a` |
| API, trabalhador e migração | `ghcr.io/caranguejo-mg/grade-onze-api@sha256:3b96b3af279e1376cd87e6ebe736437644cf6948c99e9a590b34d0573608aae0` |
| Web | `ghcr.io/caranguejo-mg/grade-onze-web@sha256:b2c6eff989a2388c1b14cad95abbeb894688dc49ca0485a2b8578b37eef47d9a` |
| Contrato e Alembic | `0.4.0` e `0008_owner_invites` |

Os quatro IDs em execução coincidiram com os IDs de configuração do manifesto das imagens atestadas. A verificação usou o ambiente isolado, sem promover produção.

No [teste de integração da main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51104007471/job/157807926236) passaram 35 testes. I7 conferiu seis leituras sem erro e máximo de 185,1 ms. A recuperação confirmou seis lojas e três recibos, com invalidação dos convites, códigos e sessões. Passaram ainda 52 testes rápidos da API, cinco do frontend e 16 jornadas de navegador, contadas uma única vez. `./dev quality` passou no clone isolado. A web ficou sem achados na varredura e a API manteve seis médios, dois baixos e um desprezível.

O ambiente de desenvolvimento preservou o banco em uso, agora em `0008_owner_invites`, com cinco serviços saudáveis e 16 leituras HTTP conferidas. Entre os quatro papéis operacionais, só `grade_review` recebeu a execução das funções de convite, sem acesso de leitura direta à tabela. O teste de envio usou apenas a caixa temporária da simulação. A conta continua inativa até o aceite. Nenhuma operação de produção.

## Continuidade

A aprovação da loja, a emissão do convite e a aceitação pela pessoa convidada são operações distintas. O painel permanece fechado até o aceite e o cadastro de credenciais. O próximo fluxo deve recusar prova vencida ou revogada, código já consumido, mudança de vínculo e tentativa em outra loja. Provar que duas aceitações simultâneas produzem um só vínculo ativo e que a credencial nunca transita na URL, no HTML de prévia ou nos registros de teste. Manter os critérios de autenticação reforçada para os papéis privilegiados, a sequência de moderação de homônimas e a compra fictícia antes de ampliar o catálogo.

Sem alteração nas premissas do planejamento. A ordem aprovada continua em vigor e a política de economia da v018 foi aplicada.
