# Escala · Transações, ACID e concorrência com PostgreSQL e C#

## Eva já saiu?

A segunda leitura independente encontrou uma prova incompleta. O agente alterou apenas a resposta da presença inativa de 409 para 200. A verificação inicial aprovou o programa defeituoso. Com uma terceira chave, a mesma mudança devolveu o código 45, que identifica o desvio. Incorporamos o caso ao capítulo 15 e à bancada.

Antes da disputa principal, um pedido com um caractere nulo no nome e outro com o mesmo problema na chave recebem 400 sem gravação. O pedido de Eva chega antes da inscrição e recebe 404. Depois da inscrição, a mesma chave em outro balcão continua trazendo a decisão anterior, agora marcada como repetida. Uma chave nova libera Eva com 200. A terceira encontra a presença já inativa e recebe 409. As três decisões produziram um único recibo de saída.

## Onde a decisão pode se perder

A aula 10 consulta `pg_blocking_pids` para confirmar que a inscrição realmente espera o fechamento do turno. A prova separa a recusa depois de um fechamento confirmado da inscrição aceita quando o fechamento é desfeito. A aula 11 localiza a primeira contagem depois das duas tentativas e antes da recuperação. Na 13, um valor que viola uma restrição na última escrita produz 23514. A presença continua ativa e não restam pedido nem recibo. A repetição com uma chave válida confirma a saída.

## Reconstrução e testes

O primeiro agente reconstruiu os 28 arquivos, aplicou 32 substituições e passou pelas aulas, pelo reinício e pela disputa em rede. O segundo montou a revisão apenas pelas aulas e fez 34 execuções principais, além das consultas e da alteração de status em cópia isolada. No confronto com a edição final, 27 arquivos coincidiram e `Plantao.cs` recebeu o caso que ele propôs. A extração posterior e o roteiro editorial em Docker confirmaram os 28 arquivos nas 15 etapas.

O ensaio de rede da versão final recusou a conferência prematura e confirmou a persistência após reiniciar o banco. Os dois balcões reproduziram o caso de Eva e a disputa com duas esperas, respostas 200 e 409, duas repetições, troca de pessoa com 409, uma pessoa de cobertura e um recibo. Passaram os 32 testes do leitor e o inventário ficou igual. O Chromium percorreu as 16 páginas e dois recursos, com 160 blocos, 60 links e 15 cópias por teclado em cada configuração, tema claro a 360 px e escuro a 1280 px.

**Entrega confirmada.** [Acervo c40b936](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50577373014) · [Leitura pública](https://tucanuvem.up.railway.app/livros/transacoes-acid-e-concorrencia-com-postgresql-e-c-1-edicao-2026-12-18/pt-br/sumario). 16 páginas 2 recursos e 2 rotas 404 confirmados. Catálogo `a7f9e332a6be42995b5e55c6718e949c259b579d77f249ea0e1381eb5f6b95d1`. 5 objetos enviados, 4 páginas indexadas, 31 edições reutilizadas.
