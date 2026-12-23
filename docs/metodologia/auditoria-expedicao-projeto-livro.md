# (5/34) Expedição · projeto e montagem independente

A revisão de *Testes de APIs em .NET* começou no commit local `88fa939` do acervo. Três agentes revisaram o [projeto](../../books/csharp/expedicao/project/README.md). Outros três reavaliaram a candidata e retornaram aos pontos alterados. A coordenação executou as verificações em laboratórios Docker isolados. O [livro em português](../../books/csharp/expedicao/pt-br/Sumário.md) contém 18 capítulos.

## Riscos, correções e provas

- **Etiqueta na tela.** Uma resposta HTTP bem-sucedida podia exibir uma etiqueta alheia. Agora exigimos a mesma remessa, o mesmo peso e um número inteiro positivo. No Chromium a 360 px, o cliente rejeitou outra remessa, outro peso, zero e número fracionário. O ensaio também cobriu interrupção, desbloqueio, repetição e conflito. Corrigimos a contagem no README. A página faz cinco envios reais e o roteiro intercepta outros cinco.
- **Identidade.** O pacto anterior, só com dígitos, escondia a distinção de maiúsculas e minúsculas na comparação de texto. O pedido do novo pacto usa letras maiúsculas. A resposta esperada está em minúsculas e o consumidor compara os valores como `Guid`. O navegador também usa um pedido em maiúsculas na recuperação.
- **Persistência.** Reiniciar com um depósito em memória poderia produzir a etiqueta número 1 e deixar o banco intocado. O primeiro pedido após cada reinício agora usa outro peso e exige conflito. A repetição correta precisa recuperar número, remessa e peso. O laboratório preservou a linha na ida, na volta e na reaplicação e recusou desfazer a coluna enquanto havia uma impressão registrada.
- **Prazos.** O parceiro de 803 g agora entrega uma resposta válida após dez segundos. Encerrar a conexão sem responder também poderia gerar 504 com prazo excessivo. Fixamos a janela inicial da prova em quatro segundos. O ensaio com PostgreSQL gerou cinco registros para os cinco casos do parceiro e conservou o número da etiqueta na repetição. A interrupção do gateway ficou limitada à bancada descartável.
- **Bancadas.** Cada comando gera um identificador aleatório independente da senha. A recuperação da etapa 11 não inicia nem encerra o projeto de estudo e para se não puder gerar a pasta. O README orienta localizar cada projeto pelo nome completo. Nos ensaios coordenados, o gerenciador local deu nome e faixa de rede exclusivos aos projetos. Os scripts do aluno continuam usando o Compose comum.

## Provas coordenadas

Com uma cópia do livro, rodamos `bash .github/validar-livro.sh expedicao` em Docker. As 18 etapas passaram, com 37 testes no último estado. A prova pegou doze alterações deliberadas, entre elas a chave trocada, o arredondamento em 501 g, a resposta com outra unidade, as violações de acesso e a dependência proibida. O Pact aceitou a igualdade das chaves e recusou o peso trocado com esquema idêntico.

- Isolamos a remessa vazia com peso válido. Ao retirar a recusa de UUID zerado, `dotnet test --project tests/Checks --filter-class HttpTests` detectou 200 em vez de 400. Os cinco testes voltaram a passar com a guarda restaurada. Executamos também `bash scripts/metrics.sh`, incluindo NUnit, MSTest e a contraprova em 501 g. O Stryker encerrou a segunda medição em 71,43%.
- Rodamos os scripts de `db`, `browser`, `rehearse` e `load` em projetos temporários, adaptando só a identificação e a rede para a máquina local. Com duas entregas pelo Redis houve uma emissão. Ao devolver o número como texto, a entrega ficou pendente. A retomada aceitou o número correto. Uma janela de quinze segundos permitiu a resposta dos 803 g, confirmando a diferença entre espera e indisponibilidade. Ao desligar a conexão com o banco na cópia, a prova de reinício recusou um 200 no lugar do 409 esperado.
- No k6, quatro operadores completaram 300 pares em oito segundos sem falhas HTTP na primeira medição local. O número é uma observação na bancada compartilhada. A verificação por operador não demonstra que operadores distintos obtiveram números distintos.

## Reconstrução independente em português

As turmas receberam apenas o sumário e as 18 páginas, pastas independentes e Docker. Cada estudante transcreveu os arquivos e as substituições dos blocos com auxílio de uma rotina própria. Os controles com falhas aconteceram em cópias, separados da entrega. Os identificadores das edições abaixo correspondem aos doze primeiros dígitos do SHA-256 dos Markdown concatenados por nome.

### Diagnóstico · `95025f09c6a4`

As três tentativas coincidiram em conteúdo, caminhos e permissão de execução com os 59 arquivos da última etapa dessa versão.

- `exp_a1` precisou retomar a bancada depois de `./m down` no capítulo 7. Uma chave nova por tentativa derrubou os três testes selecionados de repetição. Com a chave original os quatro casos passaram.
- `exp_a2` precisou distinguir o verificador em Python da montagem do aluno. Mudar `cents` para `amount` preservou cinco testes HTTP tipados e quebrou o teste do JSON. A restauração recuperou a prova.
- `exp_a3` identificou a saída do segundo terminal antes da repetição. Em um programa mínimo próprio com as classes transcritas e o simulador da resposta perdida, zerar só o retorno manteve a gravação, mas entregou zero. Restaurada a resposta, duas chamadas produziram uma linha e o número 1.

Explicitamos as retomadas de sessão, a finalidade do Python e a partida das tarefas isoladas. O exercício do seletor agora vem depois da criação do cliente de navegador. A exploração final separa memória e persistência e começa com o serviço disponível. Na prova do parceiro, uma resposta indevida com 200 agora indica o peso observado. O exercício de carga distingue o resumo dos pares da inspeção de cada resposta.

### Confirmação · `ed3d90fa41a7` e releituras

A segunda turma também montou exatamente os 59 arquivos, com as mesmas permissões. Conferimos 41 substituições por tentativa. No primeiro levantamento de B3, uma pergunta em prosa tinha entrado na contagem como substituição. A conferência dos alvos corrigiu o total.

- `exp_b1` conseguiu seguir a explicação da perda da resposta sem a imagem do capítulo 2. As entradas incluíram apenas os Markdown. Conferimos separadamente a presença do PNG no livro. O agente provocou a troca de `cents` no JSON e a troca do conflito 409 por 400. Cada alteração foi detectada por uma classe de testes diferente. Os seis casos passaram após a restauração.
- `exp_b2` distinguiu a falta de conteúdo do envio de campos inválidos. Trocou o nome no JSON e, separadamente, aceitou por engano a cotação no instante exato da expiração. O teste do documento detectou só a primeira troca. A leitura por HTTP detectou só a segunda. Os seis casos voltaram a passar.
- `exp_b3` assinalou a dificuldade de descobrir qual resposta e qual campo divergiam em um par de respostas 200. Compilou um recorte da repetição sem rede. A segunda tentativa entregou zero no lugar de 1 com uma única emissão. Restaurado o código, o número voltou a coincidir.

Nos capítulos 6 a 9, isolamos os exemplos de valores inválidos, identificamos a resposta e o campo incorreto, separamos nome do JSON e propriedade C# e indicamos onde guardar os arquivos de controle. Nos capítulos 11 a 13, limitamos as duas consultas de estado do parceiro, explicitamos as chaves do ramo de recusa e distinguimos as pendências do grupo do histórico do fluxo. No capítulo 16, a dica de redirecionamento vem após a criação do comando.

Os três agentes remontaram o livro com as correções. Na releitura de `61fb05152e3a`, ainda era possível abrir o segundo terminal na bancada original. Os capítulos 1 e 18 agora usam a configuração da própria cópia. Os três conferiram novamente a edição `52d86a5e05c5` sem consultar a referência.

## Decisão

Os três resultados finais coincidem com os 59 arquivos de `scripts/etapas.py`, inclusive nos modos de execução. Repetimos a extração, a ajuda e a sintaxe das 18 etapas. Mantivemos a prova de compilação já feita porque as alterações seguintes se limitaram a dois scripts de laboratório e às explicações. Executamos de novo as partes afetadas.

- Sem a validação do peso, a resposta 200 com 806 g para a entrada de 805 g gerou o diagnóstico esperado. Com a comparação restaurada, o roteiro completou os cinco casos e a reentrega pelo Redis. Ambas as sondagens com prazo receberam a resposta do parceiro.
- Esperar 502 g na prova de carga reprovou 300 de 300 pares. Os quatro operadores mostraram 501 g nas duas posições. Restauramos a comparação e retiramos o diagnóstico. Os 300 pares passaram, sem erro HTTP nos 600 pedidos.
- O cliente recusou trocas de remessa, peso, tipo, zero, fração e alteração do número entre tentativas. Um primeiro ensaio do coordenador omitiu a partida do banco e observou 500. Com o PostgreSQL e o esquema inicializados, a repetição, o conflito, o JSON inválido e a cotação passaram. A configuração efetiva de duas invocações de `docker compose config` por cópia manteve perfis separados e as portas 5101 e 5102. Não expusemos portas da máquina para essa conferência.

Sem pendência relevante no roteiro examinado. A prova usa agentes e serviços locais com dados fictícios. Não substitui um piloto humano nem acompanha uma impressão física. Sem envio ao GitHub ou à Railway.
