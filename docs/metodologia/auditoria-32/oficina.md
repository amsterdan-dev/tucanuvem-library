# Oficina · DDD aplicado com C#

## A mesma peça, outro preço

O cliente aceitou a troca do tensor por R$ 180,00. O serviço continua sendo o mesmo, mas a oficina revê o orçamento para R$ 185,00. O que deveria aparecer no balcão seguinte?

Antes dessa revisão, os exemplos podiam detectar a mudança de serviço sem detectar a perda do preço. Na aula 9 mantivemos o serviço, mudamos apenas o preço e consultamos o SQLite por outra conexão. A ficha deve conter 18.500 centavos na versão 2 e perder o aceite anterior. A retirada só da atualização dos centavos fez a prova falhar. Na experiência que omite o recibo, uma das três falhas aparece já na comparação da liberação com a existência do recibo.

- Na aula 2, um texto com 120 unidades UTF-16 e espaços nas pontas é válido depois do ajuste. Com 121 unidades úteis há uma recusa. O relato do exercício cobre as duas falhas observadas sem a remoção dos espaços.
- Na 11, dois reparos liberados em versões diferentes geram dois cartões e o terceiro, ainda aguardando a garantia, permanece de fora. Uma nova atualização deve acrescentar zero. Buscar somente uma linha, ou escrever de novo na segunda passagem, quebrou a prova.
- Na 12, uma versão ausente, zero ou negativa é uma entrada inválida. Uma revisão positiva já ultrapassada é um conflito. O segundo aluno também abriu a ordem enviando `liberada:true`. A API ignorou o campo extra e devolveu `201` com `liberada:false`. Esclarecemos a diferença entre ignorar um campo e recusar uma requisição.

## O que os alunos puderam reproduzir

A primeira montagem do controle `bacbdbf` conferiu as 13 aulas, 60 casos finais, recarga e entrega em rede. A segunda reconstruiu as 13 aulas, executou as etapas 1, 2, 9, 11, 12 e 13, fez quatro experimentos com defeitos e confirmou 62 testes e a imagem Release. Nas duas edições, os 44 arquivos ensinados coincidiram byte por byte com as respectivas referências. Ficam fora licença, README, dois auxiliares editoriais e a configuração local. A edição final teve nova conferência dos 44 arquivos. Os alunos foram agentes.

A primeira bancada mostrou por que baixar a imagem de desenvolvimento no início não garante o restante do curso sem internet. Ainda entram as dependências das aulas 9 e 12 e a imagem da aula 13. Indicamos os pontos de acesso à rede e corrigimos cinco totais do sumário que a segunda leitura identificou.

A validação em Docker percorreu as 13 aulas até os 62 testes e confirmou as falhas planejadas. Os 32 testes locais do leitor passaram. Na última prévia, o Chromium percorreu 14 páginas e dois recursos em cada tema. Conferimos 119 blocos, 52 links e 13 cópias pelo teclado a 360 px no claro e 1280 px no escuro. Inventário inalterado. A simulação usa dois terminais e identidades fictícias, sem autenticação de produção.

**Entrega confirmada.** [Acervo d669bc6](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50570098838) · [Leitura pública](https://tucanuvem.up.railway.app/livros/ddd-aplicado-com-c-1-edicao-2026-12-17/pt-br/sumario). 14 páginas 2 recursos e 2 rotas 404 confirmados. Catálogo `0d74482dc6169db07d04112f3eb5fe86e0dd6550ccbdd61c4018fcfcd2f9f2ae`. 9 objetos enviados, 8 páginas indexadas, 31 edições reutilizadas.
