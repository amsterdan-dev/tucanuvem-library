# Tarifa · TDD e refatoração em C#

## O mesmo tempo pode custar dois preços

Dois carros ficaram 36 horas no estacionamento e receberam o mesmo desconto de R$ 4,00. Um saiu à meia-noite e pagou R$ 28,00. O outro entrou e saiu um segundo mais tarde e pagou R$ 34,00. O segundo alcançou uma nova data. Esse par de exemplos explica por que o cálculo de um pedaço de dia e a cobrança pela permanência completa recebem dados diferentes.

- Na aula 12, uma chamada direta que cobrava mais de 24 horas como uma única diária motivou um teste vermelho. `Price` e `Quote` agora recusam uma duração acima de um dia, incluindo `TimeSpan.MaxValue`. `Between` calcula períodos de até 744 horas com as datas informadas.
- O limite da API também foi observado em vermelho. Um pedido sem deslocamento recebeu `200`. Agora pedimos um instante com `Z` ou deslocamento explícito e devolvemos `400` sem ele. Duas representações do mesmo instante produzem o mesmo recibo.
- A segunda montagem arredondou deliberadamente a entrada para segundos inteiros. Falharam as duas fronteiras de um tick, a da tolerância e a das 744 horas. Limitar o preço a 31 tetos preservou os três testes da janela e quebrou duas provas HTTP. O intervalo pode alcançar 32 datas. Cada restauração recuperou os 62 casos.
- Na aula 9, a troca de 41 por 40 minutos com relógio fixo passou com 600 centavos. Uma resposta constante de 850 quebrou o teste e a restauração passou. As aulas 4 e 7 agora mostram as demais bordas que falham no mesmo experimento.

## Evidência e alcance

O primeiro aluno montou os 25 arquivos ensinados a partir do controle `bacbdbf`. A segunda montagem reproduziu 26, incluindo `EdgeTests.cs`. Em ambas as comparações o conteúdo coincidiu byte por byte. A licença, o README e três auxiliares de revisão ficam fora da tarefa. O primeiro aluno reuniu os testes das aulas 2 a 8 em lote, viu a pista de igualdade ao localizar os marcadores da aula 12 e só depois fez sua tentativa. A segunda montagem conferiu 63 substituições e concentrou a execução nos casos novos.

A referência em Docker percorreu os 52 estados nas 12 aulas, com 21 estados de falha esperada, e passou nos 62 exemplos finais. A imagem Release respondeu ao cliente da rede interna. A bancada adaptou os nomes e as redes. O relógio real permite mais de uma combinação de preço e linha. As comparações de um tick e de datas usaram relógio controlado. No Linux, mesmo com um aviso sobre o manifesto de arquivos estáticos, o primeiro aluno observou a inicialização, a mudança de nome e a volta ao valor original. Acrescentamos esse diagnóstico e conferimos separadamente o exercício novo da aula 9.

Os 32 testes locais do leitor passaram. Na última prévia, o Chromium percorreu por tema 13 páginas, dois recursos, 215 blocos, 48 links e 12 cópias pelo teclado. Usamos 360 px no claro e 1280 px no escuro. Inventário inalterado. As leituras foram feitas por agentes.

**Entrega confirmada.** [Acervo cef7596](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50568200841) · [Leitura pública](https://tucanuvem.up.railway.app/livros/tdd-e-refatoracao-em-c-1-edicao-2026-12-17/pt-br/sumario). 13 páginas 2 recursos e 2 rotas 404 confirmados. Catálogo `df51c43f17dc1404ff81265104ad1700c2c0e081bc8f5f7b974120e45023a2ff`. 5 objetos enviados, 4 páginas indexadas, 31 edições reutilizadas.
