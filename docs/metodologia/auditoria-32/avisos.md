# Avisos · Integrações, filas e processamento assíncrono

## Nina pode encerrar um envio com uma resposta incompleta?

O histórico chega com o texto certo e um efeito. A informação sobre a chave não veio. Na versão anterior um booleano ausente podia chegar ao conciliador como `false`. Isso encobria a diferença entre um envio declarado sem chave e um fornecedor que deixou de responder a essa pergunta.

No capítulo 10 exigimos uma declaração explícita. Omitir a informação, devolver JSON truncado, mandar `null` ou repetir a propriedade com valores contraditórios conserva o registro `incerto` e pede revisão. O cliente de teste aceita apenas GET. No controle positivo, o histórico íntegro com `false`, mesmo texto, tentativas e um efeito sustenta a conclusão.

No 9, duas reservas simultâneas da mesma mensagem sem chave autorizam uma só tentativa. No 11, a reposição recusa tanto o ID errado com chave quanto o ID certo sem chave. Reabrimos a fila para conferir o corpo preservado. No 13, marcar a primeira saída não pode esconder a segunda. Entregamos também uma cópia da primeira e confrontamos os dois históricos.

## O relógio do cliente e o da fila

No roteiro da aula 9, o primeiro agente encontrou duas tentativas e um efeito. O primeiro POST passou do prazo de um segundo. Na repetição, a leitura do histórico entre as duas cópias mostrou uma tentativa e um efeito antes e depois. Incorporamos essa consulta e antecipamos a verificação de prontidão do provedor. A segunda leitura apontou um risco no sentido oposto. O broker pode ainda não ter devolvido uma mensagem quando a fila é consultada. As provas limitam a espera e o roteiro de rede só repete uma consulta vazia.

## Percurso e evidências

- O primeiro agente partiu do texto de `bacbdbf`, percorreu os 13 capítulos, incluindo o servidor com recarga, reproduziu as falhas e chegou aos 52 testes originais. O segundo reconstruiu a primeira revisão, validou os cenários de 8 a 12, as classes alteradas e a suíte final de 58 casos. Nas duas montagens independentes os 43 arquivos ensinados coincidiram byte por byte com as respectivas referências. Ficam de fora a licença, o README e os dois auxiliares editoriais.
- A revisão incorporou mais dois casos no conciliador e uma nova montagem dos 43 arquivos. A suíte no Docker percorreu 13 etapas, 60 casos finais e 16 falhas intencionais. O laboratório Release da revisão, com provedor de estudo e RabbitMQ na rede interna, confirmou cinco quedas e seis históricos. Na ordem do roteiro, os pares de tentativas e efeitos foram 1/1, 2/1, 1/1, 1/1, 2/2 e 1/1. O quinto é um controle deliberado sem a proteção da central. A bancada não mede a duração real da garantia de um fornecedor.
- Inventário sem alterações. Passaram os 32 testes locais do leitor. Em cada tema o Chromium conferiu 14 páginas, dois recursos, 140 blocos, 52 links e 13 cópias pelo teclado, com 360 px no claro e 1280 px no escuro.

**Entrega confirmada.** [Acervo 79dcadd](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50572660550) · [Leitura pública](https://tucanuvem.up.railway.app/livros/integracoes-filas-e-processamento-assincrono-1-edicao-2026-12-17/pt-br/sumario). 14 páginas 2 recursos e 2 rotas 404 confirmados. Catálogo `21da0a0f3fdea229e4a1182359dd7cabfa862bdbc2aeec4ff414dc47d93191ad`. 8 objetos enviados, 7 páginas indexadas, 31 edições reutilizadas.
