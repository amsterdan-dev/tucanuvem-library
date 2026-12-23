# Grade Onze · verificação das correções da auditoria v022

O [relatório inicial](relatorio.md) e os nove pareceres têm [somas SHA-256](auditoria.sha256) próprias. O histórico de aprovação continua ligado a [aa5aee8](https://github.com/caranguejo-mg/grade-onze/commit/aa5aee8697093a558381a2ec7251829b62564dec). O material a seguir acompanha a revisão corretiva. Não houve escrita do livro ou abertura de vendas.

[PR #37](https://github.com/caranguejo-mg/grade-onze/pull/37) · [revisão final](https://github.com/caranguejo-mg/grade-onze/commit/19a9f4b5e0c59d9550136e56dda735f3f7a7f650) · [verificações no PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51288941706)

## Resultados por prioridade

| Item | Correção e verificação |
| --- | --- |
| 01 · cancelamento | Na venda direta e no atendimento, a proposta usa o menor valor entre a fração da linha e o saldo disponível. Uma peça sem saldo adicional pode ser retirada sem gerar uma obrigação de zero. A venda precisa estar paga. A API confere a quantidade e o valor. Foram exercitados estorno de saldo residual, baixa sem movimento adicional, repetição do comando e corrida entre dois atendentes. O ensaio do centavo cobre o domínio. O cenário da campanha em C1.5 tem regra própria e permanece separado. |
| 02 · repasse | A migração `0041_movement_identity` preserva os lançamentos, compara a identidade e o valor quando a mesma movimentação chega com outro aviso e recusa divergência. O teste em PostgreSQL repetiu a contestação compatível, liberou o recurso, concedeu o abatimento e recusou novas propostas divergentes com 409. Não houve outro lançamento ou bloqueio indevido. Registros históricos divergentes exigem conciliação. |
| 03 · falha temporária | Na imagem construída, duas rotas passaram pela sequência 404, 503, 404 da API com documento 404, 500, 404, respectivamente. O teste inicial também revelou que a mensagem fictícia chegava ao HTML de hidratação. A nova prova exige que esse detalhe permaneça ausente. O host desconhecido recebe 404 sem chamada à API. |
| 04 e 05 · camisa no endereço | Os testes reproduziram a volta do código após limpar e recarregar, e a ausência do produto sem scripts. A rota remove a busca anterior e prepara a oferta já no servidor. A leitura pública valida código e cursor. O primeiro ensaio de teclado enviou Enter antes de garantir que o botão estivesse habilitado. A prova agora espera esse estado. |
| 06 e 07 · continuidade na loja | Os casos em navegador passaram para edição durante falha temporária, descarte ao perder a sessão, anúncio de erro e sucesso com busca vazia e retomada do cursor com foco no primeiro item novo. |
| 08 · recuperação | O verificador compara o checkout limpo com a ponta da main antes e depois da conferência. Entre manifesto e ponta, cada alteração deve ser apenas documental. Na amostra real, 9ff512a até aa5aee8 deu `docs` e 0f8ceb1 até aa5aee8 deu `full`. As provas recusam inclusive código revertido no meio do intervalo, ponta trocada e checkout sujo. |
| 09 · inicialização | `./dev up` agora espera a API e a identificação das duas vitrines no HTML por até 60 segundos após o Compose. As tentativas aparecem no terminal. O cliente estático do Vite sozinho não decide a disponibilidade. |
| 10 · cobertura | `./dev unit` continua executando os testes alojados no pacote. A configuração separa esses arquivos das linhas e dos ramos medidos. A conferência em JSON rejeitou qualquer caminho de teste no relatório. |
| 11 · confiabilidade | O banco confirmou que a saída elimina uma sessão e preserva a outra. O teste com vendas desabilitadas recusou a simulação antes da chamada a `sales.event`. O erro 403 no navegador agora satisfaz `Problem`. Onze mutações foram detectadas pelo caso e pelo motivo esperados. Uma exceção incidental ou a falha de outro teste não conta como prova. |
| 12 · documentação | A ADR 007 distingue a versão inicial da atual. O guia informa a regeneração do cliente, 27 consultas, 42 mutações do cliente e 11 mutantes de teste. O diário conserva falhas e limites. |

## Execução em Docker

Em clone separado, `./dev quality` e `./dev unit` passaram na base antes da edição. As contraprovas do pagamento e da contestação usaram bases PostgreSQL descartáveis, as da interface usaram Chromium e as de HTTP usaram a imagem de execução e uma API fictícia em loopback.

Depois da alteração, uma seleção de **41 integrações** passou em banco novo. A suíte da web passou com 87 testes. O verificador de compatibilidade sinalizou a primeira descrição do limite em centavos porque mudou de exclusivo para inclusivo. A versão 0.20.1 conserva a representação exclusiva. Como a entrada é um inteiro estrito maior que −1, admite zero e rejeita valores negativos. O domínio reserva zero para o cancelamento de peça já coberta. O cliente foi regenerado pelo Orval.

A execução local de `./dev quality` passou. Ruff, mypy e os testes foram repetidos depois dos acréscimos ao contrato. O `oasdiff` confirmou a compatibilidade com a base. O conjunto final executou **356 testes rápidos da API e 87 da web**. No relatório de cobertura, 3.899 de 5.963 instruções (65,4%) e 547 de 1.260 ramos (43,4%) somaram 61,55% no indicador combinado. A medição intermediária de 61,47% no diário precede as duas últimas provas. Na versão aprovada, o indicador arredondado de 64% incluía arquivos de teste, portanto não é comparável.

A primeira prova de navegador com oito cenários selecionados registrou sete sucessos e uma falha de sincronização. Depois de aguardar o botão habilitado, a bateria completa de Coleções passou nos oito cenários em 51,6 segundos. Os testes incluem os dois modos de movimento, leitura antes da hidratação, destino ausente e produto com o mesmo nome na página anterior. O primeiro ensaio da imagem SSR encontrou o detalhe da API no HTML e a repetição na imagem corrigida passou.

## Abertura em 320 px

Repetição isolada do cenário de 320 px do [anexo da simulação anterior](../grade-onze-etapa-08-reproducao.md), num banco novo e sem abrir Coleções previamente. O limite do Playwright continuou em 45 segundos. Os marcos abaixo vieram de um único percurso em Chromium emulado com a Aurora, sob carga local. As linhas de busca incluem a abertura da respectiva página.

| Marco | Tempo |
| --- | ---: |
| Primeira navegação | 9,912 s |
| Primeira busca com as duas ofertas | 18,348 s |
| Segunda abertura no mesmo percurso | 0,474 s |
| Segunda busca com as duas ofertas | 2,640 s |
| Recibo retomado, desde o início | 41,299 s |
| Última conferência de layout e acessibilidade | 1,457 s |
| Saída e fim das verificações | 43,175 s |

O percurso completo passou. O tempo global do processo com preparação e encerramento foi 50,3 s. Uma medição perto do limite não demonstra estabilidade. Não descartamos falhas anteriores, não aumentamos o prazo nem concluímos que a primeira navegação era a única causa. O ensaio ajuda a separar o tempo de espera do custo da verificação final. Não representa satisfação de compradores reais.

## Entrega

[PR #37](https://github.com/caranguejo-mg/grade-onze/pull/37) integrado por squash em [f3c154e](https://github.com/caranguejo-mg/grade-onze/commit/f3c154eccfc90185f6447f68099c81029f7f4c8e). A árvore 42731a154d817442850fddb870ff0080b820bcff coincide com a revisão final do PR. O único pai é aa5aee8. A main local avançou sem divergência.

A [primeira execução](https://github.com/caranguejo-mg/grade-onze/actions/runs/51287849379) detectou uma incoerência na prova da restauração. Mesmo uma unidade já coberta precisava de nova devolução para a verificação aceitar o histórico. O verificador agora exige o registro físico no cancelamento e confere a correspondência de valor, motivo, peça e quantidade quando há crédito a devolver. Oito contraprovas em tabelas temporárias incluíram a recusa de crédito ausente, estorno a mais e quantidades divergentes. O segundo commit alterou somente o verificador e o diário.

A [execução do PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51288941706) passou em 299 segundos. A soma do tempo dos executores foi 1.094 segundos. O teste funcional de navegador foi a parte mais longa, com 276 segundos. Foram 189 integrações regulares, dois casos de aceite em outra base, 85 cenários funcionais e 36 visuais. A restauração, incluindo o reparo seletivo, passou em 24 segundos no laboratório. Os testes de contrato e as provas em navegador compartilham casos com outras suítes. Os totais não foram somados.

Conferimos os nove checks exigidos e dois auxiliares do GitHub Actions, o SHA da base, o da branch, as regras e as conversas. Havia um só mantenedor com escrita, sem revisão independente por pessoa. Os pareceres de agentes são evidência técnica separada. O PR não publica imagens. [Entrega da main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51290084701) concluída com 11 jobs aprovados, incluindo publicação e verificação independente pelo segundo executor, em 434 segundos de relógio e 1.215 segundos de executores somados. A recuperação e o reparo seletivo foram repetidos em 33 segundos no laboratório da main.

O ensaio de inicialização repetiu as leituras duas vezes. Na primeira tentativa só a API respondeu. Na segunda, a Maré também respondeu. O comando liberou as URLs na terceira, com a identificação da Aurora e da Maré confirmada. Uma chamada posterior a `./dev probe` passou na primeira tentativa.

O [ensaio de troca de branches](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/scripts/t10.sh) partiu de 330742f antes do ajuste final do verificador e do diário. A [diferença até o squash](https://github.com/caranguejo-mg/grade-onze/compare/330742f...f3c154e) não altera os componentes exercitados pelo T10. Em clone descartável, A usou Ruff 0.17.8, clsx 2.1.1 e OpenAPI 0.20.1. B usou Ruff 0.17.7, clsx 2.1.0 e OpenAPI 0.20.1-t10. Na volta para A, a loja, a revisão, o pedido pago e o estoque continuaram íntegros, como nas duas primeiras passagens.

## Conferência do conjunto publicado

[Execução 51290084701](https://github.com/caranguejo-mg/grade-onze/actions/runs/51290084701) · [manifesto e relatórios](https://github.com/caranguejo-mg/grade-onze/actions/runs/51290084701/artifacts/17643104379). Os artefatos da CI têm retenção limitada. A referência durável é a revisão do Git com as provas reproduzíveis. O manifesto tem SHA-256 `ccd8ada3791e18000fa88b141076e14c2d03e7dc539a02d98c6bcae789823cb7`, conferido contra o valor do job de verificação. Os dois inventários, os dois relatórios de dependências e as somas de transporte passaram na verificação do selo. A API e o trabalhador usam a mesma imagem, a plataforma é `linux/amd64` e o banco está em `0041_movement_identity`. O contrato 0.20.1 tem o mesmo hash na árvore e no manifesto.

O [scanner do conjunto](https://github.com/caranguejo-mg/grade-onze/actions/runs/51290084701/job/158438920946) registrou nove itens na API, seis médios, dois baixos e um de gravidade mínima. O relatório da web não registrou achados. Essa é uma leitura do inventário das imagens, sem conclusão sobre explorabilidade ou garantia de segurança. O [registro de risco](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/entrega.md#registro-de-risco-da-fundação) estabelece nova análise até 5 de janeiro de 2027 ou antes de qualquer exposição, o que ocorrer primeiro.

### Reversão com imagens assinadas

No [ensaio T11](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/scripts/recovery/rollback.sh), `./dev rollback-test f3c154eccfc90185f6447f68099c81029f7f4c8e` conferiu quatro atestações, duas por versão, e bloqueou uma mistura de imagens e a troca do manifesto antes da migração. A revisão 4ee31c9 iniciou no esquema 0034. A aplicação f3c154e foi interrompida com uma cobrança na fila da 0041 e saldo capturado zero.

A versão incompatível aa980bd ficou bloqueada antes de acessar o banco ou a fila. A correção foi exercitada em uma cópia independente. Na volta à versão compatível, o esquema da 0041 ficou preservado. O saldo final foi **uma captura de R$ 149,90**, com R$ 7,50 de comissão e R$ 142,40 para a loja. A fila terminou vazia.

## Limites que permanecem

- O [parecer A3](A3.md) limita a generalização de índices e planos de consulta para volumes diferentes. A prova complementar de migração usou um pedido já aberto em 0034 e conferiu seu conteúdo em 0040 antes de encerrá-lo. O ensaio complementar com 0040 e 0041 também preservou a compra e a reserva. Em ambos os percursos, o pedido terminou com uma captura de R$ 149,90 e fila encerrada.
- O teste de bloqueio do simulador é uma prova da configuração fechada, sem integração com instituições de pagamento.
- O cancelamento individual de campanha continua exigindo o valor completo. O fechamento conjunto abaixo do mínimo já trata créditos anteriores. Alterar essa política de campanha requer uma decisão comercial.
- A versão de referência da auditoria continua preservada, inclusive se a nova revisão for adotada mais tarde. As simulações não substituem avaliação humana ou homologação comercial.
