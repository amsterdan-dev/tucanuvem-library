# Grade Onze · 01.6 · v019

[Plano v019](versoes/v019.md#otimização-da-execução-e-da-validação) · [Histórico](versoes/README.md) · [Tempo nas primeiras sete horas](grade-onze-gargalos-primeiras-7h.md) · [Regra de entrega](https://github.com/caranguejo-mg/grade-onze/blob/15c9b0f58e11023380e7423430216eef563b51bc/docs/entrega.md#paralelismo-e-duração)

A verificação do PR e da main somou **7 min 22 s** com a nova divisão, ante 11 min 49 s no PR imediatamente anterior. O ganho observado foi de **37,7% no tempo dessas verificações** e **5,2% na soma dos segundos de runner**. As alterações diferem em tamanho e conteúdo. A amostra é insuficiente para estimar uma redução no tempo total de desenvolvimento. Os resultados não autorizam a dispensa de testes.

## Código

[PR #18](https://github.com/caranguejo-mg/grade-onze/pull/18) · [Registro técnico](https://github.com/caranguejo-mg/grade-onze/pull/18#issuecomment-7963105967) · [ADR 027](https://github.com/caranguejo-mg/grade-onze/blob/15d5834cc2ce3e6dcb6b19cda7a2683fc3e22808/docs/decisoes.md#adr-027--paralelismo-e-medição-da-ci)

## Evidências após o squash

[CI do PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51136579213) com os nove checks obrigatórios e [CI da main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51137244297) concluídas. Revisão técnica em modo individual com um único mantenedor habilitado e zero aprovações independentes. A solicitação a outro responsável de T8 depende de uma equipe elegível. Nenhuma conversa pendente no squash.

| Item | Resultado |
| --- | --- |
| SHA incorporado | `15d5834cc2ce3e6dcb6b19cda7a2683fc3e22808` |
| Imagens e relatório | [Transporte 17582095347](https://github.com/caranguejo-mg/grade-onze/actions/runs/51137244297/job/157925626684) e [ensaio 17581845185](https://github.com/caranguejo-mg/grade-onze/actions/runs/51137244297/job/157926341138) |
| SHA-256 do manifesto | `02bc416e2c3bcab6f9d1dfaf3d414b6efe9d8584260f15827c23a2e0cb721d47` |
| API, trabalhador e migração | `ghcr.io/caranguejo-mg/grade-onze-api@sha256:dd5345e83ab3083ec28cddf1b46ef399731692127865e7212a116e1de8df6abe` |
| Web | `ghcr.io/caranguejo-mg/grade-onze-web@sha256:1e62d412c2d7c5115f3b9b807365e76e42242b3ff7a227909662717562e495b3` |
| Contrato e Alembic | `0.7.0` e `0012_password_reset` |

Os quatro IDs em execução coincidiram com os IDs de configuração do manifesto das imagens atestadas. A verificação usou o ambiente isolado, sem promover produção.

## Medição desta entrega

| Escopo completo | Duração do primeiro início ao último término | Soma de segundos de runner |
| --- | ---: | ---: |
| [PR #17](https://github.com/caranguejo-mg/grade-onze/actions/runs/51131292399) | 275 s | 656 s |
| [Main após #17](https://github.com/caranguejo-mg/grade-onze/actions/runs/51132472832) | 434 s | 858 s |
| PR #18 | 128 s | 588 s |
| Main após #18 | 314 s | 848 s |

As duas verificações passaram de 709 s para 442 s, uma variação de -37,7%. O tempo somado dos runners passou de 1514 s para 1436 s, uma variação de -5,2%. Medição pelo `scripts/ci-timing.jq`. Exclui o workflow de título, a fila inicial, o desenvolvimento e a espera entre execuções. Esta comparação isolada não prevê a duração do projeto nem o custo faturado.

O fluxo local de qualidade passou. Na main, 73 testes rápidos de API, seis de frontend, 39 integrações, sete visuais e 14 jornadas funcionais passaram. Os dois grupos cobrem a lista integral do navegador sem sobreposição. A prova de contrato é independente. No PR os sete jobs começaram com intervalo de um segundo entre o primeiro e o último. O ensaio preservou o isolamento e a revisão 0012.

O relatório da API apontou seis achados médios, dois baixos e um insignificante. Nenhum alto ou crítico registrado. Não houve promoção para produção.

## Documentação

[PR #19](https://github.com/caranguejo-mg/grade-onze/pull/19) · [Registro técnico](https://github.com/caranguejo-mg/grade-onze/pull/19#issuecomment-7963197679)

### Evidências do escopo documental

A [CI do PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51138773698) e a [CI da main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51138985589) passaram. SHA integrado `15c9b0f58e11023380e7423430216eef563b51bc`. Nas duas execuções, Scope, Quality e CI required tiveram sucesso. PR title passou no PR. Houve exatamente seis dispensas de código, Unit, Contract, Integration, UI, E2E e Build and smoke. Nenhum artefato de entrega e nenhum job de publicação ou verificação de imagens executado. O PR registrou 28 s de duração e 22 s de runners. A main registrou 22 s e 16 s, respectivamente.

Permanece o conjunto verificado de [`15d5834`](https://github.com/caranguejo-mg/grade-onze/actions/runs/51137244297/job/157926341138) e o manifesto de SHA-256 `02bc416e2c3bcab6f9d1dfaf3d414b6efe9d8584260f15827c23a2e0cb721d47`. O ambiente de desenvolvimento manteve os cinco serviços saudáveis e o mesmo contrato. Revisão técnica no modo individual, sem aprovação independente e sem conversas pendentes. A prova de T8 com outra pessoa continua condicionada à equipe elegível.

## Continuidade

A 01.6 continua valendo para as próximas alterações. A entrega 02 permanece em andamento. A autenticação reforçada e a administração da equipe no painel precedem a moderação de homônimas e a compra fictícia persistida. A ordem, o aceite do software antes do livro e as autorizações para operação real permanecem em vigor. Quando o Docker local estiver sob carga, escalonar as suítes pesadas e manter ambientes isolados. A próxima medição deve comparar jornadas de porte semelhante e registrar também falhas, consumo, cobertura e retrabalho.
