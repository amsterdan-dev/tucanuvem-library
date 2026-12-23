# Grade Onze · etapa 02 · papéis da equipe

22 de dezembro de 2026 · [v017](versoes/v017.md) · [v018](versoes/v018.md#economia-de-minutos-no-github-actions) · [PR #16](https://github.com/caranguejo-mg/grade-onze/pull/16) · [Roteiro local](https://github.com/caranguejo-mg/grade-onze/blob/cd9b6e3ac14648a1d2d3d6efb908d33187232061/docs/equipe.md)

## Entrega

02 · Duas lojas. Administração de papéis pelo simulador local. Alterar a permissão de edição do nome, voltar à leitura, transferir a titularidade, remover o acesso e consultar o recibo da decisão.

## Critérios

Confirmar a operação, o endereço completo e a pessoa. Conferir protocolo, titular e revisões sob bloqueio. Uma única decisão vence uma disputa pela mesma revisão. A transferência encerra as sessões das duas pessoas, invalida os convites pendentes e deixa ambas em consulta. Uma autorização anterior à suspensão ou à troca de titularidade continua inválida quando a loja reabre ou a titular original retorna. A conta removida não entra e não recupera o acesso com outro convite. Manter a referência da decisão por loja e impedir gravações diretas.

## Pré-requisitos

Base `8a09d76` do [PR #15](https://github.com/caranguejo-mg/grade-onze/pull/15), [imagens e revisão 0010 verificadas](https://github.com/caranguejo-mg/grade-onze/actions/runs/51119126942/job/157864344473). 01.6 e v018 em escopo completo. A revisão em equipe de T8 segue pendente.

## Resultados

Codex, 22/12/2026, clone limpo em Docker. Inicialmente faltava a política de domínio. A primeira contraprova entre lojas foi recusada na confirmação antes de chegar ao banco. Corrigimos os dados da confirmação para testar também a recusa pelo PostgreSQL. `./dev quality`, `./dev docs` e `./dev test api` passaram com 68 testes rápidos. `./dev restore-test` concluiu 38 integrações. Seis consultas I7 sem erro, máximo de 195,8 ms, nove lojas, sete decisões de equipe e três recibos de edição recuperados.

Em uma loja fictícia separada, `./dev team` recusou o endereço trocado e conferiu as quatro operações e a leitura do recibo da remoção. A autoridade para o laboratório está no papel técnico de análise. Nenhuma operação administrativa foi liberada por HTTP. Contrato 0.6.0 e telas preservados.

## Documentos

ADR 025, roteiro de equipe, diário, README, documentação da loja, ambiente e ativação. Migração 0011. No PR anterior a edição da descrição após a integração voltou a executar os dois jobs do título. Seguir o guia de entrega para anexar as evidências a este PR e conferir a quantidade de execuções antes e depois, sem dispensar nenhum check.

## Riscos e retorno

Dados fictícios. A decisão simulada não comprova identidade individual nem consentimento real das partes. A administração pelo painel depende de autenticação reforçada e autorização própria. Em retorno, interromper o simulador. Preservar o histórico, as contas inativas e as sessões revogadas. Não reverter a migração com perda de vínculos. Sem implantação em produção.

## Evidências após o squash

[CI do PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51123647454) com os nove checks obrigatórios e [CI da main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51124827095) concluídas. Revisão técnica em modo individual com um único mantenedor habilitado e zero aprovações independentes. A solicitação a outro responsável de T8 depende de uma equipe elegível. Nenhuma conversa pendente no squash.

| Item | Resultado |
| --- | --- |
| SHA incorporado | `cd9b6e3ac14648a1d2d3d6efb908d33187232061` |
| Imagens e relatório | [Transporte 17575831109](https://github.com/caranguejo-mg/grade-onze/actions/runs/51124827095/job/157883128229) e [ensaio 17574463333](https://github.com/caranguejo-mg/grade-onze/actions/runs/51124827095/job/157883753112) |
| SHA-256 do manifesto | `1ce33ef23c66696e5c595f970db5538c87b17b5bd565bf361867e2aa66b2c615` |
| API, trabalhador e migração | `ghcr.io/caranguejo-mg/grade-onze-api@sha256:0f7ba411ee15e110ca6e242796831a2db52565eeb02ccda7cd543b21c7822838` |
| Web | `ghcr.io/caranguejo-mg/grade-onze-web@sha256:011de3a09db3231ab295ac983685cc967baee146be885435fda1e0472941e76b` |
| Contrato e Alembic | `0.6.0` e `0011_team_access` |

Os quatro IDs em execução coincidiram com os IDs de configuração do manifesto das imagens atestadas. A verificação usou o ambiente isolado, sem promover produção.

Na [integração da main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51124827095/job/157881268149), 38 testes passaram. As seis leituras I7 terminaram sem erro, com máximo de 187,6 ms. A cópia restaurada preservou nove lojas, sete decisões da equipe e três recibos de edição. A titularidade foi mantida e a pessoa removida continuou inativa. Também passaram 68 testes rápidos da API, cinco de frontend e 19 jornadas de navegador, contadas uma vez. Nenhum achado na imagem web. Permanecem seis achados médios, dois baixos e um desprezível na API.

Localmente, os cinco serviços ficaram saudáveis com o banco anterior e a revisão `0011_team_access`. As 18 consultas HTTP passaram. A conferência dos quatro papéis de execução confirmou que só `grade_review` executa as três funções do simulador e nenhum deles pode consultar ou inserir diretamente no histórico da equipe. Os dados são fictícios, sem alteração em produção.

## Economia de CI

O registro das evidências no [PR anterior](https://github.com/caranguejo-mg/grade-onze/pull/15) por edição da descrição gerou [outra verificação do título](https://github.com/caranguejo-mg/grade-onze/actions/runs/51121123416) após o squash. O [procedimento atualizado](https://github.com/caranguejo-mg/grade-onze/blob/cd9b6e3ac14648a1d2d3d6efb908d33187232061/docs/entrega.md#registrar-a-entrega-sem-repetir-a-validação-de-título) manteve as duas execuções originais do SHA da contribuição, sem novos jobs. Confira o [registro do ensaio](https://github.com/caranguejo-mg/grade-onze/pull/16#issuecomment-7961344086). O título e os outros oito checks permaneceram obrigatórios.

## Continuidade

A [decisão 025](https://github.com/caranguejo-mg/grade-onze/blob/cd9b6e3ac14648a1d2d3d6efb908d33187232061/docs/decisoes.md#adr-025--papéis-e-transferência-da-loja) separa a titularidade da permissão de edição. O operador técnico do laboratório consegue ensaiar as quatro ações. A administração pela titular no painel requer autorização individual e autenticação reforçada. Prosseguir na etapa 02 com recuperação de acesso, proteção das operações e administração pela interface, antes da moderação entre lojas homônimas. As decisões do planejamento seguem na v017 e na v018.
