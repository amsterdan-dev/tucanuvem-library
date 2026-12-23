# Grade Onze · onde foram as primeiras sete horas

22/12/2026 · de 08:03:55 a 15:03:55 (UTC−3) · [primeiro commit](https://github.com/caranguejo-mg/grade-onze/commit/60eb9d390354287febd48b1da8a07427e564efbe) · [execução até o PR #16](https://github.com/caranguejo-mg/grade-onze/blob/cd9b6e3ac14648a1d2d3d6efb908d33187232061/docs/plano.md) · [plano v018](versoes/v018.md#economia-de-minutos-no-github-actions)

**O maior custo recorrente é concluir uma entrega pequena de cada vez.** Entre os PRs #13 e #16, a entrada da equipe e as permissões passaram por quatro ciclos completos. Foram 1 h 55 min 21 s desde a última validação de #12. Nesse intervalo houve 43 min 43 s de verificação de código no GitHub e cerca de 39 min com comandos locais registrados fora do Actions. A verificação remota consumiu em média 10 min 56 s por PR nesse trecho.

A etapa 01 encerrou a verificação em **1 h 56 min 23 s**. No período seguinte entraram dez PRs de produto da etapa 02 e dois da economia de CI. A recuperação de acesso estava em teste local no corte. Nenhuma estimativa de percentual do produto decorre da contagem de etapas.

## Distribuição sem somar atividades simultâneas no repositório principal

| Atividade observada | Tempo | Parcela |
| --- | ---: | ---: |
| Verificação em PRs | 00:45:46 | 10,9% |
| Verificação e entrega isolada na main | 01:19:48 | 19,0% |
| Outros workflows fora das duas linhas anteriores | 00:03:43 | 0,9% |
| Comandos locais com registros disponíveis, fora do Actions | ≈ 01:47:28 | 25,6% |
| Tempo restante sem atribuição exclusiva | ≈ 03:03:15 | 43,6% |
| **Total** | **07:00:00** | **100%** |

As tarefas do GitHub ocuparam 2 h 09 min 17 s do relógio. Durante uma parte desse tempo também houve trabalho local. O período restante contém escrita e revisão de código, desenho da interface, investigação de falhas, preparação do ambiente, documentação e intervalos sem telemetria. Não há medição individual dessas atividades. No começo, 1 h 16 min 04 s decorreram entre a base vazia e a primeira verificação do GitHub neste repositório.

## Cada intervalo termina com a conferência da main ou com o corte

| Entrega | Fim local | Intervalo | Verificação | Outros Actions | Local estimado | Sem atribuição |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 01 · Fundação, #2 a #4 | 10:00:18 | 01:56:23 | 00:23:17 | 00:00:36 | 00:01:16 | 01:31:14 |
| 02 · Isolamento, sessões e vendedores, #5 a #10 | 12:21:31 | 02:21:13 | 00:45:55 | 00:01:39 | 00:52:28 | 00:41:11 |
| 01.6 · Economia, #11 e #12 | 12:46:39 | 00:25:08 | 00:12:39 | 00:00:31 | 00:03:39 | 00:08:19 |
| 02 · Convite para a titular, #13 | 13:10:15 | 00:23:36 | 00:10:37 | 00:00:14 | 00:06:57 | 00:05:48 |
| 02 · Primeiro acesso, #14 | 13:42:56 | 00:32:41 | 00:11:16 | 00:00:16 | 00:13:05 | 00:08:04 |
| 02 · Convite para a equipe, #15 | 14:16:55 | 00:33:59 | 00:11:00 | 00:00:12 | 00:13:28 | 00:09:19 |
| 02 · Papéis e titularidade, #16 | 14:42:00 | 00:25:05 | 00:10:50 | 00:00:15 | 00:05:17 | 00:08:43 |
| 02 · Recuperação em teste até o corte | 15:03:55 | 00:21:55 | 00:00:00 | 00:00:00 | 00:11:18 | 00:10:37 |

O tempo de cada linha começa ao final da anterior. O custo de conferir as imagens locais da entrega anterior pode cair no intervalo seguinte.

## O que se repete

1. **A classificação dos arquivos ficou junto do Quality.** Desde o [PR #11](https://github.com/caranguejo-mg/grade-onze/pull/11), os [seis jobs](https://github.com/caranguejo-mg/grade-onze/blob/cd9b6e3ac14648a1d2d3d6efb908d33187232061/.github/workflows/ci.yml#L13-L130) esperam terminar também lint, tipos e arquitetura. Nos oito fluxos de código de #13 a #16, Quality ocupou 14 min 14 s. Parte desse tempo poderia coincidir com os demais jobs. No [PR #12](https://github.com/caranguejo-mg/grade-onze/pull/12), só de README, a regra economizou as seis verificações pesadas e as duas execuções de verificação juntas duraram 49 s.
2. **UI e E2E executam a suíte inteira.** O [script](https://github.com/caranguejo-mg/grade-onze/blob/cd9b6e3ac14648a1d2d3d6efb908d33187232061/scripts/integration.sh#L54-L67) prepara serviços nos dois casos. UI acrescenta o Impeccable. Depois, ambos iniciam o mesmo comando de navegador. Eles correm em paralelo. A duplicação tem impacto maior no consumo de runners. Nos oito fluxos completos de #13 a #16, os jobs de UI e E2E somaram 00:27:19 de execução de runners, incluindo a preparação e as tarefas exclusivas. Esse total não equivale a tempo economizável.
3. **Há uma verificação nova depois de cada integração.** O SHA do squash precisa de evidência própria. Na [main após #16](https://github.com/caranguejo-mg/grade-onze/actions/runs/51124827095), Quality durou 1 min 58 s. Na rodada paralela, o job mais demorado foi Build and smoke, com 2 min 15 s. A [publicação e a conferência das imagens](https://github.com/caranguejo-mg/grade-onze/blob/cd9b6e3ac14648a1d2d3d6efb908d33187232061/.github/workflows/cd.yml) levaram outros 46 s e 57 s, em sequência. A entrega foi ensaiada em ambiente isolado.

## Prioridades de melhoria

- Agrupar mudanças interdependentes de uma jornada no mesmo PR quando puderem ser revisadas e revertidas juntas. Preservar a ordem dos pré-requisitos e o teste inicial de cada regra. Manter separadas as alterações que dependem de comprovação na main.
- Separar a classificação rápida do diff das verificações de qualidade. Em uma mudança de código, iniciar os sete jobs em paralelo depois da classificação. Manter o bloqueio da entrega se qualquer prova falhar. Comparar tempo de relógio e consumo de runners, inclusive quando a qualidade falhar cedo.
- Dividir responsabilidades de UI e E2E e conferir a lista de testes antes e depois. Preservar o contrato, as comparações visuais, o axe e o Impeccable. Medir novamente. Essas sugestões não alteram as regras vigentes.

## Verificações por PR

| PR | Início da verificação | Duração no PR | Integração | Duração na main | União das verificações |
| --- | ---: | ---: | ---: | ---: | ---: |
| [#2](https://github.com/caranguejo-mg/grade-onze/pull/2) | 09:19:59 | [00:02:08](https://github.com/caranguejo-mg/grade-onze/actions/runs/51055814602) | 09:23:25 | [00:03:12](https://github.com/caranguejo-mg/grade-onze/actions/runs/51056513324) | 00:05:20 |
| [#3](https://github.com/caranguejo-mg/grade-onze/pull/3) | 09:28:01 | [00:02:22](https://github.com/caranguejo-mg/grade-onze/actions/runs/51057400532) | 09:30:49 | [00:05:59](https://github.com/caranguejo-mg/grade-onze/actions/runs/51057962660) | 00:08:21 |
| [#4](https://github.com/caranguejo-mg/grade-onze/pull/4) | 09:50:12 | [00:02:06](https://github.com/caranguejo-mg/grade-onze/actions/runs/51061800995) + [00:02:39](https://github.com/caranguejo-mg/grade-onze/actions/runs/51062132955) | 09:54:59 | [00:05:16](https://github.com/caranguejo-mg/grade-onze/actions/runs/51062750472) | 00:09:36 |
| [#5](https://github.com/caranguejo-mg/grade-onze/pull/5) | 10:14:05 | [00:02:12](https://github.com/caranguejo-mg/grade-onze/actions/runs/51066574473) | 10:16:46 | [00:04:25](https://github.com/caranguejo-mg/grade-onze/actions/runs/51067146595) | 00:06:37 |
| [#6](https://github.com/caranguejo-mg/grade-onze/pull/6) | 10:29:50 | [00:02:06](https://github.com/caranguejo-mg/grade-onze/actions/runs/51069818102) | 10:32:27 | [00:06:05](https://github.com/caranguejo-mg/grade-onze/actions/runs/51070395270) | 00:08:11 |
| [#7](https://github.com/caranguejo-mg/grade-onze/pull/7) | 10:52:04 | [00:02:03](https://github.com/caranguejo-mg/grade-onze/actions/runs/51074496257) | 10:54:48 | [00:05:11](https://github.com/caranguejo-mg/grade-onze/actions/runs/51075080398) | 00:07:14 |
| [#8](https://github.com/caranguejo-mg/grade-onze/pull/8) | 11:19:24 | [00:02:26](https://github.com/caranguejo-mg/grade-onze/actions/runs/51080402487) + [00:01:51](https://github.com/caranguejo-mg/grade-onze/actions/runs/51081990577) | 11:29:17 | [00:04:48](https://github.com/caranguejo-mg/grade-onze/actions/runs/51082605974) | 00:09:05 |
| [#9](https://github.com/caranguejo-mg/grade-onze/pull/9) | 11:52:51 | [00:02:33](https://github.com/caranguejo-mg/grade-onze/actions/runs/51087881722) | 11:55:46 | [00:04:30](https://github.com/caranguejo-mg/grade-onze/actions/runs/51088544540) | 00:07:03 |
| [#10](https://github.com/caranguejo-mg/grade-onze/pull/10) | 12:13:19 | [00:02:06](https://github.com/caranguejo-mg/grade-onze/actions/runs/51092534195) | 12:15:48 | [00:05:39](https://github.com/caranguejo-mg/grade-onze/actions/runs/51093132076) | 00:07:45 |
| [#11](https://github.com/caranguejo-mg/grade-onze/pull/11) | 12:31:23 | [00:04:26](https://github.com/caranguejo-mg/grade-onze/actions/runs/51096694360) | 12:36:24 | [00:07:24](https://github.com/caranguejo-mg/grade-onze/actions/runs/51097865009) | 00:11:50 |
| [#12](https://github.com/caranguejo-mg/grade-onze/pull/12) | 12:45:13 | [00:00:25](https://github.com/caranguejo-mg/grade-onze/actions/runs/51099840433) | 12:46:12 | [00:00:24](https://github.com/caranguejo-mg/grade-onze/actions/runs/51100084144) | 00:00:49 |
| [#13](https://github.com/caranguejo-mg/grade-onze/pull/13) | 12:59:12 | [00:03:55](https://github.com/caranguejo-mg/grade-onze/actions/runs/51102999920) | 13:03:30 | [00:06:42](https://github.com/caranguejo-mg/grade-onze/actions/runs/51104007471) | 00:10:37 |
| [#14](https://github.com/caranguejo-mg/grade-onze/pull/14) | 13:31:13 | [00:04:11](https://github.com/caranguejo-mg/grade-onze/actions/runs/51110395507) | 13:35:47 | [00:07:05](https://github.com/caranguejo-mg/grade-onze/actions/runs/51111452920) | 00:11:16 |
| [#15](https://github.com/caranguejo-mg/grade-onze/pull/15) | 14:05:12 | [00:04:10](https://github.com/caranguejo-mg/grade-onze/actions/runs/51118023184) | 14:10:02 | [00:06:50](https://github.com/caranguejo-mg/grade-onze/actions/runs/51119126942) | 00:11:00 |
| [#16](https://github.com/caranguejo-mg/grade-onze/pull/16) | 14:30:26 | [00:04:32](https://github.com/caranguejo-mg/grade-onze/actions/runs/51123647454) | 14:35:38 | [00:06:18](https://github.com/caranguejo-mg/grade-onze/actions/runs/51124827095) | 00:10:50 |

Em #3, a duração da main inclui as três tentativas sem os intervalos entre elas. Em #4, a tentativa cancelada se sobrepôs à seguinte por 25 segundos. Em #8, houve uma falha e uma correção. Os links mostram as execuções, inclusive as que falharam.

## A primeira hora e o repositório de ensaio

Nos primeiros 45 min 45 s, a [branch de fundação](https://github.com/caranguejo-mg/grade-onze/pull/2/commits) passou pela definição do domínio (08:05:57), pelo ambiente Docker e regras de arquitetura (08:22:58), pela edição da loja no PostgreSQL (08:33:33) e pela primeira integração da vitrine e do painel (08:49:40). O primeiro commit com a CI do produto veio às 09:19:48. Esses horários marcam commits. Eles não medem o tempo dedicado a uma única atividade.

O [ensaio de proteção da main](grade-onze-etapa-01-5.md) ocorreu em [outro repositório](https://github.com/caranguejo-mg/grade-onze-ensaio-015/actions). As 27 execuções, entre 08:57:37 e 09:24:51, ocuparam 17 min 36 s depois de descontadas as sobreposições internas. Desses, 3 min 24 s coincidiram com execuções no Grade Onze. O ensaio acrescenta **14 min 12 s** fora dos intervalos já atribuídos aos workflows do produto. Ele inclui recusas intencionais de título e E2E para verificar se as proteções funcionavam.

Considerando os dois repositórios, a divisão das sete horas passa a ser **2 h 23 min 29 s com Actions**, cerca de **1 h 47 min 28 s com comandos locais fora do Actions** e aproximadamente **2 h 49 min 03 s sem atribuição exclusiva**. Esse ensaio fez parte da fundação e não se repetiu nos últimos quatro PRs do período.

## Como medi

Usei os horários de 15 PRs integrados e 76 execuções registradas no Grade Onze até o corte. Para cada segundo, priorizei a verificação principal, os demais workflows do mesmo repositório e, por último, a presença de comandos locais. Considerei o intervalo entre criação e última atualização da execução, incluindo filas. Na repetição da main de #3 usei os horários de início de cada tentativa. Descontei as interseções. O tempo de relógio não equivale a minutos faturados nem a tempo integralmente parado.

A estimativa local considera o intervalo entre a criação e a última gravação de 133 arquivos de log das cópias de ensaio. Há cobertura parcial na fundação. O método pode incluir pausas entre gravações e omitir preparação ou limpeza depois da última linha. Quaisquer outros repositórios e atividades sem esses registros ficam fora da medição específica. A soma é uma descrição da janela observada. Ela não prevê a duração das demais etapas.
