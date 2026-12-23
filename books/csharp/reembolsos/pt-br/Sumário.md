# Clean Architecture em ASP.NET Core

- **Autora:** Tucanuvem
- **Edição:** 1ª edição, 17 de dezembro de 2026
- **Idioma:** Português do Brasil

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

Neste livro, vamos construir o **Reembolsos**, um sistema que ajuda uma empresa a calcular quanto deve devolver a cada funcionário pelas despesas de trabalho.

Lia trabalha em uma das lojas da empresa. Certa manhã, ela precisou chegar mais cedo e pagou R$ 42,80 do próprio bolso por uma corrida de táxi. Como a empresa já havia aprovado essa despesa, Lia pediu o reembolso pelo celular.

No fim do dia, a loja enviou à equipe financeira a lista de despesas dos funcionários. A corrida de Lia também estava na lista. Se o sistema contar o pedido feito pelo celular e a despesa da lista como duas corridas, vai indicar que Lia tem R$ 85,60 a receber. A empresa deve a ela apenas R$ 42,80.

Vamos começar com um caso mais simples. Se Lia tocar duas vezes no botão “Pedir reembolso”, o sistema deve registrar a corrida uma única vez. Depois, quando acrescentarmos a opção de receber a lista da loja, você vai aprender a organizar o código para aproveitar essa mesma regra.

## Como estudar

Comece em uma pasta vazia. Você vai precisar de um editor, Bash e Docker com Compose para containers Linux. Preveja acesso à internet na primeira partida, na inclusão do pacote SQLite no capítulo 7 e na construção da imagem de entrega no capítulo 13. O Docker pode reutilizar o que já estiver disponível na máquina. SDK, SQLite, testes e clientes HTTP rodam nos containers. É útil já saber escrever classes e testes em C# e reconhecer as partes de uma requisição HTTP.

- **Arquivo** indica um arquivo novo. Crie as subpastas pelo editor. **Em …, substitua** indica o trecho exato que sai e **Por** mostra o que entra. Faça as substituições em sequência.
- **Máquina** indica o Bash na raiz do projeto. **dev** indica o terminal dentro do container. A e B distinguem sessões simultâneas. Ensinamos cada comando completo antes de automatizá-lo em `./m`. O atalho `./m dotnet` mantém a CLI livre.
- Os capítulos se acumulam. Antes de conferir uma resposta, anote sua previsão e execute o exemplo. Restaure cada experiência antes de avançar. O número indicado em cada capítulo é o total de casos até aquele ponto.
- Quando os testes passarem, guarde uma cópia dos arquivos de código e configuração da aula em outra pasta, sem o `.env` nem os dados da bancada. Se perder uma etapa, os dois pacotes a seguir ajudam a encurtar a retomada.

O sistema trabalha com despesas fictícias previamente aprovadas. Neste livro, “reembolsar” significa registrar o lançamento interno. Não há transferência bancária. A identidade dos participantes é simulada. Use apenas dados fictícios em ambiente local.

## Se precisar retomar

Pode comparar o seu trabalho com o [fim do capítulo 6](arquivos/reembolsos-06.tar.gz) ou o [fim do 10](arquivos/reembolsos-10.tar.gz). Cada pacote contém o código até aquela aula. No fim do capítulo 6, cada processo ainda guarda os pedidos em memória. Ao sair dele, a lista se perde. No pacote do capítulo 10, a aplicação já usa o arquivo do banco no volume da bancada. Nesse caso, retomar o mesmo volume também retoma os pedidos. Para abrir uma bancada independente, pare a anterior com `./m down` e escolha um nome de projeto novo.

Salve apenas o pacote escolhido em uma pasta vazia. Abra o Bash nessa pasta. Para o capítulo 6, use os comandos abaixo. Para o 10, mude `06` para `10` nas duas primeiras linhas. A primeira usa a imagem do SDK para descompactar como seu usuário. A segunda separa os volumes pelo nome do projeto. Se já tiver usado esse nome e quiser uma base vazia, acrescente um sufixo novo, como `-turno2`. Mantenha o nome escolhido nos terminais que participam do mesmo ensaio.

```bash
docker run --rm --network none --user "$(id -u):$(id -g)" -v "$PWD:/work" -w /work mcr.microsoft.com/dotnet/sdk:10.0.405 tar -xzf reembolsos-06.tar.gz
export COMPOSE_PROJECT_NAME=reembolsos-retomada-06
./m up
./m test
```

Confira 37 casos no primeiro pacote e 51 no segundo. Comece pelo capítulo seguinte. No fim do 6, um segundo processo ainda esquece os pagamentos. No fim do 10, ele consegue ler o que o anterior gravou.

## Parte I · O botão e a regra

- [1. Dois pedidos para a mesma corrida](01%20-%20Dois%20pedidos%20para%20a%20mesma%20corrida.md) · Comece com um endpoint e reproduza o clique repetido. **4 testes.**
- [2. Onde mora a decisão](02%20-%20Onde%20mora%20a%20decis%C3%A3o.md) · Retire a decisão de negócio da rota e teste-a sem servidor. **11 testes.**
- [3. A seta que volta](03%20-%20A%20seta%20que%20volta.md) · Compare o caminho das chamadas com as referências entre projetos. **15 testes.**

## Parte II · Uma segunda entrada

- [4. Lia consegue pedir a despesa de Rui](04%20-%20Lia%20consegue%20pedir%20a%20despesa%20de%20Rui.md) · Decida quem pode pedir o reembolso e onde conferir a permissão. **20 testes.**
- [5. Uma linha tenta mudar o preço](05%20-%20Uma%20linha%20tenta%20mudar%20o%20pre%C3%A7o.md) · Leia um arquivo linha a linha sem copiar a regra. **31 testes.**
- [6. O arquivo das seis](06%20-%20O%20arquivo%20das%20seis.md) · Dê ao importador um programa próprio e investigue dois sucessos indevidos. **37 testes.**

## Parte III · Uma única gravação

- [7. Uma chave compartilhada](07%20-%20Uma%20chave%20compartilhada.md) · Ligue os dois processos ao mesmo SQLite e inverta a ordem de chegada. **40 testes.**
- [8. Quem carimbou a ficha](08%20-%20Quem%20carimbou%20a%20ficha.md) · Faça a auditoria e o pagamento sobreviverem juntos. **43 testes.**
- [9. O lote parou na segunda linha](09%20-%20O%20lote%20parou%20na%20segunda%20linha.md) · Provoque uma falha técnica e descubra até onde o lote avançou. **48 testes.**

## Parte IV · Quanto custa mudar

- [10. Quanto Lia tem a receber](10%20-%20Quanto%20Lia%20tem%20a%20receber.md) · Compare uma leitura direta com uma escrita protegida. **51 testes.**
- [11. A segunda via](11%20-%20A%20segunda%20via.md) · Separe a emissão do comprovante da autorização de acesso. **57 testes.**
- [12. Quanto custa mudar um recibo](12%20-%20Quanto%20custa%20mudar%20um%20recibo.md) · Troque o formato, meça o impacto e viole uma fronteira de propósito. **67 testes.**
- [13. O fechamento do turno](13%20-%20O%20fechamento%20do%20turno.md) · Execute os dois programas publicados numa rede isolada. **70 testes.**
