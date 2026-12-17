# Integrações, filas e processamento assíncrono

- **Edição:** 1ª edição, 17 de dezembro de 2026
- **Idioma:** Português do Brasil

A clínica prometeu avisar quando o exame estivesse pronto. O provedor aceitou o envio, a central caiu e a mensagem voltou para a fila. Se você tentar de novo, a pessoa receberá o aviso duas vezes?

Em **Avisos**, você vai construir uma central em C# e um provedor HTTP em ASP.NET Core. Começaremos com duas chamadas, perderemos um aviso de propósito e só então acrescentaremos persistência e RabbitMQ. No último turno você vai derrubar processos reais e conferir o histórico do fornecedor.

## Como estudar

É útil saber trabalhar com classes, testes e `async` em C# e reconhecer uma requisição HTTP. Comece em uma pasta vazia com editor, Bash e Docker com Compose para contêineres Linux. Reserve internet para obter imagens e pacotes. SDK, banco, broker e ferramentas de teste ficam nos contêineres.

- **Arquivo** indica um arquivo novo. Crie as subpastas pelo editor. **Em …, substitua** destaca um trecho existente. **Por** mostra o que entra no lugar. Aplique as substituições de cima para baixo.
- **Máquina** indica o Bash na raiz do projeto. **dev** é o terminal dentro da bancada. A, B e C indicam sessões simultâneas. Cada atalho começa com o comando completo. `./m dotnet` mantém a CLI disponível.
- Guarde a mesma bancada entre capítulos. Faça uma previsão, rode o exemplo, responda ao desafio e restaure alterações experimentais. Os totais de testes são cumulativos. Se tiver a pasta `project/`, seu README ensina a recuperar cada etapa.
- Use apenas dados fictícios. O provedor simula efeitos em memória. Nenhum aviso sai para um destinatário real. O laboratório trabalha com um nó de fila, um publicador e um consumidor por bancada.

## Parte I · Uma chamada HTTP

- [1. O aviso chegou duas vezes](01%20-%20O%20aviso%20chegou%20duas%20vezes.md) · Compare as tentativas e os efeitos de duas chamadas HTTP. **4 testes.**
- [2. Quem escolhe a chave](02%20-%20Quem%20escolhe%20a%20chave.md) · Leve a identidade da operação até o provedor com IHttpClientFactory. **7 testes.**
- [3. Quantas vezes tentar](03%20-%20Quantas%20vezes%20tentar.md) · Combine prazos, repetição, jitter e disjuntor. **13 testes.**

## Parte II · O limite da memória

- [4. Quando a caixa enche](04%20-%20Quando%20a%20caixa%20enche.md) · Escolha como reagir ao limite de um Channel e como encerrar a leitura. **17 testes.**
- [5. O processo acabou e o aviso sumiu](05%20-%20O%20processo%20acabou%20e%20o%20aviso%20sumiu.md) · Interrompa um processo com trabalho aceito na memória. **19 testes.**
- [6. O pedido e a obrigação de enviar](06%20-%20O%20pedido%20e%20a%20obriga%C3%A7%C3%A3o%20de%20enviar.md) · Grave intenção e saída na mesma transação SQLite. **24 testes.**

## Parte III · Um aviso atravessa a fila

- [7. Duas confirmações para uma mensagem](07%20-%20Duas%20confirma%C3%A7%C3%B5es%20para%20uma%20mensagem.md) · Distinga o aceite do RabbitMQ do ACK do consumidor. **27 testes.**
- [8. A queda entre duas gravações](08%20-%20A%20queda%20entre%20duas%20grava%C3%A7%C3%B5es.md) · Retome a publicação e conte as cópias que ficaram na fila. **30 testes.**
- [9. Duas cópias chegam à recepção](09%20-%20Duas%20c%C3%B3pias%20chegam%20%C3%A0%20recep%C3%A7%C3%A3o.md) · Registre o resultado local e reconheça uma entrega repetida. **35 testes.**

## Parte IV · Decisões do plantão

- [10. O recibo que chegou tarde](10%20-%20O%20recibo%20que%20chegou%20tarde.md) · Resolva um envio incerto por consulta ao provedor. **39 testes.**
- [11. Uma mensagem que sempre falha](11%20-%20Uma%20mensagem%20que%20sempre%20falha.md) · Valide versões, isole erros e reponha um evento sob supervisão. **46 testes.**
- [12. Um turno inteiro sem apertar Enter](12%20-%20Um%20turno%20inteiro%20sem%20apertar%20Enter.md) · Execute um BackgroundService e leia métricas por resultado. **50 testes.**
- [13. Cinco quedas no turno de Nina](13%20-%20Cinco%20quedas%20no%20turno%20de%20Nina.md) · Compare seis históricos em uma rede Docker isolada. **52 testes.**
