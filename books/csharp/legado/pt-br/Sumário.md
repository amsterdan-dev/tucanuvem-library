# Arquitetura evolutiva e modernização de sistemas legados

- **Autora:** Tucanuvem
- **Edição:** 1ª edição, 19 de dezembro de 2026
- **Idioma:** Português do Brasil

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

Às oito, Joana abre a lavanderia. Há dois casacos no varal e um cliente esperando. A tela diz que o casaco dele já pode sair. Hoje chega o programa novo. Se for preciso voltar ao antigo depois do almoço, como garantir que ele saiba quais roupas já foram entregues?

Em **Legado** você recebe uma pequena aplicação em funcionamento. Vai descobrir por que uma limpeza aparentemente inocente libera a peça errada, trocar a consulta aos poucos e decidir quando encerrar a possibilidade de voltar. Os dados e a empresa são fictícios. Criamos a aplicação para este livro.

Para acompanhar, traga familiaridade com métodos assíncronos de C#, consultas SQL e requisições HTTP. Você precisa de editor, Bash e Docker com Compose. O [projeto completo](arquivos/legado.tar.gz) inclui a versão herdada, cada mudança em arquivo próprio e os testes que distinguem uma falha planejada de um defeito na montagem. Comece com o capítulo 1.

Mantenha um caderno de plantão. Para cada mudança, anote quem ainda usa a versão anterior, qual é o sinal para interromper a troca e o que precisa continuar verdadeiro se você voltar. No último capítulo vamos conferir as respostas com o banco aberto.

## I · Descobrir o que se recebeu

1. [A ficha que o balcão ainda usa](01%20-%20A%20ficha%20que%20o%20balc%C3%A3o%20ainda%20usa.md)
2. [Quem mexe no pedido além da tela](02%20-%20Quem%20mexe%20no%20pedido%20al%C3%A9m%20da%20tela.md)
3. [O espaço que faz parte da resposta](03%20-%20O%20espa%C3%A7o%20que%20faz%20parte%20da%20resposta.md)
4. [Uma saída para duas implementações](04%20-%20Uma%20sa%C3%ADda%20para%20duas%20implementa%C3%A7%C3%B5es.md)

## II · Mudar a ficha sem parar o turno

5. [O que se perde na tradução](05%20-%20O%20que%20se%20perde%20na%20tradu%C3%A7%C3%A3o.md)
6. [Uma coluna que ainda pode faltar](06%20-%20Uma%20coluna%20que%20ainda%20pode%20faltar.md)
7. [Quando o turno antigo grava de novo](07%20-%20Quando%20o%20turno%20antigo%20grava%20de%20novo.md)
8. [As fichas que ficaram para trás](08%20-%20As%20fichas%20que%20ficaram%20para%20tr%C3%A1s.md)
9. [O caso que precisa de uma pessoa](09%20-%20O%20caso%20que%20precisa%20de%20uma%20pessoa.md)

## III · Trocar o atendimento

10. [Uma comparação que pode mentir](10%20-%20Uma%20compara%C3%A7%C3%A3o%20que%20pode%20mentir.md)
11. [A primeira turma no caminho novo](11%20-%20A%20primeira%20turma%20no%20caminho%20novo.md)
12. [Dois atendentes e uma retirada](12%20-%20Dois%20atendentes%20e%20uma%20retirada.md)
13. [O botão de volta e a entrega de hoje](13%20-%20O%20bot%C3%A3o%20de%20volta%20e%20a%20entrega%20de%20hoje.md)

## IV · Encerrar a convivência

14. [Uma candidata que dispensa o texto](14%20-%20Uma%20candidata%20que%20dispensa%20o%20texto.md)
15. [A última consulta da versão anterior](15%20-%20A%20%C3%BAltima%20consulta%20da%20vers%C3%A3o%20anterior.md)
16. [O plantão da troca](16%20-%20O%20plant%C3%A3o%20da%20troca.md)

## Montagem sem o pacote

Com um editor, Bash e Docker, construa a bancada e acrescente um arquivo C# por aula. Se você já escolheu a cópia pronta, consulte esta montagem quando quiser entender como o laboratório reconhece um defeito.

- [A · Uma ficha antes da mudança](Montagem%20A%20-%20Uma%20ficha%20antes%20da%20mudan%C3%A7a.md)
