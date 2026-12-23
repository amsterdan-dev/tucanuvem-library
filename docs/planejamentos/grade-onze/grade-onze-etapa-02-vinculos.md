# Grade Onze · etapa 02 · sessão e vínculos

22 de dezembro de 2026 · [v017](versoes/v017.md) · [PR #7](https://github.com/caranguejo-mg/grade-onze/pull/7) · [Sessão por loja](https://github.com/caranguejo-mg/grade-onze/blob/0c94f8ea275d703eb9ed606f7fdc286b4cc7040a/docs/lojas.md)

## Entrega

02 · Duas lojas. Ler a sessão no host certo, distinguir quem pode editar o perfil e encerrar uma sessão de leitura. Proteger a troca de função e a autorização de uma exportação já na fila.

## Critérios

B3, B4, isolamento de acesso, contrato, revisão visual e fluxo 01.6. A mesma pessoa é editora na Aurora e leitora na Maré. O navegador deve consultar apenas os dados de que precisa. Uma mudança de função revoga as sessões. Devolver a função não autoriza uma exportação da revisão anterior.

## Pré-requisitos

[PR #6](https://github.com/caranguejo-mg/grade-onze/pull/6) integrado em `6b89c82`. [Ensaio do conjunto](https://github.com/caranguejo-mg/grade-onze/actions/runs/51070395270) concluído na primeira tentativa. I7 verificado na primeira alteração estrutural e repetido no ensaio de restauração.

## Resultados

Codex, 22/12/2026. Em clone limpo, quatro testes falharam antes da leitura de sessão e do controle da revisão. A exportação antiga passou a ser recusada mesmo com a permissão restabelecida. A jornada de navegação também reproduziu o retorno incorreto à tela de entrada para uma leitora autenticada.

`./dev contract` gerou o cliente Orval do contrato 0.2.0. `./dev unit` passou com 29 testes rápidos da API e cinco do frontend. Vite+, Ruff e mypy passaram. A consulta privada retorna apenas papel, host e CSRF. O painel exige a mesma sessão ao abrir a edição.

`./dev restore-test` passou com 23 testes de integração, incluindo disputa entre login e revogação e recuperação com WAL. No I7, seis consultas à versão anterior sem erro e máximo de 218,8 ms. `./dev ui-check` passou com oito jornadas, inclusive a troca de host e o retorno tardio da edição após saída e nova entrada. A leitora conseguiu encerrar a sessão, sem consultar a edição.

## Documentos

README, inventário visual, ADR 017, `docs/lojas.md`, `docs/tarefas.md` e diário da execução. Referência de Maré a 320 px revisada no Chromium. O Impeccable manteve apenas o aviso conhecido de listras na folha de estilos compartilhada.

## Riscos e retorno

`0004_membership` mantém os vínculos atuais, retém exportações incompletas sem revisão comprovada e exige nova entrada quando o acesso muda. Para voltar, retirar web e API juntas, manter as revogações no banco e conter mudanças de acesso e exportações. A mudança de host usa o endereço de destino e uma sessão própria. Cadastro, convites, recuperação e acesso privilegiado permanecem na entrega 02. Sem dados reais ou publicação em produção.

## Evidências após o squash

[CI do PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51074496257) com os nove checks obrigatórios e [CI da main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51075080398) concluídas. Revisão técnica em modo individual com um único mantenedor habilitado e zero aprovações independentes. A solicitação a outro responsável de T8 depende de uma equipe elegível. Nenhuma conversa pendente no squash.

| Item | Resultado |
| --- | --- |
| SHA incorporado | `0c94f8ea275d703eb9ed606f7fdc286b4cc7040a` |
| Imagens e relatório | [Transporte 17554960419](https://github.com/caranguejo-mg/grade-onze/actions/runs/51075080398/job/157707522997) e [ensaio 17554203575](https://github.com/caranguejo-mg/grade-onze/actions/runs/51075080398/job/157708333086) |
| SHA-256 do manifesto | `d10fcb90ad2759a169a3c65c1c49f15e2b7435191dbfc110270f9206090781e7` |
| API, trabalhador e migração | `ghcr.io/caranguejo-mg/grade-onze-api@sha256:26aa6de9785a7e1cb13cd12fbbf84988eeceeffb83e2af936df3044fc8929cef` |
| Web | `ghcr.io/caranguejo-mg/grade-onze-web@sha256:6fc9c63bca4fe66890d7ff6d8d820177e33866d9c58931a8fe3629c00b867461` |
| Contrato e Alembic | `0.2.0` e `0004_membership` |

Os quatro IDs em execução coincidiram com os IDs de configuração do manifesto das imagens atestadas. A verificação usou o ambiente isolado, sem promover produção.

Em 22/12/2026, a [integração da main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51075080398/job/157705302484) passou com 23 testes, cópia e WAL. No I7, a versão anterior respondeu às seis consultas sem erro, máximo de 187,0 ms. A entrega concluiu na primeira tentativa. A varredura da API manteve seis achados médios, dois baixos e um desprezível. Nenhum alto ou crítico. A web ficou sem achados.

O banco local manteve sua instância e foi atualizado antes da API. Os quatro serviços estão saudáveis. Vitrine e painel responderam 200. Consultar configurações e sessão sem autenticação retornou 401 nos dois subdomínios. A solicitação de revisão independente ficou vazia. Somente o autor possuía escrita. [Painel de leitura a 320 px](https://github.com/caranguejo-mg/grade-onze/blob/0c94f8ea275d703eb9ed606f7fdc286b4cc7040a/web/e2e/visual.spec.ts-snapshots/leitura-linux.png).

## Continuidade

A etapa 02 segue em andamento. A troca entre os subdomínios foi conferida pelo navegador. A administração da equipe, as credenciais privilegiadas e a moderação de lojas homônimas ainda serão comprovadas. A compra fictícia chegará ao banco antes da ampliação do catálogo. A v017 permanece inalterada.
