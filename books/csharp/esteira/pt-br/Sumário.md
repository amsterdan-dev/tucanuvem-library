# Programação assíncrona, concorrência e internals do .NET

- **Autora:** Tucanuvem
- **Edição:** 1ª edição, 19 de dezembro de 2026
- **Idioma:** Português do Brasil

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

Às seis da manhã a cooperativa abre as portas. Os fornecedores mandaram dez milhões de preços para a feira de hoje. Um preço veio errado. Como avisar quem mandou, sem perder os outros e sem deixar o caixa esperando?

**Esteira** é o programa que vamos construir para conferir essa lista. Começaremos com três ofertas que cabem num papel. Depois vamos fazer o programa parar enquanto trabalha. Para decidir de onde recomeçar, teremos de descobrir a diferença entre ler uma linha e guardar uma oferta de verdade.

## Prepare a bancada

Se você já percorreu uma lista em C# e fez uma consulta em SQL, pode começar aqui. O [projeto com as vinte etapas](arquivos/esteira.tar.gz) inclui os arquivos para acompanhar, modificar e conferir a solução de cada capítulo. Tenha um editor, Bash e Docker com Compose já instalados. No primeiro capítulo você confere as versões e prepara a bancada. Se quiser escrever cada arquivo, abra a Montagem A pelo link da seção “Prepare a bancada” da aula 1. Ela também está no fim deste sumário. O laboratório usa dados inventados. Reserve a prova grande para uma máquina com espaço de sobra. Há uma versão pequena para o estudo diário.

Quem veio do Radar já dividiu trabalho entre lojas. Agora vamos olhar por dentro do .NET. Acompanharemos a vida de uma oferta na memória, a espera de quem pede um preço e a demora de quem grava o resultado. No fim, você terá de defender uma decisão com medições e com os registros que sobreviveram ao ensaio.

## I · Quanto custa uma linha

1. [Uma oferta que sumiu](01%20-%20Uma%20oferta%20que%20sumiu.md)
2. [Uma remessa maior que a memória](02%20-%20Uma%20remessa%20maior%20que%20a%20mem%C3%B3ria.md)
3. [Três números sem três cópias](03%20-%20Tr%C3%AAs%20n%C3%BAmeros%20sem%20tr%C3%AAs%20c%C3%B3pias.md)

## II · Esperar sem perder o lugar

4. [O preço ainda não chegou](04%20-%20O%20pre%C3%A7o%20ainda%20n%C3%A3o%20chegou.md)
5. [Duas esperas e uma fila](05%20-%20Duas%20esperas%20e%20uma%20fila.md)
6. [A quarta linha ficou para quem](06%20-%20A%20quarta%20linha%20ficou%20para%20quem.md)
7. [O preço conhecido no balcão](07%20-%20O%20pre%C3%A7o%20conhecido%20no%20balc%C3%A3o.md)
8. [O pedido de parar](08%20-%20O%20pedido%20de%20parar.md)

## III · Quando as etapas se encontram

9. [O pedaço que sobrou](09%20-%20O%20peda%C3%A7o%20que%20sobrou.md)
10. [Dois fiscais e um único total](10%20-%20Dois%20fiscais%20e%20um%20%C3%BAnico%20total.md)
11. [Quem devolve a vaga](11%20-%20Quem%20devolve%20a%20vaga.md)
12. [O limite entre duas velocidades](12%20-%20O%20limite%20entre%20duas%20velocidades.md)
13. [A outra ponta da fila](13%20-%20A%20outra%20ponta%20da%20fila.md)

## IV · O que fica depois de uma parada

14. [Até onde chegou a gravação](14%20-%20At%C3%A9%20onde%20chegou%20a%20grava%C3%A7%C3%A3o.md)
15. [O número escrito no recibo](15%20-%20O%20n%C3%BAmero%20escrito%20no%20recibo.md)
16. [Da linha ao lote confirmado](16%20-%20Da%20linha%20ao%20lote%20confirmado.md)
17. [Dois pedidos para a mesma feira](17%20-%20Dois%20pedidos%20para%20a%20mesma%20feira.md)

## V · O plantão de madrugada

18. [O retrato da memória](18%20-%20O%20retrato%20da%20mem%C3%B3ria.md)
19. [A demora que a média esconde](19%20-%20A%20demora%20que%20a%20m%C3%A9dia%20esconde.md)
20. [Dez milhões antes da abertura](20%20-%20Dez%20milh%C3%B5es%20antes%20da%20abertura.md)

## Montagem sem o pacote

Com um editor, Bash e Docker, construa a bancada e acrescente um arquivo C# por aula. Se você já escolheu a cópia pronta, consulte esta montagem quando quiser entender como o laboratório reconhece um defeito.

- [A · Uma posição para cada linha](Montagem%20A%20-%20Uma%20posi%C3%A7%C3%A3o%20para%20cada%20linha.md)
