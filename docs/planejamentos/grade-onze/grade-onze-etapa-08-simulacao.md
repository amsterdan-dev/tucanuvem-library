# Grade Onze · resultado da simulação e decisão sobre o software

23/12/2026 · [Plano v021](versoes/v021.md#piloto) · [Código executado em 9ff512a](https://github.com/caranguejo-mg/grade-onze/tree/9ff512a842744a0bcca88b24c60aeb8f6cf5d7b8) · [Roteiro reproduzível em Git e Docker](grade-onze-etapa-08-reproducao.md)

O responsável pelo produto cancelou o piloto com pessoas e escolheu uma simulação com agentes. Três agentes testaram os papéis de compradora, capitã com atleta e operadora de confecção. A integração verificou as regras de negócio, as falhas e a restauração. Não houve contato com voluntários, publicação da aplicação, compra real ou operação financeira. Todos os valores e identidades são fictícios.

## Decisão que cabe ao produto

A revisão técnica permite avaliar o software no laboratório. A decisão sobre o projeto continua com o responsável pelo produto. Aceitar o software para uso como referência do livro e liberar uma operação comercial são decisões separadas. A redação do livro não começou.

| O que conferir | Evidência | Limite |
| --- | --- | --- |
| [Coleções](http://central.localhost:5173/colecoes) | Buscar ORLA-27 e comparar a mesma camisa nas duas lojas | Os endereços abrem no computador do ambiente de desenvolvimento |
| [Aurora](http://aurora.localhost:5173/) e [Maré](http://mare.localhost:5173/) | Personalização, pedido, recibo e pagamento de laboratório | Os testes de toque usaram Chromium com tela emulada |
| [Painel da Aurora](http://aurora.localhost:5173/painel) e [painel da Maré](http://mare.localhost:5173/painel) | Catálogo, produção e pós-venda dependem do papel e da loja | Contas de teste em ambientes isolados. Nenhuma credencial acompanha o relatório |

As lojas locais usam a porta padrão 5173. Na raiz do [projeto](referencias/grade-onze/README.md), `./dev up` mostra as portas efetivas. Na cópia isolada de verificação foi usada a porta 5188, limitada à interface local. A aplicação original e o laboratório de simulação têm bancos separados.

## Como interpretar as provas

A simulação de cada agente partiu de um banco de laboratório separado. Os pedidos com valores iguais em ambientes diferentes são independentes. A compra avulsa, as campanhas e a reposição dos agentes não formam uma única venda. Para ver uma jornada contínua use `./dev acceptance`. O ensaio de restauração já inclui essa demonstração.

### Jornada contínua

Na Maré, um aviso repetido deixou um pedido de R$ 159,90, com R$ 8,00 para a plataforma e R$ 151,90 para a loja. Na Aurora, a atleta manteve a 10 e a capitã escolheu a 12. O ensaio preservou uma peça da arte anterior e liberou 36 após novo aceite. Onze dos doze kits ficaram completos. O calção do último kit reteve seu repasse. Uma interrupção logo após a gravação deixou uma só reposição, com linha e arte preservadas. Dos R$ 2.400,00 simulados, R$ 120,00 foram para a plataforma e R$ 2.280,00 para a loja. A parcela do último kit foi de R$ 190,00.

O [teste integrado](https://github.com/caranguejo-mg/grade-onze/blob/9ff512a842744a0bcca88b24c60aeb8f6cf5d7b8/api/tests/acceptance.py) usa a aplicação FastAPI em memória e PostgreSQL real. A prova de queda do processo da API, com imagens assinadas e retorno após escrita, está no [ensaio de reversão do #35](https://github.com/caranguejo-mg/grade-onze/pull/35#issuecomment-7983427000).

### Compras avulsas pelo celular emulado

Cada cenário comparou as lojas, abriu a oferta, escolheu cor, tamanho e personalização e pediu retirada. O agente permitiu ao servidor gravar o pedido e descartou a resposta. Depois da recarga, o agente consultou o pedido. Na Maré, também interrompeu a emissão da cobrança e a conciliou antes de simular o pagamento. Por fim, abriu a loja em outra aba, recuperou a compra pelo histórico, conferiu o preço, o pagamento e a estampa e encerrou a sessão.

| Largura | Loja | Peça | Valor fictício | Duração do caso automatizado |
| ---: | --- | --- | ---: | ---: |
| 320 px | Aurora | Azul P | R$ 149,90 | 31,402 s |
| 360 px | Maré | Verde G | R$ 159,90 | 22,861 s |
| 375 px | Aurora | Branca P | R$ 149,90 | 28,226 s |
| 390 px | Maré | Azul GG | R$ 159,90 | 32,798 s |
| 430 px | Aurora | Verde G | R$ 149,90 | 40,742 s |
| **Cinco sessões** | **Duas lojas** | | **R$ 769,50** | **5 de 5 passaram** |

**Por que o banco tem seis compras?** A primeira tentativa, em outra instalação, parou na busca antes da venda. Na segunda instalação, uma compra azul M de 320 px foi paga, mas o teste excedeu o limite de 45 segundos ao retornar à Central. O agente recuperou o pedido pelo histórico sem emitir cobrança adicional. Manteve essa venda na base e usou outra peça, azul P, para o novo teste de 320 px. O tempo do primeiro caso da tabela inclui a conferência adicional.

A consulta SQL em transação somente leitura verificou seis intenções, seis pedidos, seis reservas comprometidas e seis capturas, com uma captura no valor certo por pedido. Na Aurora foram quatro de R$ 149,90. Na Maré foram duas de R$ 159,90. O total de R$ 919,40 inclui a compra anterior de R$ 149,90. Para reproduzir em uma base vazia, o [anexo](grade-onze-etapa-08-reproducao.md) usa a azul M no primeiro caso e espera cinco compras. Os tempos servem para diagnosticar o laboratório, sem estimar o tempo necessário para uma pessoa.

**Repetição em base vazia.** Na primeira execução do anexo, a sessão de 320 px chegou ao recibo e ultrapassou o limite durante `checkLayout`. A reprodução final começa com o teste de renderização pública em Coleções, que passou em 22,1 segundos. Os cinco percursos móveis passaram em 50,5 segundos no total com as mesmas verificações e prazos. O SQL confirmou três vendas na Aurora (R$ 449,70) e duas na Maré (R$ 319,80), com cinco capturas e cinco reservas comprometidas. Essa medição usou o servidor de desenvolvimento após o primeiro acesso público.

### Campanhas

A preparação de cada proposta chamou a API como editora. Capitã e atleta usaram sessões distintas. O pedido e as respostas do provedor fictício passaram pela aplicação e pelo banco. Em ambas as lojas, a atleta salvou a 10 primeiro. A capitã recebeu HTTP 409 com `number_taken` e passou para a 11 com suas escolhas preservadas. A sessão da capitã continuou sem acesso ao recibo da atleta. Depois de sair, entrar novamente e localizar o time, a atleta reencontrou a mesma referência paga.

| Loja | Aprovação | Kit da atleta | Captura simulada |
| --- | --- | --- | ---: |
| Aurora | Conjunta | Camisa azul G e branca M | Uma de R$ 210,00 |
| Maré | Por grupo | Camisa verde G, calção GG e meião P | Uma de R$ 199,90 |

Na primeira rodada, a Aurora excedeu o limite de 45 segundos. Na segunda, a Maré terminou as verificações em 44,481 segundos e ultrapassou o limite no encerramento. O Playwright marcou falha. Em cada uma dessas duas rodadas, somente a outra loja passou. A repetição conjunta em banco vazio pelo anexo aprovou os dois testes em 49,5 segundos no total, sem ampliar o limite por caso.

### Confecção

Na Maré, o navegador fechou a aba depois de o servidor registrar a reposição de um calção GG com custo fictício de R$ 12,35. Ao voltar à expedição, a operadora encontrou o vínculo com a peça original. O novo despacho levava só a substituta. O resultado foi de três peças recebidas, uma substituída no histórico, um evento de reposição e um recibo de R$ 199,90, sem saldo pendente, excedente ou nova cobrança. Na venda avulsa da Aurora, o laboratório interrompeu a resposta da reposição e a releitura seguinte. A volta ao painel preservou uma única reposição e duas peças recebidas.

Os testes adicionais prepararam vendas pela API e usaram o navegador para verificar a expedição. A primeira tentativa da venda avulsa não alcançou a falha planejada porque a tela demorou a mostrar as peças. A bateria seguinte passou em 21 de 22 casos. Ao repetir os dois casos de autoria, inclusive o que havia excedido o tempo na abertura, ambos passaram. Esse resultado é composto por mais de uma execução.

## Instalação limpa e recuperação

Codex · 23/12/2026 · Linux, Docker Engine 29.10.2 e Compose 5.8.1. O ensaio usou uma cópia completa do código, PostgreSQL em banco descartável, Python 3.15.3, FastAPI 0.168.4, Node 26.15.1 e Vite+ 1.11.1 nos contêineres.

- **Entrada.** `./dev doctor` e `./dev up` concluíram a preparação. Na primeira chamada de `./dev probe`, a API respondeu e as duas vitrines ficaram indisponíveis. A repetição passou sem alterar os limites. Houve saturação da máquina, mas a causa específica das falhas iniciais permanece indeterminada.
- **Primeira recuperação.** `./dev restore-test` aprovou a demonstração e parou antes da cópia-base. O clone tinha sido criado com `umask 077` e o PostgreSQL não podia ler os scripts públicos montados somente para leitura. Restaurei as permissões usuais apenas no diretório público de recuperação, mantive a raiz e os dados privados restritos e conferi o acesso pelo usuário do banco. Para evitar colisões, a segunda execução usou três faixas distintas por variáveis de ambiente. O código ficou idêntico ao da revisão testada.
- **Repetição completa.** Duas provas de aceite e 183 integrações passaram. No bloqueio da migração, a versão anterior respondeu às seis consultas. O teste isolou a origem antiga e protegeu as gravações. O ensaio recuperou 17 lojas e três recibos da prova de recuperação, preservou 16 compras de teste e conferiu as 70 faces de arte do inventário. Recusou a sessão, o convite, a credencial, o fator e o canal antigos. Uma cobrança de R$ 100,00 menos um estorno de R$ 30,00 manteve saldo de R$ 70,00.
- **Cronômetro operacional.** A partir da barreira de isolamento, a separação das instalações levou 45 segundos, a compra no destino foi confirmada aos 113 segundos e o reparo seletivo terminou aos 137. A proposta ausente da Aurora voltou uma vez. A venda posterior da Maré, os acessos, as artes e os saldos foram preservados. O intervalo exclui a criação da infraestrutura e a bateria inicial de testes. Não representa um compromisso de recuperação em produção.

## Versão entregue

A [main em aa5aee8](https://github.com/caranguejo-mg/grade-onze/commit/aa5aee8697093a558381a2ec7251829b62564dec) contém o software de [9ff512a](https://github.com/caranguejo-mg/grade-onze/commit/9ff512a842744a0bcca88b24c60aeb8f6cf5d7b8) e o registro de execução adicionado pelo [PR #36](https://github.com/caranguejo-mg/grade-onze/pull/36#issuecomment-7984477375). O squash preservou a árvore revisada `5f740fe143dc56a60ce35cc09157f840499dc43d`. O diff tem cinco arquivos Markdown. A última imagem técnica continua sendo a do #35, com OpenAPI 0.20.0 e revisão de banco `0040_art_authors`. O contrato, a aplicação e os dados de desenvolvimento foram preservados.

| Verificação | Duração | Soma dos runners | Quality | Artefatos |
| --- | ---: | ---: | ---: | ---: |
| [PR #36](https://github.com/caranguejo-mg/grade-onze/actions/runs/51279693474) | 31 s | 26 s | 15 s | 0 |
| [Main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51279933079) | 28 s | 23 s | 9 s | 0 |

O PR cumpriu os nove requisitos da proteção. Título, Quality e CI required passaram. O classificador Scope confirmou o escopo documental. Unit, Contract, Integration, UI, E2E e Build and smoke foram dispensados pelo escopo. O CD não executou. O fluxo separado do título fica fora da tabela. Havia um mantenedor elegível e nenhuma aprovação independente. Os roteiros complementares podem ser repetidos com o anexo local, sem acrescentar trabalho recorrente à CI.

## Evidências e limites da entrega

- A conferência de [v017](versoes/v017.md), [v018](versoes/v018.md), [v019](versoes/v019.md), [v020](versoes/v020.md) e [v021](versoes/v021.md) encontrou os mesmos 39 identificadores e títulos e 17 cenários de aceite. Os destinos locais da matriz apontam para 78 arquivos rastreados, incluindo 42 arquivos de testes ou jornadas. Os itens têm estados próprios. O T8, de revisão especializada, requer equipe com outros revisores elegíveis.
- A [verificação do código](https://github.com/caranguejo-mg/grade-onze/actions/runs/51271310110) validou o conjunto do #35. O relatório de [desempenho e integração](grade-onze-etapa-08-desempenho.md) traz as contagens, as verificações das imagens e os testes T10 e T11. A [contraprova do extrato](grade-onze-etapa-08-extrato.md) separa o tempo até a lista aparecer da métrica do maior elemento visível.
- A [carga de referência](https://github.com/caranguejo-mg/grade-onze/blob/9ff512a842744a0bcca88b24c60aeb8f6cf5d7b8/docs/carga.md) sustentou 25 requisições por segundo por 30 minutos, com 100 sessões, dez lojas e dez mil SKUs. O p95 acumulado foi de 159,04 ms no catálogo e 513,72 ms nos pedidos. Houve picos acima da meta em intervalos menores. A medição pertence à etapa 07.
- Na [simulação de custos](https://github.com/caranguejo-mg/grade-onze/blob/9ff512a842744a0bcca88b24c60aeb8f6cf5d7b8/docs/custos.md), a plataforma gasta R$ 1.360,00 por mês para 200 pedidos, ou R$ 6,80 por pedido. A Aurora gasta R$ 12.500,00 para cem pedidos, ou R$ 125,00 por pedido. São hipóteses, sem cotações. Os testes locais não exigiram contratar um serviço.
- A [operação](https://github.com/caranguejo-mg/grade-onze/blob/9ff512a842744a0bcca88b24c60aeb8f6cf5d7b8/docs/operacao.md) exige um responsável, guarda independente de cópias, recuperação e verificação de riscos no destino. A [plataforma](https://github.com/caranguejo-mg/grade-onze/blob/9ff512a842744a0bcca88b24c60aeb8f6cf5d7b8/docs/entrega.md) deve reavaliar os nove achados herdados nas imagens até 05/01/2027 ou antes de expor qualquer serviço, o que acontecer primeiro. O último registro reuniu seis médios, dois baixos e um de impacto desprezível.
- Permanecem sem validação a autonomia de compradores, o tempo economizado em confecções, a satisfação, a intenção de contratar, o Windows nativo, o aparelho físico, o leitor de tela real e a impressão. Uma futura rodada com pessoas exigiria nova autorização. Condições comerciais, prestadores, disponibilidade mensal e ativação em produção permanecem fora do aceite de laboratório.

**Decisão pendente do responsável pelo produto.** Identificar a revisão avaliada, a data, os limites aceitos e eventuais correções. A simulação não autoriza uma venda real.
