# Grade Onze · etapa 02 · convites de equipe

22 de dezembro de 2026 · [v017](versoes/v017.md) · [v018](versoes/v018.md#economia-de-minutos-no-github-actions) · [PR #15](https://github.com/caranguejo-mg/grade-onze/pull/15) · [Roteiro local](https://github.com/caranguejo-mg/grade-onze/blob/8a09d76422b934a65304e69b6c918dc298412d4b/docs/ativacao.md#convite-de-equipe)

## Entrega

02 · Duas lojas. A União do Vale, com titular ativa, recebe uma integrante para consulta. A emissão e a revogação passam pela análise local. O formulário de primeiro acesso distingue os convites de titular e equipe. A entrada ocorre separadamente.

## Critérios

O convite da equipe nasce após a ativação da titular e depende do protocolo, host e revisão do vínculo. Isolar destinatários, finalidades e lojas. Rejeitar códigos vencidos, substituídos, revogados ou consumidos. Fechar os convites pendentes em suspensão ou mudança da titularidade. Dois aceites concorrentes devem gerar um único vínculo de leitura. Nunca conceder edição, substituir uma conta nem criar sessão no aceite.

## Pré-requisitos

Base `fe52e9c` do [PR #14](https://github.com/caranguejo-mg/grade-onze/pull/14) com [imagens e revisão 0009 verificadas](https://github.com/caranguejo-mg/grade-onze/actions/runs/51111452920/job/157837354084). Fluxo completo da 01.6 com a política v018. A revisão em equipe de T8 segue pendente.

## Resultados

Codex, 22/12/2026, clone limpo no Docker. O primeiro teste falhou por ausência do caso de uso de convites. `./dev test api` passou com 59 testes rápidos e `./dev restore-test` com 37 integrações. Duas execuções de recuperação conferiram oito lojas e três recibos. A segunda incluiu a troca de titular e a devolução do vínculo original. Seis consultas I7 sem erro, máximo de 203,8 ms. O aceite da equipe sobreviveu à recuperação e os convites pendentes foram invalidados.

Com `./dev team-invite` verificamos a entrega no Mailpit, a revogação e a repetição sem efeito. `./dev contract-check` reproduziu o cliente. `./dev quality` conferiu os limites de importação, os linters, as contraprovas e a documentação. A tolerância da comparação de imagens deixou passar a mudança do link de entrada. Corrigimos a referência e acrescentamos a conferência do texto exato. `./dev ui-check` exercitou 19 jornadas em Chromium, inclusive a mudança de finalidade por teclado, o foco, o axe, a entrada privada e a recusa de reutilização. O Impeccable avaliou oito variações sem bloqueio, com o aviso já documentado sobre a costura da camisa.

## Documentos

ADR 024, diário, README, guias do ambiente e de ativação, inventário de interface, operações da loja, migração 0010, OpenAPI 0.6.0 e referências visuais em 1360, 390 e 320 px.

## Riscos e retorno

Somente dados fictícios. O papel técnico da análise local não representa a administradora. Ainda faltam administração individual, confirmação de operações sensíveis, recuperação de conta e autenticação reforçada. Em retorno, suspender emissão e bloquear o aceite da equipe. Manter a migração, as revogações e os vínculos aceitos. Nenhuma autorização de produção.

## Evidências após o squash

[CI do PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51118023184) com os nove checks obrigatórios e [CI da main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51119126942) concluídas. Revisão técnica em modo individual com um único mantenedor habilitado e zero aprovações independentes. A solicitação a outro responsável de T8 depende de uma equipe elegível. Nenhuma conversa pendente no squash.

| Item | Resultado |
| --- | --- |
| SHA incorporado | `8a09d76422b934a65304e69b6c918dc298412d4b` |
| Imagens e relatório | [Transporte 17573091944](https://github.com/caranguejo-mg/grade-onze/actions/runs/51119126942/job/157863367940) e [ensaio 17572143351](https://github.com/caranguejo-mg/grade-onze/actions/runs/51119126942/job/157864344473) |
| SHA-256 do manifesto | `6fec9e792f4d0eb860227c20150bd2f0e4b4570f200b9ed6c78b0f963bfaa724` |
| API, trabalhador e migração | `ghcr.io/caranguejo-mg/grade-onze-api@sha256:b11d0edef22661c5a04b006fca08e49d8c536e2b9860d01dc43899aae40b3dda` |
| Web | `ghcr.io/caranguejo-mg/grade-onze-web@sha256:b233cc1043461999c717b3f7760e6c32b65f978734fce735c07f636111e7338c` |
| Contrato e Alembic | `0.6.0` e `0010_team` |

Os quatro IDs em execução coincidiram com os IDs de configuração do manifesto das imagens atestadas. A verificação usou o ambiente isolado, sem promover produção.

A [integração na main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51119126942/job/157861459498) concluiu 37 testes. As seis consultas de I7 passaram com máximo de 186,9 ms. A recuperação conferiu oito lojas e três recibos, invalidou o convite de equipe pendente e manteve a conta aceita com permissão de consulta. A CI também concluiu 59 testes rápidos da API, cinco do frontend e 19 jornadas de navegador, contadas uma vez. A varredura da web ficou sem achados. A imagem da API mantém seis achados médios, dois baixos e um desprezível.

O ambiente local preservou o contêiner do banco. Os cinco serviços estão saudáveis em `0010_team` e as 18 consultas HTTP passaram. Entre os quatro papéis da aplicação, somente `grade_app` pode usar as funções de aceite. Somente `grade_review` recebeu emissão e revogação no laboratório. Nenhum dos quatro lê diretamente a tabela de convites de equipe. Nenhum dado real ou publicação em produção.

## Interface

A [entrada no painel](https://github.com/caranguejo-mg/grade-onze/blob/8a09d76422b934a65304e69b6c918dc298412d4b/web/e2e/visual.spec.ts-snapshots/entrar-linux.png) serve para os dois tipos de convite. No [formulário de primeiro acesso](https://github.com/caranguejo-mg/grade-onze/blob/8a09d76422b934a65304e69b6c918dc298412d4b/web/e2e/visual.spec.ts-snapshots/convite-linux.png) os controles de seleção distinguem o papel da titular do [ingresso da equipe em 320 px](https://github.com/caranguejo-mg/grade-onze/blob/8a09d76422b934a65304e69b6c918dc298412d4b/web/e2e/visual.spec.ts-snapshots/equipe-320-linux.png). A seleção por teclado limpa os campos. O [ADR 024](https://github.com/caranguejo-mg/grade-onze/blob/8a09d76422b934a65304e69b6c918dc298412d4b/docs/decisoes.md#adr-024--convites-de-equipe-para-consulta) registra a separação dos códigos e os limites da simulação.

## Continuidade

A emissão e a revogação são operações do simulador local. Os próximos critérios da etapa 02 envolvem administração da equipe, recuperação da conta e autenticação reforçada antes da moderação de lojas homônimas. A compra fictícia deve ser comprovada antes da ampliação do catálogo. A ordem aprovada continua em vigor, com a economia de CI/CD da v018.
