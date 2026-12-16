# Checkpoints do segundo livro

O projeto publicado neste repositório é a referência funcional. A sequência local
`codex/eshop-checkpoints` tem sete marcos executáveis, identificados por
`codex/eshop-cp01` a `codex/eshop-cp07`. Cada marco contém o código construído até aquela fase. São pontos de comparação para a escrita, enquanto
os capítulos incluem os arquivos, comandos e resultados intermediários.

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

Da raiz do eShopOnWeb, clone os marcos em uma pasta separada.

```bash
git clone --no-hardlinks . ../eshop-livro
cd ../eshop-livro
git switch --detach origin/codex/eshop-cp01
```

Leia o README em cada marco. Os primeiros capítulos expõem a API na porta 5214.
A partir do catálogo SSR, a loja usa a porta 5115. Para mudar de marco, encerre o
Compose com `docker compose down`, troque a referência Git e suba o ambiente
seguinte. O banco pode avançar de uma fase para outra porque as migrations do
livro foram encadeadas em Catálogo, Contas e Carrinho, Pedidos e Outbox. Para
voltar a um marco anterior, use outro nome de projeto Compose e um banco novo.

As migrations da sequência do livro são próprias dos checkpoints. Elas chegam
ao mesmo modelo da aplicação final e usam outro volume. O banco da loja
modernizada conserva seu histórico original de migrations.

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
