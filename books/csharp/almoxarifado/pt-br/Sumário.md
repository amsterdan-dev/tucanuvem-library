# EF Core e PostgreSQL

- **Autora:** Tucanuvem
- **Edição:** 1ª edição, 17 de dezembro de 2026
- **Idioma:** Português do Brasil

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

O **Almoxarifado** é o sistema que vamos construir para uma oficina. Quando uma pessoa leva uma peça, o atendente precisa dar baixa no estoque e guardar um comprovante da retirada.

Resta um único anel de vedação. Lia e Mauro trabalham em balcões diferentes e consultam a ficha ao mesmo tempo. Os dois veem uma unidade, os dois confirmam a entrega e os dois anotam zero. Ao fechar a oficina, o saldo parece correto. O que os dois comprovantes revelam?

Vamos reproduzir o erro, conferir qual atendente pode entregar a peça e identificar o comprovante que precisa ficar guardado. Ao ligar o código em C# ao PostgreSQL com o EF Core, você vai aprender a observar quais instruções chegam ao banco e quanto trabalho elas exigem.

## Como estudar

Separe um editor de texto, um terminal com Bash e Docker com Compose para containers Linux. Comece em uma pasta vazia. O SDK, o EF Core, o banco, o cliente SQL e os testes rodam em containers. Se já conhece C#, `async` e rotas do ASP.NET Core, pode começar aqui. O Pauta aprofunda o contrato HTTP que vamos usar.

**Arquivo** indica o conteúdo completo. Em **substitua**, localize apenas o trecho mostrado e troque-o pelo bloco **Por**. Os caminhos partem da raiz do projeto. Na **Máquina** você controla o Docker. Em **dev B** você já entrou no container. Quando A estiver rodando a API, use B para conversar com ela. Pare A com Ctrl+C antes de alterar os fontes e preserve os arquivos e o volume do banco entre capítulos.

## Parte 1 · A última peça

1. [Uma peça para dois balcões](01%20-%20Uma%20pe%C3%A7a%20para%20dois%20balc%C3%B5es.md). Descubra a qual banco a API realmente se conectou.
2. [A primeira migration e o código repetido](02%20-%20A%20primeira%20migration%20e%20o%20c%C3%B3digo%20repetido.md). Modele a peça, inspecione o SQL e tente violar uma regra fora da API.
3. [Duas saídas para a última peça](03%20-%20Duas%20sa%C3%ADdas%20para%20a%20%C3%BAltima%20pe%C3%A7a.md). Evolua uma base com dados e reproduza duas confirmações indevidas.
4. [A versão que o banco viu](04%20-%20A%20vers%C3%A3o%20que%20o%20banco%20viu.md). Reconheça um conflito e descubra se o histórico foi revertido.
5. [Debitar e registrar na mesma transação](05%20-%20Debitar%20e%20registrar%20na%20mesma%20transa%C3%A7%C3%A3o.md). Compare a versão original com uma condição sobre o saldo atual.

## Parte 2 · O custo da consulta

6. [O preço de cem linhas](06%20-%20O%20pre%C3%A7o%20de%20cem%20linhas.md). Compare o mesmo relatório com um e cem itens e provoque uma regressão.
7. [Uma prova em banco vazio](07%20-%20Uma%20prova%20em%20banco%20vazio.md). Recrie o banco, empacote a API e ponha as duas estratégias à prova em uma rede isolada.
8. [O trabalho escondido em um comando](08%20-%20O%20trabalho%20escondido%20em%20um%20comando.md). Leia um plano de execução e conte quantas linhas o banco examinou para responder a uma consulta.
9. [O extrato que cabe em uma página](09%20-%20O%20extrato%20que%20cabe%20em%20uma%20p%C3%A1gina.md). Navegue pelo histórico usando a última linha entregue e justifique a ordem das colunas de um índice.
10. [Quando o filtro traz uma linha a mais](10%20-%20Quando%20o%20filtro%20traz%20uma%20linha%20a%20mais.md). Reproduza uma coleção filtrada que muda de tamanho conforme o que o contexto já conhece.

## Parte 3 · A resposta que não chegou

11. [O saldo mudou entre duas leituras](11%20-%20O%20saldo%20mudou%20entre%20duas%20leituras.md). Intercale dois balcões, provoque uma falha de serialização e descubra qual decisão precisa ser refeita.
12. [O pedido que perdeu a resposta](12%20-%20O%20pedido%20que%20perdeu%20a%20resposta.md). Entregue o mesmo comprovante a três pedidos da mesma operação e guarde uma cópia executável da API.

## Parte 4 · O estoque continua aberto

13. [Uma prateleira para cada peça](13%20-%20Uma%20prateleira%20para%20cada%20pe%C3%A7a.md). Acrescente a localização da peça sem exigir que o programa anterior conheça o novo campo.
14. [Dois programas no mesmo estoque](14%20-%20Dois%20programas%20no%20mesmo%20estoque.md). Converta os dados em lotes e faça duas versões da API atenderem à mesma peça.
15. [Quando o campo passa a ser obrigatório](15%20-%20Quando%20o%20campo%20passa%20a%20ser%20obrigat%C3%B3rio.md). Feche o intervalo entre a última conferência e a mudança que proíbe nulos.
16. [O dia em que precisaremos da cópia](16%20-%20O%20dia%20em%20que%20precisaremos%20da%20c%C3%B3pia.md). Restaure o banco em outro destino, compare os registros e prove que é possível voltar a escrever.

## O que guardar para a revisão

Traga o SQL da disputa, o saldo junto com os comprovantes, dois planos da mesma consulta e o resultado de um pedido repetido. Preserve a saída do programa do capítulo 12 até concluir o ensaio com duas versões. No encerramento, use essas evidências para decidir o que fazer se o balcão perder uma resposta durante uma troca de versão.

Ao parar, use `./m down` e guarde o arquivo `.env` da bancada com os volumes. Na volta, use `./m up`. O laboratório usa dados fictícios. Os ensaios em bancos descartáveis criam recursos separados e fazem a própria limpeza.
