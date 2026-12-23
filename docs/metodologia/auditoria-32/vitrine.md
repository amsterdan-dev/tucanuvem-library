# Vitrine · Desempenho, observabilidade e operação de APIs

## Por que o recuo reprovou com p95 de 144,6 ms?

As 50 buscas do primeiro recuo local trouxeram o conteúdo certo. A média ficou em 47,78 ms, o p95 em 144,6 ms e uma resposta estourou o limite de 250 ms. A rodada reprovou com 98% de buscas boas. Preservamos o critério de 99% e incorporamos a leitura desse resultado à aula 11. Não isolamos uma causa única para o atraso.

Na nova execução em Docker, o cenário deliberadamente lento reprovou com 45 de 50 e p95 de 1.210,1 ms. O recuo, a candidata corrigida e o banco recuperado passaram com 50 de 50 cada, p95 de 126,75 ms, 132,3 ms e 128,2 ms, sem perdas. As rodadas têm 50 buscas feitas por dez usuários virtuais. Separamos no texto as buscas de aquecimento e de conferência anteriores a cada amostra. A referência é a bancada, sem extrapolar para o desempenho de uma loja real.

## O que cada teste consegue descobrir

- Na aula 2, 21 tempos distintos em ordem inversa separam o p95 do máximo. Uma única falha também muda o saldo de −1 para zero ao passar de 99 a 100 observações.
- Nas aulas 5 e 6 o estoque dos cinco produtos cobre os dois depósitos, cada um sozinho, os dois juntos e nenhum. A aula 9 conta leituras na origem e usa uma terceira memória para distinguir uma cópia local de uma resposta do Redis.
- Nas aulas 12 e 13 as revisões 1, 4, 1, 7 e 1 diferenciam uma leitura verdadeira de um valor constante. O segundo agente demonstrou que a versão antiga passava quando somente o produto 2 expunha a revisão. As duas conferências do recuo agora exigem a página completa. O ensaio de rede também altera um preço de propósito e restaura a cópia em outro banco.

## O que foi repetido

O primeiro agente reconstruiu o controle `bacbdbf` pelos 13 capítulos, chegou aos 44 testes e fez as quatro medições Release juntas na aula 13. O segundo montou a primeira revisão, executou as aulas 1, 2, 5, 9 e a suíte completa, com 44 aprovações, e provocou falhas nas verificações de cálculo, estoque e cache. A primeira montagem coincidiu byte por byte nos 39 arquivos. Ao confrontar a segunda com a revisão final, 38 coincidiram e o roteiro de rede tinha exatamente as duas comparações alteradas após o achado do próprio aluno. Uma terceira extração confirmou os 39 arquivos. Licença, README, extrator e validador ficam fora da tarefa de montagem.

A edição final passou pela reconstrução das 13 etapas em Docker até os 44 testes, com 16 defeitos provocados. A prévia teve 32 testes locais do leitor e inventário sem mudanças. No Chromium conferimos 14 páginas, dois recursos, 176 blocos, 52 links e 13 cópias pelo teclado a 360 px no tema claro e 1280 px no escuro.

**Entrega confirmada.** [Acervo 635780e](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50573580968) · [Leitura pública](https://tucanuvem.up.railway.app/livros/desempenho-observabilidade-e-operacao-de-apis-1-edicao-2026-12-17/pt-br/sumario). 14 páginas 2 recursos e 2 rotas 404 confirmados. Catálogo `4a3da36b19a3b8836022b1cdea131976fe09f862c1b43ddea28fb19b69a98e09`. 10 objetos enviados, 9 páginas indexadas, 31 edições reutilizadas.
