# Sistemas intensivos em dados com ASP.NET Core

- **Autora:** Tucanuvem
- **Edição:** 1ª edição, 20 de dezembro de 2026
- **Idioma:** Português do Brasil

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

Às duas da tarde, o caminhão de Nara entrou no porto. Às três, saiu. Às quatro, o telefone de Nara voltou a ter sinal e mandou uma posição guardada desde a uma e meia. A carga reapareceu na fila de entrada. Alguém precisa ir buscá-la?

Você vai construir o **Rastro**, um programa para acompanhar cargas durante a viagem. Ele recebe notícias do caminhão e do portão, mostra onde a carga foi vista pela última vez e avisa quando o sensor registrou calor demais. Uma notícia atrasada pode mudar a avaliação do que aconteceu na viagem, mesmo quando já sabemos onde ela terminou.

Vamos acompanhar uma carga, depois duas mil. Vamos abrir arquivos pela metade, reconstruir um quadro de posições e fazer dois trabalhadores procurarem a mesma tarefa. A decisão final é sua. Quais informações precisam aparecer imediatamente e quais admitem uma revisão depois que o caminhão já saiu?

Este percurso funciona sozinho. Se você tiver construído o Doca, poderá usar uma saída gerada pelo seu programa na parte final. Também vamos produzir essa notícia aqui, com dados inventados.

## Para construir junto

Você vai ler C# com métodos assíncronos, consultas SQL e chamadas HTTP. Se for sua primeira API, faça antes os percursos de Circula e Pauta. Com Docker e Compose, um editor e Bash, dá para acompanhar do primeiro arquivo até o último teste. Não é preciso instalar .NET nem o banco na máquina.

Comece sem baixar o projeto pronto. Em cada capítulo você acrescenta um arquivo, testa uma previsão e muda uma condição. A versão completa fica na conferência final. Os dados são inventados e a bancada é local. As rotas de laboratório e o banco não devem ser expostos na internet.

## I · Três horas para um acontecimento

- 01 · [O caminhão que voltou sem dar ré](01%20-%20O%20caminh%C3%A3o%20que%20voltou%20sem%20dar%20r%C3%A9.md)
- 02 · [Uma linha para cada notícia](02%20-%20Uma%20linha%20para%20cada%20not%C3%ADcia.md)
- 03 · [O mesmo instante com outro relógio](03%20-%20O%20mesmo%20instante%20com%20outro%20rel%C3%B3gio.md)
- 04 · [A posição que resiste ao atraso](04%20-%20A%20posi%C3%A7%C3%A3o%20que%20resiste%20ao%20atraso.md)
- 05 · [Dois relatos no mesmo segundo](05%20-%20Dois%20relatos%20no%20mesmo%20segundo.md)

## II · A estrada encheu

- 06 · [Dois mil caminhões em uma mesa](06%20-%20Dois%20mil%20caminh%C3%B5es%20em%20uma%20mesa.md)
- 07 · [O caminho que o banco escolheu](07%20-%20O%20caminho%20que%20o%20banco%20escolheu.md)

## III · Por dentro do armazenamento

- 08 · [Uma estrada de linhas](08%20-%20Uma%20estrada%20de%20linhas.md)
- 09 · [O endereço do último registro](09%20-%20O%20endere%C3%A7o%20do%20%C3%BAltimo%20registro.md)
- 10 · [Uma árvore de duas alturas](10%20-%20Uma%20%C3%A1rvore%20de%20duas%20alturas.md)
- 11 · [A escrita muda de direção](11%20-%20A%20escrita%20muda%20de%20dire%C3%A7%C3%A3o.md)
- 12 · [O valor apagado que volta](12%20-%20O%20valor%20apagado%20que%20volta.md)
- 13 · [O arquivo termina no meio de um número](13%20-%20O%20arquivo%20termina%20no%20meio%20de%20um%20n%C3%BAmero.md)
- 14 · [O recomeço que conta duas vezes](14%20-%20O%20recome%C3%A7o%20que%20conta%20duas%20vezes.md)

## IV · O que duas sessões conseguem ver

- 15 · [O contador que perde um caminhão](15%20-%20O%20contador%20que%20perde%20um%20caminh%C3%A3o.md)
- 16 · [Duas fotografias do mesmo turno](16%20-%20Duas%20fotografias%20do%20mesmo%20turno.md)

## V · Como repartir o diário

- 17 · [A fronteira do meio-dia](17%20-%20A%20fronteira%20do%20meio-dia.md)
- 18 · [A transportadora que ocupa um servidor inteiro](18%20-%20A%20transportadora%20que%20ocupa%20um%20servidor%20inteiro.md)
- 19 · [Acrescentar uma máquina muda o mapa](19%20-%20Acrescentar%20uma%20m%C3%A1quina%20muda%20o%20mapa.md)

## VI · Distância, falha e autoridade

- 20 · [A cópia que ainda vê o pátio](20%20-%20A%20c%C3%B3pia%20que%20ainda%20v%C3%AA%20o%20p%C3%A1tio.md)
- 21 · [Duas respostas entre três](21%20-%20Duas%20respostas%20entre%20tr%C3%AAs.md)
- 22 · [Dois candidatos ao mesmo plantão](22%20-%20Dois%20candidatos%20ao%20mesmo%20plant%C3%A3o.md)
- 23 · [Um líder antigo acorda](23%20-%20Um%20l%C3%ADder%20antigo%20acorda.md)

## VII · Da chegada ao processamento

- 24 · [O número dois chegou primeiro](24%20-%20O%20n%C3%BAmero%20dois%20chegou%20primeiro.md)
- 25 · [A fila que cabe no bolso](25%20-%20A%20fila%20que%20cabe%20no%20bolso.md)
- 26 · [A obrigação nasce junto da leitura](26%20-%20A%20obriga%C3%A7%C3%A3o%20nasce%20junto%20da%20leitura.md)
- 27 · [Um lote sai por inteiro](27%20-%20Um%20lote%20sai%20por%20inteiro.md)
- 28 · [Quando a temperatura cruza a linha](28%20-%20Quando%20a%20temperatura%20cruza%20a%20linha.md)

## VIII · Um relatório que admite correções

- 29 · [A hora que começa às quinze](29%20-%20A%20hora%20que%20come%C3%A7a%20%C3%A0s%20quinze.md)
- 30 · [Até quando esperar](30%20-%20At%C3%A9%20quando%20esperar.md)
- 31 · [A segunda edição do boletim](31%20-%20A%20segunda%20edi%C3%A7%C3%A3o%20do%20boletim.md)
- 32 · [A média que pesa pouco](32%20-%20A%20m%C3%A9dia%20que%20pesa%20pouco.md)
- 33 · [O silêncio entre dois sinais](33%20-%20O%20sil%C3%AAncio%20entre%20dois%20sinais.md)

## IX · Investigar e recuperar

- 34 · [O índice que pula quarteirões](34%20-%20O%20%C3%ADndice%20que%20pula%20quarteir%C3%B5es.md)
- 35 · [O atalho que ficou para trás](35%20-%20O%20atalho%20que%20ficou%20para%20tr%C3%A1s.md)
- 36 · [A reconstrução que devolve o alarme](36%20-%20A%20reconstru%C3%A7%C3%A3o%20que%20devolve%20o%20alarme.md)

## X · O turno de Nara

- 37 · [Uma notícia que vem do portão](37%20-%20Uma%20not%C3%ADcia%20que%20vem%20do%20port%C3%A3o.md)
- 38 · [Duas fontes para um mapa](38%20-%20Duas%20fontes%20para%20um%20mapa.md)
- 39 · [O custo de esquecer uma leitura](39%20-%20O%20custo%20de%20esquecer%20uma%20leitura.md)
- 40 · [O último telefonema de Nara](40%20-%20O%20%C3%BAltimo%20telefonema%20de%20Nara.md)

## Material de apoio

- [Conferência e retomada](Montagem%20A%20-%20Confer%C3%AAncia%20e%20retomada.md)
