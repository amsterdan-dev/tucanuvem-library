# Resma · auditoria por rodadas

[Memória](memoria.md) · [Revisão da interface](auditoria-resma-interface.md) · [Sumário](../../books/csharp/resma/pt-br/Sum%C3%A1rio.md) · [Projeto de referência](../../books/csharp/resma/project/README.md)

**IA generativa em aplicações ASP.NET Core**, 1ª edição, pt-BR. Revisão local iniciada em 24/12/2026 sobre o acervo `7cbf65e` e o leitor `2503e5b`. O pedido abrange o título Resma. A ficha, os endereços e o acesso foram preservados. A entrega pública é uma operação separada.

## Resultado para quem vai usar o livro

Em **11 rodadas**, 33 agentes independentes montaram o Resma a partir das páginas. A última rodada terminou sem novas correções relevantes. Cada cópia da última versão passou em 45 testes sem saltos, incluindo a integração com o banco. O principal limite continua na interpretação de pedidos pelo modelo local.

| Parâmetro | Como avaliamos | O que a prova permite concluir |
| --- | --- | --- |
| Aprendizado e montagem | Reescritas literais, etapas intermediárias, erros provocados e retomadas em cópias limpas | As entregas chegam aos arquivos ensinados e ao exercício resolvido. A compilação é uma prova separada da leitura. |
| Qualidade da IA | Exemplos gravados, avaliação por campo e conversas com o modelo local | O modelo acertou quatro pedidos simples com exemplos e nenhuma das três conversas completas da mesa. A conferência humana continua indispensável. |
| Decisões comerciais | Embalagem, estoque conjunto, vigência, mudança de preço, fim de semana e corte ao meio-dia | O servidor recalcula as condições e os testes distinguem a estimativa da promessa de entrega. |
| Integridade dos dados | Duas empresas, troca de conta, duas abas, concorrência no banco e resposta perdida | Exercitamos recusa de versões antigas e repetição da mesma confirmação com um único recibo. |
| Uso da mesa | Teclado, tela estreita, texto longo, sugestão atrasada e interrupções | O atendente preserva a proposta durante uma nova tentativa autorizada e tem o histórico para conferir uma aprovação. |
| Continuidade do serviço | Cancelamento, espera, sobrecarga, telemetria e interrupção do banco | Distinguimos motivos de recusa e verificamos a volta do atendimento nos cenários descritos. |
| Instalação e recuperação | Imagem local, migração aditiva, cópia em outro volume e retorno da versão | A prova de recuperação conferiu o conteúdo da proposta e a leitura do recibo pela aplicação. |
| Integração com a biblioteca | Leitor, catálogo, licenças, simulação de pacote e leitura de capítulos em duas larguras | Conferimos a edição local sem alterar a entrega pública. |

## Quando encerrar

Cada rodada reuniu três novos agentes no papel de estudantes. Cada um recebeu somente o sumário e os capítulos em uma pasta independente. A tarefa incluiu reconstruir as etapas de 01 a 40, inclusive a resolução, prever um resultado, provocar uma falha e recuperar o funcionamento. Os leitores registraram a primeira dificuldade e os limites do ensaio. Não circularam diagnósticos entre os leitores. As três perspectivas foram percurso de um desenvolvedor júnior, decisões do atendimento e recuperação de falhas.

Consideramos relevante um problema que impeça seguir o percurso, ensine um resultado incorreto, altere uma decisão comercial, esconda falha do teste ou prejudique o isolamento e a recuperação descritos. Verificamos os casos contra a edição recebida. Um limite já explicado com saída praticável, uma preferência de estilo ou uma demanda de produção fora do laboratório não basta para mudar o exercício. Uma correção no percurso ou na referência abre nova rodada. O encerramento exige três avaliações da mesma versão sem achado relevante em aberto ou nova correção necessária.

Cada agente reconstruiu os arquivos por edição assistida dos blocos e substituições, sem executar o Markdown como um programa. A coordenação preservou as entregas antes de intervir, confrontou arquivos e modos executáveis e acrescentou em outras pastas os derivados gerados com o SDK a partir das páginas. Para as migrações, a comparação desconta apenas o prefixo temporal do nome e o atributo correspondente. O ensaio das cópias usa Docker, .NET SDK 10.0.405, PostgreSQL 18 com pgvector, bases vazias, rede interna e cache local de pacotes somente para leitura. A identificação das páginas vem de `(cd pt-br && sha256sum *.md | sha256sum)`.

## Primeira rodada

Páginas `0635d10f810a18db4eda04ad0e208527e610c0d3f9d22f5bc9c224babf1acf61`. As três montagens coincidiram em 90 arquivos ensinados e 20 derivados. Em cada uma passaram 32 testes, com integração e sem saltos. O lote gravado reproduziu 22, 31, 24 e 22 leituras estritamente corretas em 40. A aprovação da suíte antiga foi o ponto de partida para procurar falhas que ela não percebia.

| Leitor | Dificuldade, escolha e prova |
| --- | --- |
| `r1_percurso` | Identificou a raiz pela localização de `m` e percebeu a troca do serviço no 03. Conferiu 6.000 e 60.000 centavos e detectou a multiplicação indevida. Mostrou que uma leitura ausente ainda passava na prova da compra anterior. |
| `r1_comercial` | Separou os derivados do SDK dos fontes ensinados. Trocou embalagens por peças e observou 560.000 no lugar de 56.000, depois recuperou o total. Simulou uma edição atrasada com linha inválida e duas tentativas de gravação. |
| `r1_recuperacao` | Investigou o alcance do `export` ao reabrir o terminal. Uma tarefa que ignorou o cancelamento ainda devolveu 200. Sem liberar a vaga local, 429, 200 e 200 viraram 429, 200 e 429. A reposição da liberação recuperou o serviço. |

### O que as provas mudaram

- **Reconstrução.** Tornamos explícitos o serviço ativo, a retomada de terminais, a restauração antes do EF em pastas limpas e o alcance dos atalhos. A execução inicial em pasta limpa falhou com `NETSDK1004`. O ensaio corrigido conseguiu gerar as sete migrações.
- **Leitura e decisão.** A edição protege a fronteira das mensagens, normaliza o bairro conhecido e associa um trecho a uma mensagem e posição somente se a origem for única. Quatro provas novas falharam contra a versão inicial. A verificação da política agora examina a fonte efetivamente transmitida. Exercitamos respostas cortadas, chamadas extras, vetores fora do contrato, cancelamento e o retorno à consulta direta.
- **Correções concorrentes.** No navegador, uma aba atrasada com dados inválidos podia receber 422 e assumir a revisão da outra aba. O teste em Chromium reproduziu a falha. A correção preserva o trabalho visível e impede salvar sobre a versão alheia. A rotina testa também mudança de conta em outra aba, teclado, tela de 320 px e perda de resposta após a aprovação.
- **Integridade comercial.** Exercitamos o estoque agregado, a revisão de preço e o isolamento. Duas transações de pessoas diferentes disputam a mesma ficha. A prova observa o bloqueio no PostgreSQL, exige uma criação e um conflito e confere o único recibo. Uma edição durante cada uma das duas leituras assistidas impede aproveitar a resposta atrasada. A trilha distingue a sugestão da correção.
- **Operação.** As provas distinguem saturação local e global, tempo esgotado e cancelamento. O histograma de assistência inclui trabalho fora do modelo. As recusas têm motivos fixos. A composição editorial exige a execução de `Fluxo.Turno`, zero testes pulados e o placar por campo. Os ambientes de estudo cobrem o diretório de implantação. Uma falha na fonte aleatória, uma senha faltante e um par TLS incompleto interromperam a preparação isolada.
- **Entrega e restauração.** A escolha de uma imagem ausente conservou a seleção anterior. A prova por HTTPS verificou o primeiro recibo, a repetição e o isolamento. Recuperamos a cópia em outro volume, conferimos os vínculos no banco e lemos o mesmo recibo pela aplicação restaurada. O ensaio usou redes internas, sem publicar portas.

### A IA que o atendente usa

No Ollama local com `qwen3:0.6b`, a instrução direta acertou 2/4 e a instrução com exemplos acertou 4/4 no lote C. O botão da mesa usa outro leitor. Com `./m avaliar mesa`, o resultado foi **0/3 conversas inteiramente corretas**, com uma abstenção. A segunda conversa recuperou uma quantidade e uma unidade canceladas. A terceira perdeu conteúdo e gramatura. A ferramenta de saldo aceitou uma chamada. Tanto ela quanto a consulta direta retornaram 15.

Na bancada, acrescentamos um segundo grupo com pastas, clipes e marcadores. Uma candidata com exemplos independentes de lápis e sulfite recebeu as mesmas seis conversas que a versão original. Ambas terminaram com 0/6 conversas completas. Houve três abstenções no controle, incluindo um prazo vencido, e nenhuma na candidata. Reduzir recusas sem demonstrar acerto não sustentou a troca. Mantivemos a instrução, o modo manual na entrega e a decisão comercial humana. Os testes usam poucos exemplos conhecidos. O critério de palavras nos trechos é limitado e requer revisão manual. Não houve piloto humano nem estimativa de produtividade.

## Segunda rodada

Páginas `deb5eac223271d4e3ef117ccfe71483ed10f5f3c7ca6f13294a68af78d27794c`. Em cada cópia, 93 arquivos ensinados e 20 derivados coincidiram. Passaram 40 testes sem saltos e os quatro placares completos.

| Leitor | Dificuldade, escolha e prova |
| --- | --- |
| `r2_percurso` | Distinguiu os testes provisórios dos arquivos permanentes. Mostrou a previsão já ausente depois de deixar Norte no 23, recuperou Centro e só então observou a retirada da previsão no 25. Separou o teste do tratamento de erro no 31 da sua aplicação à busca no 32. |
| `r2_comercial` | Separou os artefatos de SDK antes do exercício de manutenção. Com asserções locais, diferenciou dois erros que davam o mesmo total de 72.000. No avaliador, um trecho inventado perdeu o ponto, mas citar a compra cancelada ainda dava 3/3. |
| `r2_recuperacao` | Separou a alteração temporária do 01 do estado a conservar. Provou em Docker a mudança de capacidade da fila e a recuperação. Reproduziu em simulação a inversão do histórico e a mistura de eventos de empresas diferentes na consulta manual. |

**Parecer.** Os três detectaram uma contradição sobre os relógios. A correção anterior que fazia o evento herdar o instante comercial do recibo misturava dois referenciais dentro de uma mesma revisão. Reservamos o instante comercial para o recibo e usamos UTC do servidor para todos os eventos. A prova verifica os dois tempos e o último evento. O SQL de conferência agora filtra a empresa e segue a direção da lista da tela.

Duas reconstruções diferentes provaram que o gabarito de várias mensagens aceitava uma citação da fala errada. Passamos a exigir a posição da mensagem, além do trecho. Repetimos o ensaio do estudante em contêiner isolado. Com a proposta de duas resmas mantida, citar a correção, citar as sete caixas canceladas e restaurar a citação correta deram 3/3, **2/3 com erro de origem** e 3/3. Corrigimos também a preparação do bairro e a indicação dos capítulos em que o erro do gerador é tratado.

**Prova adicional da coordenação.** Ao parar o banco, a prontidão respondeu 500. O EF envolveu uma falha do Npgsql em outra exceção. Aplicamos um filtro para esse caso. Na repetição, o processo continuou vivo, a prontidão devolveu 503 e voltou a 200 após a partida do banco. Criamos uma migração aditiva de `Referencia` numa cópia, subimos a imagem com essa migração e criamos outra venda. Depois de voltar à imagem anterior, a aplicação recuperou os dois recibos. A coluna experimental ficou restrita ao ensaio. Desmontamos os recursos privados dessa prova.

## Terceira rodada

Páginas `6981cd8623db440b2314e91d36162aa3be990e535bc4772f64c37e5f6a24d81b`. Comparamos de novo os 93 arquivos ensinados e os 20 derivados em três montagens. A geração limpa da solução, manifesto, travas e migrações repetiu o resultado. A execução unitária do SDK sem banco apresentou 39 aprovações e uma integração reservada à composição.

| Leitor | Dificuldade, escolha e prova |
| --- | --- |
| `r3_percurso` | Começou pela escolha da porta. Reproduziu o painel ainda em ordem crescente na etapa 29, antes da reescrita do 30. Com Centro apenas na conversa, obteve prévia de 13.800 e nenhuma revisão. Preencher o bairro resolveu. |
| `r3_comercial` | Separou digitação e derivados. Leu a resolução antes da tentativa, que não foi cega. Inverteu apenas as descrições de papel e canetas no dublê e o avaliador ainda pontuou 3/3. Distinguiu a revisão aprovada da versão interna da ficha. |
| `r3_recuperacao` | Distinguiu mudanças de estado e temporárias. Provou a saturação no Docker e um cancelamento independente do navegador e do relógio local contado incorretamente como estouro de prazo. Localizou a perda da intenção ao abrir o histórico. |

**Parecer.** Conservamos a porta escolhida na troca literal do 03. A ordem do painel acompanha a consulta já no 29. O roteiro do 39 registra a conversa, preenche o campo de bairro e distingue a repetição com o diálogo aberto da consulta posterior ao histórico. `Espera` agora separa `interrompida` e `tempo`. O teste inclui cancelamento por um terceiro sinal.

A proposta, a ficha aprovada e o comprovante precisam indicar a mesma revisão que o histórico. A reprovação reproduzida no Chromium apontou revisão 5 onde a proposta dizia 4. Conservamos o incremento interno para rejeitar edições antigas e mostramos na tela a revisão do recibo. A nova prova percorre os quatro pontos. Também verificamos títulos de produtos em uma lista pequena e explícita, documentando as limitações de sinônimos e da verificação das perguntas.

Na terceira rodada, as três composições de integração passaram nos 40 testes sem saltos. Com títulos certos, invertidos e restaurados, o mesmo dublê passou a dar 3/3, 2/3 com dois erros de título e 3/3. O Chromium confirmou o número da revisão nos quatro locais.

## Quarta rodada

Páginas `da970028be9221be0c8295b453364f220fb653e00b0e918106191fb8fd6e793b`. Em cada montagem conferimos 93 arquivos ensinados e 20 derivados. As três passaram nos 40 testes sem saltos. A composição do acervo concluiu o laboratório do Resma e o leitor passou nas 81 provas.

| Leitor | Dificuldade, escolha e prova |
| --- | --- |
| `r4_percurso` | A retomada de uma carga já completa exigia outra pasta. Demonstrou com um dublê de Compose que o atalho usava o novo projeto enquanto o comando direto ainda herdava o anterior. Repetir o `export` corrigiu o destino. |
| `r4_comercial` | Distinguiu caixa e conteúdo, conferiu os dois preços, fez o corte ao meio-dia falhar e o restaurou. Num dublê da operação, uma aba antiga conseguiu gravar uma sugestão da revisão interna seguinte ao encerramento. |
| `r4_recuperacao` | Separou fontes e derivados, verificou reciprocamente a liberação de vaga e o bloqueio após removê-la. Em outra reprodução da segunda aba, confirmou 200, chamada ao modelo e gravação após a aprovação. |

**Parecer.** Incluímos a seleção de projeto junto do comando administrativo no 18 e o caminho de ida e volta da cópia no 20. Nessa altura já existem migrações que dependem da extensão de vetores. A sequência habilita a extensão antes de migrar uma base nova.

Na mesa, o número da revisão agora acompanha os pedidos de assistência. A API recusa fichas encerradas e versões incompatíveis com 412 antes da chamada. A sugestão só vira histórico após uma nova leitura com bloqueio curto, iniciada **depois** da espera pela IA. A prova integrada verifica a ausência de sugestão e de chamada ao modelo. O Chromium reproduz o clique na segunda aba após a aprovação e exige o aviso para reabrir. Esses ensaios passaram na referência corrigida.

## Quinta rodada

Páginas `39107915d2564beb23c0ba66242957abdf080ece26346e435584f1b9b5808f54`. Conferimos 93 arquivos e 20 derivados por montagem. As três passaram nos 40 testes sem saltos. A simulação local do pacote também passou.

| Leitor | Dificuldade, escolha e prova |
| --- | --- |
| `r5_percurso` | Identificou uma troca apenas de prefixo no 27. Reproduziu no Razor duas tentativas visualmente iguais que perdiam posições diferentes. Testou também o corte do 25 e recuperou a condição original. |
| `r5_comercial` | Conservou o sufixo da troca no 27. Reproduziu em Razor o retorno indevido à ficha 7 ao buscar `10.0` e `1e1`. Mediu 405 px de conteúdo em 320 px com uma descrição sem espaços. |
| `r5_recuperacao` | Conferiu o trecho da rota no 27. Reproduziu em JavaScript duas tentativas sem envio de aprovação após troca de conta. Com a sessão recuperada, observou um envio. Conferiu com `MeterListener` as causas simuladas de recusa, além da perda e devolução de vaga. |

**Parecer.** Ampliamos o trecho de substituição para incluir a assinatura até o fim da linha. Explicamos como criar a ficha da cópia nova, salvar o bairro e preparar uma ficha aberta para a prova do modo manual. A tela mantém os números de linha na tentativa que perdeu a disputa e permite quebrar títulos longos. Um identificador inválido devolve 400 com orientação. Só a ausência do parâmetro abre a ficha padrão.

Agora o diálogo distingue uma falha ao verificar a conta de uma resposta perdida após o envio. A troca de pessoa invalida a intenção anterior e o aviso fica dentro do diálogo. No Chromium conferimos o número de tentativas que chegaram à rota de aprovação.

## Sexta rodada

Páginas `e6438acd8168dbb606546c3c1a7b47d33bab6b7e7fd2451ee410f0bef98e0987`. Em cada cópia, 93 arquivos ensinados e 20 derivados conferidos, com 40 testes aprovados e nenhum salto.

| Leitor | Dificuldade, escolha e prova |
| --- | --- |
| `r6_percurso` | Separou mudanças permanentes e contraprovas. Compilou até o 04 e conferiu as três respostas da API. Demonstrou que a saída do avaliador escondia duas perguntas de sentidos diferentes com o mesmo resultado. |
| `r6_comercial` | Distinguiu os derivados das intervenções do exercício. Conferiu o lote gravado, o estoque conjunto e o sábado da política antiga. A entrada na segunda estava no cálculo, sem fundamento explícito na fonte citada. |
| `r6_recuperacao` | Identificou a convenção no sumário. Reproduziu a recusa da fila e a devolução de vaga, validou a configuração das quatro composições e verificou com dublê as decisões de escolha de imagem. Não trouxe falha relevante adicional. |

**Parecer.** A primeira política fictícia agora declara como funciona a entrada no fim de semana. Uma prova de 26/12/2026 às 11h verifica a fonte, a entrada na segunda e a entrega na terça. Para quem estuda a avaliação, a execução mostra as propostas e as perguntas produzidas. Com o dublê, “Chega sexta?” e “Não é para entregar sexta?” continuam com 3/3 na heurística, mas as duas saídas se distinguem no terminal. O texto orienta a recusar a inversão de sentido. O placar não dispensa a leitura das frases.

## Sétima rodada

Páginas `57812e174fde7093bac061b84501253f86ea43efb285764474fc8f2954842650`. Conferimos os 93 arquivos ensinados e os 20 derivados de cada reconstrução. Foram 41 testes por montagem sem saltos, incluindo o sábado da vigência antiga.

| Leitor | Dificuldade, escolha e prova |
| --- | --- |
| `r7_percurso` | Distinguiu blocos de terminal e arquivos. Reproduziu **Calcular** chamando **Sugerir** após uma sugestão sem JavaScript. Só indicar a ação resultou em 400. Com o destino e o token explícitos recuperou o cálculo. |
| `r7_comercial` | Separou arquivos e experiências. Com dublês, identificou a sugestão de P75-R para uma busca incompatível por P90-R e o reaparecimento da análise antiga entre editar e navegar. Conferiu os erros deliberados de manutenção e a retomada. |
| `r7_recuperacao` | Separou a variação temporária da primeira tela dos arquivos permanentes. Em simulação, alterar o corpo do retrato preservou uma conferência feita só pelos identificadores. Observou também a mesma classificação para dois modos de trabalho distintos. |

**Parecer.** Especificamos o destino do formulário inicial, o momento da consulta às tabelas e a conversa obrigatória na elaboração do orçamento. O exercício final diferencia a confirmação do bairro do aceite do prazo pelo cliente. O teste de navegador segura um envio para garantir que a sugestão obsoleta continue oculta.

O formato de código do catálogo agora exige correspondência exata com um produto elegível, mesmo com a busca por proximidade ligada. O motivo da recusa registra o modo escolhido, `manual` ou `regras`. A restauração compara o conteúdo do retrato, lê o histórico e confere o identificador e o total na página da proposta.

## Oitava rodada

Páginas `03336235c4f3ac67a9efac5ea65fdaa679396765315bc013c747f9b60f50d69a`. Conferimos os 93 arquivos e os 20 derivados nas três cópias. Cada uma passou nos 41 testes sem saltos.

| Leitor | Dificuldade, escolha e prova |
| --- | --- |
| `r8_percurso` | Usou o sumário para separar a transcrição da geração do SDK. Reproduziu uma aprovação ainda ativa com o histórico no lugar do preço e do prazo no 29. A recuperação do exercício de manutenção passou. |
| `r8_comercial` | Diferenciou as pastas de teste e de aplicação. Com dublês, manteve a proposta de uma caixa ligada ao botão enquanto o painel mostrava a sugestão de dez caixas. Editar impediu o envio. Conferiu as datas e os quatro placares. |
| `r8_recuperacao` | Identificou os comandos temporários. Verificou pelo Compose que selecionar um modo e exportar a telemetria ocorriam em execuções distintas. Ouvindo o medidor local, comprovou as recusas e a liberação das vagas. |

**Parecer.** A tela definitiva já separava as regiões. Alteramos também o 28 e o 29 para o documento de aprovação permanecer visível e perder a validade ao editar. Repetimos a sequência revisão, histórico, sugestão e aprovação com o JavaScript da etapa 29 e respostas controladas. O documento de R$ 300 permaneceu na região de aprovação. No 35, o comando de observação passou a aceitar o modo no mesmo processo em que configura a exportação.

Repetimos a prova com o coletor OpenTelemetry em uma rede local isolada, ligando a observação em cada modo. As duas recusas devolveram 503 e registraram razões distintas. A mensagem usada como sentinela não apareceu nos registros examinados.

## Nona rodada

Páginas `57c624589115d4a0d0bbd090753c534642be8c1cc12a6fa9b97d44c578f99013`. Conferimos os 93 arquivos e os 20 derivados em cada cópia. As três passaram nos 41 testes sem saltos.

| Leitor | Dificuldade, escolha e prova |
| --- | --- |
| `r9_percurso` | Separou a base permanente das variações do 01. Removeu uma condição do alerta por vez, conferiu os dois erros deliberados do exercício final e retomou os totais de 27.000, 72.000 e 72.000 centavos. Observou que as duas medições do modelo podiam ocorrer com os pesos já em memória. |
| `r9_comercial` | Separou as experiências que exigem desfazer mudanças. Conferiu o corte de sexta às 12h e a mudança de R$ 138 para R$ 141. Com respostas controladas, demonstrou que duas quedas diferentes escondiam o documento que ainda podia ser confirmado. |
| `r9_recuperacao` | Distinguiu a chave de uma tentativa, a ficha e o recibo. Restaurou uma base mínima em PostgreSQL 18.7, detectou o arquivo truncado e a alteração no texto da proposta. Conferiu as recusas da fila e a retomada. Sem novo defeito relevante. |

**Parecer.** Para o ensaio do 05, orientamos a conferir `ollama ps` antes e depois do descarregamento no laboratório pessoal. No 23, “Entrega garantida” prometia e omitia o corte ao mesmo tempo. O teste continuava verde mesmo após remover uma das regras. Incluímos quatro casos para distinguir cada causa, a combinação e uma frase aceitável.

No 30 a área de retorno passou a receber os avisos da aprovação. Em Chromium, interrompemos primeiro a consulta à sessão e depois a resposta de uma aprovação já encaminhada ao servidor. A proposta inteira permaneceu visível nas duas tentativas. Comparamos o texto exibido e verificamos o recibo na retomada.

## Décima rodada

Páginas `b7b258e342edf7b0f4ebd7236480c9504d6995a24bd7ca81adc097f64fdcd237`. Cada reconstrução coincidiu em 93 arquivos ensinados e 20 derivados. Os 45 testes passaram sem saltos nas três.

| Leitor | Dificuldade, escolha e prova |
| --- | --- |
| `r10_percurso` | Manteve a composição entre terminais. Encontrou uma contraprova antes do primeiro teste capaz de percebê-la. Reproduziu a perda do texto com o identificador certo e retomou o exercício de R$ 270 depois de provocar dois erros de R$ 720. |
| `r10_comercial` | Distinguiu os derivados do SDK. Comparou o texto enviado pelo navegador e a conversão do MVC. Com dez linhas e uma quantidade escrita como `1e1`, só nove valores chegaram ao vetor inteiro. Simulou também a troca de conta entre duas requisições. |
| `r10_recuperacao` | Separou o que conservar dos experimentos. Provou com pacote local que o SDK podia criar um lock ausente mesmo com `--locked-mode` e rejeitava um lock incoerente. Recuperou o recibo, detectou a alteração do documento e confirmou a devolução das vagas. |

**Parecer.** A contraprova do capítulo 22 agora vem depois de `Contexto.cs`. A leitura em largura de celular no 30 usa a emulação local, pois a porta do laboratório escuta em `127.0.0.1`.

Nos capítulos 14 e 30 a tela exige a escrita de inteiros de 1 a 999. No teste em Chromium, `1e1` e `1.0` invalidam a entrada e a prévia. Em outra prova guardamos uma resposta válida de sessão de Clara, entramos como Bia em outra aba e liberamos a resposta. O servidor recusou o envio com 409. O diálogo retirou a proposta, desabilitou a repetição e orientou a conferir a conta e o histórico. A recusa comercial também pode gerar 409.

Retiramos o lock da aplicação de uma cópia do próprio Resma. A restauração aceitou sua ausência e gerou outro idêntico. Os capítulos 36 e 38 passaram a conferir os três arquivos antes desse passo. Extraímos as instruções da imagem e da integração e retiramos um lock por vez. As seis contraprovas interromperam a execução. Os dois comandos restauraram as dependências com os três arquivos de volta.

Na cópia transcrita até o 22, executamos o teste real `Contexto.Recuperar`. Passou com a fonte, falhou com `KeyNotFoundException` ao retirar apenas o texto e voltou a passar depois de restaurá-lo. Compilamos novamente as etapas 14 e 30 com os campos novos.

## Décima primeira rodada

Páginas `8af41f4d70464a43a82b7687686f1d396c4f5a36a18a74ea8aca88f008b641dd`. O sumário e os 40 capítulos foram os mesmos nas três tentativas. Em cada uma, as 11 reescritas e as 134 substituições encaixaram. Os 93 arquivos ensinados, inclusive os quatro executáveis, e os 20 derivados coincidiram com a referência. As três montagens passaram nos 45 testes, sem saltos.

| Leitor | Dificuldade, escolha e prova |
| --- | --- |
| `r11_percurso` | Distinguiu os arquivos iniciais dos derivados. Explicou por que voltar à geração A preserva as linhas de B e como retomar o capítulo 20. No 40, dois totais de R$ 720 falharam por causas diferentes. Restaurar os campos recuperou R$ 270. Leu a resolução antes da tentativa. |
| `r11_comercial` | Separou alterações permanentes e contraprovas. Conferiu os dois preços e a entrega de segunda que antecipava para sexta ao incluir meio-dia no corte. Restaurar a desigualdade recuperou a prova. Reproduziu os quatro placares e identificou os erros nos casos 31 e 39. |
| `r11_recuperacao` | Distinguiu restaurar os dados de voltar à versão anterior. Na base reduzida com quatro contas e um recibo, alterar o corpo preservou os seis campos visíveis. A comparação integral detectou a divergência. O teste de cancelamento falhou sem o sinal e passou de novo quando ele voltou. |

**Parecer e encerramento.** Os erros do lote gravado fazem parte do exercício de avaliação. As contraprovas provocaram as falhas previstas e as respectivas recuperações funcionaram. Os três leitores terminaram sem identificar um novo defeito relevante no percurso, na referência ou na recuperação. Encerramos aqui o ciclo de revisão.

## Como repetir as provas da referência

Siga a [primeira execução](../../books/csharp/resma/project/README.md) em uma cópia exclusiva. Antes de recompilar, pare o servidor de desenvolvimento. Conserve os volumes do estudante.

| Prova | Comando no projeto | O que conferir |
| --- | --- | --- |
| Integração | `./m validar` | Procure a aprovação de `Fluxo.Turno` e a ausência de testes pulados. |
| Tela | `./m navegador` | Confira `Mesa 320` e a saída zero. O teste usa banco próprio e controla as respostas de sugestão. |
| Avaliação gravada | `./m avaliar gravado` | Em 40 casos, a regra, o dicionário, a instrução direta e a instrução com exemplos acertam 22, 31, 24 e 22. Compare também os erros por campo. |
| Modelo local | `./m avaliar mesa` | Prepare antes o modelo textual como no guia. Leia as propostas e perguntas de cada conversa, inclusive quando o placar dá o ponto. A execução pode variar. |

## Conferência da edição

- Os capítulos foram transcritos em ordem e as etapas de 01 a 40 compilaram em contêiner sem rede. Repetimos a compilação dos marcos modificados e a conferência da árvore final. A cada rodada comparamos os arquivos ensinados com a referência, separando os derivados do SDK. Nenhuma edição da ficha, migração real do acervo ou troca de licença foi necessária.
- A integração em PostgreSQL descartável passou sem saltos nas três cópias de cada rodada. O teste de navegador usa Chromium com 320 px. Pelo sumário abrimos os 40 capítulos a 360 px no tema escuro e a 1.280 px no tema claro. Nas 80 aberturas conferimos a resposta HTTP, a presença de blocos de código, o carregamento e o texto alternativo das imagens existentes e a ausência de rolagem horizontal da página. A leitura de código pode exigir rolar dentro do bloco.
- A revisão pública do leitor coincidiu com a local. `./m validar --livro resma`, `./m publicar-livros --simular` e a consulta de modernidade foram exercitados separadamente. A conferência do leitor abrangeu 81 testes, 35 edições e 664 páginas. O catálogo manteve os direitos, o acesso e a ordem de leitura. A simulação não transfere nem ativa a edição.
- Os ensaios são locais. Os alunos são agentes independentes auxiliados por editores de texto e provas isoladas. As cópias não representam experiências de leitura sem assistência. A prova do navegador controla as respostas de IA e a perda de uma resposta de aprovação. Avaliamos o modelo vivo à parte e usamos dados fictícios. Não aferimos capacidade sob carga, não testamos todos os navegadores e não fizemos uma pesquisa com vendedores. A demonstração existente e seus volumes ficaram fora das alterações de banco.
