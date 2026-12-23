# Redis avançado e sistemas de cache distribuído

- **Autora:** Tucanuvem
- **Edição:** 1ª edição, 19 de dezembro de 2026
- **Idioma:** Português do Brasil

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

Caju e Duna terminam a rodada com 18 pontos cada uma. Lago tem 12. De repente, o telão apaga. Enquanto a equipe tenta ligá-lo de novo, chega uma correção da mesa. A torcida pergunta quem ficou em primeiro.

**Placar** é o programa que vai responder à torcida. A mesa guarda cada resultado oficial. O programa prepara uma lista rápida para quem está acompanhando o torneio. Precisaremos reconstruir essa lista sem pedir que o jogo pare.

## Para acompanhar

O [material de estudo](arquivos/placar.tar.gz) contém as quinze etapas. Use um editor, Bash e Docker com Compose. Você já deve saber escrever rotas simples em C#, aguardar tarefas e consultar tabelas SQL. A classificação e os times foram criados para este exercício.


## I · Da regra ao telão

1. [O segundo lugar que não existe](01%20-%20O%20segundo%20lugar%20que%20n%C3%A3o%20existe.md)
2. [Uma conexão para a equipe inteira](02%20-%20Uma%20conex%C3%A3o%20para%20a%20equipe%20inteira.md)
3. [A lista que já nasce ordenada](03%20-%20A%20lista%20que%20j%C3%A1%20nasce%20ordenada.md)
4. [Oito empates cabem numa página?](04%20-%20Oito%20empates%20cabem%20numa%20p%C3%A1gina.md)

## II · Duas cópias da mesma partida

5. [Um ponto precisa de comprovante](05%20-%20Um%20ponto%20precisa%20de%20comprovante.md)
6. [A leitura que evita o banco](06%20-%20A%20leitura%20que%20evita%20o%20banco.md)
7. [O minuto seguinte ao vencimento](07%20-%20O%20minuto%20seguinte%20ao%20vencimento.md)
8. [A resposta antiga voltou por último](08%20-%20A%20resposta%20antiga%20voltou%20por%20%C3%BAltimo.md)

## III · A disputa entre processos

9. [Um pedido de cada vez](09%20-%20Um%20pedido%20de%20cada%20vez.md)
10. [O aviso que a outra réplica não ouviu](10%20-%20O%20aviso%20que%20a%20outra%20r%C3%A9plica%20n%C3%A3o%20ouviu.md)
11. [Muitas chamadas, uma viagem de rede](11%20-%20Muitas%20chamadas%2C%20uma%20viagem%20de%20rede.md)
12. [Continuar com o painel fora do ar](12%20-%20Continuar%20com%20o%20painel%20fora%20do%20ar.md)

## IV · Recuperação durante o jogo

13. [Construir sem interromper a partida](13%20-%20Construir%20sem%20interromper%20a%20partida.md)
14. [O ponto que chegou durante a reconstrução](14%20-%20O%20ponto%20que%20chegou%20durante%20a%20reconstru%C3%A7%C3%A3o.md)
15. [A final com o painel apagado](15%20-%20A%20final%20com%20o%20painel%20apagado.md)

## Montagem sem o pacote

Com um editor, Bash e Docker, construa a bancada e acrescente um arquivo C# por aula. Se você já escolheu a cópia pronta, consulte esta montagem quando quiser entender como o laboratório reconhece um defeito.

- [A · Dois atletas no mesmo segundo](Montagem%20A%20-%20Dois%20atletas%20no%20mesmo%20segundo.md)
