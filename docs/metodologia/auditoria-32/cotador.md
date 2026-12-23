# Cotador · Padrões de projeto para backends em C#

## Por que duas gravações?

Dois atendentes abriram a mesma cotação pendente. Um aceitou e gerou o envio. O outro, com a leitura antiga, tentou aceitar também. Acoplamos esse caso ao código de `bacbdbf`. Seis dos sete casos de transação passaram. No sétimo, o SQLite recebeu o `INSERT` de envio antes do `UPDATE` da cotação. A restrição única de `Dispatches.QuoteId` interrompeu o processo com o erro 19. Esperávamos o conflito de concorrência sinalizado pelo EF Core.

Agora `Booking.Decide` abre uma transação, verifica a mudança de estado na primeira gravação, inclui o envio na segunda e confirma. Com a leitura antiga, a disputa termina na atualização da cotação. Uma repetição após nova leitura encontra um único envio. A aula 10 também provoca uma falha no segundo passo. Retirar a transação deixou uma cotação aceita sem envio e quebrou o teste. A restauração preservou a cotação pendente. O exercício que compara os dois desenhos aparece depois da criação do teste.

## O que os outros exemplos distinguem

- O ensaio de preço cobre o primeiro grama do segundo quilo com desconto. Na comparação das consultas, o desempate pela chave e a linha no limite ganharam testes próprios. O comando de SQL pede pelo menos os cinco casos que a aula define.
- Dezesseis onças ficam entre 453 e 454 gramas nas duas conversões que o aluno compara. Em 567 gramas a constante abreviada cobra vinte onças e a contratada cobra vinte e uma. A substituição provocou a falha esperada.
- Pela API, 10.000 g e 10.001 g na cidade escolheram transportadoras diferentes. Na serra, 19.844 g ainda receberam preço e 19.845 g deram `422`. A leitura após tentar inverter o aceite também exige os 2.859 centavos originais.
- No Linux houve um aviso de manifesto no `watch`. A primeira leitura confirmou o serviço e a recarga. Incluímos instruções para separar esses sinais.

## Evidência e limites

Dois alunos independentes montaram 39 arquivos em cada edição. Todos coincidiram byte por byte com a referência respectiva. Licença, README, dois auxiliares editoriais e configuração local ficam fora desse conjunto. O primeiro percorreu as 13 aulas e os 60 casos originais. O segundo reconstruiu as 13 e executou as etapas 1, 3, 9, 10, 12 e 13. As duas montagens chegaram à prova de rede com dados fictícios. Após o último ajuste de texto, comando e asserção, repetimos a extração do segundo aluno em pasta vazia, a comparação dos 39 arquivos, os 67 testes e o filtro dos cinco casos de consulta.

A referência percorreu as 13 etapas em Docker, com 15 falhas induzidas detectadas, e a imagem Release respondeu ao cliente em outra instância. A prova de leitura passou nos 32 testes locais e no Chromium. Em cada tema foram 14 páginas, dois recursos, 110 blocos, 52 links e 13 cópias por teclado. Usamos 360 px no claro e 1280 px no escuro. Inventário sem alteração. Os alunos independentes foram agentes.

**Entrega confirmada.** [Acervo 0185aae](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50569053260) · [Leitura pública](https://tucanuvem.up.railway.app/livros/padroes-de-projeto-para-backends-em-c-1-edicao-2026-12-17/pt-br/sumario). 14 páginas 2 recursos e 2 rotas 404 confirmados. Catálogo `47959f20bd06cf30ac5d76c9e52e25d41c7f30ebe9db7e5c05e17fcff1dea2b9`. 12 objetos enviados, 11 páginas indexadas, 31 edições reutilizadas.
