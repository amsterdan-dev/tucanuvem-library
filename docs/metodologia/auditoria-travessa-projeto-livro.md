# (31/34) Travessa · Infraestrutura distribuída no meu Linux

A revisão começou em `ee82e62`. Primeiro trabalhei no [projeto de referência](../../books/csharp/travessa/project/README.md). A [edição](../../books/csharp/travessa/pt-br/Sumário.md) deve permitir reconstruir o laboratório com as mesmas verificações. Usei dados fictícios em bancadas Docker separadas, com serviços no mesmo espaço de rede local e sem publicar portas.

## Projeto, primeira fase

Três revisores avaliaram a aplicação, os dados e a operação. Repeti os ensaios de falha com a edição de partida e com as mudanças.

- Conectei web02 à API de app01, ambas na v1. A página continuou atribuindo a leitura a app02 e o teste de caminhos passou. A página agora confere o nó devolvido pela API e recusa o desvio. Com o par correto, a prova do rodapé voltou a passar.
- Cada API mostrava duas sessões, enquanto a consulta direta encontrava uma por nó. A métrica passou a usar também o nome da aplicação. As duas séries coincidiram com as contagens individuais.
- Criei `origem` sem valor padrão, aceitando nulos. A expansão original terminou com sucesso. A nova recusou o esquema e o cliente SQL terminou com código 3. Sem a coluna indevida, a rodada aplicou a expansão e testou a retirada da candidata defeituosa.
- Com o replay pausado, a prova exige recebimento do WAL até o alvo e aplicação ainda atrás. A retomada, a remoção replicada e a restauração em outra base passaram. Na queda surpresa houve uma divergência em quatro recibos. Antes da revisão, a reconciliação deixava cinco linhas e a própria conferência reprovava o arquivo. Agora a nova confirmação fica em `reconciliados`, e as quatro linhas originais continuam válidas.
- A configuração com o pacote compacto parou com código 2 antes de instalar qualquer arquivo. A automação de observação passou a exigir o registro do pedido no nó que atendeu e a repetir as cargas depois de iniciar a coleta.
## Projeto, segunda fase

Outro trio apontou dois casos. Parei o Redis de teste e pedi uma sessão diretamente à API. Na edição de partida o cliente recebeu 500 e o contador de erros permaneceu em zero. Com a correção, a API e o log informaram 503 e o contador passou de zero para um. Reiniciar o cache permitiu criar a sessão com 204.

Durante o plantão substituí o anexo da tarefa 1 por outro de 65.536 bytes, o mesmo tamanho. A comparação original aprovou o conteúdo alterado. Incluí o SHA-256 do anexo no inventário. A comparação passou a falhar e voltou a passar depois da reposição dos bytes. Verifiquei também a correlação do pedido nos logs da entrada e da API, o trace com operação de banco, as séries no Prometheus e o painel no Grafana. Os três revisores releram o projeto sem apontar outra questão relevante.

## Atualização da edição

Atualizei os blocos das montagens e as explicações sobre identidade do nó, indisponibilidade da sessão, migração, atraso de replay, reconciliação, coleta de métricas e prova de integridade do plantão. Regenerei a trava com a imagem de Node e o instante UTC da montagem B. A comparação com a referência foi exata. Recriei o anexo com os 81 arquivos previstos e conferi o inventário de direitos.
## Livro, primeira fase

Três agentes na posição de estudantes partiram das 20 páginas, sem pacote nem referência. Duas entregas tinham os 81 arquivos, incluindo a trava, com os mesmos bytes e modos de execução. A revisão automática de permissões recusou o acesso ao registro npm na terceira tentativa e o cache local não bastou. Preservei essa entrega parcial. Conferi seus 80 arquivos e distingui a trava que eu e os outros dois estudantes conseguimos gerar. As três cópias congeladas passaram pelas provas de sintaxe dos scripts, drenagem e conferência dos recibos com exemplos válidos, inválidos e recuperados.

Os relatos mostraram problemas de retomada, medição e transição entre máquinas. Em terminal novo, trocar só `LAB` podia deixar o leitor acompanhando outra bancada. Corrigi os caminhos usados nos comandos, separei a definição do diretório da escolha entre atalho e execução manual e conferi cinco retomadas com nome alternativo. A verificação manual do HTML agora detecta a troca de nó mesmo com a tarefa certa. Incluí `write_lsn` na consulta de replicação. Diferenciei os totais do percurso manual e do automático e separei a medição do primeiro HTML útil do retorno dos quatro destinos.

Na trilha opcional, indiquei quando criar cada diretório do anel, quando ligar a segunda aplicação e como distinguir falha de leitura do selo e ausência do registro. Explicitei a volta à rotação depois de cada recuo e a necessidade de identificar o escritor antes de retirar uma extensão.

Na reprodução da primeira montagem, as doze etapas passaram. As cargas antes e depois da duplicação e durante a coleta não registraram falha HTTP. A prova de cota devolveu 200 na vivacidade e 503 na prontidão. A segunda aplicação do Ansible não mudou os seis destinos. O incidente terminou com comparação dos dados e restabelecimento da página.
## Livro, segunda fase

O segundo trio reconstruiu os 81 arquivos por tentativa. Conferi os conteúdos e a marca de execução nos 21 executáveis. Na bancada, comparei as políticas de distribuição com a rota lenta, gravei a cor em uma tarefa nova e li `azul` pelo outro nó. A segunda promoção inesperada preservou quatro confirmações e um recibo separado da reconciliação.

A rodada ainda mostrou problemas relevantes. Um erro por nome repetido podia ser seguido de comandos sobre uma bancada anterior, inclusive o descarte no exemplo do README. Separei o descarte da instalação e condicionei os passos ao sucesso do anterior. Também fiz a cópia do banco exigir os marcadores de versão e de réplica e condicionei sua partida ao sucesso. Com substitutos locais para os comandos, os três exemplos pararam na primeira recusa e avançaram quando a preparação funcionou. Ajustei o percurso de duas VMs, a relação entre prontidão das APIs e IP virtual e os instantes em que se devem anotar contadores ao trocar a política do balanceador.

Em uma simulação, o nome da peça só no JSON da página bastou para aprovar a leitura. A nova verificação procura título, tarefa em `strong` e rodapé, respeitando a marcação da aplicação. A simulação do instalador aceitava ainda a candidata feita para falhar quando ela respondia 200, e deixava as rotas abertas se o teste posterior à liberação falhasse. Passei a bloquear a candidata e a pedir a drenagem das duas rotas em caso de erro na liberação. Com controle simulado, verifiquei as duas ordens de retirada para HTML incompleto, candidata inesperadamente saudável, espera frustrada e falha da chamada pública. A recusa prevista por 503 continuou identificável e a versão boa voltou à rotação. Em ambiente real, a retirada depende de confirmação no painel.
## Repetição e fecho

O terceiro trio reconstruiu os 81 arquivos. Na releitura do resultado, corrigi o recuo manual que podia esconder uma falha de prontidão com uma leitura posterior bem-sucedida. Simulei falha de partida, consulta recusada, status, nó, revisão, tarefa e origem da página incorretos. O bloco recusou os sete casos e voltou a passar com a resposta correta. Registrei também os dois instantes da queda e da observação pelo balanceador. No último ensaio houve três falhas entre 42 tentativas e um intervalo de 1.505 ms até observar a retirada. Essa janela é um resultado daquela execução.

A prova de recuperação agora lê o HTML pela entrada e também por cada nó. Uma resposta incompleta de app02, simulada com a entrada ainda atendida por app01, passou no teste antigo e falhou no novo. As duas leituras diretas e a recuperação passaram no ensaio integrado com o banco promovido. A primeira instalação do anfitrião de aplicação em VM ganhou uma condição explícita sobre o escritor autorizado. A última revisão passou a exigir o nome da bancada antes das operações, a separar as etapas de diagnóstico e a bloquear a consulta de estatísticas sem destinos selecionados. Simulei ausência da variável, seleção vazia, erro de comando e retomada.

Os três estudantes releram os ajustes até não restar apontamento relevante. As cópias revistas coincidiram com os 81 arquivos e seus modos de execução. A validação editorial verificou o pacote, as doze aulas e os recursos. Conferi 111 blocos de terminal e 79 referências locais. Um dos lançadores intermediários terminou com código 143 depois de registrar os marcos de leitura, integração e limpeza. A nova execução dos exercícios finais terminou com código zero.

## Limites

Avaliações independentes por agentes e ensaios automatizados em ambiente local. Não houve teste com turmas humanas. As instalações em KVM, a eleição VRRP e a operação entre máquinas independentes passaram por leitura e simulação dos controles aplicáveis. Não foram executadas em convidados reais. Sem envio ao GitHub ou à Railway.
