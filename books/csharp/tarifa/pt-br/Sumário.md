# TDD e refatoração em C#

- **Autora:** Tucanuvem
- **Edição:** 1ª edição, 17 de dezembro de 2026
- **Idioma:** Português do Brasil

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

Vamos construir o **Tarifa**, o programa que calcula quanto cada motorista deve pagar ao deixar um estacionamento. A placa promete dez minutos de tolerância. Lia entrou às oito em ponto e tentou sair às oito e dez. A cancela cobrou seis reais.

Nando, o atendente, quer resolver o problema sem oferecer estacionamento grátis a quem ficou a manhã inteira. Que dois horários de saída você mostraria a ele para conferir a correção?

Vamos transformar cada exemplo em uma verificação que o computador consegue repetir. Primeiro veremos o preço errado. Depois mudaremos o cálculo e usaremos os exemplos anteriores para reorganizar o código com segurança. A cada conversa com Nando, você vai decidir qual exemplo ainda falta.

## Antes de entrar

Traga familiaridade com métodos, classes e testes básicos em C#. Circula ajuda na linguagem, Pauta nas rotas de ASP.NET Core e Expedição nas ferramentas de teste de APIs. Todo o trabalho aqui parte de uma pasta vazia. Você precisa de um editor, um terminal Bash e Docker com Compose para containers Linux. Reserve internet para baixar imagens e pacotes. O SDK, os testes e os clientes HTTP rodam nos containers.

- **Arquivo** indica o conteúdo completo para um caminho novo. **Em …, substitua** indica um trecho existente. Troque-o pelo bloco **Por**, incluindo o contexto mostrado. Salve antes de executar.
- **Máquina** indica o terminal de onde você controla o Docker. **dev** indica o terminal dentro do container. Conheça o comando completo antes de guardar o atalho equivalente em `./m`.
- **Etapa** marca um estado que pode ser reproduzido. Em vermelho, confira se falhou o teste esperado pelo motivo previsto. Em verde, confira o conjunto inteiro. Em uma refatoração, os exemplos anteriores precisam continuar passando. No capítulo 10 há um desvio breve e uma volta explícita.
- Desfaça os experimentos de cada exercício antes de passar ao próximo capítulo. Use somente dados fictícios. O projeto simula decisões da guarita e não processa pagamentos.

## Parte 1 · Uma pergunta de cada vez

1. [A cancela cobrou cedo demais](01%20-%20A%20cancela%20cobrou%20cedo%20demais.md) Transforme duas interpretações em um teste e monte a bancada em Docker.
2. [O primeiro instante pago](02%20-%20O%20primeiro%20instante%20pago.md) Use a menor diferença de tempo possível para derrubar uma resposta constante.
3. [A meia hora que começou depois](03%20-%20A%20meia%20hora%20que%20come%C3%A7ou%20depois.md) Separe tempo gratuito, tempo pago e fração iniciada.
4. [O terceiro degrau](04%20-%20O%20terceiro%20degrau.md) Descubra quando abandonar uma cadeia de condições e extraia uma função.

## Parte 2 · Dinheiro, duração e calendário

5. [Os cinquenta centavos que sumiram](05%20-%20Os%20cinquenta%20centavos%20que%20sumiram.md) Proteja a unidade do dinheiro e recuse uma duração inválida.
6. [O teto que esconde um erro](06%20-%20O%20teto%20que%20esconde%20um%20erro.md) Encontre um exemplo que comprove o limite da cobrança diária.
7. [Duas datas no mesmo recibo](07%20-%20Duas%20datas%20no%20mesmo%20recibo.md) Divida a permanência em datas sem conceder outra tolerância.
8. [Um segundo que custa seis reais](08%20-%20Um%20segundo%20que%20custa%20seis%20reais.md) Avance um relógio de teste e observe dois orçamentos sucessivos.

## Parte 3 · Do visor ao papel

9. [O teste que aceitou um preço fixo](09%20-%20O%20teste%20que%20aceitou%20um%20pre%C3%A7o%20fixo.md) Conecte o cálculo ao ASP.NET Core e explore o que uma resposta de sucesso pode esconder.
10. [Dois caminhos para uma cortesia](10%20-%20Dois%20caminhos%20para%20uma%20cortesia.md) Compare começar pelo consumidor HTTP e começar pelo valor em centavos.
11. [O espaço no fim da linha](11%20-%20O%20espa%C3%A7o%20no%20fim%20da%20linha.md) Caracterize o formato de uma impressora antiga antes de mudar o recibo.
12. [A última mudança do turno](12%20-%20A%20%C3%BAltima%20mudan%C3%A7a%20do%20turno.md) Resolva um desafio sem pistas e verifique a aplicação pela rede.
