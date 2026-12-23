# Design avançado de APIs e integrações públicas

- **Autora:** Tucanuvem
- **Edição:** 1ª edição, 19 de dezembro de 2026
- **Idioma:** Português do Brasil

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

No fim do turno, a padaria confere o que recebeu. O caixa mostra R$ 7,90. O painel da loja mostra R$ 10,90. A diferença é o valor de uma compra que ainda espera confirmação. Qual dos dois pôs essa compra na conta?

**Conector** é o serviço que vamos construir para entregar os relatórios às lojas. Uma delas pode mudar de programa hoje. A outra só consegue instalar uma atualização daqui a alguns meses. As duas precisam fechar o mesmo caixa durante a troca.

Começaremos escrevendo o acordo que as lojas vão receber. Depois usaremos os programas das duas lojas para cobrar esse acordo. No fim, um aviso chegará duas vezes. Para liberar a mudança, você terá de mostrar quantas ações aconteceram do outro lado.

## Antes de abrir a loja

É útil ter feito requisições HTTP em C#, conhecer uma tabela SQL e saber ler um método assíncrono. Quem vem de Pauta encontrará aqui a outra ponta da conversa, a equipe que precisa continuar usando uma API depois que ela muda. O [pacote de estudo](arquivos/conector.tar.gz) traz os contratos, os exemplos e as etapas para praticar com editor, Bash e Docker com Compose. Os programas das lojas usam Go e TypeScript. Você vai acompanhar a chamada em cada linguagem sem instalar seus compiladores.

## I · Um acordo verificável

1. [Que valor a loja prometeu](01%20-%20Que%20valor%20a%20loja%20prometeu.md)
2. [Do papel à primeira resposta](02%20-%20Do%20papel%20%C3%A0%20primeira%20resposta.md)
3. [A loja que não pode atualizar](03%20-%20A%20loja%20que%20n%C3%A3o%20pode%20atualizar.md)
4. [Quando o mesmo número muda de sentido](04%20-%20Quando%20o%20mesmo%20n%C3%BAmero%20muda%20de%20sentido.md)

## II · Clientes que mudam em tempos diferentes

5. [Dois fechamentos no mesmo instante](05%20-%20Dois%20fechamentos%20no%20mesmo%20instante.md)
6. [Cada parceiro no seu ritmo](06%20-%20Cada%20parceiro%20no%20seu%20ritmo.md)
7. [O último dia da versão antiga](07%20-%20O%20%C3%BAltimo%20dia%20da%20vers%C3%A3o%20antiga.md)

## III · Pedidos que continuam depois da resposta

8. [Quem pode repetir o pedido](08%20-%20Quem%20pode%20repetir%20o%20pedido.md)
9. [Um lote com uma linha recusada](09%20-%20Um%20lote%20com%20uma%20linha%20recusada.md)
10. [Um pedido que leva minutos](10%20-%20Um%20pedido%20que%20leva%20minutos.md)
11. [O trabalhador que não voltou](11%20-%20O%20trabalhador%20que%20n%C3%A3o%20voltou.md)

## IV · O compromisso na outra ponta

12. [A assinatura do aviso](12%20-%20A%20assinatura%20do%20aviso.md)
13. [A resposta que se perdeu](13%20-%20A%20resposta%20que%20se%20perdeu.md)
14. [Quantas consultas cabem no minuto](14%20-%20Quantas%20consultas%20cabem%20no%20minuto.md)
15. [Um manual que faz a chamada](15%20-%20Um%20manual%20que%20faz%20a%20chamada.md)
16. [O turno da migração](16%20-%20O%20turno%20da%20migra%C3%A7%C3%A3o.md)

## Montagem sem o pacote

Com um editor, Bash e Docker, construa a bancada e acrescente um arquivo C# por aula. Se você já escolheu a cópia pronta, consulte esta montagem quando quiser entender como o laboratório reconhece um defeito.

- [A · Dois caixas leem a mesma etiqueta](Montagem%20A%20-%20Dois%20caixas%20leem%20a%20mesma%20etiqueta.md)
