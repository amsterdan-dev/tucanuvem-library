# Avaliações 04 e 05 do marketplace de uniformes de futebol

**22 de dezembro de 2026 · Parecer sobre o planejamento**

**Recomendo encerrar a revisão documental na [v017](versoes/v017.md) e submeter o plano à aprovação.** Os três revisores encontraram problemas de saldo, autorização de corte e recuperação na quarta avaliação. O quinto ciclo confirmou a coerência das correções. As decisões restantes precisam de uma confecção, de um operador ou de uma implementação que se possa testar.

[Planejamento atual](arquitetura-marketplace-2026-2027.md) · [Histórico e restauração](versoes/README.md) · [Sequência das entregas](versoes/v017.md#critérios-de-execução-por-entrega)

## Como os ciclos foram conduzidos

Em cada ciclo, três agentes examinaram primeiro o backend, depois o frontend e por último a infraestrutura. Cada área recebeu uma rodada de leituras independentes e outra de contestação das conclusões. Foram 36 pareceres curtos, considerando os dois ciclos. A coordenação conferiu as regras no texto, integrou os ajustes e verificou o documento.

A condição de encerramento foi percorrer as três áreas, nas duas rodadas, sem encontrar uma correção material que pudesse ser resolvida pelo próprio planejamento. Um cenário adicional que já tem resultado definido pode ser usado durante a construção.

## Ciclo 04 · Correções aplicadas

O ponto de partida foi a [v008](versoes/v008.md). Cada link abaixo abre uma cópia integral após a mudança indicada. As linhas da última coluna correspondem à v017.

| Alteração | Resultado incorporado | Linhas finais |
| --- | --- | ---: |
| [v009 · Estorno](versoes/v009.md) | Em R$ 100, a falha da tentativa de devolver R$ 70 conserva R$ 70 devidos e deixa R$ 30 para outros ajustes | 219, 347, 692 |
| [v010 · Atendimento](versoes/v010.md) | A mesma titular pode ter o pedido 42 em duas lojas. A ocorrência alcança apenas a combinação escolhida | 381 |
| [v011 · Início de corte](versoes/v011.md) | Duas estações disputam a mesma peça. Apenas uma inicia. Recuperar a resposta perdida não dá outra autorização | 614–636, 743 |
| [v012 · Campanha](versoes/v012.md) | A campanha liberada pode entrar em compensação se o mínimo se tornar inviável antes do corte e o acordo exigir cancelamento conjunto | 284, 628–630 |
| [v013 · Extrato](versoes/v013.md) | A tela distingue tentativa falha, obrigação pendente e saldo disponível. A retomada usa o ajuste original | 744, 882–888 |
| [v014 · Fila da bancada](versoes/v014.md) | A peça 13 continua pendente se a 12 desaparecer enquanto o operador confirma a ação | 1607–1609 |
| [v015 · Revisão de código](versoes/v015.md) | Uma dupla verifica a regra efetiva, o bloqueio e a aprovação especializada. A tentativa com outro aprovador exige um terceiro participante | 1157–1166 |
| [v016 · Recuperação](versoes/v016.md) | A operação distingue reabertura parcial, recuperação das jornadas essenciais e normalização das pendências | 1353, 1397–1399 |
| [v017 · Identificação](versoes/v017.md) | O plano explica onde localizar a versão e como preservar o histórico numa restauração | 33–35 |

**O que mudou após a contestação.** A identidade composta do pedido já estava prevista. A v010 acrescenta a demonstração no canal de atendimento. Na v015, a prova com duas pessoas continua exigindo revisão especializada. Seu limite é que a aprovação do único revisor, sozinha, não demonstra o que ocorreria com um aprovador comum.

## Ciclo 05 · Tentativas de refutar a versão corrigida

| Área | Primeira rodada | Segunda rodada e conclusão |
| --- | --- | --- |
| Backend | Conferir os saldos de uma devolução recusada, o vínculo entre loja e pedido e as transições da campanha | Combinar cancelamento coletivo, dinheiro ainda devido, aviso tardio e perda de resposta na bancada. A obrigação é reaproveitada e uma ordem suspensa continua sem autorização de corte |
| Frontend | Conferir identidade de linha, revisão exibida, extrato e retorno de foco | Simular no papel a chegada de erro de uma sessão anterior, uma fila reordenada e a reconexão durante um estorno. O contrato e as regras da tela preservam o alvo e distinguem uma retomada de uma nova intenção |
| Infraestrutura | Conferir entrada da equipe, imagens de entrega, retorno da instalação antiga e critérios de recuperação | Uma versão antes aprovada permanece bloqueada se for incompatível com dados gravados depois. Uma venda restabelecida em 90 minutos não encerra a medição se a expedição for essencial e continuar indisponível |

**Conclusão do ciclo.** Nenhuma das três áreas exigiu alteração adicional na v017. A quinta avaliação tem registro neste relatório. O texto do planejamento permaneceu idêntico, por isso não há uma nova cópia numerada só para assinalar a passagem da rodada.

## Verificações e limites

- Conferi no documento os vínculos dos 39 itens, a ordem das quatro etapas, das oito entregas e das seis subetapas iniciais. Validei as 63 tabelas e renderizei localmente os 12 diagramas Mermaid.
- Recalculei o exemplo de R$ 100 com R$ 70 comprometidos. Um ajuste adicional de R$ 40 excede o saldo. Com R$ 30, a soma final após quitar a obrigação é R$ 100.
- Verifiquei as impressões SHA-256 das 17 cópias. Em pasta descartável, recuperei cada texto e ensaiei a volta à v008 e o retorno à v017 como duas novas gravações, preservando as anteriores.
- A v017 corresponde ao SHA-256 `6a13517342d61cacc2da5194bb287236b4785a06919adfaad0f659f3ad30333d`. O histórico é local e registra as alterações feitas por este fluxo. Edições externas precisam ser incorporadas ao histórico quando ocorrerem.

**O que requer evidência futura.** O planejamento ainda depende de aprovação. Durante a construção, a equipe deverá provar concorrência no PostgreSQL, integração com o intermediador escolhido, acessibilidade no navegador, proteção efetiva da branch e recuperação com os tempos medidos. A confecção precisa validar o procedimento de parada na bancada. O livro começa após a aprovação do software. O lançamento comercial exige autorização própria e as evidências de operação previstas no plano.
