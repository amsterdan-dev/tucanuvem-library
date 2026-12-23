# APIs REST com ASP.NET Core

- **Autora:** Tucanuvem
- **Edição:** 1ª edição, 17 de dezembro de 2026
- **Idioma:** Português do Brasil

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

Vamos construir o **Pauta**, o sistema em que uma equipe de suporte anota os pedidos de ajuda. A impressora do estoque parou. Ana e Bruno abriram a mesma ficha, que ainda dizia “prioridade normal”.

Ana descobriu que os pedidos do dia estavam presos na impressora. Marcou a ficha como urgente e salvou. Bruno, que ainda tinha a primeira versão aberta, corrigiu um erro de digitação e salvou o formulário inteiro. A correção apareceu, mas a urgência sumiu. Os dois receberam uma confirmação de sucesso.

Primeiro vamos reproduzir a perda da edição de Ana. Depois você vai ensinar o programa a reconhecer uma ficha desatualizada e dar a Bruno a oportunidade de conservar as duas mudanças. A conversa entre o programa do balcão e o serviço que guarda as fichas será nossa entrada no estudo das APIs.

## Como estudar

Você já sabe ler métodos, classes, expressões lambda e `async` em C#. Agora vai seguir uma chamada de uma ponta à outra, desde o comando que o cliente envia até a decisão de aceitar uma escrita. Para estudar, separe um editor, um terminal compatível com Bash e Docker com Compose. O SDK e os clientes HTTP ficam no container. O Git é opcional.

Comece com uma pasta vazia. Em cada experiência, anote o que espera receber, faça a requisição e explique qualquer diferença. Ao encontrar um comando novo, execute-o por extenso antes de construir o atalho em `m`. Ao fim do primeiro capítulo, você poderá usar a CLI do .NET diretamente ou chamá-la pelo script.

Os capítulos formam um projeto contínuo. **Arquivo** apresenta o conteúdo completo. **Substitua** e **Por** delimitam uma troca no arquivo que você já tem. Nos exemplos de terminal, **Máquina** é o shell com acesso ao Docker, **dev A** roda a API e **dev B** representa o cliente. Ao experimentar um defeito, desfaça a alteração indicada antes de seguir em frente.

## Parte 1 · A primeira chamada

1. [Um chamado chega à equipe](01%20-%20Um%20chamado%20chega%20%C3%A0%20equipe.md). Produza duas confirmações de sucesso e descubra o que se perdeu.
2. [Da conexão ao endpoint](02%20-%20Da%20conex%C3%A3o%20ao%20endpoint.md). Ligue uma resposta ao trecho exato do servidor que atendeu o pedido.
3. [Por que dois serviços receberam estados diferentes?](03%20-%20Por%20que%20dois%20servi%C3%A7os%20receberam%20estados%20diferentes.md) Compare serviços criados a cada resolução, por requisição e por aplicação.

## Parte 2 · Um contrato para o cliente

4. [O endereço do novo chamado](04%20-%20O%20endere%C3%A7o%20do%20novo%20chamado.md). Crie um recurso e siga o endereço recebido em `Location`.
5. [O corpo que a API recusou](05%20-%20O%20corpo%20que%20a%20API%20recusou.md). Separe problemas de formato, conversão e regras de entrada.
6. [Erros que o cliente entende](06%20-%20Erros%20que%20o%20cliente%20entende.md). Relacione o problema devolvido ao registro do servidor.
7. [Quem pode encerrar o chamado?](07%20-%20Quem%20pode%20encerrar%20o%20chamado.md) Descubra por que identificar uma pessoa ainda não autoriza a operação.

## Parte 3 · Duas formas de expor a regra

8. [Do endpoint ao controller](08%20-%20Do%20endpoint%20ao%20controller.md). Faça o mesmo caso de uso funcionar pelas duas entradas.
9. [Filtro ou middleware?](09%20-%20Filtro%20ou%20middleware.md) Investigue o que cada mecanismo consegue observar quando a entrada falha.
10. [Uma suíte para os dois hosts](10%20-%20Uma%20su%C3%ADte%20para%20os%20dois%20hosts.md). Faça um consumidor e uma suíte HTTP denunciarem uma quebra de contrato.

## Parte 4 · O que muda sob uso real

11. [Uma lista que muda durante a leitura](11%20-%20Uma%20lista%20que%20muda%20durante%20a%20leitura.md). Avance por uma fila que ganha itens enquanto você navega.
12. [Duas pessoas salvaram. Qual edição sobreviveu?](12%20-%20Duas%20pessoas%20salvaram.%20Qual%20edi%C3%A7%C3%A3o%20sobreviveu.md) Condicione uma gravação à versão que o usuário viu e recupere uma edição recusada.
13. [O cliente tentou de novo](13%20-%20O%20cliente%20tentou%20de%20novo.md). Recupere a confirmação de uma abertura sem duplicar o chamado.
14. [O cliente foi embora e a API continuou trabalhando](14%20-%20O%20cliente%20foi%20embora%20e%20a%20API%20continuou%20trabalhando.md). Limite o trabalho simultâneo e meça quando uma vaga é liberada.

## Parte 5 · Uma versão nova, um cliente antigo

15. [Uma versão nova, um cliente antigo](15%20-%20Uma%20vers%C3%A3o%20nova%2C%20um%20cliente%20antigo.md). Confronte OpenAPI, resposta real e um consumidor preservado.
16. [Duas instâncias e uma base comum](16%20-%20Duas%20inst%C3%A2ncias%20e%20uma%20base%20comum.md). Faça duas APIs disputarem a mesma gravação no PostgreSQL e reinicie os servidores.

## Como saber se terminou

No ensaio manual do capítulo 12, peça a uma colega que escolha qual cliente salva primeiro. Demonstre o que acontece com o segundo pedido e confira os campos na leitura final. Troque a ordem e explique por que o resultado continua válido. Na prova paralela do capítulo 16, cada pedido segue para uma instância diferente. Descubra o vencedor pela resposta e pela leitura da ficha. Você deve conseguir apontar a operação que impede as duas de aceitar a mesma versão.
