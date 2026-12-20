# Segunda leitura dos oito laboratórios

Comparei os capítulos e os anexos em português disponíveis ao estudante antes e durante esta rodada. Segui as instruções de montagem e reconstruí as respostas esperadas em leitura, sem consultar projetos privados ou pareceres anteriores. Não executei os programas, o Docker, máquinas virtuais ou serviços reais. Os pontos abaixo descrevem o material no momento da leitura e as verificações propostas.

## Galeria

Na aula 04, acompanhei o documento de destaque como texto, o JSON incompleto, o envio à rota errada e a consulta válida. Espero, nessa ordem de casos, 415, 400, 404 e 200 com Vento. O trecho corresponde ao arquivo do pacote. Uma implementação que reconheça só `application/json` ainda passaria, apesar da explicação sobre `+json`. Uma contraprova útil seria enviar os mesmos bytes com um tipo JSON de sufixo estruturado e conferir o título no campo esperado. Procurar Vento no corpo inteiro poderia aceitar esse texto dentro de uma mensagem de erro.

## Razão

Na aula 03, comparei o caso de 1.000 centavos em três partes com o de dois centavos em três. A matriz do pacote coincide com a página. Contando os valores distintos, espero 46 distribuições. Em 10.001 centavos para duas pessoas, mudar a prioridade conserva o total e a distância, mas troca 5.001 e 5.000 de lugar. O teste de ordem identifica a mudança. O limite de mil pessoas aparece como regra da bancada. Se a guarda passasse a permitir 1.001, a matriz continuaria verde. Vale conferir também a rejeição do primeiro valor acima do limite.

## Legado

Na aula 04, segui a ficha 42 com selo `P ` e a 99 ausente. A resposta esperada é 200 com SIM para a primeira e 404 para a segunda. Ambas precisam impedir armazenamento. O arquivo entregue corresponde ao capítulo. Como a implementação usa uma expressão condicional, a orientação de colocar o cabeçalho apenas no sucesso fica mais direta se indicar que se deve mover a atribuição para depois de `await consultar(id)` e condicioná-la a `r.Codigo == 200`. Execute a aula normal nessa variação. A modalidade de erro transforma a ausência em resposta 200 e mistura duas causas.

## Frota

Na aula 12, o trecho de `aulas/12` corresponde ao pacote. A primeira solicitação de despejo usa o orçamento com dois esperados, dois saudáveis e margem zero. Exigir o motivo e os mesmos dois destinos elimina um falso positivo por erro de conexão. A próxima tentativa pede a retirada do mesmo pod com o orçamento já removido. O script espera a substituição e julga as amostras. A diferença entre os modos merece destaque. O executor do anexo produz 42 no modo de erro depois de percorrer o incidente e a recuperação. A evidência de proteção é a primeira recusa com os dois destinos intactos. A experiência não simula pane do nó.

## Balcão

Na aula 06, retirar `ProducesProblem(404)` afeta os metadados. Alterar só o status do problema preserva a descrição e afeta a visita ao produto 8. O arquivo avulso está na página e os pacotes da loja não precisam recebê-lo. Encontrei uma falha no roteiro de repetição. O `|| break` termina o laço na primeira falha e o próprio `break` bem-sucedido pode deixar `bash comparar.sh` com código zero. Isso pode ocultar o defeito até quando o segundo SDK nem foi exercitado. Recomendo envolver o laço em uma subshell, imprimir o SDK de cada rodada e usar `|| exit "$?"` dentro dela. Depois de restaurar o código, exigir dois pares de resultados e retorno zero. Volte à raiz da loja para guardar o OpenAPI e o cliente gerado.

## Encontros

Na aula 04, o JSON esperado da proposta 7 serve de controle independente para as rotas MVC e mínima. Ao devolver uma sequência vazia na rota nova, o 200 permanece e o conteúdo diverge. O arquivo avulso não integra os pacotes de retomada. O laço da comparação tem o mesmo problema de código de saída do Balcão. Também falta tornar explícita a volta ao terminal da solução antes de `docker compose down`. Na pasta vazia onde o aluno acabou de executar o programa, não há composição do projeto. A prova de leitura não exercita o cancelamento ou os filtros de autorização.

## Pátio

Na aula 06, segui o teste até a primeira subida da bancada da aula 03. O ramo `iniciar` chama `sondar inicio`. Já `./m lab testar` chama a verificação posterior e não repete os dois pedidos inválidos. Para refazer essa passagem, use uma bancada nova com nome livre, preservando a anterior. No anexo, após cada 400 o caminho consulta a lista vazia. O controle seguinte procura o trecho `"id":1` na resposta. Ele também aceitaria o número 10 e não exige o status 201 exato. Uma comparação integral do identificador e do código HTTP separaria esses casos.

## Travessa

Na aula 06, acompanhei os quatro pedidos inválidos em `ops/repetir` até a comparação SQL em `ops/falha`. Uma linha vazia e a ausência do campo produzem decisões diferentes. A prova recusa 81 caracteres e aceita um identificador válido mais curto. Uma guarda que recusasse também o valor permitido de 80 ainda passaria. Repetir a experiência com uma chave válida de exatamente 80 cobriria a borda. A diferença final de três itens prova o total do conjunto. Para atribuir a ausência de gravação às quatro recusas isoladamente, faça uma leitura antes dos reenvios válidos. Uma gravação indevida e uma inserção válida perdida poderiam se compensar no total.
