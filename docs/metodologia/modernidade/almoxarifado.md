# Almoxarifado

**Tentativa pela edição em português.** Parti de uma oficina com uma unidade, confrontei o saldo com as saídas e segui a versão da linha, o débito condicional, o custo das leituras, o cursor e a transação. No capítulo 12 o mesmo UUID deve identificar uma única saída. Acompanhei a adição da prateleira e a recuperação no capítulo 16. A cópia passaria pela comparação das linhas e pela primeira retirada mesmo que perdesse o índice único de operações. Registrei a necessidade de testar a segunda inserção na cópia, isolada da origem, e distinguir uma chave repetida de erro de quantidade ou saldo.

**Confronto e correção.** A referência comparava a cópia com a origem e verificava uma escrita. Acrescentei uma segunda inserção no destino e a exigência de que a recusa venha de `ux_operation`. Trocar o UUID só nessa inserção deve fazer a prova reclamar de aceitação. Na via HTTP, o teste agora verifica o saldo e o extrato logo após recusar uma chave vazia e quantidade zero. O roteiro de recuperação precisa de execução própria. A reconstrução das migrations por si só não demonstra a restauração.

Na prova específica, apliquei seis migrations e repeti a restauração contra o PostgreSQL isolado. O UUID alterado fez a asserção falhar como previsto. Após a recuperação, os totais da origem foram conservados.
