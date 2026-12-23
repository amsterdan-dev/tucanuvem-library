# 12. Consultas, paginação e rastreamento

## Mapa do capítulo

- Seguir uma consulta LINQ da rota até o SQL.
- Observar a diferença entre carregar uma entidade e projetar um recibo.
- Entender o custo e a estabilidade de paginação por offset.

## Quem vai executar o filtro?

A listagem chama `PostgresBookStore.ListAsync`. `db.Books` oferece um `IQueryable<Book>`, então `OrderBy`, `Skip` e `Take` descrevem a consulta em uma árvore de expressões. A execução acontece em `ToArrayAsync`. Na prática o banco recebe operações equivalentes a `ORDER BY id`, `OFFSET` e `LIMIT`. Até esse momento, nenhuma coleção de livros precisou vir inteira para a memória da API. Colocar um `ToList` cedo mudaria onde o restante do trabalho acontece.

## Capture o SQL do LINQ

Para o experimento, substitua somente o método `ListAsync` de `PostgresBookStore` pelo trecho abaixo. Use a versão sem a impressão quando terminar.

```csharp
public Task<Book[]> ListAsync(int offset, int limit, CancellationToken ct)
{
    var query = db.Books.AsNoTracking()
        .OrderBy(book => book.Id)
        .Skip(offset)
        .Take(limit);

    Console.WriteLine(query.ToQueryString());
    return query.ToArrayAsync(ct);
}
```

Reinicie a API em A como no capítulo 8 ou use `./m watch` na máquina para acompanhar as mudanças. Em B, abra `./m shell` na máquina e rode a consulta dentro de `dev`.

```bash
# dev B
curl -i 'http://127.0.0.1:5086/books?offset=0&limit=2'
```

Em qual janela apareceu o SQL? O cliente em B recebeu a resposta HTTP. O `Console.WriteLine` foi executado pelo processo da API em A.

Guarde o SQL exibido ao pedir `/books?offset=0&limit=2`. O `OrderBy`, o `Skip` e o `Take` ainda são descrições de consulta quando chamamos `ToQueryString()`. A enumeração assíncrona executa a consulta. Se carregar com `ToListAsync` antes de aplicar `Skip` e `Take`, as linhas já vieram pela conexão e a paginação ocorrerá sobre a lista em memória. Compare o SQL e a quantidade de linhas que precisariam atravessar a rede nos dois casos. Os parâmetros e aliases do SQL gerado podem diferir do exemplo manual abaixo.

Em um terminal da máquina, inspecione o plano do banco na tabela da migration. Primeiro rode algumas chamadas de criação do capítulo 9B para ter dados. O alvo do PostgreSQL é selecionar um plano barato para os dados reais, então numa tabela pequena o otimizador pode até preferir uma leitura sequencial.

```bash
# Máquina
docker compose exec -T postgres psql -v ON_ERROR_STOP=1 -U circula -d circula <<'SQL'
EXPLAIN (ANALYZE, BUFFERS)
SELECT id, title FROM books ORDER BY id OFFSET 0 LIMIT 2;

SELECT id, book_id, borrowed_at, returned_at
FROM loans
ORDER BY borrowed_at DESC
LIMIT 5;
SQL
```

`EXPLAIN ANALYZE` executa a instrução. Em consultas de escrita, use uma sessão descartável ou uma transação revertida quando a ideia for só entender o plano. Veja o número de linhas retornadas, a estimativa de linhas do planner e os buffers acessados. Um índice é uma estrutura mantida também nas escritas. Escolha índices olhando filtros, ordenação e cardinalidade recorrentes. O índice parcial de empréstimos do capítulo anterior já tem valor como garantia de integridade.

A consulta do recibo usa `Select(... new LoanReceipt(...))`, então o adaptador seleciona as colunas que entram na representação. `MemberCode` permanece no banco e fora do recibo. Publicar diretamente uma entidade de persistência pode revelar campos à medida que eles são adicionados. A rota do livro hoje usa um record pequeno com dois campos públicos. Se o modelo interno crescer, mapearemos um DTO de resposta correspondente.

`AsNoTracking` evita cadastrar no *change tracker* entidades que só serão lidas. Por padrão o EF rastreia entidades para identificar mudanças e persistir quando `SaveChangesAsync` roda. Rastreamento traz conveniência em fluxos de alteração e custo de memória em consultas grandes. Projeções puras em DTOs, como o recibo, também reduzem o volume transferido. Para comparar o SQL gerado em uma depuração local, `ToQueryString()` mostra a consulta antes da execução.

## Conte as entidades que o contexto guarda

Quando a API devolve dois exemplares, quantos ficam registrados no contexto? Cadastre pelo menos dois e substitua temporariamente `ListAsync` mais uma vez. A palavra `async` na assinatura permite examinar o resultado após o `await`.

```csharp
public async Task<Book[]> ListAsync(int offset, int limit, CancellationToken ct)
{
    var page = await db.Books.AsNoTracking()
        .OrderBy(book => book.Id).Skip(offset).Take(limit).ToArrayAsync(ct);
    Console.WriteLine($"Rastreados = {db.ChangeTracker.Entries<Book>().Count()}");
    return page;
}
```

1. Reinicie o host e chame `curl -i 'http://127.0.0.1:5086/books?offset=0&limit=2'`. Confira dois livros no JSON e `Rastreados = 0` no servidor.
2. Remova apenas `.AsNoTracking()`, reinicie e repita a mesma chamada. Agora espere `Rastreados = 2` com os mesmos dados. Cada requisição começou com um contexto novo.
3. Reponha o método do capítulo 11. Ele mantém a leitura sem rastreamento e remove a saída de diagnóstico.

A projeção de recibos cria apenas DTOs com campos escalares. Nesse caso, o EF nem precisa materializar uma entidade `Loan` para rastrear. [Consultas com e sem rastreamento](https://learn.microsoft.com/ef/core/querying/tracking)

## Uma página estável e um limite

A API retorna até 100 exemplares e exige uma ordem determinística. `id` é único, então duas linhas não empatam. Evite prometer que esse GUID indica a ordem de chegada. Se a tela precisar mostrar os itens recentes, acrescente um campo de criação e use `Id` para desempatar.

Com offset, o cliente pede que o banco ignore as primeiras N linhas. Em volumes grandes isso pode ficar caro. Um cursor é uma alternativa para uma listagem contínua. Ele carrega a última chave da página e usa um predicado como `WHERE id > @last_id` com a mesma ordenação. Relacione o cursor aos filtros usados, defina como ele é codificado e teste mudanças enquanto o cliente pagina. Uma paginação viva admite inserções e remoções entre chamadas. Uma exportação que exige visão imutável envolve outras escolhas sobre snapshots e duração da operação.

## Reproduza o deslocamento entre páginas

`ORDER BY id` define a ordem, mas as páginas são consultas separadas. Em uma sessão descartável, simule o catálogo ordenado com IDs pequenos para prever a posição de uma nova entrada.

```bash
# Máquina
docker compose exec -T postgres psql -v ON_ERROR_STOP=1 -U circula -d circula <<'SQL'
CREATE TEMP TABLE demo_pages (id integer PRIMARY KEY);
INSERT INTO demo_pages VALUES (10), (20), (30), (40);
SELECT id FROM demo_pages ORDER BY id LIMIT 2;
INSERT INTO demo_pages VALUES (15);
SELECT id FROM demo_pages ORDER BY id OFFSET 2 LIMIT 2;
SELECT id FROM demo_pages WHERE id > 20 ORDER BY id LIMIT 2;
SQL
```

A primeira página contém 10 e 20. Com a chegada do 15, a segunda página por offset contém 20 e 30, repetindo o 20. A consulta pelo cursor `id > 20` continua de onde a primeira parou e encontra 30 e 40. O 15 ficou atrás do cursor. Esse contrato serve para navegar para a frente em dados mutáveis. Se o cliente precisar de um retrato imutável do acervo, precisa de uma estratégia que preserve esse retrato durante a navegação.

## Confira

Se iniciou a API com `dotnet run` em A, encerre o processo com Ctrl+C e use o comando do capítulo 11 para iniciá-lo com o método restaurado. Se está com `./m watch`, salve e aguarde a recompilação. Deixe só um processo atendendo nessa porta. Em dev B, experimente os limites. Observe como um inteiro que viola a regra passa pelo binder e recebe um erro de validação do endpoint, enquanto `offset=x` é recusado ao converter o parâmetro.

```bash
# dev B
curl -i 'http://127.0.0.1:5086/books?offset=0&limit=2'
curl -i 'http://127.0.0.1:5086/books?offset=2&limit=2'
curl -i 'http://127.0.0.1:5086/books?limit=101'
curl -i 'http://127.0.0.1:5086/books?offset=x'
```

Espere `200` nas duas primeiras chamadas, mesmo se a segunda página estiver vazia. As últimas retornam `400`. Procure `errors.pagination` na resposta de `limit=101`. Em `offset=x`, a conversão falha antes do handler, por isso o erro não contém a mensagem personalizada da paginação.

## A página que encolheu

Refaça o bloco SQL da tabela temporária com uma mudança. No lugar de `INSERT INTO demo_pages VALUES (15);`, use `DELETE FROM demo_pages WHERE id = 10;`. Faça a previsão no papel antes de executar. A primeira leitura trouxe 10 e 20. Que fichas chegam na página seguinte com deslocamento e com a última chave lida? Se não houver duplicatas, podemos concluir que vimos todas as fichas que restaram?

**Resposta comentada.** Restaram 20, 30 e 40. Saltar dois agora pula o 30 e entrega só 40. Procurar as chaves maiores que 20 traz 30 e 40. Uma conferência que contasse apenas repetições aprovaria os dois resultados. Verifique também os identificadores ausentes. Continuar pela chave resolve essa mudança antes da posição de leitura. Ainda é possível que alguém retire uma ficha que você nem chegou a consultar.

[Consultas eficientes com EF Core](https://learn.microsoft.com/ef/core/performance/efficient-querying) · [Paginação no EF Core](https://learn.microsoft.com/ef/core/querying/pagination)
