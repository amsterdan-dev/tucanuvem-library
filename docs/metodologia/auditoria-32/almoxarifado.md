# Almoxarifado · EF Core e PostgreSQL

## É possível montar o estoque a partir do texto?

Dois estudantes independentes receberam os capítulos, cada um com uma pasta e um banco próprios. O primeiro usou a versão de `bacbdbf`. O segundo usou o texto revisto antes do último esclarecimento sobre o aviso do EF no capítulo 15. O primeiro percorreu as 16 aulas. O segundo remontou os arquivos das 16 e concentrou as execuções nas passagens alteradas, na convivência entre versões e na prova final.

Nos dois confrontos com as respectivas referências, **37 arquivos coincidiram byte a byte**. Outros seis arquivos de metadados coincidiram após descontar a data e a hora que o EF atribuiu à criação de cada migration. No pareamento também normalizamos os nomes gerados. A licença, o README e os dois auxiliares privados de validação ficaram fora do exercício. As saídas locais da CLI, o SQL de estudo e a compilação da versão anterior ficaram fora do código exigido.

Dois avisos reais agora têm orientação para quem os encontra. No capítulo 2, o primeiro acesso à tabela do histórico pode falhar antes da criação dela. O estudante deve confirmar o resultado do comando, a aplicação de `Inicial` e a estrutura de `parts`. No 15, o aviso sobre perda de dados leva a conferir o destino dos nulos antes de tornar a coluna obrigatória. O estudante conferiu a sequência de preenchimento, restrição e valor padrão, preservou `B-09` e verificou que a versão antiga ainda escrevia.

## O que um status sozinho escondia

O cenário antigo pedia uma unidade e depois trocava a quantidade mantendo a chave. Um conflito poderia resultar tanto da repetição quanto do saldo. Agora, com três unidades, cada rota recebe três pedidos **com chaves diferentes**.

| Quantidade | Resposta | Saldo | Unidades no histórico |
| --- | --- | --- | --- |
| 2 | 204 | 1 | 2 |
| 2 | 409 | 1 | 2 |
| 1 | 204 | 0 | 3 |

Em duas bancadas, trocar a subtração pedida por uma baixa fixa de uma unidade deixou a rota de retiradas verde e fez a de baixas falhar logo no primeiro saldo. O estudante confirmou duas unidades restantes no SQL quando esperava uma. Restaurar o cálculo fez as duas rotas passarem.

O capítulo 12 separa a identidade do pedido da quantidade. Depois de A retirar duas unidades e B retirar a última, repetimos A com o saldo zerado. A resposta precisa recuperar o comprovante original de A e conservar os dois movimentos. Também testamos as confirmações concorrentes. Os capítulos de cadastro e localização recusam o caractere de código zero antes da escrita. Testamos o nome reservado com espaços, os tamanhos 24 e 25 e a preservação de `A-07` a cada recusa.

## A cópia aceita a operação certa?

Retiramos o débito em uma cópia do roteiro de restauração. Os totais coincidiam. Uma consulta antes de `ROLLBACK` detectou a falta da escrita. A verificação exige uma peça no saldo zero, sua prateleira padrão e uma saída de uma unidade para ela. Ao restaurar a instrução, a prova passou e a consulta aos bancos temporários encontrou zero sobras nas duas bancadas.

## Alcance da entrega

A reconstrução editorial em Docker conferiu os 16 capítulos. Em banco novo, as disputas preservaram uma única retirada. A consulta por projeção usou um comando onde o laço usou 101 para cem itens. Sob `RepeatableRead` observamos `40001`, reinício da transação e saldo final zero. As seis migrations, a aplicação Release, a convivência entre versões e a recuperação foram exercitadas com dados fictícios em PostgreSQL. Usamos redes isoladas e limite de processadores. A prova de restauração ocorre no mesmo servidor de laboratório. Perda física de máquina, operação sob carga real e leitura-piloto humana permanecem fora do ensaio.

O leitor passou nos 32 testes locais. Em Chromium, a 360 px no tema claro e 1280 px no escuro, conferimos 17 páginas e dois recursos, 211 blocos, 63 links e 16 cópias por teclado em cada passagem. O inventário permaneceu igual.

**Entrega confirmada.** [Acervo 3ed1c49](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50563803713) · [Leitura pública](https://tucanuvem.up.railway.app/livros/ef-core-e-postgresql-1-edicao-2026-12-17/pt-br/sumario). 17 páginas 2 recursos e 2 rotas 404 confirmados. Catálogo `e03b14672850b472b41355570efdb170408d3a4ad0554d32c76eb54701fd8bd7`. 7 objetos enviados, 6 páginas indexadas, 31 edições reutilizadas.
