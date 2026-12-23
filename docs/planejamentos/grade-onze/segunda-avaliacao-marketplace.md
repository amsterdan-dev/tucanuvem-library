# Segunda avaliação do marketplace de uniformes de futebol

**22 de dezembro de 2026 · Planejamento · Parecer para decisão**

**Recomendo manter a arquitetura e incorporar as condições de aceite abaixo ao planejamento antes de aprová-lo.** O domínio já justifica DDD. Quando a loja devolve R$ 100, a contabilidade consegue informar o saldo. Para saber se a fábrica pode cortar o tecido, a equipe ainda precisa descobrir qual peça foi cancelada e qual mínimo o time contratou. Essa separação de responsabilidades é o melhor argumento para os módulos propostos.

Foram selecionados **20 pontos de decisão e teste** em três áreas. A prioridade indica quando cada um precisa estar resolvido. Parte dos pontos reforça controles que o plano já prevê.

| Área | Principal risco a resolver | Evidência decisiva |
| --- | --- | --- |
| [Backend](#backend) · 7 pontos | Duas tentativas podem cobrar a mesma dívida. Um estorno pode alterar o lote sem que o saldo revele qual peça mudou | Duas abas resultam em uma cobrança. Três devoluções de mesmo valor produzem as três grades corretas |
| [Frontend](#frontend) · 6 pontos | A confirmação pode enviar a versão atual enquanto a pessoa vê uma arte antiga | Atrasar a imagem, inverter respostas e demonstrar que só a revisão conferida pode ser aprovada |
| [Infraestrutura](#infraestrutura) · 7 pontos | Recuperar dados pode reativar privilégios ou uma segunda instalação | Restaurar, reconectar a máquina anterior e comprovar um único emissor autorizado e a manutenção das revogações |

**Decisão imediata.** Registrar no plano o que será provado em cada entrega. As decisões que envolvem a confecção, o meio de pagamento e o operador têm marcos próprios no [roteiro de aceite](#roteiro-de-aceite). O original continua intacto. A construção depende da aprovação do plano. O livro começa após a aprovação do software.

**O que preservar.** Monólito modular em Python e FastAPI, camadas dentro de cada contexto, PostgreSQL e TDD. No frontend, TypeScript, React, TanStack Start, Router e Query, Orval a partir de OpenAPI e Vite+ sem ESLint. Preservar a direção visual inspirada no CSS Design Awards na vitrine, na conta e nos dois painéis. Continuar com Git e Docker como requisitos do desenvolvimento e GitHub Actions para a entrega.

**O que simplificar.** Retirar da orientação visual a espera pela imagem para atualizar a cor escolhida. Evitar uma segunda reserva de número por peça do mesmo atleta. Para a agenda, as cobranças e a retomada de tarefas, começar com as transações e os processos já previstos. Nenhum achado exige um novo serviço ou uma assinatura adicional para desenvolver.

[Como foi feita a revisão](#como-foi-feita-a-revisão)

## Backend

**Parecer.** Conservar os módulos por contexto e o PostgreSQL com transações locais. As correções de maior impacto estão nas transições entre pedido, pagamento e produção. Elas cabem nos módulos existentes.

### B1 · Duas abas podem tentar cobrar o mesmo saldo

**Bloqueio antes de dinheiro real · Financeiro · Linhas 550–557, 564–574 e 1379.** O plano já trata a repetição da mesma chave e o saldo já quitado. Ainda permite duas interpretações enquanto o pagamento está em processamento. Duas abas usam chaves diferentes para pagar os mesmos R$ 100 do mesmo pedido. Os dois pedidos HTTP são distintos, mas a dívida é uma só.

**Mudança proposta.** Vincular uma única tentativa ativa ao saldo do pedido na mesma transação que cria a tarefa de cobrança. Proteger a decisão com bloqueio do pedido ou [unicidade condicional no PostgreSQL](https://www.postgresql.org/docs/19/indexes-partial.html). Se o resultado estiver incerto, devolver o protocolo existente até resolução. Uma nova tentativa requer falha ou cancelamento comprovado da anterior e saldo ainda em aberto. [Idempotência no provedor](https://docs.stripe.com/api/idempotent_requests) e [reutilização da intenção de pagamento](https://docs.stripe.com/payments/payment-intents) cobrem problemas diferentes.

**Prova.** Duas conexões enviam chaves diferentes simultaneamente. Exigir um protocolo ativo, uma tarefa inicial e uma só cobrança efetiva no simulador. Em outro ensaio, entregar duas capturas de R$ 100 com identificadores financeiros realmente distintos. Registrar os R$ 200 recebidos, atender uma compra e mostrar os R$ 100 excedentes para resolução. Deduplicar as duas capturas esconderia dinheiro.

### B2 · O mesmo estorno pode liberar ou bloquear a fábrica

**Bloqueio antes da liberação coletiva · Campanhas, Comercial e Financeiro · Linhas 137–142, 150–165, 224–227, 511–515 e 555–559.** O plano permite estornar uma peça e exige mínimo por grupo. Falta explicitar o vínculo entre o ajuste financeiro e a quantidade que a fábrica ainda deve produzir.

O exemplo parte do lote do plano após a inclusão da décima branca, com 15 azuis e 10 brancas. Uma das compras contém uma camisa de cada cor, de R$ 100 cada. As três opções abaixo devolvem R$ 100 e deixam o mesmo valor líquido nessa compra. O mínimo vale por cor e arte, com a mesma arte dentro de cada cor.

| Motivo | Azuis | Brancas | Valor líquido da compra | Mínimo de 10 por grupo |
| --- | ---: | ---: | ---: | --- |
| Cancelamento da azul | 14 | 10 | R$ 100 | Atendido |
| Cancelamento da branca | 15 | 9 | R$ 100 | Bloqueado |
| Abatimento sem cancelar peças | 15 | 10 | R$ 100 | Atendido |

**Mudança proposta.** Registrar motivo, linhas e quantidades afetadas. Recalcular elegibilidade, revisão da grade e reservas quando mudar a obrigação de fabricar. Um abatimento mantém a peça se esse for o acordo. Antes do corte, uma alteração da grade exige nova conferência. Depois de iniciado o corte, preservar a ordem original e seguir a decisão de exceção da linha 515.

**Prova.** Executar as três alternativas em campanhas independentes e repetir cada evento. O mínimo deve bloquear apenas o segundo caso. A liberação continua condicionada aos demais aceites e à capacidade. O mesmo evento não pode descontar uma peça duas vezes.

### B3 · Quem descobre a loja de uma tarefa pendente?

**Bloqueio antes do primeiro trabalhador que atenda várias lojas · Plataforma · Linhas 307, 316, 554–557, 566, 574 e 1028.** O plano fecha consultas privadas sem contexto. Um consumidor de fila ainda precisa descobrir para qual loja trabalhar. Dar ao consumidor acesso global ao conteúdo privado enfraqueceria a separação pretendida.

**Mudança proposta.** Permitir ao despachante ler somente os identificadores de roteamento e de posse necessários, com origem validada. Abrir uma transação com o contexto da loja e então buscar a tarefa privada. Separar comandos delegados por uma pessoa de obrigações da plataforma. [Guia da OWASP para trabalho assíncrono](https://cheatsheetseries.owasp.org/cheatsheets/Multi_Tenant_Security_Cheat_Sheet.html) e [políticas de linha do PostgreSQL](https://www.postgresql.org/docs/19/ddl-rowsecurity.html).

**Prova.** Alternar A e B na mesma conexão. Retirar de uma funcionária a autorização para exportar antes da execução. A exportação deve ser recusada e a conciliação financeira pendente deve continuar. O despachante não lê o conteúdo privado de nenhuma loja.

### B4 · O pós-venda precisa sobreviver à suspensão da loja

**Bloqueio antes do piloto com vendas · Plataforma e Atendimento · Linhas 73, 87, 314–315, 340, 566 e 1029–1032.** A regra de negar o host suspenso é clara. A lacuna é o caminho autorizado da compradora que já pagou. Não dá para concluir que o plano cancela os webhooks, nem que já existe um canal alternativo.

**Mudança proposta.** Publicar uma política por situação da loja, separando compra nova, pedido anterior, atendimento, estorno, conciliação e exposição pública. Prever um canal autenticado do marketplace para a titular consultar o pedido com dados mínimos e abrir ocorrência. A suspensão comercial pode exigir regras mais restritas em caso de incidente de segurança.

**Prova.** Suspender entre pagamento e aviso. Bloquear nova venda e retirar o item da busca. Registrar o recebimento uma vez, permitir atendimento à titular e negar a consulta de outra cliente.

### B5 · Aprovar exatamente a revisão exibida

**Correção prioritária na entrega 01 · API · Linhas 599–606, 635–638 e 1086–1087.** O documento já exige `428` na ausência da precondição e `412` para versão vencida. Resta definir o subconjunto aceito de `If-Match`. A [RFC 9110](https://www.rfc-editor.org/rfc/rfc9110.html#section-13.1.1) permite curinga, que verifica existência, e lista de etiquetas. Para aprovar uma prova específica, recomendo exigir uma única etiqueta forte correspondente à leitura.

**Prova.** Com corpo válido, pessoa autorizada e uma intenção nova, testar cabeçalho ausente, curinga, lista, etiqueta fraca, etiqueta válida antiga e atual. Documentar a recusa dos formatos insuficientes em OpenAPI. Somente a revisão atual pode gravar. Tratar a ausência de forma específica para cumprir o [428 previsto](https://www.rfc-editor.org/rfc/rfc6585.html#section-3) sem converter todos os [erros de validação do FastAPI](https://fastapi.tiangolo.com/tutorial/handling-errors/) nesse status.

### Duas provas para a fábrica

| Item | Parecer após contestação | Prova antes de concluir a entrega 05 |
| --- | --- | --- |
| **B6 · Agenda compartilhada** · L158, 194, 226, 512–517 | A capacidade já é uma regra. Falta testar campanhas diferentes que disputam o mesmo intervalo. Definir unidade, recurso e limites de horário | Uma bancada comporta dez unidades por hora. Cada lote usa seis por hora, um das 8 às 10 e outro das 9 às 11. Das 9 às 10, a demanda é 12. Sem remanejamento, só um pode obter a reserva inteira. O lote recusado não retém recursos. Iniciar o segundo às 10 permite ambos |
| **B7 · Ordem impressa antiga** · L141, 159, 515, 1076 e 1380 | Confirmar com a confecção como a bancada recebe uma suspensão. É uma decisão operacional. Evitar automação industrial fora do escopo | Imprimir a revisão 2 e suspendê-la antes de iniciar o corte. Demonstrar como o operador percebe o bloqueio. Se o corte já começou, manter a revisão e registrar a decisão de reaproveitamento ou refação |

**Hipótese descartada.** Uma segunda camisa da mesma atleta no mesmo elenco reutiliza a atribuição do número. As linhas 324, 487–489 e 999–1001 já distinguem atribuição e inclusão de peça. Completar o exemplo da resposta de inclusão em OpenAPI e preservar o `409` para outra inscrição. Também não se sustenta que os módulos fariam commits independentes. A coordenação da transação já está indicada nas linhas 393–399.

## Frontend

**Parecer.** Manter a organização por funcionalidade e a integração TanStack Start, Query e Orval. O ponto mais sensível da interface é garantir que a informação vista, a ação confirmada e a resposta exibida pertençam ao mesmo contexto.

### F1 · A versão aprovada precisa ser a que a pessoa conseguiu conferir

**Prova obrigatória antes de aprovar arte · Criação e Campanhas · Linhas 140, 157, 600, 612, 689, 695 e 1197.** A conferência do ETag permite recusar uma edição baseada em dados desatualizados. Ele pode estar correto para a revisão 3 enquanto a imagem na tela ainda exibe o patrocinador da revisão 2. Nessa situação, a confirmação passa na API, mas a pessoa viu outra arte.

**Mudança proposta.** Vincular o identificador da prova, as revisões da arte e da grade, os arquivos, a descrição acessível e a ação de aprovar. Uma revisão nova invalida a indicação de que a anterior está pronta para aceite. Liberar a ação somente quando a representação escolhida para conferência estiver disponível e identificada. Na comparação, sinalizar com clareza qual revisão será aprovada. O servidor ainda verifica a revisão no envio. Ver [confirmação dos dados relevantes de uma transação](https://cheatsheetseries.owasp.org/cheatsheets/Transaction_Authorization_Cheat_Sheet.html) e [carregamento da imagem](https://developer.mozilla.org/en-US/docs/Web/API/HTMLImageElement/decode).

**Prova.** Mostrar a frente da versão 3 e atrasar as costas da mesma versão, entregar uma resposta da 2 fora de ordem e simular falha na nova imagem. Nenhum desses estados pode autorizar a 3 com base na 2. Repetir com descrição equivalente atualizada, teclado e leitor de tela. Preservar a possibilidade de aprovação acessível.

### F2 · A cobrança começou, mas o protocolo não chegou

**Bloqueio antes de dinheiro real · Checkout · Linhas 530–538, 550–551, 564 e 690–692.** O plano orienta consultar o protocolo. Se a primeira resposta se perder e a página recarregar, a cliente pode não ter recebido esse protocolo. A deduplicação do servidor é necessária e precisa de uma forma de retomada no cliente.

**Mudança proposta.** Associar a intenção ao pedido antes do primeiro envio. Prever uma consulta autenticada por referência opaca no contrato, ou uma forma equivalente de localizar a tentativa ativa no histórico da conta e da loja. A referência não concede acesso. Evitar dados financeiros, segredos ou credenciais na URL. Um resultado inconclusivo não autoriza gerar outra cobrança automaticamente.

| Falha injetada no ensaio | Resultado esperado |
| --- | --- |
| A conexão cai antes de a API receber a compra | A consulta distingue ausência confirmada de indisponibilidade. A pessoa pode tentar de novo conscientemente com a mesma intenção |
| O banco confirma e a resposta se perde | Após recarregar e autenticar, recuperar o pedido e o estado da tentativa existente |
| A consulta de recuperação falha | Apresentar a pendência e uma via de atendimento. Nenhuma nova cobrança automática |
| Outra conta abre a mesma máquina | Não exibir nem recuperar a operação da conta anterior |

**Critério conjunto com B1.** Uma compra concluída continua com um pedido, uma obrigação financeira e uma entrega, inclusive depois de recarregar a página.

### F3 · A resposta da campanha A não deve interromper quem já está na B

**Correção prioritária na entrega 04 · Escalação · Linhas 419, 428–431, 662–664 e 679.** As consultas já distinguem os recursos. A lacuna é o efeito local de uma resposta tardia, dentro da mesma sessão e da mesma loja.

**Prova.** Solicitar a camisa 10 em A, navegar para B e preencher o nome. Entregar o `409` de A. Atualizar a consulta de A quando necessário, sem reescrever o nome, exibir erro ou mover o foco em B. Repetir permanecendo em A e exigir o aviso. Associar rascunhos e efeitos à combinação de campanha e inscrição. [Identidade de consultas no TanStack Query](https://tanstack.com/query/latest/docs/framework/react/guides/query-keys) e [isolamento do estado de formulários no React](https://react.dev/learn/preserving-and-resetting-state).

### O que acrescentar à revisão visual

Manter shadcn/ui, Motion e Impeccable. Acrescentar três cenários ao inventário existente. São refinamentos dos testes de interação e acessibilidade. O relatório não atribui nota visual a telas que ainda não foram construídas.

| Cenário | Decisão ou prova |
| --- | --- |
| **F4 · Troca de cor com rede lenta** · Vitrine, L693, 1193 e 1222 | Atualizar de imediato a seleção, o nome acessível da cor e a variante disponível. Se a foto nova demorar, identificar a prévia pendente e retirar a foto anterior da área de confirmação. Testar três trocas rápidas, respostas em ordem inversa e falha da última foto. A cor anunciada antes da confirmação e o SKU no carrinho precisam coincidir |
| **F5 · Última peça da fila** · Confecção, L703, 1198 e 1223 | Confirmar a penúltima e a última peça usando teclado. O botão de origem desaparece. Direcionar o foco para a linha seguinte ou para o resumo da fila vazia e anunciar o resultado uma vez. Repetir com movimento reduzido. [Orientação do W3C para diálogos](https://www.w3.org/WAI/ARIA/apg/patterns/dialog-modal/) |
| **F6 · Moderação em tela estreita** · Plataforma, L613, 1200 e 1234 | Testar a suspensão de uma loja a 320 px CSS equivalentes, inclusive em 1280 px com zoom de 400%. Conferir o nome da loja, as consequências, os botões de cancelar e confirmar e o foco visível. Avaliar separadamente tabelas que precisem de duas dimensões. [Refluxo](https://www.w3.org/WAI/WCAG22/Understanding/reflow.html) e [foco desobstruído](https://www.w3.org/WAI/WCAG22/Understanding/focus-not-obscured-minimum.html) |

**Hipótese descartada.** A recomendação de destacar o escudo no convite não autoriza mostrar dados privados antes do login. A linha 677 já veda a exposição. Interpretar a linha 1191 como orientação para o estado autorizado, mantendo a entrada pública com identidade da loja.

## Infraestrutura

**Parecer.** Manter Docker em desenvolvimento e produção, comandos curtos com `./dev`, GitHub Actions e entrada na `main` somente por PR. Os dois riscos mais graves aparecem na retomada após perda da instalação. A equipe precisa provar que há uma única instalação autorizada e que ninguém recuperou acesso indevido.

### I1 · O primeiro PR precisa de revisão com a base ainda vazia

**Ajuste de procedimento na entrega 01 · Mantenedores · Linhas 863, 889–892, 926 e 1084–1088.** A proteção por PR já vem antes de qualquer arquivo. A base inicial, porém, ainda não contém `CODEOWNERS`. O [GitHub usa o arquivo da branch de base](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/customizing-your-repository/about-code-owners) para solicitar revisões.

1. Proteger a base vazia como planejado. No primeiro PR, solicitar manualmente a revisão especializada em equipe. No modo individual, registrar a ausência de segunda aprovação humana, preservando PR e verificações.
2. Manter o PR em rascunho durante a preparação. Obter resultados reais, conferir os nomes estáveis e a [aplicação de origem](https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-rulesets/available-rules-for-rulesets) e tornar os checks obrigatórios antes do squash. O [GitHub exige sucesso nos últimos sete dias](https://docs.github.com/en/pull-requests/how-tos/merge-and-close-pull-requests/troubleshooting-required-status-checks) no repositório para configurar o check obrigatório.
3. Em repositório descartável autorizado, reproduzir desde a base vazia. Uma revisão posterior com E2E vermelho precisa impedir o merge. Corrigir, conferir o SHA corrente e concluir por squash. No segundo PR elegível, já fora de rascunho e alterando arquivo coberto, verificar a solicitação automática em modo equipe.

### I2 · Uma validação de título pulada pode parecer verde

**Correção prioritária antes do primeiro merge · CI · Linhas 896, 917, 926, 943 e 1373.** O título já é obrigatório e a edição já dispara nova validação. O agregador geral examina apenas os jobs do seu próprio workflow. O [GitHub pode aceitar como sucesso um job pulado por condição](https://docs.github.com/en/actions/how-tos/write-workflows/choose-when-workflows-run/control-jobs-with-conditions).

**Mudança proposta.** Manter `PR title` como verificação independente. No fluxo de título, publicar o resultado obrigatório por um job final que sempre examine o resultado da validação e falhe se ele estiver ausente, pulado ou diferente de sucesso. Garantir que o próprio job final seja executado nos eventos previstos.

**Prova.** Na cópia descartável, pular deliberadamente a validação interna e verificar que o resultado final falha. Depois editar só o título para torná-lo inválido, sem novo commit. O merge deve ficar bloqueado nos dois casos. Restaurar um título válido e comprovar a liberação com os demais checks aprovados.

### I3 · Restaurar o banco pode devolver uma permissão revogada

**Bloqueio antes da retomada de produção · Operação e Plataforma · Linhas 123, 314–316, 1027, 1045, 1053–1056 e 1382.** O RPO é a perda de dados máxima tolerada. No exemplo abaixo, a perda fica dentro dos 15 minutos propostos. O estado das permissões ainda é inseguro.

| Hora | Ocorrência | Consequência da restauração |
| --- | --- | --- |
| 10h00 | Último ponto recuperável. Há uma sessão, um convite e um vínculo administrativo válidos | Os três estão na cópia |
| 10h08 | A loja revoga a sessão, o convite e o vínculo | As revogações são posteriores ao ponto disponível |
| 10h12 | Perda da instalação | Voltar às 10h00 pode reativar os três. Exigir novo login, por si só, mantém o vínculo antigo |

**Mudança proposta.** Na restauração integral com perda de histórico, invalidar sessões, convites e links de recuperação restaurados. Reconciliar alterações de privilégio e suspensões com uma fonte confiável fora do histórico perdido. Se ela não existir, bloquear as concessões duvidosas até revalidação por responsável autorizado. Incluir essa espera na medição das duas horas de recuperação. A [gestão de sessões da OWASP](https://cheatsheetseries.owasp.org/cheatsheets/Session_Management_Cheat_Sheet.html) orienta a invalidação no servidor. A política após restauração é uma proposta para este produto.

**Prova.** Antes da reabertura, exigir três recusas distintas. O cookie antigo falha, o convite não pode ser resgatado e uma nova sessão da pessoa removida não consegue administrar a loja. Uma administradora reconfirmada consegue entrar. Se a loja havia sido suspensa nessa janela, a vitrine permanece fechada.

### I4 · O servidor antigo pode voltar depois da troca

**Bloqueio antes de reativar escrita e envios · Operação · Linhas 574, 787, 807, 832–838 e 1054–1056.** Há trava de implantação, posse de tarefas e conciliação. Duas instalações com cópias independentes do banco podem acreditar que detêm a mesma tarefa. As [políticas de reinício do Docker](https://docs.docker.com/engine/containers/start-containers-automatically/) permitem a retomada de processos. O [PostgreSQL descreve o risco de retorno do servidor antigo](https://www.postgresql.org/docs/19/warm-standby-failover.html) em uma troca de primário. O mesmo princípio de isolamento vale aqui, mesmo sem réplica permanente.

**Mudança proposta.** Antes de reabrir, comprovar por um controle externo ao host perdido que ele está desligado ou isolado do tráfego, do armazenamento e dos provedores. Se preciso, substituir os acessos usados pela instalação anterior. Trocar apenas o endereço da vitrine deixa o trabalhador antigo livre para fazer envios.

**Prova.** Em rede isolada, simular a volta da máquina antiga com tarefa pendente. Só a instalação escolhida pode aceitar gravações e chegar ao simulador de e-mail ou pagamento. Guardar o histórico das tentativas por origem, inclusive quando o provedor deduplicar o efeito.

### Três ensaios adicionais para controles existentes

| Item | O que o plano já cobre | Contraprova proposta |
| --- | --- | --- |
| **I5 · Versão íntegra** · L931–933 e 944–952 | Manifesto, digest por imagem, procedência, homologação e autorização | Combinar API da versão A e web da B, ambas legítimas. Conferir a combinação contra o manifesto exato homologado, seu SHA e a origem de cada imagem. Recusar antes da migração. Repetir com o par correto. Se houver workflow reutilizável, verificar o [assinante efetivo](https://cli.github.com/manual/gh_attestation_verify) |
| **I6 · Recuperação conjunta** · L1045 e 1053–1056 | Banco, versões dos arquivos, arquivamento externo e perda em baixo tráfego | Remover, em cópias de ensaio separadas, um segmento intermediário do [diário de transações do PostgreSQL](https://www.postgresql.org/docs/19/continuous-archiving.html) e a versão de uma arte aprovada. Apurar o último ponto em que banco e arquivos estão completos. Alertar se a perda exceder 15 minutos. Não declarar íntegro o ponto mais recente apenas pela data do último arquivo |
| **I7 · Migração em disputa** · L505, 832–837, 952 e 1374 | Mudança aditiva, compatibilidade com a versão anterior e interrupção controlada | Reter uma transação que impeça o [bloqueio da alteração de tabela](https://www.postgresql.org/docs/19/sql-altertable.html). Limitar espera e execução na [sessão de migração](https://www.postgresql.org/docs/19/runtime-config-client.html) dentro da janela acordada. Medir o atendimento da versão anterior enquanto a candidata desiste. Liberar o bloqueio e provar que a repetição termina uma única vez |

**Conclusão da contestação.** A sequência da primeira entrega é viável sob as condições propostas e deve ser ensaiada. O plano já prevê promoção sem recompilar e restauração de arquivos. Preservar esses mecanismos e acrescentar os testes acima evita duplicar ferramentas.

## Roteiro de aceite

Seguir a sequência das entregas do plano, nas linhas 1061–1089. A coluna final descreve o resultado que a equipe deve demonstrar, com dados fictícios e ambiente isolado até haver autorização para operação real.

| Entrega | Quem fecha a decisão | Resultado que permite avançar |
| --- | --- | --- |
| **01 · Fundação** | Mantenedores e responsáveis pelo contrato | Proteger a base, revisar o primeiro PR e impedir validação pulada (I1, I2). Provar o contrato de revisão com o cliente gerado (B5). Iniciar o ensaio de restauração e validar o par de imagens logo após o primeiro squash (I5) |
| **02 · Duas lojas** | Plataforma e produto | Isolar o primeiro consumidor de tarefas multilojas desde sua estreia (B3). Definir o efeito da suspensão e provar o diálogo em tela estreita (B4, F6) |
| **03 · Venda direta** | Comercial, financeiro e equipe de checkout | Demonstrar a cobrança única e a retomada sem protocolo recebido (B1, F2). Confirmar a cor correta no carrinho (F4). Guardar a relação entre ajustes e itens desde a primeira devolução (B2) |
| **04 · Time** | Responsável pela campanha | Aplicar o mínimo contratado após cancelamento ou abatimento (B2). Provar o isolamento dos rascunhos de duas campanhas na mesma sessão (F3) |
| **05 · Fábrica** | Criação e confecção | Identificar a revisão aceita, impedir reserva de capacidade em excesso e demonstrar a suspensão na bancada (F1, B6, B7). Conferir a última peça pelo teclado (F5) |
| **06 · Pós-venda** | Atendimento e financeiro | Resolver uma ocorrência com a loja suspensa, preservar o atendimento da titular e conciliar a devolução da peça certa (B4, B2) |
| **07 · Operação** | Operador e plataforma | Conferir revogações e isolar o servidor antigo (I3, I4). Testar a promoção, a restauração conjunta e a migração bloqueada (I5, I6, I7). Medir perda de dados e tempo de retomada |
| **08 · Piloto** | Responsável pelo produto e operador | Reunir resultado, versão, data, responsável e pendências. Bloquear a exposição a clientes reais enquanto persistir risco de cobrança duplicada, acesso indevido, fabricação incorreta ou retomada insegura |

**Como transformar os casos em TDD.** Começar B2 com uma tabela de exemplos de domínio, sem FastAPI. Para B1, B3 e B6, usar conexões reais do PostgreSQL. Exercitar B5 com OpenAPI, o cliente gerado e a API. Reproduzir F1–F6 no navegador com atrasos controlados e conferir as alternativas acessíveis. Ensaiar I1–I7 fora do ambiente de produção. Em cada PR, registrar o exemplo que falhou antes da correção e o resultado após a mudança.

**Decisões ainda humanas.** Validar com uma confecção o que cada devolução muda na grade e como interromper uma ordem impressa. Combinar com o responsável financeiro o tratamento de recebimento excedente. Designar quem atende uma loja suspensa e quem pode autorizar a retomada. Registrar a política comercial em exemplos de negócio e usar ADRs para decisões técnicas duradouras, como o isolamento do processamento assíncrono e a recuperação dos acessos.

**Limites do parecer.** Os critérios comerciais e operacionais das linhas 1396–1413 continuam pendentes. O relatório não comprova demanda, custo total, disponibilidade, conformidade jurídica nem satisfação dos clientes. A compatibilidade das versões precisa ser medida na construção e revalidada nas atualizações de 2027.

## Como foi feita a revisão

O objeto é o [planejamento do marketplace](arquitetura-marketplace-2026-2027.md) de 22/12/2026, com 1.425 linhas. As referências de linha correspondem à cópia de SHA-256 `e8560dae7de3d7cfdad909e238da4004b3cd29bda470fe6c3eaa2aad556bb44a`.

Participaram **três agentes revisores**, identificados abaixo por A, B e C, com responsabilidades alternadas. Cada área passou por duas rodadas de agentes e uma síntese da coordenação antes do início da área seguinte. A primeira rodada produziu dois pareceres independentes por área. Na segunda, o terceiro agente procurou refutar as hipóteses à luz do próprio plano. A coordenação confrontou os nove pareceres com o texto e as fontes técnicas, agrupou duplicatas e classificou o que permaneceu.

| Ordem | Rodada 1 · Leituras independentes | Rodada 2 · Contestação | Síntese da coordenação |
| --- | --- | --- | --- |
| 1 · Backend | A examinou regras de fabricação e dinheiro. B conferiu API, autorização e persistência | C reviu os casos de concorrência, escopo e duplicação | Separar pagamento de quantidade fabricada. Preservar a atribuição única de número |
| 2 · Frontend | B examinou tarefas, interação e acessibilidade. C conferiu integração, estado e recuperação | A confrontou as hipóteses com as telas e os contratos | Manter os riscos de revisão e retomada. Descartar exposição de convite já vedada |
| 3 · Infraestrutura | A examinou as regras de entrega. C conferiu Docker, migrações e recuperação | B conferiu as hipóteses contra os procedimentos já previstos | Priorizar acessos recuperados e retorno do host. Tratar a mistura de versões como teste adicional |

**Leitura das prioridades.** Um bloqueio impede avançar além do marco indicado, como aceitar uma cobrança real. Uma correção prioritária entra na entrega da funcionalidade. Uma contraprova tenta fazer um controle existente falhar em condições conhecidas. São recomendações de projeto, sem estimativa de probabilidade de falha.

**O que foi verificado.** A revisão conferiu o texto, as referências técnicas vinculadas nos achados e os exemplos numéricos. Os ensaios de aplicação, acessibilidade, repositório e recuperação são propostas para a implementação. Esta avaliação não executou o marketplace nem alterou o planejamento.
