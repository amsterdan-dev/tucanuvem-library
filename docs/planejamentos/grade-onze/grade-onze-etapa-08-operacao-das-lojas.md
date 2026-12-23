# Grade Onze · etapa 08 · operação das lojas

23 de dezembro de 2026 · [PR e resultados](https://github.com/caranguejo-mg/grade-onze/pull/34#issuecomment-7982449889) · [Revisão integrada](https://github.com/caranguejo-mg/grade-onze/commit/0f8ceb15ce44c157f852eea034707a777e7baf0a) · [Planejamento v020](versoes/v020.md)

**O ambiente de laboratório está disponível para avaliação do produto.** O parecer cobre as provas técnicas abaixo. Dependem de decisão humana o piloto, o aceite final e qualquer ativação comercial. A redação do livro ficará para depois da aprovação do software.

[Comparar as lojas](http://central.localhost:5173/colecoes) · [Aurora](http://aurora.localhost:5173/) · [Maré](http://mare.localhost:5173/) · [Roteiro de demonstração](https://github.com/caranguejo-mg/grade-onze/blob/0f8ceb15ce44c157f852eea034707a777e7baf0a/docs/aceite.md#reproduzir-a-demonstração) · [Suporte e operação](https://github.com/caranguejo-mg/grade-onze/blob/0f8ceb15ce44c157f852eea034707a777e7baf0a/docs/operacao.md)

| O que foi avaliado | Resultado e alcance |
| --- | --- |
| Integração técnica | [Revisão](https://github.com/caranguejo-mg/grade-onze/actions/runs/51264064893) e [versão integrada](https://github.com/caranguejo-mg/grade-onze/actions/runs/51265029764) verificadas. Sem aprovação humana independente. |
| Aplicação em duas lojas | A mesma atleta fez uma compra avulsa e participou da campanha de 12 kits. O laboratório simulou perda de resposta, reposição e conciliação. |
| Instalação | Git e Docker em Linux. O ensaio local usou caminho com espaço, duas revisões e o mesmo banco. A entrada nativa em Windows ainda precisa de uma máquina Windows. O suporte a macOS e ARM64 continua sem validação. |
| Validação do produto | Falta observar pessoas usando o software. [Ficha de decisão](#ficha-de-decisão-do-produto) e [roteiro do piloto](https://github.com/caranguejo-mg/grade-onze/blob/0f8ceb15ce44c157f852eea034707a777e7baf0a/docs/piloto.md) preparados para uso privado. |
| Venda ao público | Bloqueada. Pagamentos, expedições e prestadores são simulados. |

## Por que a rodada precisou de outra correção

O [PR #33](https://github.com/caranguejo-mg/grade-onze/pull/33) integrou os ajustes por perfil. O [ensaio da main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51261896798/job/158345817365) revelou um problema de reabertura da confirmação. A entrega foi interrompida antes da publicação das imagens. A correção tem uma [jornada de teste](https://github.com/caranguejo-mg/grade-onze/blob/0f8ceb15ce44c157f852eea034707a777e7baf0a/web/e2e/team-payment.spec.ts) que fecha e reabre a revisão sem esperar e confirma o pedido uma vez. O parecer abaixo considera o novo SHA.

## O que mudou desde o [PR #32](grade-onze-etapa-08-aceite.md)

| Tarefa | Como conferir |
| --- | --- |
| Distinguir números repetidos | Como capitã, abra [Meu time](http://aurora.localhost:5173/time). A seção de pendências lista a referência da inscrição e a próxima ação, sem comprovantes de outra atleta. Consulte [o roteiro do elenco](https://github.com/caranguejo-mg/grade-onze/blob/0f8ceb15ce44c157f852eea034707a777e7baf0a/docs/campanhas.md). |
| Impedir a aprovação da própria arte | Na [revisão por grupo e por conjunto](https://github.com/caranguejo-mg/grade-onze/blob/0f8ceb15ce44c157f852eea034707a777e7baf0a/docs/arte-web.md#quando-a-capitã-criou-a-arte), a capitã precisa de uma nova publicação por outra pessoa de criação. A fila de Vera preserva o acesso separado. |
| Autorizar uma avaliação | Na [central de atendimento](http://central.localhost:5173/atendimento), compare uma avaliação privada com uma [avaliação compartilhada](https://github.com/caranguejo-mg/grade-onze/blob/0f8ceb15ce44c157f852eea034707a777e7baf0a/docs/avaliacoes.md) antes e depois da moderação. |
| Conferir a margem e exportar | No [financeiro da Aurora](http://aurora.localhost:5173/repasses), use o [relatório de vendas e custos](https://github.com/caranguejo-mg/grade-onze/blob/0f8ceb15ce44c157f852eea034707a777e7baf0a/docs/relatorios.md) com um período de até 31 dias em UTC. O CSV exige a revisão atual. |
| Revisar telas | A [matriz das onze rotas](https://github.com/caranguejo-mg/grade-onze/blob/0f8ceb15ce44c157f852eea034707a777e7baf0a/docs/interface.md#rotas-de-página) vincula tela, tarefa e referência visual. Compare [vitrine a 320 px](referencias/grade-onze/web/e2e/visual.spec.ts-snapshots/venda-direta-320-linux.png), [repasses a 320 px](referencias/grade-onze/web/e2e/visual.spec.ts-snapshots/repasses-320-linux.png) e [repasses a 1440 px](referencias/grade-onze/web/e2e/visual.spec.ts-snapshots/repasses-1440-linux.png). |

## Como avaliar agora

1. Abra [Coleções](http://central.localhost:5173/colecoes) no ambiente local. Se ele estiver desligado, execute `./dev up` na raiz do [Grade Onze](referencias/grade-onze/README.md). Use [a gravação de 13 segundos](referencias/grade-onze/docs/demonstracao/colecoes.webm) para comparar o resultado.
2. Busque `ORLA-27`. Confira R$ 149,90 na Aurora e R$ 159,90 na Maré. Abra a segunda loja, compare o guia de medidas e confira a estampa ANA 12. O [roteiro por perfil](https://github.com/caranguejo-mg/grade-onze/blob/0f8ceb15ce44c157f852eea034707a777e7baf0a/docs/piloto.md) mostra as tarefas da compradora, capitã, confecção, suporte e plataforma.
3. Execute `./dev acceptance` com Docker e histórico Git completo para repetir as duas provas em banco separado. O ambiente não exige instalar Node, Python ou PostgreSQL na máquina. Os comprovantes do simulador não representam pagamentos reais.

![As duas lojas na página de Coleções](referencias/grade-onze/web/e2e/visual.spec.ts-snapshots/colecoes-1440-linux.png)

## O que sustenta a decisão

| Etapa | Evidência |
| --- | --- |
| 01 · Fundação | [Docker, contrato e governança](grade-onze-etapa-01-6.md) |
| 02 · Duas lojas | [Perfis, vitrines e compra fictícia](grade-onze-etapa-02-compra-ficticia.md) |
| 03 · Venda direta | [Reserva e pagamento](grade-onze-etapa-03-venda-direta.md) |
| 04 · Campanhas | [Grade, número e mínimo](grade-onze-etapa-04-campanhas.md) |
| 05 · Fábrica | [Revisões de arte, materiais e peças](grade-onze-etapa-05-fabrica.md) |
| 06 · Pós-venda | [Expedição, atendimento e repasses](grade-onze-etapa-06-pos-venda.md) |
| 07 · Operação | [Carga, restauração e reversão](grade-onze-etapa-07-operacao.md) |
| 08 · Aceite técnico | [Matriz de critérios, decisões e recuperação](https://github.com/caranguejo-mg/grade-onze/blob/0f8ceb15ce44c157f852eea034707a777e7baf0a/docs/aceite.md) |

## Reabertura do pedido verificada

Codex, 23/12/2026, horário de Brasília. O squash [0f8ceb1](https://github.com/caranguejo-mg/grade-onze/commit/0f8ceb15ce44c157f852eea034707a777e7baf0a) preservou a árvore da revisão `9636a8a563327652c86aef92c30078f4a90eb165`. Os nove checks obrigatórios e a classificação de escopo passaram. Revisei as alterações e confirmei o SHA e o conteúdo dos três commits. Somente o autor do PR tinha permissão de escrita, sem solicitação automática ou aprovação humana independente. A [ADR 034](https://github.com/caranguejo-mg/grade-onze/blob/0f8ceb15ce44c157f852eea034707a777e7baf0a/docs/decisoes.md#adr-034--agrupamento-de-prs-por-etapa) registra o motivo do agrupamento.

**Origem da correção.** O [PR #33](https://github.com/caranguejo-mg/grade-onze/pull/33) passou no SHA revisado e revelou uma falha ao repetir os testes na [main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51261896798/job/158345817365). O navegador fechou a confirmação e devolveu o foco antes da notificação de fechamento. A reabertura imediata deixou a revisão sem o botão de confirmar. A entrega das imagens daquela revisão foi bloqueada. O [teste de regressão](https://github.com/caranguejo-mg/grade-onze/blob/0f8ceb15ce44c157f852eea034707a777e7baf0a/web/e2e/team-payment.spec.ts) agora exercita essa ordem sem esperar entre os cliques. A prova inclui recuperar o pagamento sem resposta, cancelar somente a camisa branca e conferir o estorno.

**Por perfil.** A capitã acompanha as pendências sem dados de cobrança de colegas. O estúdio identifica a autoria e recusa que a capitã aprove a própria revisão, por cor ou por conjunto. Uma nota privada permanece fora da média. A publicação e a retenção exigem escopo de moderação. O CSV confirma novamente período, permissão financeira e revisão. A [matriz visual](https://github.com/caranguejo-mg/grade-onze/blob/0f8ceb15ce44c157f852eea034707a777e7baf0a/docs/interface.md#rotas-de-página) liga as 11 páginas ao respectivo cenário.

**Aceite em laboratório.** A [matriz](https://github.com/caranguejo-mg/grade-onze/blob/0f8ceb15ce44c157f852eea034707a777e7baf0a/docs/aceite.md) detalha os 39 itens e 17 cenários, as evidências anteriores e as pendências. A [gravação](https://github.com/caranguejo-mg/grade-onze/blob/0f8ceb15ce44c157f852eea034707a777e7baf0a/docs/demonstracao/colecoes.webm) mostra a comparação das duas lojas. Confirmamos a retirada de uma oferta e a suspensão da Maré sem interromper a Aurora. A compra avulsa de R$ 159,90 foi capturada uma vez. Os doze kits somaram R$ 2.400,00, com R$ 120,00 da plataforma e R$ 2.280,00 da loja. A troca de patrocinador exigiu nova prova. Onze pedidos tiveram 33 peças confirmadas na primeira entrega. O calção do último kit voltou com defeito. Depois da interrupção do cliente HTTP, a equipe recuperou a reposição e um único repasse simulado de R$ 190,00.

**Recuperação.** A primeira restauração bem-sucedida desta rodada reuniu 17 lojas e 70 faces de arte, antes das contraprovas adicionais da revisão cruzada. O isolamento levou 32 s. A venda no destino foi confirmada aos 133 s. A operação com reparo seletivo terminou aos 163 s. Na execução do squash, o GitHub confirmou a compra aos 23 s e concluiu a operação aos 27 s. Esses tempos de laboratório não incluem transferência externa ou liberação humana. O retorno comparou os registros de criação, avaliações e exportações e conferiu a revogação de desafios. A perda simulada foi de 12 minutos no ponto íntegro. A falta de um segmento de WAL ou de uma arte e a ausência de transporte confirmado impedem prometer o mesmo resultado em outras condições.

**GitHub.** Em cada revisão aprovada passaram 348 testes rápidos da API, 86 do frontend, 183 integrações com PostgreSQL e duas provas de aceite. A cobertura da API foi de 64%, incluindo ramos. Foram 75 jornadas funcionais e 36 provas visuais. O Impeccable apontou zero antipadrões e 35 avisos. O contrato HTTP é 0.20.0 e a revisão de banco é `0040_art_authors`. Na rodada local do #33, passaram 111 casos em 15,1 minutos e as sete jornadas alteradas pela revisão cruzada foram conferidas novamente. No [primeiro commit](https://github.com/caranguejo-mg/grade-onze/commit/6d411163d64a14796ed30130c0b99bf6681fab5f), o teste definitivo falhou ao procurar o diálogo reaberto. O [segundo commit](https://github.com/caranguejo-mg/grade-onze/commit/0b53e1bef901a54519b1f4b965e8f6740ba6511d) corrigiu a reabertura. O roteiro de pagamento e estorno passou três vezes seguidas em 15,8 s.

| Verificação | Duração | Soma dos runners | Quality | UI | E2E |
| --- | ---: | ---: | ---: | ---: | ---: |
| [PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51264064893) | 286 s | 978 s | 109 s | 157 s | 266 s |
| [Main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51265029764) | 418 s | 1149 s | 113 s | 188 s | 268 s |

Os dois ciclos aprovados somaram 704 s de duração e 2127 s de trabalho dos executores. A medição inclui tarefas simultâneas e não determina o valor da fatura.

| Imagem | Críticos | Altos | Médios | Baixos | Insignificantes | Sem classe |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| api | 0 | 0 | 6 | 2 | 1 | 0 |
| web | 0 | 0 | 0 | 0 | 0 | 0 |

O [CD do squash](https://github.com/caranguejo-mg/grade-onze/actions/runs/51265029764/job/158359126565) conferiu o contrato, as atestações e os processos das duas imagens em ambiente efêmero. A distribuição dos achados por severidade e componente coincide com a da rodada do #32. A API manteve oito alertas associados ao Python 3.15.3 e um à biblioteca SQLite. A varredura da web não encontrou alertas. O registro do [risco residual](https://github.com/caranguejo-mg/grade-onze/blob/0f8ceb15ce44c157f852eea034707a777e7baf0a/docs/entrega.md#registro-de-risco-da-fundação) fica com o mantenedor de plataforma até 5 de janeiro de 2027 ou antes de qualquer exposição externa, o que ocorrer primeiro.

| Evidência | Referência |
| --- | --- |
| Manifesto SHA-256 | `156d9d38caaad4de53f5518fa138345056c6434ce918a469f2b48466e2774af4` |
| API, trabalhador e migração | `ghcr.io/caranguejo-mg/grade-onze-api@sha256:a610c1130d830f49019d80a66329e81d5022c9ce1e5b350074f649ed799ae488` |
| Web | `ghcr.io/caranguejo-mg/grade-onze-web@sha256:1dd0b2e3368cafbd984185f88782dd36ee6ba959e626b8df93e35be9e9a7d142` |
| OpenAPI SHA-256 | `bb26bb2c7fe08dd3c6fb1ff5b5fdf447cc988e4da97337688e7106e07a32ecad` |

**Depois do squash.** O processo local foi interrompido na primeira tentativa. O ensaio de [reversão](https://github.com/caranguejo-mg/grade-onze/blob/0f8ceb15ce44c157f852eea034707a777e7baf0a/docs/reversao.md) foi refeito desde o início com banco isolado e os mesmos digests assinados. O legado sem suporte à mensagem foi barrado. A correção passou em cópia independente. A versão de referência do [PR #30](https://github.com/caranguejo-mg/grade-onze/commit/4ee31c90f12047344e3389f54056bfd5ff78f399) processou uma compra de R$ 149,90 sem duplicar a captura. T10 preservou o pedido, a loja e o estoque nas trocas A → B → A. O desenvolvimento local manteve o volume do PostgreSQL e aplicou a migração 0040. A sonda da API e as duas vitrines responderam. A página Coleções exibiu as duas ofertas. Nove arquivos visuais, incluindo o kit e o ícone, tiveram o mesmo SHA-256 no Git e na imagem web assinada. O acesso anônimo às rotas privadas continuou recusado.

Os ensaios usaram dados e provedores fictícios. A guarda externa e o tempo de recuperação real, a revisão em equipe, o uso com leitor de tela e impressora, o piloto com pessoas e a decisão final do produto continuam pendentes. Nenhuma autorização de produção ou cobrança real foi concedida.

## Custo da integração

A correção foi necessária depois de o squash do PR #33 interromper a entrega. As quatro execuções abaixo cobrem o trabalho desde a primeira rodada de aceite do PR #32. A duração mede do início da primeira tarefa ao fim da última, sem a fila inicial. A soma dos executores inclui tarefas paralelas.

| Execução | Duração | Soma dos executores | Resultado |
| --- | ---: | ---: | --- |
| [PR #33](https://github.com/caranguejo-mg/grade-onze/actions/runs/51261114940) | 223 s | 879 s | Verificações aprovadas |
| [Main do #33](https://github.com/caranguejo-mg/grade-onze/actions/runs/51261896798) | 232 s | 1.015 s | Falha no pagamento do time e entrega bloqueada |
| PR #34 | 286 s | 978 s | Verificações aprovadas |
| Main do #34 | 418 s | 1.149 s | Imagens e comprovações conferidas |
| **Soma** | **1.159 s** | **4.021 s** | **Inclui a execução interrompida** |

O par aprovado do #34 somou 704 s, uma variação de 7,3% em relação à referência de 656 s por par dos PRs #13 a #16. No #32, os dois ciclos somaram 588 s. A abrangência das provas mudou. Esses dados não permitem calcular o quanto o agrupamento economizou em relação à abertura de PRs menores. O tempo de implementação e o valor da fatura não foram medidos.

O PR #34 não gerou artefatos no Actions. A tabela mostra o armazenamento da execução da main, que é separado do registro de imagens. A [estratégia para poupar minutos](https://github.com/caranguejo-mg/grade-onze/blob/0f8ceb15ce44c157f852eea034707a777e7baf0a/docs/entrega.md#economia-de-minutos) explica o que acontece quando só a documentação muda.

| Artefato | Bytes | Retenção configurada |
| --- | ---: | --- |
| `release-0f8ceb15ce44c157f852eea034707a777e7baf0a-1` | 304.097 | 7 dias |
| `images-51265029764-1` | 124.738.773 | 1 dia |

## Limites do parecer

- O teste de carga da etapa 07 confirmou 45.000 respostas em 1.800,3 s, com dez lojas, 100 sessões e dez mil SKUs. O p95 agregado ficou em 159,04 ms nas consultas de catálogo e 513,72 ms nos pedidos. Houve picos acima da meta. A página Coleções, os relatórios, a moderação de avaliações e a fila de criação entraram na etapa 08. As medições de carga anteriores não cobrem esses novos fluxos.
- A [simulação mensal](https://github.com/caranguejo-mg/grade-onze/blob/0f8ceb15ce44c157f852eea034707a777e7baf0a/docs/custos.md) usa 200 pedidos fictícios para a plataforma e cem para a Aurora. Os custos médios de R$ 6,80 e R$ 125,00 por pedido são hipóteses. Faltam valores reais de provedores, operação e atendimento.
- A [operação](https://github.com/caranguejo-mg/grade-onze/blob/0f8ceb15ce44c157f852eea034707a777e7baf0a/docs/operacao.md) exige responsável, guarda externa e autorização de retomada. O ensaio de tempo local não cobre a espera humana ou o restauro por uma rede remota. O registro das pendências das imagens está no PR.
- Antes de convidar pessoas, decidir a autorização, os responsáveis, o ambiente e o tratamento dos registros. O plano prevê duas confecções, duas pessoas que organizam times e dois atletas adultos. Para duas campanhas completas, negociar redução de 30% no tempo de conferência sem aumento de correções, quatro de cinco compradores concluindo sem ajuda no celular, zero divergências críticas e interesse de uma loja em continuar.
- Confirmar com pessoas o uso assistivo em aparelho real e a produção física, inclusive amostras, etiquetas e autorização das marcas. Reunir os resultados para a decisão de aceite. Nenhum contato externo foi feito.

## Ficha de decisão do produto

**Situação inicial em 23/12/2026** · aceite do produto pendente, piloto com pessoas sem autorização e sem autorização para produção. Esta ficha serve para preparar a decisão. Uma autorização de piloto não autoriza cobrança ou publicação.

| A conferir | Responsável pela decisão | Situação |
| --- | --- | --- |
| Escolher o ambiente privado, o protocolo, os perfis adultos, a guarda e o descarte dos registros | Produto e operação | Pendente |
| Validar medidas, revisão da arte, impressão, etiqueta e uso de marca | Confecção | Pendente |
| Aplicar os prazos de revisão das imagens e conferir a restauração externa | Operação | Pendente |
| Confirmar tarifas, custos, suporte e conciliação com prestadores | Financeiro e suporte | Pendente |
| Observar uma pessoa da loja refazer a jornada sem ajuda do desenvolvimento | Produto e confecção | Pendente |
| Aprovar o software ou especificar o que corrigir | Responsável pelo produto | Pendente |

Se o piloto for autorizado, manter somente resultados agregados na cópia privada da ficha. Evitar nomes, imagens de sessão, pedidos, credenciais e contatos. Registrar as tarefas individuais no modelo restrito do roteiro.

| Medida | Campanha 1 | Campanha 2 |
| --- | --- | --- |
| Tempo anterior e atual de conferência em minutos | — | — |
| Redução percentual com tempo anterior positivo | — | — |
| Correções anteriores e atuais | — | — |
| Divergências críticas em aberto | — | — |
| Reposição de uma peça após interrupção feita sem ajuda | — | — |

No conjunto das duas campanhas, registrar quantas das cinco pessoas realizaram as três tarefas pelo celular sem ajuda e quantas confecções aceitaram continuar com as condições apresentadas. Se surgir risco de cobrança dupla, exposição de dados, saldo incorreto, produção indevida ou recuperação insegura, interromper a rodada. Registrar o caso, a função responsável e o resultado da nova prova.

A decisão final deve identificar data, versão, responsável pelo produto, responsável pela operação, restrições aceitas e providências pendentes.
