# Arquitetura de software com ASP.NET Core

- **Autora:** Tucanuvem
- **Edição:** 1ª edição, 20 de dezembro de 2026
- **Idioma:** Português do Brasil

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

Lia já está na estrada quando o telefone toca. Outro caminhão recebeu a mesma hora para descarregar. O cais tem uma única vaga. Quem vai fazer a viagem em vão?

Você vai construir o **Doca**, o programa que recebe pedidos das transportadoras e acompanha a carga da marcação até a saída do caminhão. A equipe da portaria precisa saber quem pode entrar. A do pátio precisa reservar o guindaste. A do caixa quer cobrar pelo tempo certo, mesmo quando alguém aperta o botão duas vezes.

Começaremos com uma pergunta que cabe no telefone de Lia. Ao fim, você terá acompanhado um turno inteiro, provocado uma interrupção no envio de avisos e decidido quais partes vale a pena manter juntas. Esse conjunto de decisões sobre como as partes se relacionam e quanto custa mudá-las é o que vamos chamar de arquitetura de software.

## Para construir junto

Você vai ler C# com métodos assíncronos, consultas SQL e chamadas HTTP. Se for sua primeira API, faça antes os percursos de Circula e Pauta. Com Docker e Compose, um editor e Bash, dá para acompanhar do primeiro arquivo até o último teste. Não é preciso instalar .NET nem o banco na máquina.

Comece sem baixar o projeto pronto. Em cada capítulo você acrescenta um arquivo, testa uma previsão e muda uma condição. A versão completa fica na conferência final. Os dados são inventados e a bancada é local. As rotas de laboratório e o banco não devem ser expostos na internet.

## I · Uma vaga, duas promessas

- 01 · [A hora que ainda está livre](01%20-%20A%20hora%20que%20ainda%20est%C3%A1%20livre.md)
- 02 · [Dois nomes no quadro](02%20-%20Dois%20nomes%20no%20quadro.md)
- 03 · [Dezesseis atendentes](03%20-%20Dezesseis%20atendentes.md)

## II · Onde a regra mora

- 04 · [Uma segunda porta de entrada](04%20-%20Uma%20segunda%20porta%20de%20entrada.md)
- 05 · [O substituto que aceita demais](05%20-%20O%20substituto%20que%20aceita%20demais.md)
- 06 · [O recibo se perdeu na estrada](06%20-%20O%20recibo%20se%20perdeu%20na%20estrada.md)

## III · A operação do cais

- 07 · [A última fração de minuto](07%20-%20A%20%C3%BAltima%20fra%C3%A7%C3%A3o%20de%20minuto.md)
- 08 · [Um salto impossível](08%20-%20Um%20salto%20imposs%C3%ADvel.md)
- 09 · [O segundo clique da portaria](09%20-%20O%20segundo%20clique%20da%20portaria.md)
- 10 · [A vaga presa pelo guindaste](10%20-%20A%20vaga%20presa%20pelo%20guindaste.md)
- 11 · [O que aconteceu entre a entrada e a saída](11%20-%20O%20que%20aconteceu%20entre%20a%20entrada%20e%20a%20sa%C3%ADda.md)
- 12 · [O nome na prancheta](12%20-%20O%20nome%20na%20prancheta.md)
- 13 · [Quantos caminhões estão lá dentro](13%20-%20Quantos%20caminh%C3%B5es%20est%C3%A3o%20l%C3%A1%20dentro.md)

## IV · O caixa e seus vizinhos

- 14 · [O minuto de doze reais e cinquenta](14%20-%20O%20minuto%20de%20doze%20reais%20e%20cinquenta.md)
- 15 · [A conta que só nasce depois da saída](15%20-%20A%20conta%20que%20s%C3%B3%20nasce%20depois%20da%20sa%C3%ADda.md)
- 16 · [A balança fala em segundos](16%20-%20A%20balan%C3%A7a%20fala%20em%20segundos.md)
- 17 · [Quem deve saber da saída](17%20-%20Quem%20deve%20saber%20da%20sa%C3%ADda.md)

## V · A entrega atravessa uma interrupção

- 18 · [O aviso que aguarda o próximo turno](18%20-%20O%20aviso%20que%20aguarda%20o%20pr%C3%B3ximo%20turno.md)
- 19 · [Uma língua comum para dois programas](19%20-%20Uma%20l%C3%ADngua%20comum%20para%20dois%20programas.md)
- 20 · [Receber outra vez sem dobrar o efeito](20%20-%20Receber%20outra%20vez%20sem%20dobrar%20o%20efeito.md)
- 21 · [A confirmação que nunca voltou](21%20-%20A%20confirma%C3%A7%C3%A3o%20que%20nunca%20voltou.md)
- 22 · [Duas mãos na mesma fila](22%20-%20Duas%20m%C3%A3os%20na%20mesma%20fila.md)
- 23 · [A ficha que ninguém consegue ler](23%20-%20A%20ficha%20que%20ningu%C3%A9m%20consegue%20ler.md)

## VI · Quanto custa sair do processo

- 24 · [O preço atravessa uma fronteira](24%20-%20O%20pre%C3%A7o%20atravessa%20uma%20fronteira.md)
- 25 · [Um intervalo antes de bater outra vez](25%20-%20Um%20intervalo%20antes%20de%20bater%20outra%20vez.md)
- 26 · [O preço volta para dentro](26%20-%20O%20pre%C3%A7o%20volta%20para%20dentro.md)

## VII · Quem pode decidir

- 27 · [Cancelar sem apagar a história](27%20-%20Cancelar%20sem%20apagar%20a%20hist%C3%B3ria.md)
- 28 · [Quem segura o crachá](28%20-%20Quem%20segura%20o%20crach%C3%A1.md)
- 29 · [Fechar as entradas antigas](29%20-%20Fechar%20as%20entradas%20antigas.md)
- 30 · [O banco entrou na regra de preço](30%20-%20O%20banco%20entrou%20na%20regra%20de%20pre%C3%A7o.md)

## VIII · O plantão da madrugada

- 31 · [Costurar duas pontas de uma investigação](31%20-%20Costurar%20duas%20pontas%20de%20uma%20investiga%C3%A7%C3%A3o.md)
- 32 · [O painel que parece rápido](32%20-%20O%20painel%20que%20parece%20r%C3%A1pido.md)
- 33 · [Uma coluna atravessa duas versões](33%20-%20Uma%20coluna%20atravessa%20duas%20vers%C3%B5es.md)
- 34 · [O quadro desapareceu](34%20-%20O%20quadro%20desapareceu.md)
- 35 · [O turno das onze](35%20-%20O%20turno%20das%20onze.md)

## Material de apoio

- [Conferência e retomada](Montagem%20A%20-%20Confer%C3%AAncia%20e%20retomada.md)
