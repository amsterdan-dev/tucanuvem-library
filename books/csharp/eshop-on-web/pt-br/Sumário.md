# Carrinho, estoque e pedidos com ASP.NET Core

- **Edição** · 1ª edição, 15 de dezembro de 2026
- **Autora:** Tucanuvem
- **Idioma** · Português do Brasil
- **Projeto da coleção** · Balcão (estudo de eShopOnWeb)

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).
>
> O estudo parte de eShopOnWeb, da .NET Foundation e colaboradores. Cada pacote inclui `AVISO-MIT.txt`. Preserve esse arquivo ao compartilhar material derivado. A licença do projeto de referência está no fim deste sumário.

Neste livro, vamos construir o **Balcão**, uma loja pela internet. Nela, os clientes vão poder escolher produtos, fazer pedidos e acompanhar as compras.

Ana encontrou uma caneca de que gostou e a colocou no carrinho. Enquanto ela escolhia uma camiseta, Bruno colocou a mesma caneca no carrinho dele. Só restava uma na loja.

A loja poderia guardar a caneca para Ana assim que ela a colocasse no carrinho. Mas e se Ana fechasse a página sem fazer o pedido? Por quanto tempo Bruno teria de esperar?

No Balcão, vamos deixar os dois montar seus carrinhos. Quando aceitar o primeiro pedido, a loja vai reservar a caneca para quem fez esse pedido e avisar a outra pessoa que o produto acabou. Você vai aprender a fazer a loja cumprir essa promessa mesmo que Ana e Bruno cliquem no botão de confirmar ao mesmo tempo.

## Antes de abrir o editor

Se você já escreveu um método em C#, usou uma lista e leu uma consulta SQL simples, pode começar. No [Circula](../../circula/pt-br/Sum%C3%A1rio.md), o que passava de mão em mão era um exemplar identificado. Aqui vamos vender canecas iguais por quantidade. Para acompanhar esta história, basta saber que uma unidade reservada sai do saldo disponível.

No primeiro capítulo você vai fazer o programa responder a uma pergunta bem pequena. Ele está no ar? Só depois vamos buscar produtos, criar um carrinho e aceitar pedidos. O pagamento é uma simulação. Nenhuma etapa movimenta dinheiro ou pede um cartão.

O Balcão é um estudo do [eShopOnWeb da Microsoft](https://github.com/MicrosoftLearning/eShopOnWeb), sob licença MIT. Os arquivos para estudar estão nestas páginas e nos anexos. Você pode começar numa pasta vazia.

## Como acompanhar o projeto

Use seu editor, um navegador, Bash com as ferramentas básicas do sistema, Docker com Compose e acesso à internet. O capítulo 1 explica a rede usada nos exemplos. O SDK do .NET, o banco, o Node e os comandos para consultar a loja e abrir anexos rodam em containers. Primeiro você vê o comando completo. Em seguida guarda a parte repetitiva num arquivo chamado `m`. Abrir outro terminal passa a ser uma questão de voltar à pasta da loja.

Até o capítulo 8 você monta os arquivos aos poucos. Do 9 em diante, o anexo de cada aula contém **só as mudanças** sobre a anterior. Liste o conteúdo antes de aplicar e guarde sua versão se quiser compará-la. Ao parar com `docker compose down`, mantenha o `.env`, os arquivos de mudança do banco e o volume de dados juntos. O capítulo 24 usa outro banco, próprio para ensaiar uma implantação.

Se já estudou parte do livro e precisa começar em outra pasta, há três pontos de retomada depois da lista de capítulos.

## Sumário

### Parte I · Uma loja que já responde

1. [Do Circula à primeira resposta da loja](01%20-%20Do%20Circula%20a%20primeira%20resposta.md)
2. [Do código ao container](02%20-%20Do%20codigo%20ao%20container.md)
3. [Catálogo em memória e a primeira regra de estoque](03%20-%20Catalogo%20em%20memoria.md)
4. [Catálogo no PostgreSQL com EF Core](04%20-%20Catalogo%20no%20PostgreSQL.md)
5. [Busca, filtros e paginação no catálogo](05%20-%20Busca%20filtros%20e%20paginacao.md)

### Parte II · Do contrato à vitrine

6. [OpenAPI e o cliente da loja](06%20-%20OpenAPI%20e%20o%20cliente%20da%20loja.md)
7. [O catálogo renderizado no servidor](07%20-%20Catalogo%20renderizado%20no%20servidor.md)
8. [Busca e navegação no catálogo](08%20-%20Busca%20e%20navegacao%20no%20catalogo.md)

### Parte III · Carrinho, identidade e administração

9. [Carrinho anônimo e estado no servidor](09%20-%20Carrinho%20anonimo.md)
10. [Conta e confirmação por e-mail](10%20-%20Conta%20e%20confirmacao%20por%20email.md)
11. [Login, sessão e fusão do carrinho](11%20-%20Login%20e%20fusao%20do%20carrinho.md)
12. [Administração do catálogo com MFA](12%20-%20Administracao%20com%20MFA.md)

### Parte IV · Do carrinho ao pedido

13. [O pedido guarda o preço da compra](13%20-%20Pedido%20e%20preco%20da%20compra.md)
14. [Checkout e reserva atômica](14%20-%20Checkout%20e%20reserva%20atomica.md)
15. [Recupere uma tentativa de checkout](15%20-%20Recuperacao%20da%20tentativa.md)
16. [Pagamento simulado e cancelamento](16%20-%20Pagamento%20e%20cancelamento.md)
17. [Expiração da reserva e devolução do estoque](17%20-%20Expiracao%20da%20reserva.md)

### Parte V · Entrega de mensagens e testes

18. [Grave o pagamento e a outbox juntos](18%20-%20Pagamento%20e%20outbox.md)
19. [Entrega do recibo e recuperação após falha](19%20-%20Entrega%20e%20recuperacao%20do%20email.md)
20. [Teste as fronteiras, o banco e a compra no navegador](20%20-%20Integracao%20e%20E2E.md)
21. [Teste a compatibilidade do contrato OpenAPI](21%20-%20Testes%20de%20contrato%20OpenAPI.md)

### Parte VI · Observe, meça e prepare o deploy

22. [Siga o checkout com traces e métricas no Grafana](22%20-%20Traces%20e%20metricas%20no%20Grafana.md)
23. [Meça o checkout sob concorrência](23%20-%20Teste%20de%20carga%20do%20checkout.md)
24. [Faça um deploy de staging com Docker e HTTPS](24%20-%20Staging%20com%20Docker%20e%20HTTPS.md)
25. [Verifique o staging depois do deploy](25%20-%20Smoke%20test%20e%20operacao%20do%20staging.md)

## Como retomar em outra pasta

Escolha o último capítulo que concluiu. Os três pacotes abaixo trazem o código acumulado, as imagens com licença, os arquivos de versões das dependências, as mudanças de esquema já geradas, o contrato da API e o cliente TypeScript. Você vai recriar as dependências, as imagens Docker e os dados de demonstração. Contas, senhas e pedidos pessoais ficam de fora.

- [Depois do 8](arquivos/balcao-retomada-08.tar.gz) · confira o catálogo antes de construir o carrinho no 9.
- [Depois do 14](arquivos/balcao-retomada-14.tar.gz) · confira a reserva antes de recuperar uma tentativa no 15.
- [Depois do 20](arquivos/balcao-retomada-20.tar.gz) · confira os testes antes de comparar contratos no 21.

Pare a outra loja para liberar as portas. Abra um terminal em uma **pasta nova e vazia**. No exemplo, troque `08` por `14` ou `20` se necessário. Use um nome de projeto Compose que nunca tenha usado para essa pasta. O nome separa os volumes mesmo que o arquivo Compose declare um nome padrão. Anote o nome completo e volte a exportá-lo quando trocar de terminal, por exemplo `export COMPOSE_PROJECT_NAME=balcao-retomada-08`. Retome aqui depois de conhecer os comandos dos capítulos 1 a 7.

```bash
etapa=08
export COMPOSE_PROJECT_NAME="balcao-retomada-$etapa"
pacote="$HOME/Downloads/balcao-retomada-$etapa.tar.gz"
docker run --rm --network none -v "$pacote:/livro:ro" node:24-bookworm-slim tar -tzf /livro
docker run --rm --network none --user "$(id -u):$(id -g)" \
  -v "$pacote:/livro:ro" -v "$PWD:/loja" -w /loja node:24-bookworm-slim tar -xmzf /livro
chmod +x m
./m npm ci
./m up
./m curl -fsS --retry 30 --retry-all-errors --retry-delay 1 http://127.0.0.1:5214/health/ready
```

Abra `http://127.0.0.1:5115/`. Verifique os 12 produtos e procure por `Roslyn`. No 14, execute `bash scripts/test-checkout.sh`. No 20, execute `bash scripts/test-integration.sh`. Avance para a aula seguinte sem repetir as mudanças de esquema anteriores. Se ainda tem a sua pasta e o seu banco, continue com eles. Cada banco guarda os identificadores dos arquivos que já aplicou. Misturar duas sequências geradas em horários diferentes pode fazer o banco tentar criar a mesma tabela duas vezes.

## Licença do projeto de referência

O material de estudo utiliza código e documentação de [eShopOnWeb](https://github.com/MicrosoftLearning/eShopOnWeb). Ao reutilizar o material derivado, mantenha o aviso da licença MIT reproduzido a seguir.

MIT License

Copyright (c) .NET Foundation and Contributors

Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
