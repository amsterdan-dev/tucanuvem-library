# Grade Onze · economia no GitHub Actions

22 de dezembro de 2026 · [v018](versoes/v018.md#economia-de-minutos-no-github-actions) · [Histórico](versoes/README.md) · [ADR 021](https://github.com/caranguejo-mg/grade-onze/blob/237a4a94f50a5e80309e0360b3d2f0dea1d3b847/docs/decisoes.md#adr-021--cota-de-execução-e-documentação)

## O que muda

O [PR #11](https://github.com/caranguejo-mg/grade-onze/pull/11) adotou a classificação na etapa 01.6. O [PR #12](https://github.com/caranguejo-mg/grade-onze/pull/12) acrescentou ao README a orientação para a equipe e permitiu verificar o caminho documental no GitHub. O [guia de entrega](https://github.com/caranguejo-mg/grade-onze/blob/237a4a94f50a5e80309e0360b3d2f0dea1d3b847/docs/entrega.md#economia-de-minutos) descreve os critérios e o acompanhamento da franquia.

Um PR com alteração só no README da raiz ou em guias Markdown simples diretamente em `docs/` continua protegido e recebe validação local dos documentos. Os seis jobs pesados ficam dispensados. Qualquer alteração fora da lista, inclusive de workflows, aciona a bateria completa. A bateria aguarda o resultado de Quality. A equipe economiza a execução dos testes caros quando a qualidade falha, com o custo de esperar Quality no fluxo completo.

## Contraprovas

Passaram 14 cenários de Git e 15 verificações do agregador no runner. A simulação local de 450 guias entrou no escopo documental. O acréscimo de código como arquivo 451 voltou ao escopo completo. `./dev docs` recusou um link local inexistente e aceitou a correção em Docker. `./dev quality` passou no clone isolado.

## Evidências após o squash

A main incorporou apenas `README.md` em `e4aa3d5315b5753355b023c7f6f8b917781cd9ee`. O PR exigiu `PR title`, `Quality` e `CI required` aprovados. Unit, Contract, Integration, UI, E2E e Build and smoke foram dispensados. A main repetiu a classificação e a conferência sem publicar imagens. O [último ensaio de imagens](https://github.com/caranguejo-mg/grade-onze/actions/runs/51097865009/job/157789802001) continua associado ao SHA `237a4a94f50a5e80309e0360b3d2f0dea1d3b847` e ao manifesto de SHA-256 `bb192cfacd6b57af28e7f3b63f74a9aa70b656d14ace2f2813a99ed0af65c85e`.

| Escopo | Jobs executados | Tempo acumulado | Artefatos |
| --- | ---: | ---: | ---: |
| [Bateria completa no PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51096694360) | 8 | 646 s | 0 |
| [Só README no PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51099840433) | 2 | 19 s | 0 |
| [Bateria completa na main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51097865009) | 10 | 890 s | 2 |
| [Só README na main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51100084144) | 2 | 16 s | 0 |

A tabela considera apenas o workflow Verificação. Soma a duração de cada job executado entre o início e o término, inclusive jobs paralelos e a entrega reutilizável na main. O título pertence a um workflow separado. Os tempos variam entre execuções. Esta comparação não mede minutos faturados, custos nem o tempo de espera de uma pessoa.

A proteção permaneceu ativa, com nove checks exigidos. Um único mantenedor elegível e zero aprovações independentes. A prova em equipe de T8 segue pendente. Sem alteração de orçamento ou implantação em produção.

## Continuidade

A ordem da v017 permanece em vigor. A automação incorpora a v018 e a etapa 02 segue em andamento. O próximo fluxo de produto é o convite da titular de uma loja fictícia. A Tucanuvem e o acervo ficaram fora das alterações.
