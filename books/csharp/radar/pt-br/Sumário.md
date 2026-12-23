# Processadores, concorrência e paralelismo com C#

- **Autora:** Tucanuvem
- **Edição:** 1ª edição, 18 de dezembro de 2026
- **Idioma:** Português do Brasil

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

Lia precisa do preço de três livrarias. Davi tenta descobrir quais combinações de livros cabem no dinheiro de uma escola. Os dois esperam a manhã inteira. Vale a pena comprar um computador mais rápido para os dois?

Com o projeto **Radar**, você vai medir quanto tempo o computador passa fazendo contas e quanto passa à espera das lojas. Depois vai deixar vários pedidos em andamento, dividir um cálculo e verificar se a escola continuou recebendo o mesmo resultado. Vamos escrever a ferramenta em C# e simular as lojas no próprio computador.

## Antes de começar

Tenha um editor, Bash e Docker com Compose para contêineres Linux. A primeira execução precisa de internet para baixar a imagem. Conhecer métodos, laços, coleções, exceções e tipos de C# ajuda. Você vai investigar como `Task` e `await` funcionam durante o percurso.

- Comece em uma pasta vazia. Crie os diretórios pelo editor. **Arquivo** traz o arquivo inteiro. **Em …, substitua** e **Por** indicam uma troca exata, preservando o restante. Use UTF-8 e finais de linha LF.
- **Máquina A** é o Bash na pasta do projeto. **dev** é o terminal dentro do contêiner. Execute primeiro a forma extensa. Depois monte o atalho em `m`. A CLI continua livre por `./m dotnet` e `./m shell`.
- Faça os defeitos em cópias separadas. Anote previsão, observação, hipótese descartada e limite da conclusão. Restaure a versão funcional e repita antes de avançar. Use sempre a mesma carga ao comparar tempos.
- Guarde em outra pasta os arquivos da última aula aprovada e anote a cota de CPU que o programa encontrou. Ao retomar, repita a prova de correção antes de medir. A mesma versão pode levar tempos diferentes em contêineres com cotas distintas.

## Parte I · Descobrir onde o tempo passa

- [1. O computador que o programa enxerga](01%20-%20O%20computador%20que%20o%20programa%20enxerga.md) · Leia a cota de CPU no contêiner e confronte a previsão com o que o .NET vê.
- [2. O segundo que custou pouco](02%20-%20O%20segundo%20que%20custou%20pouco.md) · Separe tempo de parede e de CPU com um cálculo de pacotes que cabe conferir à mão.
- [3. Três lojas em fila](03%20-%20Tr%C3%AAs%20lojas%20em%20fila.md) · Meça três consultas HTTP em sequência e inclua o frete na decisão.
- [4. O que acontece no await?](04%20-%20O%20que%20acontece%20no%20await.md) · Controle a conclusão de uma tarefa e descubra quando uma chamada devolve o controle.
- [5. Uma prova de concorrência](05%20-%20Uma%20prova%20de%20concorr%C3%AAncia.md) · Exija três pedidos em andamento juntos e mostre por que a versão em fila falha.
- [6. Dividir o cálculo sem perder um pacote](06%20-%20Dividir%20o%20c%C3%A1lculo%20sem%20perder%20um%20pacote.md) · Particione o cálculo, verifique o resultado e escolha um grau de paralelismo com base nas medições.

## Parte II · Preservar as garantias sob concorrência

- [7. Quando duas lojas falham](07%20-%20Quando%20duas%20lojas%20falham.md) · Guarde os resultados e os dois erros de uma cotação com falhas.
- [8. Quem ainda trabalha depois da desistência?](08%20-%20Quem%20ainda%20trabalha%20depois%20da%20desist%C3%AAncia.md) · Cancele uma consulta HTTP e confirme se a origem deixou de trabalhar.
- [9. Só duas consultas por vez](09%20-%20S%C3%B3%20duas%20consultas%20por%20vez.md) · Limite o número de acessos a um fornecedor e recupere uma permissão perdida.
- [10. Uma vaga e duas confirmações](10%20-%20Uma%20vaga%20e%20duas%20confirma%C3%A7%C3%B5es.md) · Reproduza uma atualização perdida e proteja a decisão de reserva.
- [11. O impasse das duas caixas](11%20-%20O%20impasse%20das%20duas%20caixas.md) · Construa um ciclo de espera e quebre-o com uma ordem comum de aquisição.

## Parte III · Controlar a carga do painel

- [12. Quando a fila fica sem trabalhadores](12%20-%20Quando%20a%20fila%20fica%20sem%20trabalhadores.md) · Diferencie bloqueio no ThreadPool de CPU ocupada com uma fila observável.
- [13. Uma fila que aprende a esperar](13%20-%20Uma%20fila%20que%20aprende%20a%20esperar.md) · Use um canal limitado, acompanhe o produtor e prove a drenagem.
- [14. Dois limites para o mesmo painel](14%20-%20Dois%20limites%20para%20o%20mesmo%20painel.md) · Separe a espera pelas livrarias da capacidade de cálculo em uma API.
- [15. O plantão da feira](15%20-%20O%20plant%C3%A3o%20da%20feira.md) · Compare duas políticas de admissão e defenda a decisão sob carga.
