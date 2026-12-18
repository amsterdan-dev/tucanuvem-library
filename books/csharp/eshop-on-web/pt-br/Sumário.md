# Carrinho, estoque e pedidos com ASP.NET Core

- **Edição** · 1ª edição, 15 de dezembro de 2026
- **Idioma** · Português do Brasil
- **Projeto da coleção** · Balcão (estudo de eShopOnWeb)

Vamos construir uma loja do zero e usar cada etapa para aprender a tomar decisões em outros backends. A história parte do [Circula](../../circula/pt-br/Sum%C3%A1rio.md). Lá, duas pessoas tentavam retirar o mesmo exemplar. Aqui, dois compradores querem a última unidade de um produto. Nos dois casos, precisamos declarar a regra, identificar quem a garante e descobrir como verificar o resultado quando as operações concorrem.

A loja começa com uma resposta HTTP. Ganha catálogo, banco de dados, uma interface no navegador, contas e carrinho. Mais adiante, vai pedir que o comprador reconfirme um resumo alterado, reservar estoque, recuperar uma compra quando uma resposta se perde e enviar recibos mesmo quando o servidor de e-mail fica indisponível. O projeto de referência usa C#, ASP.NET Core, PostgreSQL e TanStack Start com SolidJS. Ele deriva do [eShopOnWeb da Microsoft](https://github.com/MicrosoftLearning/eShopOnWeb), distribuído sob licença MIT.

Cada capítulo começa com um mapa. Você escreve os arquivos, observa o que o programa faz e testa as mudanças. As explicações acompanham as decisões para que você consiga reaplicar os conceitos quando mudar o domínio, o banco ou a forma de apresentar a aplicação.

## Como acompanhar o projeto

Comece pelo capítulo 1 em uma pasta vazia e continue nela. Os capítulos 1 a 8 indicam quais arquivos criar ou substituir. A partir do capítulo 9, cada anexo contém as mudanças daquela etapa. Extraia um anexo por vez na raiz da sua loja, execute as migrations que o capítulo pedir e teste antes de avançar. A opção `-m` faz os arquivos extraídos usarem a data da extração. Isso permite que builds incrementais percebam quais fontes o anexo substituiu. Os checkpoints citados são referências da sequência original. A revisão do checkout e dos testes entra pelos anexos do livro.

Use o Zed ou seu editor, um terminal Bash, Docker com Compose e acesso à internet para baixar as dependências e as imagens. O .NET e o Node rodam dentro dos containers. Os comandos no host também usam `curl`, `tar` e `openssl`. Ao abrir um terminal novo, defina novamente as funções de que a etapa precisa. `shop_sdk` aparece no capítulo 3, `shop_node` no capítulo 6 e `shop_refresh` no capítulo 9. Copie as definições das funções. Os comandos que vêm depois delas fazem parte da etapa em que aparecem.

Os exercícios compartilham o banco de desenvolvimento durante a leitura. Preserve o `.env`, o volume e os arquivos de migrations já gerados ao passar de capítulo. Use `docker compose down` para pausar. Quando um exercício pedir uma alteração temporária no código ou nos dados, restaure o estado indicado antes de seguir. O capítulo 24 cria um staging local com banco e credenciais próprios.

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

## Licença do projeto de referência

O material de estudo utiliza código e documentação de [eShopOnWeb](https://github.com/MicrosoftLearning/eShopOnWeb). Ao reutilizar o material derivado, mantenha o aviso da licença MIT reproduzido a seguir.

MIT License

Copyright (c) .NET Foundation and Contributors

Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
