# Padrões de projeto para backends em C#

- **Autora:** Tucanuvem
- **Edição:** 1ª edição, 17 de dezembro de 2026
- **Idioma:** Português do Brasil

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

Vamos construir o **Cotador**, o programa que Joana usa no balcão de uma livraria para descobrir quanto vai custar o envio de uma caixa. O cliente quer saber o preço antes de decidir se leva os livros ou pede a entrega.

A caixa pesa exatamente um quilo. Joana acrescenta um cartão de agradecimento de um grama. A transportadora cobra por quilo iniciado. A loja vai pagar o envio de um quilo ou de dois?

Primeiro vamos escrever o cálculo de uma transportadora. Quando chegar outra que pesa a caixa de maneira diferente, você terá de decidir o que pode aproveitar e o que precisa mudar. É assim que vamos estudar os padrões de projeto. Guarde uma folha com três colunas. Anote o pedido da livraria, os trechos de código que mudaram e o teste que denunciaria uma escolha errada.

## Como acompanhar

Traga familiaridade com C#, testes e leitura de SQL. Circula, Expedição e Almoxarifado ajudam nessas bases. Tarifa apresenta o ciclo de testes e refatoração. Para começar aqui, basta uma pasta vazia, um editor, um terminal Bash e Docker com Compose para containers Linux. Reserve internet para baixar imagens e pacotes. SDK, SQLite e clientes de teste rodam nos containers.

- **Arquivo** indica um arquivo novo com o conteúdo completo. **Em …, substitua** mostra um trecho existente para trocar pelo bloco **Por**. Aplique os trechos do capítulo na ordem apresentada e preserve espaços e linhas em branco.
- **Máquina** indica o terminal de onde você controla o Docker. **dev** indica o terminal dentro do serviço. Quando houver A e B, deixe o servidor no primeiro e faça os pedidos no segundo.
- Execute o comando completo ao conhecê-lo. Depois use o atalho ou a CLI livre. Nos exercícios que alteram código, volte à versão do capítulo antes de avançar.
- As tarifas e empresas são fictícias. A API e a base são de estudo. Use só os exemplos do livro ou outros dados de teste.

## Parte 1 · Uma fórmula e dois contratos

1. [Um grama a mais](01%20-%20Um%20grama%20a%20mais.md). Monte a bancada em Docker e faça a primeira conta com uma função.
2. [Duas etiquetas para a mesma caixa](02%20-%20Duas%20etiquetas%20para%20a%20mesma%20caixa.md). Compare um switch com uma função recebida como argumento.
3. [O contrato que pode dizer não](03%20-%20O%20contrato%20que%20pode%20dizer%20n%C3%A3o.md). Escolha uma estratégia e monte o contrato com uma fábrica simples.

## Parte 2 · O que acontece entre a balança e o preço

4. [Duas transportadoras e três unidades](04%20-%20Duas%20transportadoras%20e%20tr%C3%AAs%20unidades.md). Use Adapter para traduzir gramas, quilos, blocos e preços.
5. [O desconto que chegou até a fita](05%20-%20O%20desconto%20que%20chegou%20at%C3%A9%20a%20fita.md). Investigue a ordem dos decoradores de preço.
6. [Quem tem o direito de responder](06%20-%20Quem%20tem%20o%20direito%20de%20responder.md). Construa uma cadeia de responsabilidade e defina quando ela deve parar.
7. [O segundo clique de Joana](07%20-%20O%20segundo%20clique%20de%20Joana.md). Use State para distinguir repetição e conflito.

## Parte 3 · Padrões de persistência

8. [Uma cotação em outro balcão](08%20-%20Uma%20cota%C3%A7%C3%A3o%20em%20outro%20balc%C3%A3o.md). Compare dois contextos do EF Core sobre o mesmo banco SQLite.
9. [As mesmas duas linhas](09%20-%20As%20mesmas%20duas%20linhas.md). Combine Specification e Repository e compare o SQL de três soluções.
10. [A decisão que ficou pela metade](10%20-%20A%20decis%C3%A3o%20que%20ficou%20pela%20metade.md). Retire uma abstração e teste os limites da unidade de trabalho.

## Parte 4 · A prova da mudança

11. [A transportadora que pesa em onças](11%20-%20A%20transportadora%20que%20pesa%20em%20on%C3%A7as.md). Adicione um parceiro e preserve a cobertura contratada pelas filiais.
12. [O balcão em HTTP](12%20-%20O%20balc%C3%A3o%20em%20HTTP.md). Integre a API de cotações e teste as decisões do operador.
13. [A última caixa do dia](13%20-%20A%20%C3%BAltima%20caixa%20do%20dia.md). Verifique a imagem Release pela rede e reavalie a prioridade comercial.
