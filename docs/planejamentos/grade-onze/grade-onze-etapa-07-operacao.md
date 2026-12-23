# Grade Onze · etapa 07 · operação

23 de dezembro de 2026 · [v017](versoes/v017.md) · [v018](versoes/v018.md) · [v019](versoes/v019.md) · [v020](versoes/v020.md) · [Evidências do PR](https://github.com/caranguejo-mg/grade-onze/pull/31#issuecomment-7979091069)

## Operação verificada

Codex, 23/12/2026, horário de Brasília. O squash [87ca6fd](https://github.com/caranguejo-mg/grade-onze/commit/87ca6fd0657073623cda761a9ee7fbc7212af258) preservou a árvore da revisão `117a76021f251eb08df4dac0c77f220d77651109`. Os nove checks obrigatórios e a classificação de escopo passaram. O repositório está no modo individual, com um mantenedor com escrita e sem aprovação humana independente. A [ADR 034](https://github.com/caranguejo-mg/grade-onze/blob/87ca6fd0657073623cda761a9ee7fbc7212af258/docs/decisoes.md#adr-034--agrupamento-de-prs-por-etapa) registra o motivo do agrupamento.

**Recuperação local.** O [ensaio](https://github.com/caranguejo-mg/grade-onze/blob/87ca6fd0657073623cda761a9ee7fbc7212af258/docs/operacao.md) conferiu 17 lojas e 54 faces de arte. Na rodada de laboratório antes do PR, o isolamento levou 17 s. Uma compra foi confirmada no banco recuperado aos 55 s. O reparo de uma campanha enquanto a outra loja vendia terminou aos 64 s. O relógio de negócio marcou perda de 12 minutos com os arquivos íntegros e 22 minutos com uma lacuna de WAL ou uma revisão ausente. A troca de canal foi preservada, o comprovante divergente ficou retido e a repetição de avisos produziu um único estorno de R$ 30,00. Um acabamento avançou com o despacho duvidoso ainda bloqueado.

**Carga.** Em 1.800,3 s com 100 sessões, dez lojas e dez mil SKUs, o cliente recebeu 45.000 respostas sem erro, a 25 req/s. O p95 acumulado foi de 159,04 ms em 29.916 consultas de catálogo e 513,72 ms em 4.984 pedidos, com metas de 400 e 900 ms. A auditoria do PostgreSQL confirmou um pedido, uma reserva e uma cobrança por intenção, inclusive com cem reenvios. Houve picos parciais acima do alvo de pedidos. A rodada inclui a contenção da máquina compartilhada. O simulador não representa a latência de um provedor externo e o período observado não comprova disponibilidade mensal.

**GitHub.** Em cada revisão aprovada passaram 328 testes rápidos da API, 70 do frontend e 170 integrações em PostgreSQL. A cobertura da API foi de 63%, incluindo ramos. Foram 62 provas funcionais e 34 visuais. Impeccable registrou zero antipadrões e 33 observações consultivas. O contrato HTTP permaneceu em 0.18.0. Na main, a compra sintética no banco recuperado terminou aos 22 s e o reparo seletivo aos 26 s de laboratório. A revisão de banco é `0036_payment_labs`.

| Verificação | Duração | Soma dos runners | Quality | UI | E2E |
| --- | ---: | ---: | ---: | ---: | ---: |
| [PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51242343048) | 272 s | 946 s | 101 s | 178 s | 251 s |
| [Main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51243468940) | 429 s | 1191 s | 126 s | 139 s | 231 s |

Os dois ciclos aprovados somaram 701 s de duração e 2137 s de trabalho dos executores. A medição inclui tarefas simultâneas e não determina o valor da fatura.

| Imagem | Críticos | Altos | Médios | Baixos | Insignificantes | Sem classe |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| api | 0 | 0 | 6 | 2 | 1 | 0 |
| web | 0 | 0 | 0 | 0 | 0 | 0 |

O [CD do squash](https://github.com/caranguejo-mg/grade-onze/actions/runs/51243468940/job/158288473277) conferiu o contrato, as atestações e os processos das duas imagens em ambiente efêmero. O registro do [risco residual](https://github.com/caranguejo-mg/grade-onze/blob/87ca6fd0657073623cda761a9ee7fbc7212af258/docs/entrega.md#registro-de-risco-da-fundação) fica com o mantenedor de plataforma até 5 de janeiro de 2027 ou antes de qualquer exposição externa, o que ocorrer primeiro. Os componentes, identificadores e níveis de gravidade dos nove achados da API coincidiram com os da etapa 06.

| Evidência | Referência |
| --- | --- |
| Manifesto SHA-256 | `aee3bb5331dd147171d944082950ca3484dc00aa1d850abe3122d09aa482d0e6` |
| API, trabalhador e migração | `ghcr.io/caranguejo-mg/grade-onze-api@sha256:34a3e7c13871fa65e61de4fddc4306d5a97bb52012d237476f4285e6b6698812` |
| Web | `ghcr.io/caranguejo-mg/grade-onze-web@sha256:324b2b8469d4bcdf5887916140df9cd8d576728c7bee0d80db9c0d07287fff28` |
| OpenAPI SHA-256 | `7cb02f2c94adc52b890e199905a7a7b7e2c0d383d9c8f83916b4a30344293c19` |

**Depois do squash.** A [reversão](https://github.com/caranguejo-mg/grade-onze/blob/87ca6fd0657073623cda761a9ee7fbc7212af258/docs/reversao.md) usou os digests assinados. O legado sem suporte à mensagem foi barrado. A correção passou em cópia independente. A versão anterior processou uma compra de R$ 149,90 sem duplicar a captura. T10 preservou o pedido, a loja e o estoque nas trocas A → B → A. O volume local foi preservado. A sonda da API e as duas vitrines responderam. O acesso anônimo às rotas privadas continuou recusado.

Os ensaios usaram dados e provedores fictícios. A guarda externa e o tempo de recuperação real, a validação da equipe, o uso assistivo, o piloto com pessoas e o aceite humano permanecem em aberto. Nenhuma autorização de produção ou cobrança real foi concedida.

## Evidências por risco

| Risco | Prova na revisão integrada | Resultado relevante |
| --- | --- | --- |
| Conjunto de imagens trocado | [I5](https://github.com/caranguejo-mg/grade-onze/blob/87ca6fd0657073623cda761a9ee7fbc7212af258/scripts/recovery/pair.sh) | O manifesto e o par de imagens divergentes são recusados antes da migração |
| Migração em disputa | [I7](https://github.com/caranguejo-mg/grade-onze/blob/87ca6fd0657073623cda761a9ee7fbc7212af258/api/scripts/migration_probe.py) | Na execução conjunta, seis leituras, zero erro, máxima local de 190 ms e de 181,9 ms na CI da main e transição única |
| Compra anterior à falha | [T11](https://github.com/caranguejo-mg/grade-onze/blob/87ca6fd0657073623cda761a9ee7fbc7212af258/docs/reversao.md) | Preservação do pedido, da mensagem, da comissão e da captura |
| Versão de arte trocada ou lacuna em WAL | [I6](https://github.com/caranguejo-mg/grade-onze/blob/87ca6fd0657073623cda761a9ee7fbc7212af258/scripts/recovery/archive.sh) | O ponto anterior fica a 22 min da perda. A falta do ponto comum bloqueia a recuperação |
| Duas origens ativas | [I4](https://github.com/caranguejo-mg/grade-onze/blob/87ca6fd0657073623cda761a9ee7fbc7212af258/docs/isolamento.md) | Oito tentativas antigas bloqueadas. Só o destino produziu efeito |
| Sessão, autorização ou canal reativados | [I3 e D7](https://github.com/caranguejo-mg/grade-onze/blob/87ca6fd0657073623cda761a9ee7fbc7212af258/docs/recuperacao-acessos.md) | Sessão e convite recusados, suspensão preservada, recuperação restrita ao canal reconfirmado |
| Corte ou envio repetido | [D8](https://github.com/caranguejo-mg/grade-onze/blob/87ca6fd0657073623cda761a9ee7fbc7212af258/docs/recuperacao-fisica.md) | Acabamento confirmado em conexão independente e outro despacho retido. Uma única saída após a comprovação |
| Duplo abatimento | [Conciliação](https://github.com/caranguejo-mg/grade-onze/blob/87ca6fd0657073623cda761a9ee7fbc7212af258/docs/recuperacao-financeira.md) | Uma devolução de R$ 30 em R$ 100, com repetição e nova notificação do mesmo movimento |
| Perda em uma só loja | [Reparo](https://github.com/caranguejo-mg/grade-onze/blob/87ca6fd0657073623cda761a9ee7fbc7212af258/scripts/recovery/selective.sh) | A recuperação de uma proposta da Aurora preservou a venda posterior da Maré |
| Sobrecarga | [Medição](https://github.com/caranguejo-mg/grade-onze/blob/87ca6fd0657073623cda761a9ee7fbc7212af258/docs/carga.md) | Leitura conjunta da latência, do volume e dos atrasos. Máquina compartilhada |

## Custo da integração

A duração dos dois ciclos aprovados do PR e da main somou 701 s. A referência histórica dos quatro PRs de código de #13 a #16 era de 656 s por par. A variação do par aprovado em relação a essa referência foi de 6,9%. Em #26 o par de execuções durou 494 s. Em #27, 479 s. Em #28, 538 s. Em #29, 572 s. No #30 foram 560 s no par aprovado, além de 270 s em uma execução anterior. A carga de testes e o volume de trabalho variam. A comparação de um único PR não demonstra quanto teria custado dividir as mesmas alterações. O cálculo não soma espera de fila externa nem tempo de implementação.

O PR não publicou artefatos. Na main, os tamanhos abaixo representam armazenamento de artefatos de Actions, separado do registro das imagens. O custo financeiro depende da franquia e do uso da conta e não foi medido.

| Artefato | Bytes | Retenção configurada |
| --- | ---: | --- |
| `release-87ca6fd0657073623cda761a9ee7fbc7212af258-1` | 304.289 | 7 dias |
| `images-51243468940-1` | 124.246.247 | 1 dia |

## Revisão integrada

A [decisão sobre o agrupamento](versoes/v020.md) foi aplicada a 12 commits em um único PR. A consulta ao GitHub encontrou um mantenedor com permissão de escrita e nenhum pedido de revisão a outra pessoa. O código passou pelo fluxo protegido no modo individual. Conferimos o commit da contribuição, a soma do contrato OpenAPI, os quatro processos do conjunto de imagens e o volume existente do ambiente local. O registro de evidências no PR não alterou a descrição.

Em desenvolvimento, a vitrine da Aurora respondeu com R$ 149,90 e a da Maré com R$ 159,90. As rotas privadas consultadas sem sessão responderam com 401. A etapa 08 consolida o aceite e depende das condições do piloto autorizado.
