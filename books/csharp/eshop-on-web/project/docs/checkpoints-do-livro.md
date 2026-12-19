# Balcão · marcos do percurso

As referências Git desta tabela são históricas e pertencem a outro clone de autoria. O acervo não contém essas branches. Para estudar ou retomar, use os materiais da edição pública. A pasta project/ é a referência de comparação.

| Marco | Capítulos do índice | Resultado observável |
| --- | --- | --- |
| `codex/eshop-cp01` | 1–2 | API no Docker responde `/health/live`; salve e observe o `dotnet watch`. |
| `codex/eshop-cp02` | 3 | Catálogo em memória; xUnit cobre o limite de uma unidade e produto inativo. |
| `codex/eshop-cp03` | 4–5 | Catálogo no PostgreSQL; primeira migration, seed, busca e paginação. |
| `codex/eshop-cp04` | 6–8 | Contrato OpenAPI e cliente Orval; catálogo renderizado pelo TanStack Start e SolidJS. |
| `codex/eshop-cp05` | 9–12 | Carrinho anônimo, conta confirmada no Mailpit, transferência para o comprador e administração com MFA. |
| `codex/eshop-cp06` | 13–17 | Pedidos, checkout transacional, recuperação da tentativa, cancelamento e expiração. |
| `codex/eshop-cp07` | 18–25 | Outbox, testes de contrato e carga, painel Grafana e staging HTTPS. |

## Trabalhar em uma cópia

A referência usa a porta 5110 e duas migrations. A trilha pública usa a API na 5214, a vitrine na 5115 e cinco migrations. Não monte o volume de uma na outra. Para retomar, siga o [sumário](../../pt-br/Sum%C3%A1rio.md) em outra pasta e use um nome de projeto Compose novo. Preserve a primeira pasta, o arquivo de configuração e os volumes associados. Arquivos de uma única aula a partir da nona representam diferenças, não a loja inteira.

## Roteiro para escrever os capítulos

1. Defina a primeira promessa da loja. Verifique a rota de saúde.
2. Mostre o problema que o Docker resolve. Salve uma alteração e compare o retorno.
3. Escreva a regra de estoque antes do HTTP. Faça o teste falhar e voltar a passar.
4. Pare e suba o banco. Observe o que permanece no volume.
5. Acrescente a busca e a paginação. Compare o SQL e o JSON retornado.
6. Exporte o contrato e gere o cliente. Identifique onde os tipos entram no frontend.
7. Abra o catálogo com JavaScript desabilitado. Distinga SSR da interação após hidratar.
8. Busque, filtre e abra um produto no navegador.
9. Atualize e remova itens no carrinho anônimo. Inspecione o papel do cookie.
10. Registre uma conta e abra o link de confirmação no Mailpit.
11. Entre e confirme a fusão do carrinho. Observe sessão e proteção antiforgery.
12. Entre com MFA na administração. Abra o mesmo produto em duas sessões e observe a revisão do estoque.
13. Modele um pedido com preço próprio. Altere o preço do catálogo e compare o recibo.
14. Dispute a última unidade e observe o rollback quando um item falhar.
15. Reenvie uma tentativa e simule uma resposta perdida. Recarregue e recupere o mesmo pedido.
16. Pague no sandbox, cancele um pedido pendente e confira as transições.
17. Expire uma reserva e verifique a devolução do estoque uma única vez.
18. Grave o pagamento e a mensagem da outbox na mesma transação.
19. Pare o SMTP, confirme uma compra e observe o retry e a retomada do worker.
20. Compare um teste do caso de uso, um Testcontainers e um cenário Playwright.
21. Remova uma rota em uma cópia do OpenAPI e verifique a falha no contrato.
22. Siga o checkout e a reserva pelo trace e pelos painéis.
23. Rode a carga local e compare p95, erros e saldo final.
24. Suba o staging com HTTPS e verifique o banco e o papel de migração.
25. Rode o smoke test e verifique saúde, HTML renderizado e cookie seguro.
