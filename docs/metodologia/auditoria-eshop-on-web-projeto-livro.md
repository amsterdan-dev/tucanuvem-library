# (13/34) Balcão · carrinho, estoque e pedidos com ASP.NET Core

Parti da revisão local `4e3d7aa`. Separei o [projeto de referência](../../books/csharp/eshop-on-web/project/README.md) do [percurso das 25 aulas](../../books/csharp/eshop-on-web/pt-br/Sumário.md). A ficha e os endereços já publicados foram preservados. Os pareceres são de agentes independentes e os ensaios ocorreram em laboratórios descartáveis. Este ciclo complementa o histórico do estudo de caso.

## Projeto

Na primeira fase, a primeira revisão acompanhou a inclusão de produtos e a confirmação do que a pessoa viu, a segunda seguiu as reservas vencidas e a terceira repetiu ações em duas abas.

- A leitura podia chegar antes do fim das inclusões. Em Chromium, a página mostrava o carrinho vazio com duas inclusões em curso. A fila do navegador agora inclui as alterações de quantidade e a consulta aguarda a escrita. Abas distintas ainda têm filas independentes.
- Uma mudança só de nome deixava comprar um item diferente do resumo apresentado. A vitrine e o cenário de carga passam o nome. A comparação protege a primeira confirmação e a repetição. Um consumidor que o omita conserva a verificação anterior, limitada aos campos que enviou. Houve nova exportação de OpenAPI, geração do cliente e conferência dos tipos.
- Uma página inteira de devoluções impedidas deixava a reserva 101 aguardando pagamento. A consulta fixa o corte temporal e percorre as páginas pela data e pelo identificador. Cada tentativa de devolução mantém sua própria transação. O teste com a busca anterior teve 24 aprovações e uma falha. A reserva do outro produto permaneceu pendente.
- O cancelamento em uma aba podia deixar ações de pagamento visíveis em outra mesmo após o conflito. Na resposta 409, o detalhe relê o pedido e preserva o aviso. Antes das correções, dois dos sete cenários de navegador falharam. Depois, passaram os sete.

Na segunda fase, duas revisões independentes seguiram o login enquanto o navegador recebe o primeiro cookie. O novo teste falhou com a compra ausente. As entradas simples, por segundo fator e por recuperação agora esperam a fila. O ensaio confere a ordem das respostas. A outra revisão encontrou a disputa com a varredura automática no teste e o bloqueio da edição após uma devolução acima do limite administrativo. A fixture desliga o disparo periódico e chama a rotina diretamente. O administrador pode preservar ou reduzir o saldo que já passou do teto. Em cópia de controle, dois dos seis cenários selecionados falharam ao retirar as verificações de nome e de saldo.

A revisão técnica terminou com os 26 testes em Release e os oito cenários em Chromium aprovados, incluindo os casos novos. Os testes usam PostgreSQL, correio de laboratório e pagamento simulado. As três releituras técnicas não apontaram pendência relevante.

## Revisão aberta pela montagem

O ensaio de carga revelou uma divergência específica da referência. O script da aula, exercitado com a configuração de navegador do projeto, recebeu 403 no primeiro cadastro. O k6 usava o nome interno do serviço enquanto a vitrine esperava a origem local. O arquivo `compose.load.yaml` da referência agora compartilha a rede da vitrine e usa a mesma origem do ensaio web. O cenário da referência passou com cinco compradores, quatro rodadas por pessoa, 20 reservas, 187 verificações e saldo recomposto. O p95 observado de 430 ms nessa bancada não constitui meta de produção.

A revisão A1 identificou também que uma variável de banco exportada podia prevalecer na partida sobre o arquivo conferido na preparação. Reabri a fase técnica. O preparador interrompe antes de gravar com a variável já definida e escolhe o mesmo arquivo ao validar e subir a loja. A releitura encontrou a seleção implícita do arquivo na partida. Corrigi o comando e os exemplos do manual e obtive três pareceres favoráveis. Em Docker sem rede, um substituto de Compose conferiu a recusa, a permissão do arquivo e a preservação do conteúdo em duas execuções, na referência e nos dois preparadores ensinados. A integração real usou outra instância do Compose e valores efêmeros.

## Livro em português

As leituras começaram pelo Sumário, sem o diretório de referência ou as retomadas. Primeiro cada agente trabalhou só com as páginas. Depois usou os incrementos da própria edição. Trata-se de **reprodução com anexos**. Os estudantes preservaram as tentativas antes da comparação. A coordenação assumiu banco, migrations, contratos, clientes gerados e testes integrados.

### Fase A · páginas `5dba19e68ad7`

As três leituras chegaram ao anexo de imagens e licença do capítulo 7 com 39 arquivos e concluíram com 149 arquivos de trabalho. Os três estudantes montaram os dois padrões de exclusão que a prosa do capítulo 6 pedia, mas faltavam na reconstrução automática. O capítulo 1 passou a incluí-los e o 6 agora manda acrescentar apenas as seis linhas de Git. A comparação das permissões considerou os modos dos incrementos originais. Em A3 houve ainda uma linha em branco entre dois testes, sem efeito executável.

- A1 transcreveu os arquivos, aplicou os incrementos e testou a última unidade em `dotnet run` no SDK 10.0.405. A troca do limite inclusivo pelo estrito falhou como previsto. Os seis casos passaram após a restauração. As amostras de paginação agora usam uma imagem que chega com o catálogo. A partida antecede a busca da aula 8.
- A2 verificou as regras de estoque e o contrato HTTP com falha induzida e recuperação. Os capítulos 17 e 20 concordam sobre o pedido 101 e os saldos. O 21 distingue a criação da operação de uma quebra hipotética. O 22 explica o alcance de encontrar métricas acumuladas.
- A3 compilou e testou seis casos com a mesma falha de fronteira e recuperação. O ensaio de conexão lenta agora usa sessão separada após instalar o carrinho. Na aula 16 a leitura do saldo usa o catálogo por HTTP. Na 22 a consulta inicial ocorre com o Grafana iniciado. As três leituras apontaram a expectativa antiga de saldo no teste de devolução, corrigida antes da fase seguinte.

### Fase B · páginas `8b4c05d9fd8d`

B1, B2 e B3 começaram sem solução, registraram o limite no capítulo 7, aplicaram os 18 incrementos disponíveis e chegaram à aula 25. Compilaram a API inicial e reproduziram a rejeição indevida da última unidade ao tornar estrito o limite de estoque. A restauração recuperou as provas. Nos 149 arquivos, a montagem B1 apenas omitiu comentários de identificação dos blocos no atalho. B2 separou dois testes com uma linha vazia. B3 coincidiu integralmente.

- B1 pediu uma observação do HTML depois do reinício da API. O ensaio da aula 25 passou a repetir a leitura do título além da prontidão e da identidade da conta.
- B2 identificou o tratamento divergente do cookie de visitante em homologação. A política de transporte acompanha agora a das sessões no projeto e nos incrementos 9 e 11. Com o filtro `FullyQualifiedName~ShoppingSessionTests`, três dos seis casos novos falharam no código anterior e todos passaram após a correção. Os três revisores técnicos conferiram novamente a alteração e aprovaram. O teste só compara atributos.
- B2 e B3 observaram que a atualização sobrescreve os contratos das aulas anteriores. No exercício do capítulo 21 o leitor localiza `confirmedItems` entre os campos obrigatórios de `CheckoutInput` pelo contrato presente. O texto explica o que aconteceria em uma versão hipotética que já aceitasse esse pedido sem o campo.

Esses achados motivaram uma nova confirmação independente.

### Fase C · páginas `b74fc0c23186`

Três leitores novos chegaram ao catálogo ilustrado da aula 7, registraram a necessidade do recurso e reconstruíram as 25 aulas. C1 separou dois testes por uma linha em branco. C2 e C3 reproduziram os 149 arquivos com os mesmos bytes e permissões dos incrementos. Os três distinguiram a compra da última unidade de uma quantidade excessiva, observaram a falha ao trocar o limite e recuperaram o comportamento original. C3 também reproduziu e corrigiu a falta de restauração das dependências.

C2 sugeriu ligar as decisões de domínio do 3 à atualização condicional do 14. A edição agora mostra por que o teste de `CanReserve` pode falhar sem afetar o SQL da reserva e pede a localização das condições nos dois caminhos.

Os três identificaram por inspeção a mesma janela entre a gravação do segundo pedido e a consulta inicial de saldo no navegador. Uma passagem do worker nesse intervalo após o envelhecimento poderia produzir uma devolução correta e um falso negativo. O roteiro do 17 passou a exigir saldo zero no PostgreSQL **antes** de alterar a data das duas reservas. O navegador continua verificando o pedido pago, o cancelado, a recusa do pagamento tardio e o saldo depois de cancelar novamente. O risco original foi identificado pela ordem das operações. Não houve reprodução forçada da corrida original.

### Fase D · páginas `5a0826edb931`

D1, D2 e D3 também partiram do Sumário, registraram o limite das ilustrações no 7 e chegaram aos 149 arquivos. D1 coincidiu integralmente. D2 e D3 acrescentaram um espaço entre testes do produto, sem diferença funcional. Os três reproduziram o erro no limite da última unidade e a restauração. D1 também testou a ausência dos arquivos de restauração. D3 experimentou a repetição de uma tentativa com identificador errado e verificou respostas de produto presente e ausente no laboratório.

D3 encontrou uma aceitação indevida no exercício do Tempo. A soma da ausência do trecho HTTP e da ausência do identificador de pai do checkout satisfazia a comparação anterior. O teste agora exige os identificadores das três operações e os dois vínculos corretos. A função anterior aceitou o contraexemplo. Com Node 24 em Docker, a nova verificação recusou oito exemplos incorretos e aceitou dois completos, inclusive com ordem de chegada invertida.

Os três revisores reaplicaram o anexo em cópias preservando as tentativas originais. Conferi as montagens com os incrementos 23 a 25 na sequência, pois 24 substitui o ponto de entrada da API. Apenas a prova interna da aula 22 precisou mudar nessa releitura. As instruções e a construção da loja permaneceram iguais. As três confirmações terminaram sem achado relevante remanescente.

## Provas do percurso

- A receita de `bash .github/casos/verificar.sh eshop-on-web` rodou por partes em Docker. Preservei os estados por aula para a comparação. A montagem usou os blocos reconhecidos e os anexos. A API compilou em Release com PostgreSQL. Na aula 6, `npm run check` acusou TS2322 para a página em texto e voltou a passar com o número. Da aula 7 à 25 a vitrine foi construída e tipada depois da geração do cliente de cada contrato. O exercício de relógio entrou na 17 e saiu na 18.
- A retomada da aula 8, com 68 arquivos, mostrou os 12 produtos, a pesquisa por Roslyn e três casos de navegador. A do 14, com 112 arquivos, passou no teste da última unidade e do rollback. A do 20, com 145 arquivos, passou nos 30 testes integrados. Usei pastas e bancos independentes. O acréscimo posterior ao pacote do 20 afetou apenas o roteiro e a prova de navegador do 17. O teste de expiração rodou à parte em Chromium com o worker real. O saldo era zero antes de adiantar as datas. A reserva paga foi preservada e a unidade pendente retornou uma única vez.
- O ensaio da aula 25 usou em rede interna a montagem do aluno, Caddy com confiança local, PostgreSQL e Mailpit. Um cliente independente confirmou o HTML do catálogo e a identidade da mesma conta antes e depois de reiniciar apenas a API. Não houve acesso a hospedagem externa. A prova focalizou esse percurso e não executou cada comando de operação do anexo.
- Conferi os blocos, os arquivos alterados e os avisos de licença. As três retomadas foram atualizadas a partir das montagens daquelas aulas, preservando os nomes das migrations após comparar os identificadores normalizados. A conferência sem rede repetiu a reconstrução com o registro revisado, comparou as 25 etapas e aprovou os três pacotes. O inventário conferiu os 25 recursos.
- Ao final das mudanças técnicas, `dotnet test Shop.slnx -c Release --no-restore` passou nos 32 casos da referência. Essa suíte é distinta dos exercícios de integração da edição.
- O segundo percurso completo da API terminou com os 30 casos da última aula aprovados. Os contratos das 20 versões de vitrine coincidiram entre as montagens. O controle dos testes dos capítulos 17 e 22 foi separado das mudanças de backend. Não repeti o painel completo do Grafana nem medi o tempo de coleta do Tempo.
- Conferi em Docker sem rede o domínio extraído das 12 tentativas congeladas. As regras de estoque, o total da compra e a exclusão entre pagamento e cancelamento passaram nas 12. Antes da execução válida corrigi a inicialização da coleção somente no programa de apoio.

## Decisão

Revisão local aprovada no escopo do estudo e das provas descritas. Os identificadores das páginas são os 12 primeiros caracteres do SHA-256 dos Markdown ordenados por nome. Os hashes dos blocos e pacotes ficam no [registro da edição](../../.github/casos/eshop-on-web.json). Sem envio ao GitHub ou à Railway.
