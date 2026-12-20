# Esteira

**Passagem independente.** A ficha, os vinte capítulos e os fontes cumulativos do anexo dão a sequência da oferta individual à retomada pelo recibo. Na aula 10 reconstituí a corrida de dois saldos antigos, 790 e 250 contra 1.040. Na 12 segui a retirada da ficha 1, o envio da 2 e o fechamento do canal. Uma fila de capacidade um não distingue o descarte do mais novo do descarte do mais velho entre os que já estão nela. É preciso manter duas fichas diferentes à espera quando a terceira chega.

**Confronto e correção.** A referência também usava só uma vaga na comparação. A aula 12 agora identifica o descarte por `itemDropped` e compara a ordem dos sobreviventes nos três modos. Trocar `DropNewest` por `DropOldest` mantém o total, mas muda o par 1, 3 para 2, 3. A aula 10 usa `System.Threading.Lock` em uma função síncrona, com o caso de leitura antiga preservado. Conferi os fontes do anexo contra a referência. A experiência ensina exclusão no processo e política de perda, sem estimar vazão.

O capítulo inicial distingue a cópia que já tem os serviços da segunda extração para consulta.
