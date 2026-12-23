# Grade Onze · etapa 01.6

22 de dezembro de 2026 · [v017](versoes/v017.md) · [PR #4](https://github.com/caranguejo-mg/grade-onze/pull/4) · [Procedimento](https://github.com/caranguejo-mg/grade-onze/blob/b3b4368926ba6ac475bd314476a2df80df3776d2/docs/entrega.md)

## Entrega

01.6 · Fundação · Continuidade dos PRs #2 e #3. Preparar cada mudança com critérios, pré-requisitos, resultados e documentos identificáveis.

## Critérios

I1, T8 e I5. O modelo não distinguia as cinco informações e a entrega anterior precisou de duas retomadas após o GHCR retornar `unknown blob`. Exigir identificação, limitar o reenvio ao mesmo destino e rejeitar combinações de imagens antes da migração.

## Pré-requisitos

[Ensaio anterior de 68aef82](https://github.com/caranguejo-mg/grade-onze/actions/runs/51057962660) aprovado. Nove checks de aplicação 15368, zero bypass e squash. Apenas um mantenedor habilitado em 22/12/2026. Não há revisor independente para T8. Conferir a solicitação ao retirar o rascunho.

## Resultados

Codex, 22/12/2026. `./dev quality` em clone limpo, `sh scripts/quality.sh` e `git diff --cached --check` passaram. Os testes de entrega falharam inicialmente pela ausência do verificador e das seções. O registro simulado confirmou sucesso na terceira tentativa, interrupção após três falhas e recusa imediata por falta de acesso. Foram recusadas web, API, trabalhador e identidade de manifesto divergentes. A comparação dos dois conjuntos consta abaixo.

## Documentos

A checagem de documentos reproduziu a colisão dos IDs 008 e 009 em ba347ff. A correção em `4a8bd65` e o novo teste passaram em clone limpo. Registros de decisão 010 e 014, modelo de PR, `docs/plano.md` e `docs/entrega.md`, incluindo o procedimento de recuperação e as condições da revisão especializada.

## Riscos e retorno

Nenhuma mudança de esquema, contrato ou interface. Se houver divergência, preservar a versão em serviço e reabrir a correção pelo fluxo protegido. A prova é isolada e não promove produção.

## Evidências após o squash

[CI do PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51062132955) com os nove checks obrigatórios e [CI da main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51062750472) concluídas. Revisão técnica em modo individual com um único mantenedor habilitado e zero aprovações independentes. A solicitação a outro responsável de T8 depende de uma equipe elegível. Nenhuma conversa pendente no squash.

| Item | Resultado |
| --- | --- |
| SHA incorporado | `b3b4368926ba6ac475bd314476a2df80df3776d2` |
| Imagens e relatório | [Transporte 17547419321](https://github.com/caranguejo-mg/grade-onze/actions/runs/51062750472/job/157665078528) e [ensaio 17548878225](https://github.com/caranguejo-mg/grade-onze/actions/runs/51062750472/job/157665771503) |
| SHA-256 do manifesto | `42a2360b8927a9d64b85eb913653576a012e964e11f164128fc3c7244a494799` |
| API, trabalhador e migração | `ghcr.io/caranguejo-mg/grade-onze-api@sha256:fe9ccbc164b9e9ed47ec372fedfb62f043df926d3e0abca785ef077317e60ce2` |
| Web | `ghcr.io/caranguejo-mg/grade-onze-web@sha256:a129b87085ecc8e840f1b9c29b94e8a514fae80ae00de0bfe9c5d6279bdde9ac` |
| Contrato e Alembic | `0.1.0` e `0001_platform` |

Os quatro IDs em execução coincidiram com os IDs de configuração do manifesto das imagens atestadas. A verificação usou o ambiente isolado, sem promover produção.

**I5 com duas versões reais.** Em 22/12/2026, a prova local com os dois manifestos baixados e seus digests conferidos recusou a web de `b3b4368` com a API de `68aef82`. Rejeitou também a troca isolada da API, do trabalhador e da identidade do manifesto antes de qualquer migração. Os dois conjuntos íntegros passaram. O cenário positivo do novo conjunto foi confirmado no runner de ensaio.

A varredura da API manteve seis achados médios, dois baixos e um desprezível. Nenhum alto ou crítico. A web ficou sem achados. O PR foi retirado do rascunho e a lista de revisores solicitados permaneceu vazia. Só o próprio autor tinha acesso de escrita.
