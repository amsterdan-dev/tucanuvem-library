# Integrações, filas e processamento assíncrono

- **Autora:** Tucanuvem
- **Edição:** 1ª edição, 17 de dezembro de 2026
- **Idioma:** Português do Brasil

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

Nina prometeu avisar um paciente assim que o exame ficasse pronto. Ela pediu o envio da mensagem. A tela apagou. Quando o computador voltou, o pedido continuava na lista de pendências. Nina deve pedir o envio outra vez?

Vamos olhar a lista da clínica e o caderno de quem entrega os avisos. Eles podem contar histórias diferentes sobre o mesmo pedido. Em **Avisos**, construiremos os dois lados em C#. Primeiro vamos contar quantos envios aconteceram. Depois vamos interromper o trabalho em cinco momentos e decidir, a cada volta, se é seguro continuar.

## Como estudar

É útil saber trabalhar com classes, testes e `async` em C# e reconhecer uma requisição HTTP. Comece em uma pasta vazia com editor, Bash e Docker com Compose para contêineres Linux. Reserve internet para obter imagens e pacotes. SDK, banco, broker e ferramentas de teste ficam nos contêineres.

- **Arquivo** indica um arquivo novo. Crie as subpastas pelo editor. **Em …, substitua** destaca um trecho existente. **Por** mostra o que entra no lugar. Aplique as substituições de cima para baixo.
- **Máquina** indica o Bash na raiz do projeto. **dev** é o terminal dentro da bancada. A, B e C indicam sessões simultâneas. Cada atalho começa com o comando completo. `./m dotnet` mantém a CLI disponível.
- Guarde a mesma bancada entre capítulos. Faça uma previsão, rode o exemplo, responda ao desafio e restaure alterações experimentais. Os totais de testes são cumulativos.
- Quando os testes passarem, guarde em outra pasta os arquivos do projeto sem o `.env`, identificados pelo número da aula. Para corrigir um trecho, compare-o com essa cópia e repita os testes. Voltar o código não desfaz uma publicação na fila nem apaga a reserva no SQLite. Confira o estado do pedido antes de repetir um envio.
- Use apenas dados fictícios. O provedor simula efeitos em memória. Nenhum aviso sai para um destinatário real. O laboratório trabalha com um nó de fila, um publicador e um consumidor por bancada.

## Parte I · Uma chamada HTTP

- [1. O aviso chegou duas vezes](01%20-%20O%20aviso%20chegou%20duas%20vezes.md) · Compare as tentativas e os efeitos de duas chamadas HTTP. **4 testes.**
- [2. Quem escolhe a chave](02%20-%20Quem%20escolhe%20a%20chave.md) · Leve a identidade da operação até o provedor com IHttpClientFactory. **7 testes.**
- [3. Quantas vezes tentar](03%20-%20Quantas%20vezes%20tentar.md) · Combine prazos, repetição, jitter e disjuntor. **13 testes.**

## Parte II · O limite da memória

- [4. Quando a caixa enche](04%20-%20Quando%20a%20caixa%20enche.md) · Escolha como reagir ao limite de um Channel e como encerrar a leitura. **17 testes.**
- [5. O processo acabou e o aviso sumiu](05%20-%20O%20processo%20acabou%20e%20o%20aviso%20sumiu.md) · Interrompa um processo com trabalho aceito na memória. **19 testes.**
- [6. O pedido e a obrigação de enviar](06%20-%20O%20pedido%20e%20a%20obriga%C3%A7%C3%A3o%20de%20enviar.md) · Grave intenção e saída na mesma transação SQLite. **25 testes.**

## Parte III · Um aviso atravessa a fila

- [7. Duas confirmações para uma mensagem](07%20-%20Duas%20confirma%C3%A7%C3%B5es%20para%20uma%20mensagem.md) · Distinga o aceite do RabbitMQ do ACK do consumidor. **28 testes.**
- [8. A queda entre duas gravações](08%20-%20A%20queda%20entre%20duas%20grava%C3%A7%C3%B5es.md) · Retome a publicação e conte as cópias que ficaram na fila. **31 testes.**
- [9. Duas cópias chegam à recepção](09%20-%20Duas%20c%C3%B3pias%20chegam%20%C3%A0%20recep%C3%A7%C3%A3o.md) · Registre o resultado local e reconheça uma entrega repetida. **37 testes.**

## Parte IV · Decisões do plantão

- [10. O recibo que chegou tarde](10%20-%20O%20recibo%20que%20chegou%20tarde.md) · Resolva um envio incerto por consulta ao provedor. **46 testes.**
- [11. Uma mensagem que sempre falha](11%20-%20Uma%20mensagem%20que%20sempre%20falha.md) · Valide versões, isole erros e reponha um evento sob supervisão. **56 testes.**
- [12. Um turno inteiro sem apertar Enter](12%20-%20Um%20turno%20inteiro%20sem%20apertar%20Enter.md) · Execute um BackgroundService e leia métricas por resultado. **60 testes.**
- [13. Cinco quedas no turno de Nina](13%20-%20Cinco%20quedas%20no%20turno%20de%20Nina.md) · Compare seis históricos em uma rede Docker isolada. **62 testes.**
