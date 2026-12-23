# Legado · da etiqueta antiga à última entrega

## Corrigir uma ficha sem desfazer o trabalho de outra pessoa

O turno antigo ainda consegue escrever enquanto o sistema novo aprende a ler o estado das peças. A correção da ficha 44 só vale se a situação examinada continuar a mesma. Depois da baixa, o turno atrasado não pode voltar a peça para a fila. O teste exige a recusa do banco, a leitura da peça entregue e uma nova tentativa pela API. A troca da coluna que recebe as escritas também cobre a entrada de uma peça e a recusa de uma inserção pelo contrato que acabou de sair.

## Uma recusa no lugar certo

O primeiro estudante retirou a restrição de estados conhecidos durante a contração. As aulas 15 e 16 passaram mesmo quando o banco aceitou `ok`. Agora um valor fora da lista precisa produzir `23514` e um estado nulo precisa produzir `23502`. A peça precisa continuar pronta.

O segundo estudante substituiu a condição de peça pronta por uma que aceitava qualquer peça ainda não entregue. Mesmo assim, todas as disputas passaram. Uma peça na lavagem saiu com 204. As aulas 14 e 15 passaram a exigir 409 e conferir o estado no banco nas duas fases da migração. A disputa pela peça pronta continua obrigatória. Esperamos um 204 e um 409, tanto com a coluna antiga presente quanto depois da remoção.

Os 28 arquivos de cada tentativa coincidiram com as respectivas versões antes do último acréscimo sobre lavagem. O primeiro estudante testou 8, 12, 15 e 16. O segundo percorreu a abertura e os ciclos de 7, 9, 12 e 14 a 16. A bancada final recompilou e executou os 16 ciclos de falha e recuperação em Docker.

A conferência do inventário incluiu o pacote revisado. Os 32 testes do leitor passaram. O Chromium percorreu 17 páginas e 6 recursos. Em cada tema, claro a 360 px e escuro a 1280 px, foram 44 blocos, 96 links e 16 cópias pelo teclado.

**Entrega confirmada.** [Acervo 311e51a](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50586237099) · [Leitura pública](https://tucanuvem.up.railway.app/livros/arquitetura-evolutiva-e-modernizacao-de-sistemas-legados-1-edicao-2026-12-19/pt-br/sumario). 17 páginas 6 recursos e 2 rotas 404 confirmados. Catálogo `4ea15dac20d35a9d60635e2f18f5c9f99b94ee476435da3239f6a3997f641d9d`. 7 objetos enviados, 5 páginas indexadas, 31 edições reutilizadas.
