# CQRS e Event Sourcing com C# e PostgreSQL

- **Autora:** Tucanuvem
- **Edição:** 1ª edição, 17 de dezembro de 2026
- **Idioma:** Português do Brasil

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

Lia vende ingressos para a última sessão de um curta. No primeiro guichê, uma cliente reserva a poltrona 3. A impressora para antes de entregar o recibo. No segundo guichê, outra pessoa aponta para a mesma cadeira. A quem Lia deve entregá-la?

No projeto **Ingressos**, cada guichê vai pedir autorização para vender. O mapa na entrada pode demorar a mostrar uma venda. Vamos descobrir quem pode dar a resposta final e como refazer o mapa a partir do que já aconteceu. Vamos escrever o programa da bilheteria em C# com ASP.NET Core e guardar a história de cada sessão no PostgreSQL.

## Como estudar

Comece em uma pasta vazia com editor de texto, Bash e Docker com Compose para contêineres Linux. Reserve acesso à internet para baixar imagens e pacotes. O SDK, os clientes HTTP, o PostgreSQL e as ferramentas de conferência rodam nos contêineres. É útil conhecer `async`, injeção de dependências, testes em C# e SQL básico.

- **Arquivo** indica um arquivo novo. Crie as subpastas pelo editor. **Em …, substitua** indica o trecho exato que sai e **Por** mostra o que entra. Aplique os pares de cima para baixo.
- **Máquina** indica o Bash na raiz do projeto. **dev** indica o terminal dentro da bancada. A e B são terminais simultâneos. Os comandos aparecem por extenso antes dos atalhos. Para explorar a CLI, use `./m dotnet`.
- Execute os testes ao fim de cada etapa. Experimente a falha sugerida, observe a mensagem, restaure o trecho e volte à suíte completa. Os totais são cumulativos.
- Ao concluir uma etapa, guarde em outra pasta o código, os testes, os comandos e os scripts SQL daquela aula. Mantenha o `.env` original apenas na bancada que o gerou. Para refazer uma venda ali, escolha uma sessão nova. Trocar arquivos de código por si só preserva as vendas no volume do PostgreSQL.
- Para revisitar uma aula, abra a cópia em pasta separada, sem copiar o `.env` ou os volumes. As aulas 1 a 4 montam a pasta inteira em `dev`. A partir da aula 5, a bancada guarda dados de acesso ao banco. Se quiser voltar à aula 4, por exemplo, escolha um nome de projeto e uma porta livres e use `export COMPOSE_PROJECT_NAME=ingressos-revisao04 INGRESSOS_PORT=5604` em cada terminal novo. Na cópia, execute `./m up`, `./m test` e, ao terminar, `./m down`. Feche esses terminais. Retome o estudo principal na pasta e nos terminais originais.
- A sala tem quatro lugares e cada sessão nasce vazia. Use dados fictícios. O projeto estuda consistência e recuperação. Pagamento, autenticação, autorização de clientes e operação contínua de um trabalhador de projeção ficam fora do exercício. Mantenha a bancada local.

## Parte I · A promessa da bilheteria

- [1. Dois guichês e uma poltrona](01%20-%20Dois%20guich%C3%AAs%20e%20uma%20poltrona.md) · Suba a API e aprenda os comandos Docker antes de criar atalhos. **4 testes.**
- [2. O lugar 2 continua livre](02%20-%20O%20lugar%202%20continua%20livre.md) · Separe comando e consulta usando o mesmo armazenamento. **7 testes.**
- [3. A reserva que voltou do passado](03%20-%20A%20reserva%20que%20voltou%20do%20passado.md) · Recomponha a sessão e proteja a reserva contra um cancelamento antigo. **12 testes.**

## Parte II · O histórico compartilhado

- [4. O arquivo com a palavra assento](04%20-%20O%20arquivo%20com%20a%20palavra%20assento.md) · Leia dois formatos de evento e detecte registros incompatíveis. **18 testes.**
- [5. Depois que o guichê fecha](05%20-%20Depois%20que%20o%20guich%C3%AA%20fecha.md) · Persista os fatos e limite permissões no PostgreSQL. **22 testes.**
- [6. A única posição que sobrou](06%20-%20A%20%C3%BAnica%20posi%C3%A7%C3%A3o%20que%20sobrou.md) · Dispute uma posição do fluxo entre escritores concorrentes. **26 testes.**
- [7. O recibo que não chegou](07%20-%20O%20recibo%20que%20n%C3%A3o%20chegou.md) · Recupere o resultado de um pedido após perder a resposta. **30 testes.**

## Parte III · A tela da entrada

- [8. O mapa que mente por alguns segundos](08%20-%20O%20mapa%20que%20mente%20por%20alguns%20segundos.md) · Prepare uma projeção que pode ficar atrás da venda. **32 testes.**
- [9. Retomar da linha certa](09%20-%20Retomar%20da%20linha%20certa.md) · Retome o processamento em transação e investigue lacunas. **35 testes.**
- [10. O que mostrar a quem acabou de comprar](10%20-%20O%20que%20mostrar%20a%20quem%20acabou%20de%20comprar.md) · Use o recibo para definir o quanto a leitura precisa estar atualizada. **38 testes.**

## Parte IV · Investigação e recuperação

- [11. Quatro cadeiras livres e duas vendas](11%20-%20Quatro%20cadeiras%20livres%20e%20duas%20vendas.md) · Consulte uma versão histórica e encontre o pico de ocupação. **42 testes.**
- [12. A versão bate e o mapa está errado](12%20-%20A%20vers%C3%A3o%20bate%20e%20o%20mapa%20est%C3%A1%20errado.md) · Corrija uma projeção danificada e teste a reversão de uma falha. **47 testes.**
- [13. A estreia em três servidores](13%20-%20A%20estreia%20em%20tr%C3%AAs%20servidores.md) · Dispute uma cadeira e restaure o histórico em outro banco. **52 testes.**
