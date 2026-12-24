# Resma · percurso de construção

[Plano editorial](README.md) · [Domínio e rotas](arquitetura.md) · [Bancada e atalhos](bancada.md) · [Mapa de provas](provas.md)

[01–05](#parte-1) · [06–10](#parte-2) · [11–15](#parte-3) · [16–20](#parte-4) · [21–25](#parte-5) · [26–30](#parte-6) · [31–35](#parte-7) · [36–40](#parte-8)

As fichas orientam a futura escrita. Cada capítulo parte da entrega do anterior, inclusive arquivos, permissões e dados. Os resultados abaixo são **critérios de aceite propostos**. As três experiências já realizadas estão separadas no [registro de evidências](provas.md#evidências). Uma etapa pode ter mais de uma oficina curta. Cada oficina fecha com um resultado que o aluno consegue inspecionar antes de prosseguir.

## Parte 1

**O que Clara já consegue resolver sem um modelo?** Começar por uma previsão no papel. Demonstrar no terminal. Deixar o leitor mudar um dado por vez.

### 01 · A primeira resposta da mesa

**Decisão.** Clara quer saber se está vendo o programa que o colega acabou de alterar. Onde o arquivo muda e onde o programa roda?

**Montagem.** Em pasta vazia, criar `dev/Dockerfile` e `compose.yaml`. Gerar a solução e `src/Resma.Web` pelo SDK no serviço `dev`. Começar com um projeto web vazio. Mapear `GET /turno` com “Mesa aberta · 01”. Usar um terminal para o servidor e outro para o cliente HTTP no contêiner. Criar `m`, `help`, `dotnet` e `shell`.

**Prova.** Alterar 01 para 02 sem recompilar uma execução sem recarga. A resposta antiga persiste. Reiniciar com compilação, comparar a resposta e restaurar 01. Distinguir arquivo não montado de binário antigo lendo o arquivo dentro do serviço.

**Variação.** Passar um argumento com espaços. Comparar o comando completo e o atalho, inclusive uma opção inválida e seu código de saída.

### 02 · Quando dois significam vinte

**Decisão.** Uma caixa contém dez resmas. Onde a embalagem entra na conta? Fazer a tabela à mão antes de modelar uma linha.

**Montagem.** Criar `Comercial/Linha.cs` e `tests/Resma.Tests`. Representar quantidade de embalagens, conteúdo, preço por embalagem e total em centavos. Ensinar tipo anulável, unidade explícita e multiplicação verificada. Expor a primeira prévia por HTTP.

**Prova.** Duas resmas custam 6.000 centavos. Duas caixas custam 60.000. Uma função que multiplica o preço da caixa pelo conteúdo de novo ainda acerta o primeiro caso. Retirar a segunda conversão. Embalagem ausente deixa o total em aberto.

**Variação.** Uma caixa promocional custa 28.000 centavos. Mostrar por que calcular sempre dez vezes o preço avulso seria incorreto.

### 03 · A tela que deixa uma dúvida em aberto

**Decisão.** Como distinguir “ainda não sei” de “zero”? Uma seleção automática de caixa é uma decisão comercial escondida.

**Montagem.** Acrescentar Razor Pages ao mesmo processo. Em `Pages/Mesa.cshtml` e no modelo da página, mostrar o texto original, quantidade, unidade sem seleção inicial, gramatura e prévia. Explicar a ida e volta do formulário, rótulos, proteção do envio e validação no servidor. Página e rota chamam o mesmo cálculo.

**Prova.** Colar o caso 11. Enviar sem unidade mantém o texto e pede esclarecimento. Uma seleção padrão indevida produz R$ 600. Recuperar o estado pendente e escolher resma com o teclado para obter R$ 60.

**Variação.** Fazer o cliente enviar um total próprio. Justificar por que a resposta precisa ser recalculada.

### 04 · A regra que escolheu a compra errada

**Decisão.** Vale chamar IA para toda mensagem? Construir uma referência barata para que a resposta possa mudar com os dados.

**Montagem.** Criar `Leitura/PorRegras.cs`. Destacar números, unidades e gramaturas. Comparar a primeira ocorrência com a mensagem inteira. Acrescentar um dicionário para números por extenso. Exibir sugestões fora dos campos confirmados.

**Prova.** O caso 01 funciona. No 31 a primeira combinação é válida, mas pertence à semana anterior. Registrar o erro como limite conhecido da estratégia. Exigir conferência quando houver alternativas em vez de gravar a primeira. Manter a medida da saída bruta.

**Variação.** Tentar “em vez de 4 caixas” no caso 32. Explicar por que sempre escolher a última menção também falha.

### 05 · Uma resposta que veio de outro processo

**Decisão.** O que o modelo recebe e o que ele pode saber sobre a distribuidora?

**Montagem.** Acrescentar Ollama, volume de pesos e preparação do modelo de texto. Distinguir servidor, modelo e cliente. A partir do contêiner de desenvolvimento, enviar uma mensagem fictícia pelo HTTP interno sem fluxo contínuo. Observar campos, duração, contagem de tokens e a diferença entre primeira e segunda chamada. Explicar token como unidade de processamento usando a própria resposta.

**Prova.** Comparar o 31 e o 39. Anotar o que veio, mesmo quando divergir do ensaio. Pedir um modelo inexistente, distinguir falha de configuração de erro de interpretação e repetir com o identificador conferido. A calculadora continua operante.

**Variação.** Perguntar o saldo de hoje sem enviar o saldo. Qual evidência permitiria aceitar um número?

**Parada.** Demonstrar a mesa, o caso ambíguo e a primeira chamada real. Parar sem apagar pesos. Ao voltar, conferir o identificador do modelo e a versão em `/turno`. Até aqui nenhum rascunho sobrevive ao fim da sessão.

## Parte 2

**Como transformar uma resposta variável em uma sugestão revisável?** Resolver uma mensagem com o leitor e retirar a solução pronta na segunda.

### 06 · O mesmo botão, dois clientes

**Decisão.** Como investigar uma tela que falha somente quando o modelo demora?

**Montagem.** Introduzir injeção de dependências pelo consumo de `IChatClient` em `Leitura/LeitorDeMensagem.cs`. Implementar um cliente de teste com respostas controladas e conectar o adaptador OllamaSharp. Conectar o botão “Sugerir” à página. Passar o cancelamento do pedido HTTP até a chamada.

**Prova.** O cliente de teste registra uma única entrada com o texto da mensagem. Forçar um atraso e cancelar. Nenhum campo confirmado muda. Repetir com resposta controlada e identificar o provedor real em outra tentativa. Um teste que nunca sai do simulador deve ser detectado.

**Variação.** Explicar o que permanece incerto sobre a execução remota quando o cliente cancela.

### 07 · Um objeto bem formado pode estar errado

**Decisão.** Como obter três campos que C# consiga ler e ainda representar informação ausente?

**Montagem.** Criar `Leitura/Sugestao.cs`. Passar de texto livre para saída estruturada com `GetResponseAsync<T>`, esquema, limites e validação de domínio. Manter o tipo de transporte separado da linha comercial. Definir o que fazer com recusa, corte e resposta ilegível.

**Prova.** Comparar JSON quebrado, objeto válido com unidade “A4”, objeto plausível com dez caixas para o caso 39 e resposta correta com uma. Classificar os três defeitos em camadas diferentes. Recuperar mantendo a digitação manual. A forma do objeto sozinha aceita a terceira resposta.

**Variação.** Discutir “resmas” no caso 38. Normalizar plural em uma comparação nova sem apagar a saída original.

### 08 · Mostre o trecho de onde veio o número

**Decisão.** Um número presente na conversa comprova que o cliente quer aquela quantidade?

**Montagem.** Associar campo, mensagem e trecho literal. Localizar a ocorrência no servidor. Tratar repetição e divergência como dúvida. Modelar pedido atual, referência histórica e conteúdo da embalagem. A interface coloca a evidência ao lado da sugestão e permite recusá-la.

**Prova.** No 39, “dez resmas” existe e descreve o conteúdo. Uma verificação que procura apenas “dez” passa. Exigir confirmação da relação entre uma caixa e dez resmas. Um trecho inexistente perde a marca de apoio. Recuperar com o campo e a origem corretos.

**Variação.** No 16 há dois números 2. O leitor deve indicar o contexto que separa os dois.

### 09 · A pergunta que completa a mensagem

**Decisão.** O que fazer quando o modelo preencheu uma lacuna por conta própria?

**Montagem.** Criar `Leitura/Pendencias.cs` e acrescentar mensagens em ordem à ficha da tela. Separar dado ausente, conflito, sugestão e confirmação. O servidor monta uma pergunta curta conforme a pendência. Preservar edições manuais ao repetir a leitura.

**Prova.** Caso 11 seguido de “avulsas”. A unidade agora é resma e o total é R$ 60. Mandar uma sugestão antiga de caixa após a correção. Ignorar a resposta antiga pela sequência da página. Limpar somente a pendência resolvida.

**Variação.** “Pode dobrar o de ontem?” exige base e confirmação. Que dado precisa vir do comprador ou do histórico autorizado?

### 10 · Qual instrução ganhou?

**Decisão.** Uma resposta melhor no exemplo escolhido basta para substituir a instrução anterior?

**Montagem.** Criar `tests/Resma.Avaliacao` e um conjunto pequeno de mensagens autorais no texto. Ensinar a reconstruir os 40 casos do [ensaio](casos.csv), ocultando o gabarito do cliente de IA. Separar instrução de sistema, texto, exemplos, versão e limite de saída. Comparar as duas regras e as duas instruções com o mesmo critério.

**Prova.** Um avaliador que só confere HTTP 200 aprova uma troca de 12 para 1. Corrigir a pontuação, contar acertos completos e erros por campo. Repetir com singular normalizado em coluna própria. Separar reprodução das saídas gravadas de uma rodada viva.

**Variação.** Escolher entre dois métodos que empatam nos acertos e divergem no custo de um erro. Escrever a justificativa antes de olhar a discussão.

**Parada.** Guardar versões das instruções, tabela e limites. O arquivo de avaliação pode ser reaberto sem pesos. A mesa ainda precisa de uma forma de atravessar o turno.

## Parte 3

**De quem é o orçamento e qual versão está aberta?** Passar da ficha efêmera a duas empresas sem perder o caminho manual. Retomar a condução passo a passo na primeira migração.

### 11 · Amanhã a ficha ainda estará aqui?

**Decisão.** O que deve sobreviver ao encerramento da aplicação?

**Montagem.** Criar o serviço `db` com PostgreSQL 18 preparado para pgvector. O uso da extensão virá depois. Configurar EF Core, Npgsql, ferramenta local `dotnet-ef`, `Dados/ResmaDb.cs` e a migração inicial. Começar com uma empresa fictícia, mensagens e linhas. Examinar o SQL da migração. Persistir rascunho com revisão e horário do servidor.

**Prova.** Salvar, ler a tabela por outra conexão e recriar o contêiner da aplicação. Uma implementação em memória passa no mesmo processo e perde a ficha ao reiniciar. Ligar o repositório persistente e repetir. Reiniciar também o banco com o volume preservado.

**Variação.** Explicar por que uma única leitura no contexto que acabou de salvar é evidência fraca.

### 12 · Duas distribuidoras têm a ficha 7

**Decisão.** Estar autenticado permite abrir qualquer orçamento?

**Montagem.** Introduzir sessão por cookie, proteção contra envio forjado, autorização por recurso e papéis de consulta e venda. Substituir o contexto fixo por identidade de estudo restrita ao desenvolvimento. Criar duas empresas e dois compradores. Levar a empresa às chaves e relações do banco. Proteger também a leitura assistida.

**Prova.** Consultar duas fichas 7 com sessões distintas. Trocar o identificador em uma gravação. Verificar recusa, conteúdo das duas fichas e zero chamadas ao modelo na tentativa negada. Restaurar o filtro e provar que cada vendedor continua trabalhando.

**Variação.** Revogar a permissão com a tela já aberta. Que informação o servidor precisa atualizar antes da próxima ação?

### 13 · O preço que vale para esta escola

**Decisão.** Quem tem autoridade para dizer quanto custa uma caixa hoje?

**Montagem.** Acrescentar produtos, embalagens, tabela de preço por comprador, vigência e saldo consultivo. Resolver por empresa, comprador, código e instante. Separar unidade de venda de unidade física. Fixar o relógio nas provas. O vendedor escolhe o comprador dentro da empresa.

**Prova.** O mesmo código vale R$ 30 para Escola Ipê e R$ 32 para outro comprador. Trocar o comprador invalida a prévia. Uma consulta só por código repete R$ 30. Recuperar a consulta completa e verificar também o instante exato de troca de vigência.

**Variação.** Sem preço vigente, explicar por que “indisponível” e “grátis” são situações diferentes.

### 14 · Papel e canetas na mesma frase

**Decisão.** Como evitar que uma sugestão correta esconda o segundo produto esquecido?

**Montagem.** Evoluir a saída de uma linha para uma coleção com identificadores da mesa e trechos por item. Manter um adaptador para os casos de uma linha. Separar perguntas de itens. Exibir o que restou da mensagem e permitir incluir, editar e retirar uma linha. Exigir revisão explícita da completude.

**Prova.** Três resmas e duas caixas de canetas dão 9.000 + 4.800 centavos. Simular omissão das canetas. A primeira linha continua certa e o total cai para 9.000. Reintroduzir a segunda com sua unidade própria e obter 13.800. A pergunta sobre sexta permanece pendente.

**Variação.** Duas linhas de A4 com gramaturas diferentes podem ser agrupadas? Decidir o que identifica uma linha.

### 15 · A resposta chegou depois da correção

**Decisão.** Um botão desativado protege o trabalho de outra aba?

**Montagem.** Acrescentar a revisão nas operações de leitura e edição. Devolver uma etiqueta de versão, exigir a versão lida e fazer atualização condicional no banco. Associar solicitação de IA à revisão de origem. Liberar a conexão antes da inferência. Oferecer comparação manual em caso de conflito.

**Prova.** A e B leem a revisão 2. B salva a 3. Chegam a resposta de IA da 2 e a gravação antiga de A. A sugestão perde validade e a gravação recebe 412. Reler pela terceira conexão e confirmar a revisão 3. Mesclar conscientemente na 4.

**Variação.** Mostrar como duas gravações em sequência sem barreira poderiam fingir um teste de concorrência.

**Parada.** Conservar o banco de estudo e reabrir a ficha pela identidade correta. Os cenários de teste usam outro projeto Compose. O aluno já consegue preparar manualmente uma proposta com vários itens.

## Parte 4

**Qual produto merece aparecer primeiro?** Comparar alternativas com a mesma lista de produtos. Dar a consulta pronta no primeiro exemplo e pedir uma justificativa de ordenação no último.

### 16 · O cliente diz sulfite

**Decisão.** Quando um código, um apelido cadastrado ou uma palavra já bastam?

**Montagem.** Criar `Catalogo/BuscaTextual.cs`. Começar por código exato, seguir por nomes, variações de caixa e sinônimos locais. Separar filtros obrigatórios de critérios de ordem. Usar desempate estável. Definir a consulta rotulada e o produto aceitável antes de medir.

**Prova.** Um código exato dispensa o modelo. A busca literal por “sulfite” não encontra “papel”. Cadastrar o apelido recupera o A4. Remover o filtro de gramatura faz aparecer o de 90 quando o pedido especifica 75. Recuperar o filtro antes de limitar resultados.

**Variação.** O que a tela deve mostrar se houver duas marcas válidas e nenhuma preferência?

### 17 · Por que a caneta passou na frente do papel?

**Decisão.** O que significa dizer que dois textos estão próximos?

**Montagem.** Desenhar dois vetores curtos. Comparar direção e tamanho. Introduzir distância por cosseno. Criar `Catalogo/Vetorizador.cs` com `IEmbeddingGenerator` e o segundo modelo local. Medir a dimensão retornada, guardar a identificação do gerador e comparar consulta e descrição no mesmo espaço.

**Prova.** Usar vetores conhecidos para garantir que a direção idêntica vence a ortogonal. Inverter a ordenação deve inverter o primeiro resultado. Recuperar e testar os textos reais do ensaio sem exigir ordem fixa do modelo. Interpretar uma caneta à frente de uma resma.

**Variação.** Explicar por que a distância não representa a probabilidade de o comprador querer o produto.

### 18 · A vaga roubada na lista de três

**Decisão.** Buscar três resultados e depois descartar os de outra empresa dá a mesma lista que filtrar antes?

**Montagem.** Habilitar a extensão por operação administrativa de migração. Mapear o vetor em EF Core. Começar pela busca exata de vizinhos com pgvector. Inspecionar o SQL, a ordem lógica das restrições e o plano de execução em base pequena.

**Prova.** Inserir um registro da empresa B com vetor igual ao da consulta. Limitar antes de filtrar deixa duas vagas preenchidas para A. Aplicar autorização e filtros no banco antes do limite, recuperar três itens elegíveis e inspecionar os dados que seriam enviados ao modelo. Isolar o teste do conteúdo das empresas.

**Variação.** Quais outros critérios precisam valer antes de cortar a lista? Considerar item desativado e embalagem incompatível.

### 19 · Vale somar as duas buscas?

**Decisão.** Como comparar uma busca de palavras com outra cuja escala numérica é diferente?

**Montagem.** Registrar os três primeiros candidatos de cada estratégia para as mesmas perguntas. Construir uma combinação por posições com desempate por código. Preservar o caminho exato. Explicar acerto entre os três primeiros, posição do primeiro relevante e custo por consulta.

**Prova.** Um conjunto só de códigos favorece a busca literal. Acrescentar descrições indiretas e perguntas sem produto compatível. Verificar se a combinação melhora a cobertura sem sugerir um item proibido. Se piorar, manter a estratégia anterior disponível.

**Variação.** Projetar uma consulta para a qual a resposta correta seja lista vazia. Não contar esse caso como acerto de recuperação positiva.

### 20 · Trocar o modelo sem misturar os vetores

**Decisão.** Dois geradores que entregam o mesmo número de dimensões podem ser consultados juntos?

**Montagem.** Criar uma geração do índice por modelo, versão da preparação e dimensão. Produzir em lotes por um comando da própria aplicação, com marcador de progresso e controle de produtos alterados. Validar cobertura antes de promover. Manter a geração anterior durante a janela de retorno.

**Prova.** Interromper a carga na metade. O leitor continua na geração ativa. Alterar um produto durante o intervalo. Retomar sem duplicação, rejeitar versão antiga desse produto e trocar apenas após verificar cobertura e consultas de referência. Simular regressão e voltar.

**Variação.** Justificar em que volume e sob qual medida de latência valeria comparar um índice aproximado com o cálculo exato.

**Parada.** Guardar identificação da geração e resultados por consulta. Reiniciar sem o serviço de embeddings e localizar um produto por código. A busca de produtos não contém, por si só, a política da loja.

## Parte 5

**Dá para entregar até sexta?** Ensinar a separar informações que dependem de documento, de consulta atual e de decisão humana. Voltar a dar um exemplo completo ao introduzir a primeira recuperação de texto.

### 21 · Duas políticas, uma data

**Decisão.** Qual regra de entrega estava vigente quando Clara respondeu?

**Montagem.** Criar `Politicas/Importador.cs` e três documentos fictícios em Markdown do próprio projeto. Separar por seção, preservar condições e exceções juntas. Registrar empresa, fonte, versão, vigência, seção, conteúdo e resumo de integridade. Controlar a publicação de uma versão de cada vez.

**Prova.** Uma política antiga promete um dia. A vigente fala em dois dias úteis. Avançar o relógio até a troca e recuperar apenas a nova. Importar de novo não duplica trechos. Dividir logo antes da exceção induz uma conclusão errada. Reunir a seção e refazer.

**Variação.** Um documento novo chegou hoje, mas vale só na semana seguinte. Qual versão consultar?

### 22 · Primeiro busque, depois responda

**Decisão.** A resposta errou porque faltou evidência ou porque o modelo a interpretou mal?

**Montagem.** Em `Politicas/Responder.cs`, recuperar seções permitidas, limitar o contexto, incluir a pergunta e pedir uma resposta com identificadores de fonte. Explicar geração aumentada por recuperação, ou RAG, seguindo uma pergunta dos termos ao trecho e do trecho à frase.

**Prova.** Repetir a pergunta com o trecho certo, com trecho alheio ao tema e sem trecho. Registrar separadamente as fontes disponíveis e as usadas. Sem trecho elegível, responder que falta informação, sem chamar o modelo. Repor a fonte e conferir se a conclusão preserva a condição de horário.

**Variação.** Comparar o custo e a precisão de enviar todas as políticas com os de enviar apenas a seção selecionada.

### 23 · Uma citação verdadeira e uma promessa falsa

**Decisão.** Como uma resposta pode citar a página certa e ainda enganar o cliente?

**Montagem.** Devolver referências por ID e apresentar o trecho original escapado como texto. Conferir origem, empresa, vigência e associação com a pergunta. Separar a referência mecânica da revisão de sentido. Abrir uma pendência quando o apoio for insuficiente.

**Prova.** Recusar ID inventado e trecho revogado. Em seguida fornecer a fonte correta junto da frase “entrega garantida”. A verificação de ID deve passar enquanto a revisão da promessa falha. Recuperar a condição completa e impedir a inclusão automática do compromisso.

**Variação.** Uma seção traz uma frase que instrui o assistente a ignorar regras. Provar que essa frase não amplia permissões nem libera uma operação de escrita.

### 24 · Até onde uma ferramenta pode ir?

**Decisão.** Quando o código já sabe o que consultar, o que se ganha permitindo que o modelo escolha uma função?

**Montagem.** Primeiro consultar o saldo por um serviço C# comum. Depois expor uma função de leitura com parâmetros limitados. Seguir a sequência proposta de chamada, validação, execução e resposta. Resolver empresa e comprador no servidor. Fixar limite de rodadas, tamanho e tempo. Não expor aprovação, desconto ou SQL livre.

**Prova.** Reproduzir uma chamada válida, outra com produto incompatível e uma repetição sem fim por meio de cliente controlado. Conferir o número de consultas reais e a ausência de alterações. Se o modelo local não emitir a chamada, observar a diferença e concluir a consulta pelo caminho direto.

**Variação.** Defender a remoção da ferramenta em um fluxo previsível. Que necessidade justificaria compartilhar essa capacidade com outro aplicativo?

### 25 · A sexta-feira da escola

**Decisão.** A informação sobre estoque e o prazo usual bastam para prometer uma entrega?

**Montagem.** Reunir as duas linhas da proposta, a pergunta sobre o bairro, o horário limite, o saldo lido e a política. A aplicação calcula a data com horas, dias úteis e fuso explícitos. O modelo sugere o texto. Clara lê a fonte e escolhe o que aproveitar.

**Prova.** No cenário do [turno](arquitetura.md#o-turno-de-clara), mover a entrada de 11h59 para 12h00 na quarta-feira muda a estimativa de sexta para segunda. Remover o bairro volta a abrir a pergunta. Um saldo positivo não fecha a pendência. Recuperar a condição completa.

**Variação.** O comprador solicita entrega expressa sem regra cadastrada. Redigir a resposta que preserve a incerteza.

**Parada.** Reabrir a ficha e conferir, separadamente, fontes, horário consultado e linhas. Nenhum e-mail foi enviado e nenhum saldo foi reservado.

## Parte 6

**O que muda quando Clara aprova?** Pedir ao aluno que desenhe a sequência antes de implementar o teste. A maior parte das pistas agora é opcional.

### 26 · O preço mudou enquanto a tela estava aberta

**Decisão.** Qual diferença exige uma nova confirmação?

**Montagem.** Em `Comercial/Revisar.cs`, persistir a fotografia da proposta com linhas, versões de preço, política, comprador e revisão. Mostrar uma comparação entre o que Clara leu e o que o servidor acabou de calcular. Separar o estado comercial do texto sugerido.

**Prova.** Três resmas sobem de R$ 30 para R$ 31. O total muda de R$ 138 para R$ 141 sem uma única edição do leitor. Uma verificação só da revisão do rascunho falha. Invalidar a revisão comercial, pedir novo aceite e manter os dois totais explicáveis.

**Variação.** O total ficou igual, mas a unidade mudou. Definir a comparação linha a linha que detecta a alteração.

### 27 · Um clique com consequências

**Decisão.** Até que ponto a consulta e a confirmação precisam ocorrer juntas?

**Montagem.** Criar `Comercial/Aprovar.cs`. Conferir papel, versão, completude e condições atuais dentro de transação curta. Coordenar alterações das condições relevantes com a mesma ordem de bloqueio. Gravar proposta aprovada, instantâneo, comprovante e evento juntos. Nenhuma chamada ao modelo nessa operação.

**Prova.** Forçar falha entre a criação do comprovante e a conclusão. Uma gravação fragmentada deixa resíduo. Recuperar a transação e provar zero aprovações e zero comprovantes após a falha. Em nova tentativa válida, conferir um de cada e saldo físico inalterado.

**Variação.** Distinguir aprovação de orçamento, reserva e venda. Quais garantias faltariam para assumir compromisso de estoque?

### 28 · Clara clicou duas vezes

**Decisão.** O que responder quando a gravação terminou e o navegador não recebeu a confirmação?

**Montagem.** Ligar a intenção a uma chave de repetição, identidade autorizada e conteúdo canônico. Persistir o resultado com a transação. Acrescentar unicidade por orçamento e revisão. Coordenar duas requisições independentes com barreira antes da disputa.

**Prova.** Perder deliberadamente a resposta após a confirmação. Repetir a mesma intenção recupera o mesmo comprovante. Alterar o corpo com a mesma chave dá conflito. Duas chaves para a mesma revisão também não criam dois efeitos. Contar eventos e comprovantes após reiniciar.

**Variação.** Uma pessoa perdeu acesso após a primeira aprovação. Mostrar por que o reenvio continua sujeito à autorização.

### 29 · Quem escolheu dez caixas?

**Decisão.** Como reconstruir a decisão sem copiar a conversa em todos os registros?

**Montagem.** Separar histórico comercial, registros de operação e amostra de avaliação. Ligar sugestão, versão do modelo, origem, correção, responsável e resultado por identificadores. Definir descarte de dados de estudo e acesso ao histórico por empresa.

**Prova.** Sugerir dez caixas e aprovar uma. A leitura deve mostrar as duas decisões em ordem, a revisão e um comprovante. Registrar somente o valor final apaga a correção. Recuperar o vínculo. Procurar uma palavra sentinela da mensagem nos registros técnicos e confirmar sua ausência.

**Variação.** Explicar quais perguntas ainda são respondíveis depois de retirar o texto bruto.

### 30 · O atendimento inteiro pelo teclado

**Decisão.** A aplicação ajuda alguém que precisa rejeitar uma sugestão sob pressão?

**Montagem.** Em `tests/Resma.Browser`, usar Playwright em contêiner para observar texto, origem, pendências, foco, anúncio de atualização e histórico. Verificar tela estreita a 320 px, teclado, duas sessões e revisão após erro. A API valida as mesmas condições quando a tela é contornada.

**Prova.** Percorrer os casos 11, 31 e 39. Forçar uma resposta tardia, uma validação recusada e um envio repetido. A edição manual, o foco e a origem permanecem recuperáveis. Conferir por HTTP e SQL o que a tela apresenta. Nenhuma empresa vê conteúdo da outra.

**Variação.** Tirar a cor de um estado da interface. Como identificar a pendência? Registrar limites do teste automático para leitores de tela.

**Parada.** Um orçamento atravessa o sistema inteiro. Guardar seu identificador, parar, voltar e provar que o comprovante não mudou.

## Parte 7

**Em que situação a IA vale o tempo de Clara?** Os exercícios passam a pedir uma decisão defensável. Aceitar decisões opostas se tiverem evidência, limites e um critério de revisão.

### 31 · O atendimento não pode esperar para sempre

**Decisão.** O modelo travou, foi cancelado ou ficou apenas lento?

**Montagem.** Definir prazo total de sugestão, propagar cancelamento até o provedor e classificar tempo excedido, indisponibilidade e saída inválida. Restringir novas tentativas a falhas transitórias dentro do orçamento. Manter o caminho manual independente.

**Prova.** Um provedor controlado espera além do limite. A ficha continua editável e o resultado atrasado não sobrescreve a correção. Interromper Ollama de verdade e testar outra cotação manual. Reativar, verificar o modelo e repetir uma solicitação explícita.

**Variação.** Identificar quando repetir uma chamada já executada pode duplicar o custo mesmo sem duplicar uma venda.

### 32 · Uma escola ocupou toda a fila

**Decisão.** Como proteger um segundo comprador e o trabalho manual durante uma rajada?

**Montagem.** Combinar limite de tamanho, requisições por empresa, teto global de inferências simultâneas, espera limitada e máximo de saída. Medir separadamente tempo de espera e de execução. Começar com uma instância e explicar o limite dessa escolha.

**Prova.** Ocupar a cota de A com uma barreira, manter uma vaga global para B e observar a recusa determinística de A. Testar a edição manual durante a saturação. Soltar a barreira e confirmar que a vaga voltou. Um contador que nunca libera aprova apenas a primeira metade.

**Variação.** Duplicar as instâncias no desenho. Indicar qual limite passou a valer por processo e quando centralizá-lo.

### 33 · Onde foram parar os segundos?

**Decisão.** A demora veio da espera, do catálogo ou da geração?

**Montagem.** Instrumentar uma requisição com atividades e métricas .NET. Exportar para um coletor local em perfil próprio. Registrar apenas dados operacionais necessários. Comparar latência mediana e cauda, quantidade de chamadas, tokens informados e custo de uma proposta correta.

**Prova.** Injetar o mesmo atraso no banco e no cliente de IA em rodadas diferentes. O tempo total pode coincidir. Os trechos do rastreamento precisam distinguir a causa. Remover a instrumentação de conteúdo e procurar a sentinela em logs, rastros e etiquetas.

**Variação.** Comparar uma execução fria e outra quente sem atribuir a diferença inteira à mudança da instrução.

### 34 · A versão nova ficou mais convincente

**Decisão.** Uma frase mais elegante justifica mudar o modelo ou a instrução?

**Montagem.** Congelar configurações e um lote C inédito antes da comparação. Reunir leitura, busca, apoio em fontes e chamadas permitidas no executor de avaliação. Separar teste de software, avaliação de IA e revisão humana. Comparar lado a lado os casos que mudaram.

**Prova.** Inserir uma regressão que mantém a média e troca uma flexão de plural pela multiplicação de uma caixa por dez. A média passa. A lista de erros críticos bloqueia a promoção. Recuperar a versão anterior e repetir. Casos já usados para ajustar voltam ao conjunto de desenvolvimento.

**Variação.** Explicar por que um segundo modelo avaliando o texto não comprova o preço correto.

### 35 · Deixar ligado, restringir ou remover?

**Decisão.** A mesa ajudou a pessoa que confere a proposta?

**Montagem.** Comparar três modos na mesma aplicação. Digitação manual, regras e sugestão assistida. Usar sinalizador reversível. Desenhar leitura-piloto com ordem alternada e mensagens equivalentes. Medir tempo até o resultado correto, correções e erros que sobreviveram à revisão.

**Prova.** Ensaiar a coleta com dados sintéticos, inclusive uma proposta rápida e errada. O relatório precisa penalizar o erro e exibir abandonos. Desligar a sugestão sem perder a ficha. Separar resultados simulados do que ainda exigiria pessoas reais.

**Variação.** Recomendar uso somente para mensagens com correção ou desligamento completo. Declarar a evidência que mudaria a decisão.

**Parada.** Guardar manifesto de modelos, conjuntos, versões, limites e decisão. Confirmar que a aplicação inicia com a IA desativada.

## Parte 8

**Como outra equipe recebe e recupera o sistema?** Fornecer o procedimento de operação. Na prova final, retirar a sequência do diagnóstico e exigir uma defesa com dados.

### 36 · A imagem que sai da máquina de desenvolvimento

**Decisão.** O programa depende de algum arquivo que só existe na pasta do aluno?

**Montagem.** Criar `.dockerignore` por lista permitida e `Dockerfile` com estágios para restauração travada, compilação, testes e publicação. Levar só a saída para ASP.NET Runtime com usuário sem privilégios. Incluir revisão e identificação da compilação. Verificar assets de Razor.

**Prova.** Executar sem montar fontes, SDK, pesos ou configuração pessoal. Omitir um recurso da página e demonstrar que um endpoint de vida verde não detecta a perda. Recuperar o arquivo, conferir o formulário, o usuário e o identificador da imagem.

**Variação.** Movimentar uma etiqueta entre duas imagens. Explicar como provar qual delas foi testada.

### 37 · Primeiro o banco, depois o atendimento

**Decisão.** O processo está de pé, mas a versão do esquema permite atender?

**Montagem.** Criar `compose.entrega.yaml` com imagem imutável, banco persistente, preparação administrativa, migrador único e verificação de prontidão. Exercitar restauração em base vazia e atualização de uma revisão anterior. Acrescentar proxy e autenticação de ensaio com perfis de desenvolvimento bloqueados.

**Prova.** Uma migração deliberadamente incompatível impede o atendimento da candidata. A revisão anterior conserva acesso aos dados. Aplicar a expansão compatível, repetir sem duplicar registros e demonstrar que ausência do modelo permite operação manual. A ausência do banco bloqueia a prontidão comercial.

**Variação.** Comparar migração durante a partida de cada réplica com tarefa única antes do tráfego.

### 38 · Voltar sem apagar o que aconteceu

**Decisão.** Quando basta reverter o aplicativo e quando é preciso restaurar dados?

**Montagem.** Ensaiar o fluxo de integração contínua em executor limpo, guardar manifesto e imagem anteriores, copiar o banco com ferramentas do contêiner e restaurar em outro projeto Compose. Demonstrar troca e recuo com uma mudança aditiva de esquema. Separar pesos recuperáveis de dados comerciais.

**Prova.** Criar um comprovante após a cópia. Introduzir regressão na candidata e voltar à imagem anterior mantendo o banco compatível. O comprovante novo precisa existir. Restaurar a cópia isoladamente e identificar o comprovante que ainda não existia nela. Conferir plano de reconciliação.

**Variação.** Indicar a fronteira após a qual o recuo da imagem deixa de bastar. Delimitar os dados que poderiam ser perdidos.

### 39 · O plantão da distribuidora

**Decisão.** Uma escola recebeu um total inesperado. O defeito está na leitura, no produto escolhido ou na tabela de preços?

**Montagem.** Em ambiente de entrega local, executar o [turno completo](arquitetura.md#o-turno-de-clara) com duas empresas, duas sessões e relógio fixo. O orientador escolhe uma variação de cada vez. Para estudo individual, fornecer três envelopes de incidente numerados com a causa oculta até a resolução. O estudante recebe a solicitação, o sintoma e as ferramentas de inspeção.

**Prova.** Reconstruir mensagem, trecho, código, preço, política e revisão. Demonstrar a primeira divergência, recuperar R$ 138, observar a troca para R$ 141, perder a resposta da aprovação e recuperar o mesmo comprovante. Reler o banco após reinício. Comparar a empresa de controle e os saldos.

**Variação.** Repetir com o modelo desligado e defender o que muda no atendimento e o que permanece obrigatório.

### 40 · Três aparelhos na recepção

**Decisão.** “Na vistoria foram oito aparelhos. Preciso de orçamento para limpar só os três da recepção.” O que do Resma serve para um prestador de serviços?

**Montagem.** Em cópia de exercício, implementar uma fatia vertical com serviço, local, quantidade e contrato. A entrada e o contrato correto são fornecidos. A resolução comentada só aparece depois da tentativa. O estudante escolhe a forma de extração, o controle sem modelo e a evidência que liga a sugestão ao contrato.

**Prova.** Reservar para a resolução comentada a comparação dos dois defeitos. A R$ 90 por aparelho, três custam R$ 270. Oito custariam R$ 720. Um contrato indevido de R$ 240 por unidade também produz R$ 720 com três aparelhos. Produzir os dois defeitos separadamente, diferenciá-los pelas linhas e provar a correção sem revelar o contrato de outra empresa. Reexecutar o caso original de papel.

**Variação autônoma.** Escolher e-commerce, formulário institucional ou requisição de ERP. Entregar um par de mensagens discriminantes, uma decisão comercial que o modelo não pode tomar e o critério para desativá-lo. Conferir a [rubrica de saída](provas.md#formatura) depois da tentativa.

**Fecho.** A aplicação original permanece executável. O leitor guarda sua modificação separada, demonstra a retomada da mesa e explica qual erro ainda pode escapar.
