# Terceira avaliação do marketplace de uniformes de futebol

**22 de dezembro de 2026 · Revisão do planejamento após a integração dos 20 critérios**

**Parecer.** Recomendo manter a arquitetura, a stack e as oito entregas. Os **20 critérios anteriores estão incorporados** e têm um marco de verificação. A nova leitura identificou **oito decisões a completar** e **onze testes adicionais**. A prioridade é fechar as regras de dinheiro, corte e recuperação antes de expor clientes a esses fluxos. A fundação pode seguir a sequência proposta quando o plano for aprovado.

O caso mais revelador envolve um pedido de R$ 200. Duas devoluções de R$ 100 podem ser perfeitamente corretas se cancelarem duas camisas. Se ambas cancelarem a mesma camisa, a conferência do saldo total ainda passa. A diferença aparece na quantidade que permanece cancelável em cada linha.

| Área | Critérios anteriores localizados | Resultado após contestação |
| --- | --- | --- |
| [Backend](#backend) | B1 a B7 | 3 decisões e 3 testes. Cancelamento por unidade, cobrança durante suspensão e autorização de corte |
| [Frontend](#frontend) | F1 a F6 | 3 decisões e 4 testes. Retomada do estorno, resposta antiga e edição de peças personalizadas |
| [Infraestrutura](#infraestrutura) | I1 a I7 | 2 decisões e 4 testes. Credenciais substituídas e trabalho físico depois da cópia |

[Ordem das entregas](#ordem-das-entregas) · [Rastreabilidade dos 20 critérios](#rastreabilidade-dos-20-critérios) · [Método e limites](#método-e-limites)

Uma **decisão** define o que o produto deve fazer em uma situação ainda ambígua. Um **teste adicional** exercita uma regra já estabelecida ou uma escolha técnica que precisa de confirmação. Os códigos D1–D8 e T1–T11 identificam os novos casos neste relatório. As referências de linha apontam para o [plano atualizado](arquitetura-marketplace-2026-2027.md).

## Backend

### D1. Um cancelamento por unidade elegível

**Entrega 03 · Comercial e financeiro · B2, linhas 194–198, 325, 606 e 623–624.** O plano liga estorno e linha, deduplica eventos e protege o saldo global. Dois atendentes ainda podem abrir solicitações diferentes para a mesma camisa branca de R$ 100. A outra camisa, azul, também custou R$ 100. Cada solicitação possui sua própria chave e ambas cabem nos R$ 200 recebidos.

**Decisão proposta.** Ao aceitar um cancelamento, verificar e comprometer na mesma transação a quantidade ainda cancelável da linha e o direito ao reembolso desse cancelamento. Uma falha do provedor pode exigir retomar a devolução pendente. Ela não recria automaticamente a peça cancelada. Manter a possibilidade de abatimento sem retirada de peça prevista em B2.

**Contraprova calculada.** Modelei dois atendentes, A e B. Cada um primeiro lê a disponibilidade e depois tenta registrar o cancelamento. Existem seis ordens possíveis em que cada leitura precede seu registro. Comparei três regras e repeti o cálculo com uma peça diferente por atendente.

| Regra do modelo | Resultados indevidos ao disputar a mesma branca | Resultados indevidos ao cancelar uma de cada cor |
| --- | ---: | ---: |
| Conferir somente saldo global | 6 de 6 | 0 de 6 |
| Usar a quantidade que o atendente leu, sem revalidar na gravação | 4 de 6 | 0 de 6 |
| Condicionar a gravação à quantidade e ao saldo ainda disponíveis | 0 de 6 | 0 de 6 |

Na segunda regra, as quatro falhas ocorrem quando ambos leem antes de qualquer gravação. São contagens de um modelo simplificado, sem interpretação estatística. **Prova a executar** com duas conexões reais do PostgreSQL e uma barreira antes de gravar. Na disputa pela branca, exigir uma baixa, R$ 100 comprometidos e a azul intacta. No controle, exigir duas baixas e R$ 200 comprometidos. Ver [coordenação de gravações concorrentes no PostgreSQL](https://www.postgresql.org/docs/19/explicit-locking.html).

### D2. O que acontece com um link de pagamento durante a suspensão?

**Definir na entrega 02, testar na 03 e concluir o atendimento na 06 · Plataforma e financeiro · B4, linhas 346–357, 581–590 e 629–637.** O texto recusa uma nova compra e concilia um pagamento recebido. Entre esses estados existe o pedido já criado e ainda sem pagamento. A política precisa separar suspensão comercial de incidente de segurança.

| Momento da suspensão | Política inicial que recomendo validar com a operação |
| --- | --- |
| A tarefa ainda não criou a cobrança | Revalidar a situação da loja ao executar. Reter a emissão até decisão autorizada, registrar o motivo e respeitar o prazo da reserva |
| O link foi emitido e ainda pode ser utilizado | Suspender a reapresentação. Se a política exigir o bloqueio, solicitar expiração quando suportada e consultar o resultado. Ocultar o botão não invalida o link já entregue |
| O provedor confirma o dinheiro durante a suspensão | Registrar a captura uma vez, conferir a reserva e abrir resolução quando a entrega estiver impedida. Manter atendimento à titular |

A [expiração de uma sessão aberta no Stripe Checkout](https://docs.stripe.com/api/checkout/sessions/expire) ilustra uma opção de adaptador. A capacidade real depende do intermediador escolhido. No simulador, inverter a ordem da expiração e da captura e conferir dinheiro, estoque e atendimento nos dois resultados.

### D3. Da ordem emitida ao primeiro corte

**Entrega 05 · Confecção e produção · B2 e B7, linhas 196–198, 551–554 e 564–568.** O plano exige uma ordem original por lote, registra o consumo de recursos na emissão e orienta o operador a conferir a autorização. Falta fechar o intervalo entre a consulta da autorização e o registro do início, inclusive quando a grade muda depois da emissão.

- **Se a suspensão vencer**, recusar o início na revisão antiga. Havendo cancelamento de uma azul, conferir novamente 14 azuis e 10 brancas. Vincular a retomada à ordem existente, registrar a nova revisão e ajustar uma única vez os recursos que ainda podem ser liberados. Com 15 azuis e 9 brancas, o mínimo continua impedindo a retomada.
- **Se o registro de início vencer**, interromper o restante afetado e conferir com a bancada o que foi realmente cortado. Preservar a origem e registrar a decisão física para cada peça em dúvida.

**Prova.** Fazer o registro de início e a suspensão concorrerem pela mesma ordem e revisão. Exercitar as duas sequências de confirmação, reapresentar o ajuste e conferir que não há segunda ordem original nem consumo ou devolução duplicados. A autorização no software precisa do procedimento humano de parada.

### Testes adicionais de backend

| Caso | Alteração mínima na prova de aceite |
| --- | --- |
| **T1 · Cupom vence durante o checkout** · L240, 543, 631–635, 656 | Avançar o relógio entre a revisão de R$ 90 e o envio. Honrar o total ainda garantido ou exigir confirmação de R$ 100 antes de cobrar. A repetição de um pedido já fechado recupera o valor original. A proposta aplica a regra de [confirmar os dados relevantes](https://cheatsheetseries.owasp.org/cheatsheets/Transaction_Authorization_Cheat_Sheet.html) |
| **T2 · Mesma chave, outra revisão** · L615, 663–682 | Aprovar a revisão 2 e perder a resposta. A repetição exata autorizada recupera a 2. Incluir prova e `If-Match` nos parâmetros comparados. Reutilizar a chave mudando apenas a revisão para 3 gera `409` por divergência, sem aceitar a 3. Uma intenção nova com revisão vencida mantém `412` |
| **T3 · Capacidade exatamente preenchida** · L558–562 | Manter a sobreposição de horários de B6 e diminuir a segunda demanda de seis para quatro. O pico passa de 12 para 10 unidades por hora. Ambas as reservas devem caber. Isso distingue capacidade compartilhada de uma simples proibição de sobreposição |

## Frontend

### D4. Retomar uma devolução cujo protocolo se perdeu

**Entregas 03 e 06 · Financeiro e atendimento · F2, linhas 615–624, 665, 766–784 e 1378.** O plano recupera uma compra pela intenção e acompanha o estorno quando o protocolo chega. Uma compra pode ter vários ajustes. Saber qual é o pedido não basta para distinguir qual devolução foi solicitada.

Uma atendente solicita R$ 30 de abatimento em uma venda de R$ 100. A API aceita, mas o `202` se perde. Outra devolução de R$ 30 ainda caberia no saldo. D1 protege a quantidade cancelável e aqui nenhuma peça foi cancelada.

**Decisão proposta.** Dar à solicitação uma referência recuperável pela pessoa autorizada no histórico daquele pedido. Mostrar motivo, montante e situação antes de oferecer outra ação. A referência não concede acesso. A mesma solicitação recupera o estado registrado. Uma segunda devolução legítima requer nova intenção, mesmo com valor igual.

**Prova.** Perder o `202`, recarregar o extrato, localizar a solicitação por teclado e leitor de tela e acompanhar o resultado. Exigir uma reserva inicial de R$ 30 e uma única devolução no simulador. Repetir deliberadamente com um segundo ajuste válido e conferir dois lançamentos separados.

### D5. Voltar à mesma campanha com outra escolha

**Entrega 04 · Escalação · F3, linhas 738–740 e 786–790.** A regra protege a campanha B de uma resposta tardia da A. O teste abaixo volta à campanha de origem antes de a resposta chegar.

1. Pedir a 10 em A. O servidor recusa a disputa, mas a resposta permanece em trânsito.
2. Navegar para B, voltar a A, escolher a 11 e receber a confirmação.
3. Só então entregar o `409` da tentativa pela 10.

Loja, conta, campanha e inscrição coincidem novamente. **Decisão proposta.** Associar mensagens, foco e rascunho à tentativa ainda vigente. A resposta antiga pode provocar a revalidação da consulta de A. Ela não deve substituir a 11, anunciar o erro superado ou tirar o foco. Repetir sem a segunda tentativa e conferir que o conflito pertinente continua comunicado. As [chaves de consulta](https://tanstack.com/query/latest/docs/framework/react/guides/query-keys) separam os dados de recursos diferentes. A tela também precisa distinguir intenções sucessivas sobre o mesmo recurso.

### D6. Duas camisas iguais no catálogo e diferentes na estampa

**Entrega 03 · Produto e carrinho · F4, linhas 57, 194, 1372–1373, 1408 e 1450.** A confirmação de cor e SKU já cobre a troca de variante. Duas camisas azuis M podem compartilhar o SKU e levar estampas diferentes. Definir se a oferta admite as duas personalizações na mesma compra.

**Recomendação.** Se admitir, vincular prévia, edição, quantidade e resumo a uma linha identificável. Alterar “BIA 11” para “BIA 12”, atrasar as imagens e inverter a entrega das prévias. Conferir que “ANA 10” continua intacta após recarregar, confirmar e emitir o comprovante. Em outro ensaio, remover uma das duas linhas. Se a oferta restringir essa combinação, avisar antes de incluir a segunda peça e preservar a primeira.

### Testes adicionais de frontend

| Caso | Alteração mínima na prova de aceite |
| --- | --- |
| **T4 · Lojas homônimas** · L1364, 1379 e 1416 | Na moderação a 320 px, exibir também o subdomínio ou identificador inequívoco acessível. Inverter a fila enquanto o diálogo está aberto. A confirmação deve usar o ID apresentado ao operador. Verificar o resultado nas duas lojas |
| **T5 · Resposta negativa fora de ordem** · L631–637, 754 e 775–784 | Reter uma consulta que ainda não encontrou o pedido. Confirmá-lo em outra aba e depois soltar a resposta antiga. Ao retomar, revalidar a mesma intenção. Um sucesso já conhecido não deve regredir. Sem certeza, indicar pendência. A unicidade de B1 continua protegendo a compra |
| **T6 · Primeira execução adiada** · L768, 784 e 821 | Com a rede já indisponível, tentar um estorno. Reconectar e exigir zero escritas até nova confirmação. Repetir com um envio que saiu antes da queda e recuperar o estado por D4. [Modo de rede e repetição são opções distintas de useMutation](https://tanstack.com/query/latest/docs/framework/react/reference/useMutation). Um teste com `retry: false` sozinho não demonstra essa regra |
| **T7 · Duas provas chamadas revisão 3** · L150–157, 239, 663 e 794–798 | Mostrar os grupos e as quantidades abrangidos no aceite visual e textual. Se o aceite é por grupo, aprovar as 15 azuis mantém as dez brancas pendentes. Se é conjunto, impedir confirmação enquanto faltar um grupo. Preservar a política da oferta |

## Infraestrutura

### D7. A recuperação pode restaurar uma forma de acesso substituída

**Entrega 07 · Plataforma e operação · I3, linhas 331 e 1204–1218.** O plano já invalida sessões, convites e links restaurados. O ensaio anterior revogava o papel administrativo. Aqui o vínculo continua válido, mas a forma de entrar na conta mudou.

| Instante | Variação da prova de restauração |
| --- | --- |
| 10h00 | Ponto recuperável com o cadastro e o canal anterior |
| 10h08 | A titular substitui uma credencial e o canal de recuperação, sem mudar seu papel |
| 10h12 | O operador restaura o ponto das 10h00, invalida as sessões e exige novo login |

**Decisão proposta.** Identificar quais dados de autenticação voltam com a cópia e quais permanecem sob uma autoridade independente. Para os dados recuperados, incluir alterações de fatores e destinatários de recuperação na reconciliação prevista em I3. Se não houver confirmação confiável, reter o acesso duvidoso e reconfirmar a identidade de forma independente.

**Prova.** A credencial retirada continua recusada e nenhum novo link é enviado ao canal antigo. A titular consegue recuperar o acesso pelo canal reconfirmado. Se a identidade for externa, demonstrar que a restauração local preserva a decisão atual dessa autoridade. Conferir as orientações da OWASP sobre [substituição de fatores](https://cheatsheetseries.owasp.org/cheatsheets/Multifactor_Authentication_Cheat_Sheet.html) e [recuperação de contas](https://cheatsheetseries.owasp.org/cheatsheets/Forgot_Password_Cheat_Sheet.html).

### D8. A cópia recuperada não mostra o que já saiu da bancada

**Definir os registros nas entregas 05 e 06, ensaiar na 07 · Confecção, expedição e operador · B7 e I6, linhas 553–568 e 1177–1194.** Uma ordem válida às 10h00 aparece pendente. A costureira corta a peça às 10h08. A perda das 10h12 apaga esse apontamento. Banco e arte podem voltar em perfeita concordância e ainda assim sugerir um segundo corte.

**Decisão proposta.** Antes de liberar os lotes atingidos pela janela de perda, confrontar a fila com as peças identificadas na bancada, as ordens em uso e os comprovantes de expedição disponíveis. Reter divergências por lote ou peça e registrar responsável e motivo da liberação. Uma segunda execução exige a decisão de refação prevista pelo produto.

**Prova.** Repetir o cenário com uma peça cortada e outra já entregue à transportadora. Conferir o destino das duas e comprovar ausência de segundo corte, segundo envio e registro duplicado de consumo. Retirar um comprovante no ensaio seguinte. A peça duvidosa continua retida até resolução. Medir essa conferência no tempo de recuperação.

### Testes adicionais de infraestrutura

| Caso | Alteração mínima na prova de aceite |
| --- | --- |
| **T8 · Aprovação especializada** · L972 e 999–1007 | Em equipe, no segundo PR elegível, alterar um workflow em repositório descartável. Uma aprovação comum sozinha deve deixar o merge bloqueado até a aprovação do responsável elegível. [O GitHub distingue solicitação de aprovação obrigatória](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/customizing-your-repository/about-code-owners#codeowners-and-branch-protection). Preservar o primeiro PR com revisão manual e o modo individual documentado |
| **T9 · Título durante E2E** · L1041–1047 e 1055 | Se houver cancelamento de execuções antigas, distinguir os [grupos de concorrência por workflow e PR](https://docs.github.com/en/actions/how-tos/write-workflows/choose-when-workflows-run/control-workflow-concurrency). Editar e corrigir apenas o título durante E2E. O resultado de título deve acompanhar a edição e a CI do código deve concluir sem cancelamento cruzado |
| **T10 · Troca de branch com volumes existentes** · L833, 842, 861, 888 e 914 | Com Git e Docker, alternar A → B → A com lockfiles diferentes e esquema de dados compatível. Rodar `./dev up` a cada troca. Comprovar versões, geração de contrato e preservação do pedido local. Um [volume preenchido pode ocultar arquivos da imagem](https://docs.docker.com/engine/storage/volumes/#mounting-a-volume-over-existing-data). Sincronizar as dependências ou renovar apenas os volumes delas |
| **T11 · Reversão após a primeira escrita** · L938–947 e 1055 | Deixar B receber tráfego de ensaio e persistir um estado e uma mensagem antes de falhar. Se A for incompatível, bloquear seu acesso ao tráfego e à fila e ensaiar uma versão corretiva. Na variante compatível, exigir retomada e processamento único. A política de contenção já existe |

## Ordem das entregas

A proposta é acrescentar os exemplos aos casos de aceite existentes, preservando a sequência de 01 a 08. A construção depende da aprovação do planejamento e a redação do livro continua condicionada à aprovação do software.

| Entrega | Prioridade para a equipe |
| --- | --- |
| **01 · Fundação** | Provar instalação após troca de branch (T10), editar o título durante a CI (T9) e verificar a revisão especializada no primeiro PR posterior elegível (T8). Iniciar o caso de repetição com outra revisão na edição de loja (T2) |
| **02 · Duas lojas** | Fechar a política de suspensão com a operação (D2). Diferenciar lojas homônimas no painel (T4) |
| **03 · Venda direta** | Antes de aceitar dinheiro real, provar D1, D2 e D4. Definir a personalização por linha (D6). Ensaiar cupom, duas abas e escrita offline (T1, T5 e T6) |
| **04 · Time** | Repetir D1 no cálculo do mínimo e testar o retorno à campanha com outra tentativa (D5) |
| **05 · Fábrica** | Resolver D3 e identificar as peças que permitirão a conferência de D8. Aplicar T2 à aprovação da arte, testar o limite de capacidade (T3) e demonstrar o escopo do aceite (T7) |
| **06 · Pós-venda** | Encerrar os casos de suspensão e ajuste (D2 e D4). Conferir como identificar a expedição de D8 |
| **07 · Operação** | Exercitar D7 e D8 antes de autorizar a retomada. Testar a reversão após escrita pela versão nova (T11) |
| **08 · Piloto e aceite** | Consolidar provas, responsáveis e pendências dos critérios aplicáveis. Impedir o piloto real enquanto persistirem riscos sem controle de dinheiro, permissão, fabricação ou recuperação |

## Rastreabilidade dos 20 critérios

Cada link leva à seção correspondente do planejamento. **Incorporado** significa que o texto contém a regra e uma prova prevista. A última coluna registra o resultado da nova leitura. Os casos considerados suficientes continuam dependendo de implementação e teste.

| Critério incorporado | Linha inicial | Conclusão da terceira avaliação |
| --- | ---: | --- |
| [B1. Uma tentativa ativa por saldo do pedido](arquitetura-marketplace-2026-2027.md#b1-uma-tentativa-ativa-por-saldo-do-pedido) | 629 | Manter tentativa única. Esclarecer validade da oferta em T1 e estado visual em T5 |
| [B2. Qual camisa saiu da encomenda?](arquitetura-marketplace-2026-2027.md#b2-qual-camisa-saiu-da-encomenda) | 184 | D1 separa cancelamento concorrente de repetição. D3 considera ordem já emitida |
| [B3. Isolamento das tarefas por loja](arquitetura-marketplace-2026-2027.md#b3-isolamento-das-tarefas-por-loja) | 336 | Suficiente para o despacho restrito e a revalidação da autorização previstos |
| [B4. Atendimento durante a suspensão de uma loja](arquitetura-marketplace-2026-2027.md#b4-atendimento-durante-a-suspensão-de-uma-loja) | 346 | D2 fecha o intervalo anterior ao pagamento |
| [B5. Uma revisão por confirmação](arquitetura-marketplace-2026-2027.md#b5-uma-revisão-por-confirmação) | 671 | T2 combina a precondição com a chave de operação |
| [B6. Duas campanhas disputam a mesma bancada](arquitetura-marketplace-2026-2027.md#b6-duas-campanhas-disputam-a-mesma-bancada) | 558 | T3 verifica a igualdade exata com o limite |
| [B7. Uma ordem impressa pode perder a validade](arquitetura-marketplace-2026-2027.md#b7-uma-ordem-impressa-pode-perder-a-validade) | 564 | D3 protege o início do corte. D8 confere a retomada física |
| [F1. Conferir a arte antes de aprovar](arquitetura-marketplace-2026-2027.md#f1-conferir-a-arte-antes-de-aprovar) | 792 | T7 exercita a abrangência do aceite, já prevista |
| [F2. Retomar a compra sem ter recebido o protocolo](arquitetura-marketplace-2026-2027.md#f2-retomar-a-compra-sem-ter-recebido-o-protocolo) | 773 | T5 e T6 ampliam as falhas de rede. D4 estende o mecanismo ao estorno |
| [F3. Uma resposta tardia pertence à campanha de origem](arquitetura-marketplace-2026-2027.md#f3-uma-resposta-tardia-pertence-à-campanha-de-origem) | 786 | D5 acrescenta a intenção vigente após voltar ao mesmo contexto |
| [F4. Cor escolhida e imagem atrasada](arquitetura-marketplace-2026-2027.md#f4-cor-escolhida-e-imagem-atrasada) | 1406 | D6 distingue personalizações que podem compartilhar o SKU |
| [F5. A última peça sai da fila](arquitetura-marketplace-2026-2027.md#f5-a-última-peça-sai-da-fila) | 1410 | Suficiente para o foco e o anúncio ao retirar a última linha |
| [F6. Suspender a loja certa em tela estreita](arquitetura-marketplace-2026-2027.md#f6-suspender-a-loja-certa-em-tela-estreita) | 1414 | T4 confirma o alvo quando o nome não basta |
| [I1. Proteger o primeiro PR a partir da base vazia](arquitetura-marketplace-2026-2027.md#i1-proteger-o-primeiro-pr-a-partir-da-base-vazia) | 1003 | T8 comprova o bloqueio da revisão especializada no modo equipe |
| [I2. O título exige validação explícita](arquitetura-marketplace-2026-2027.md#i2-o-título-exige-validação-explícita) | 1043 | T9 verifica a independência entre os workflows |
| [I3. Preservar as revogações após restaurar](arquitetura-marketplace-2026-2027.md#i3-preservar-as-revogações-após-restaurar) | 1204 | D7 amplia o conjunto de dados cuja recuperação exige revalidação |
| [I4. Impedir duas instalações ativas](arquitetura-marketplace-2026-2027.md#i4-impedir-duas-instalações-ativas) | 1196 | Suficiente para o isolamento e o retorno do host antigo |
| [I5. Promover a versão homologada como um conjunto](arquitetura-marketplace-2026-2027.md#i5-promover-a-versão-homologada-como-um-conjunto) | 1075 | Suficiente para recusar imagens de versões diferentes. T11 trata do que acontece após a promoção |
| [I6. Até que instante os dados podem voltar juntos?](arquitetura-marketplace-2026-2027.md#i6-até-que-instante-os-dados-podem-voltar-juntos) | 1190 | O ponto comum de banco e arquivos já está previsto. D8 acrescenta a realidade da oficina |
| [I7. Migração aditiva sob disputa](arquitetura-marketplace-2026-2027.md#i7-migração-aditiva-sob-disputa) | 943 | Suficiente para a disputa de bloqueio. T10 e T11 tratam de outros momentos do ciclo de entrega |

## Método e limites

Os mesmos três agentes participaram das duas rodadas em cada área. Primeiro, cada um releu uma parte do plano atualizado de forma independente. Depois, cada um recebeu hipóteses dos colegas para tentar refutá-las no texto. Cada área foi encerrada antes da seguinte. A coordenação conferiu os resultados, eliminou duplicações e distinguiu decisões de novos casos de teste.

| Área | Revisor A | Revisor B | Revisor C | Efeito da segunda rodada |
| --- | --- | --- | --- | --- |
| Backend | Dinheiro e pedidos | Autorização e contrato | Concorrência e fábrica | Os três mantiveram D1. A validade do cupom gerou divergência. Foi classificada como detalhe de aceite porque o plano já preserva valores acordados |
| Frontend | Arte e personalização | Painéis e acessibilidade | Navegação e estado | A resposta negativa atrasada ficou como regressão de interface. B1 já protege a cobrança. A recuperação de um ajuste continuou como decisão própria |
| Infraestrutura | Proteção e entrega | Recuperação e acesso | Docker e reversão | A reversão insegura já exige contenção. Foi mantido o teste após uma escrita nova. Credenciais e efeitos físicos permaneceram em aberto |

**Verificação realizada.** Comparei os identificadores do [relatório anterior](segunda-avaliacao-marketplace.md) com o plano vigente e sua matriz das linhas 1257–1270. Conferi no modelo os seis ordenamentos de D1, os picos de capacidade de T3 e a coincidência dos identificadores de D5. Não executei a aplicação, as políticas do GitHub, o banco, o navegador ou o plano de recuperação. O software permanece na etapa de planejamento.

**Versão examinada.** Arquivo de 1.618 linhas com SHA-256 `a9845b9801b952c896d0ade1e7176081ec2dc124fcb50d4da1335221cfe742d2`. As linhas do relatório anterior pertencem à versão anterior à integração.
