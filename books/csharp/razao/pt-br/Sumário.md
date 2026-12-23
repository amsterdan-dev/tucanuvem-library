# Processamento financeiro e consistência de dados

- **Autora:** Tucanuvem
- **Edição:** 1ª edição, 19 de dezembro de 2026
- **Idioma:** Português do Brasil

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

Rita comprou um vale de dez reais na entrada da feira. O caixa recebeu o dinheiro. Pouco depois ela gastou sete na barraca de bolos. Onde estão os dez reais agora? Quanto a feira ainda deve a Rita? E quanto deve à barraca?

Em **Razão**, cada alteração vai ter de responder a essas perguntas. Depois vamos colocar dois atendentes diante do mesmo saldo. Quando uma confirmação se perder, você terá de decidir como repetir o pedido sem registrar outra venda.

O projeto usa C#, PostgreSQL e registros fictícios. Traga prática de SQL, tarefas assíncronas e tipos numéricos. O primeiro capítulo inclui o pacote e a bancada em Docker. Separe um editor e Bash. Faça as contas em papel antes de comparar o resultado do programa.

Este é um laboratório de consistência de software com uma única moeda e uma feira inventada. As regras de valor, de registro e de devolução pertencem ao exercício. Não há conexão com instituições financeiras, processamento de pagamentos reais ou orientação contábil, fiscal ou de investimento.


## I · O destino de cada centavo

1. [A venda de um único vale](01%20-%20A%20venda%20de%20um%20%C3%BAnico%20vale.md)
2. [Um centavo não pode desaparecer](02%20-%20Um%20centavo%20n%C3%A3o%20pode%20desaparecer.md)
3. [A divisão que deixou um resto](03%20-%20A%20divis%C3%A3o%20que%20deixou%20um%20resto.md)
4. [Dois lados da mesma história](04%20-%20Dois%20lados%20da%20mesma%20hist%C3%B3ria.md)

## II · Registros que se explicam

5. [As contas da feira](05%20-%20As%20contas%20da%20feira.md)
6. [Uma linha que já nasce equilibrada](06%20-%20Uma%20linha%20que%20j%C3%A1%20nasce%20equilibrada.md)
7. [O recibo e o lançamento](07%20-%20O%20recibo%20e%20o%20lan%C3%A7amento.md)

## III · Pedidos concorrentes e respostas perdidas

8. [Duas compras disputam o último saldo](08%20-%20Duas%20compras%20disputam%20o%20%C3%BAltimo%20saldo.md)
9. [A encomenda entregue duas vezes](09%20-%20A%20encomenda%20entregue%20duas%20vezes.md)
10. [A resposta que se perdeu](10%20-%20A%20resposta%20que%20se%20perdeu.md)

## IV · Corrigir e prestar contas

11. [Desfazer sem apagar](11%20-%20Desfazer%20sem%20apagar.md)
12. [Quem pode mudar o passado](12%20-%20Quem%20pode%20mudar%20o%20passado.md)
13. [Um extrato que explica o saldo](13%20-%20Um%20extrato%20que%20explica%20o%20saldo.md)

## V · A conferência do dia

14. [O dia em que os totais coincidiram](14%20-%20O%20dia%20em%20que%20os%20totais%20coincidiram.md)
15. [Fechar a feira depois da interrupção](15%20-%20Fechar%20a%20feira%20depois%20da%20interrup%C3%A7%C3%A3o.md)

## Montagem sem o pacote

Com um editor, Bash e Docker, construa a bancada e acrescente um arquivo C# por aula. Se você já escolheu a cópia pronta, consulte esta montagem quando quiser entender como o laboratório reconhece um defeito.

- [A · Onde foram parar os centavos](Montagem%20A%20-%20Onde%20foram%20parar%20os%20centavos.md)
