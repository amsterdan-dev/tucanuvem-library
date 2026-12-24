# DDD aplicado com C#

- **Autora:** Tucanuvem
- **Edição:** 1ª edição, 17 de dezembro de 2026
- **Idioma:** Português do Brasil

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

Rui recebe uma ligação. O cliente aceita pagar pela troca da correia. Bia encontra uma autorização da garantia para trocar o tensor. A oficina precisa das duas respostas para o mesmo serviço. Já pode começar o conserto?

No projeto **Oficina**, vamos acompanhar os dois atendentes até descobrir como a palavra “aprovado” pode levar a um conserto indevido. Ao fim, dois atendentes poderão tentar liberar o mesmo reparo. Você vai conferir o que ficou no banco e o que chegou à tela da equipe.

## Como acompanhar

É útil conhecer classes, interfaces, exceções e testes em C#. Vamos construir o projeto do zero com .NET 10, xUnit, SQLite e ASP.NET Core. Na máquina, use um editor, um terminal Bash e Docker com Compose para containers Linux. Planeje acesso à internet para a primeira partida e para as novas dependências nos capítulos 9, 12 e 13, caso ainda não estejam na máquina. Todas as ferramentas de desenvolvimento rodam nos containers. A oficina e a garantia são fictícias.

- Comece em uma pasta vazia. Os capítulos são cumulativos. **Arquivo** indica o caminho e o conteúdo de um arquivo novo. **Em …, substitua** mostra o trecho exato que deve sair. **Por** traz o texto que entra no lugar dele. Aplique as trocas na ordem de leitura.
- **Máquina** marca um comando no terminal da pasta do projeto. **dev** marca um comando depois de entrar no container. No capítulo 12 usaremos dois terminais. Apresentamos os comandos completos antes de criar os atalhos em `m`. A opção `./m dotnet` aceita argumentos livres da CLI.
- Antes de olhar a resposta de um exercício, tente prever qual exemplo vai falhar. Ao terminar, desfaça a alteração experimental e rode a suíte. Os números de testes no sumário são cumulativos.
- Se tiver a pasta de referência `project/` ao lado desta edição, o README explica como extrair qualquer capítulo e conferir o projeto final. Todo o código necessário também está no texto.

## Parte I · Do balcão à proposta

- [1. Aprovado por quem](01%20-%20Aprovado%20por%20quem.md) · Transforme uma palavra ambígua em quatro exemplos. **4 testes.**
- [2. O preço não mudou](02%20-%20O%20pre%C3%A7o%20n%C3%A3o%20mudou.md) · Organize os fatos com EventStorming e defina igualdade de valor. **11 testes.**
- [3. A assinatura tem endereço](03%20-%20A%20assinatura%20tem%20endere%C3%A7o.md) · Dê identidade à proposta e proteja o aceite da versão certa. **16 testes.**

## Parte II · Quem decide o quê

- [4. A chave sai do balcão uma vez](04%20-%20A%20chave%20sai%20do%20balc%C3%A3o%20uma%20vez.md) · Inverta a chegada das confirmações e conte as liberações. **22 testes.**
- [5. O dicionário da garantia](05%20-%20O%20dicion%C3%A1rio%20da%20garantia.md) · Desenhe o mapa de contextos e traduza o contrato externo. **29 testes.**
- [6. A mensagem de ontem](06%20-%20A%20mensagem%20de%20ontem.md) · Descubra o que uma revisão precisa invalidar. **34 testes.**

## Parte III · O que precisa ficar gravado

- [7. O turno da manhã](07%20-%20O%20turno%20da%20manh%C3%A3.md) · Retome uma ordem sem anunciar fatos antigos. **40 testes.**
- [8. Duas escritas na mesma versão](08%20-%20Duas%20escritas%20na%20mesma%20vers%C3%A3o.md) · Separe versão de negócio e controle de gravação. **44 testes.**
- [9. A ficha e o recibo](09%20-%20A%20ficha%20e%20o%20recibo.md) · Grave a decisão e a liberação numa transação SQLite. **52 testes.**
- [10. O último telefonema chega duas vezes](10%20-%20O%20%C3%BAltimo%20telefonema%20chega%20duas%20vezes.md) · Dispute uma gravação e interrompa outra a meio caminho. **57 testes.**

## Parte IV · Da ficha à rede

- [11. A fila pode esperar](11%20-%20A%20fila%20pode%20esperar.md) · Meça o atraso de uma projeção e avalie CQRS e Event Sourcing. **60 testes.**
- [12. Dois terminais no balcão](12%20-%20Dois%20terminais%20no%20balc%C3%A3o.md) · Exponha os casos de uso pela API e veja os conflitos por HTTP. **63 testes.**
- [13. Bia devolve a chave](13%20-%20Bia%20devolve%20a%20chave.md) · Confronte o código com o glossário e ensaie a versão Release. **65 testes.**
