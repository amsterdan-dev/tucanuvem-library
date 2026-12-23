# Balcão · carrinho, estoque e pedidos

## O que cada pessoa recebeu

Dois estudantes abriram pastas vazias. Construíram a solução dos oito capítulos iniciais, a vitrine e os exercícios. Só receberam as imagens licenciadas e os anexos incrementais necessários à sequência. Mantivemos os pacotes de retomada e a aplicação de referência separados. As duas tentativas geraram 165 arquivos cada. Na comparação com os 152 arquivos do montador, 148 coincidiram byte a byte. Duas sondas temporárias de compilação não fazem parte da entrega do estudante. As outras duas diferenças ficam nas regras de exclusão e nos casos adicionais de teste de produto. Os quinze extras incluem as cinco migrações geradas no momento certo, os arquivos do EF, o contrato e o cliente.

A primeira passagem demonstrou que o exercício de integração apagava o nome Compose de quem veio de uma retomada. A nova versão restringe o nome à execução do ensaio. Com um substituto local do comando em Docker, conferimos a preservação do nome, a limpeza nas duas saídas e a propagação do erro. O segundo estudante observou a disponibilidade da API em 200, 503 e novamente 200 enquanto o banco parava e voltava. Na continuação, o livro deixa uma caneca no carrinho antes da mudança de esquema. O estudante tem uma evidência para procurar depois.

## Três resultados que mereciam outra prova

- Uma falha na reposição de um pedido não deve deixar todos os seguintes presos. O teste restringe apenas o primeiro retorno. Exige o segundo cancelado e o primeiro ainda pendente. Quando a causa desaparece, repetir o processo não pode duplicar as unidades.
- Um envio antigo falhou depois que outro operador já tinha confirmado a entrega do e-mail. Conferimos o registro de perda da autorização e a ausência de uma nova tentativa indevida.
- A primeira escrita de dois botões podia criar dois carrinhos de visita. O teste da referência segura a primeira requisição e confirma ambas as linhas depois de recarregar. O capítulo 9 descreve essa extensão e identifica o botão único da vitrine que o leitor tem naquele momento.

Na homologação simulada, separamos o diagnóstico da origem (403) e da proteção da escrita (400). Com a mesma requisição em uma bancada privada, a primeira passagem reproduziu os dois resultados. A busca no HTML da instalação limpa recusou um documento contendo só o título.

## Conferência em Docker

As 25 etapas cumulativas passaram, com 29 testes na solução das aulas, o cliente e a vitrine. As retomadas de 8, 14 e 20 conferiram com 68, 112 e 145 arquivos. A aplicação separada passou nos 25 testes e nos sete cenários Chromium, incluindo compra, recuperação depois da perda da resposta e confirmação após alteração do carrinho.

O k6 confirmou vinte pedidos. Cada comprador precisa encontrar quatro identificadores diferentes e os respectivos cancelamentos no histórico. A primeira execução, concorrente com outras compilações, aprovou as 187 verificações e saiu com 99 por ultrapassar o limite de duração. Com menos trabalho concorrente o p95 passou de 1,42 segundo para 376,23 ms e o processo terminou em zero. Mantivemos o limite de 1.000 ms e as duas evidências. São amostras locais. Não executamos um deploy externo de homologação da loja.

A conferência do inventário incluiu o pacote revisado. Os 32 testes do leitor passaram. O Chromium percorreu 26 páginas e 25 recursos. Em cada tema, claro a 360 px e escuro a 1280 px, foram 217 blocos, 169 links e 26 cópias pelo teclado.

**Entrega confirmada.** [Acervo 4110e13](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50586767715) · [Leitura pública](https://tucanuvem.up.railway.app/livros/do-catalogo-ao-checkout-com-asp-net-core-1-edicao-2026-12-15/pt-br/sumario). 26 páginas 25 recursos e 2 rotas 404 confirmados. Catálogo `20dc2507d4da16e412be600f769f4d87e0d4975c7763dbcc96f5970bf1b85eac`. 19 objetos enviados, 11 páginas indexadas, 31 edições reutilizadas.
