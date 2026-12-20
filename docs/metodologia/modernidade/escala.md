# Escala

**Tentativa independente.** Acompanhei as 15 etapas em português a partir da ficha e reconstruí em memória 28 arquivos. Na aula 3 comparei a saída solta com a transação que une presença e recibo. A aplicação conferia quantas linhas a baixa alcançou. Um comando que encontrasse Lia mas preservasse sua situação ainda poderia devolver um. Restava verificar o que mudou antes de emitir o recibo.

**Confronto e correção.** Os 28 arquivos coincidiam com a referência. A aula 3 usa `RETURNING old.ativa, new.ativa` do PostgreSQL 18 e confere também a identidade da ficha. A contraprova mantém o valor anterior e exige a interrupção antes do recibo. Ao restaurar a atribuição, a mesma prova pede uma saída e um recibo. A proteção depende de uma transação aberta para desfazer uma alteração indevida.
