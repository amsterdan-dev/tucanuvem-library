# 4. A versão que o banco viu

Mauro encontra a linha no relatório de ontem. O saldo é zero e existem duas saídas. A planilha da expedição diz que uma delas precisa ser cancelada. O banco consegue impedir a próxima confirmação indevida, mas como saberá que o segundo balcão leu uma versão antiga?

Na linguagem do Pauta, o servidor precisava receber a versão que o cliente viu. Aqui o cliente do PostgreSQL é o EF Core. Ele já guarda informações sobre a leitura. Vamos descobrir qual informação precisa acompanhar o UPDATE.

## Compare a versão vista com a versão que ainda existe

Ao ler uma peça em uma consulta rastreada, o contexto guarda os valores originais. Ao salvar, pode incluir no predicado uma propriedade marcada como *token de concorrência*. Se nenhuma linha corresponder, o EF informa que a premissa de atualização deixou de ser válida. Esse modelo de [concorrência otimista](https://learn.microsoft.com/en-us/ef/core/saving/concurrency) permite que Lia e Mauro trabalhem sem manter a peça bloqueada durante toda a decisão.

O PostgreSQL mantém uma coluna de sistema chamada `xmin`. Ela identifica a transação que criou aquela versão da linha. Uma atualização normal feita em outra transação produz uma nova versão. O [Npgsql mapeia uma propriedade `uint` configurada com `IsRowVersion`](https://www.npgsql.org/efcore/modeling/concurrency.html) para essa coluna.

**Em `src/Estoque/Inventory.cs`, substitua**

```csharp
    public int Balance { get; set; }
    public List<Withdrawal> Withdrawals { get; } = [];
```

**Por**

```csharp
    public int Balance { get; set; }
    public uint Version { get; set; }
    public List<Withdrawal> Withdrawals { get; } = [];
```

**Em `src/Estoque/Inventory.cs`, substitua**

```csharp
        var movement = model.Entity<Withdrawal>();
```

**Por**

```csharp
        part.Property(p => p.Version).IsRowVersion();

        var movement = model.Entity<Withdrawal>();
```

A expressão `IsRowVersion` tem tradução específica do provedor. A aplicação não incrementa `Version`. Também não vamos ordenar acontecimentos por esse valor, usá-lo como ID permanente ou supor que toda alteração dentro da mesma transação gere um número diferente.

## Procure uma coluna que já existia

```bash
# Máquina
./m sql -c 'SELECT id,code,balance,xmin FROM parts ORDER BY id;'
./m dotnet restore src/Estoque
./m ef migrations add Versao
./m ef migrations script Historico Versao --output /tmp/versao.sql
docker compose exec dev cat /tmp/versao.sql
```

O SELECT funcionou **antes** da migration. Abra o arquivo terminado em `_Versao.cs` no editor e compare-o com o SQL. No ensaio deste livro, o C# continha `AddColumn<uint>` para `xmin` e o script não continha `ALTER TABLE`. Vimos a inserção em `__EFMigrationsHistory` dentro da transação. O modelo mudou. O provedor reconheceu uma coluna que já pertence às linhas do PostgreSQL.

```bash
# Máquina
./m ef database update
./m ef migrations has-pending-model-changes
./m sql -c 'SELECT "MigrationId" FROM "__EFMigrationsHistory" ORDER BY 1;'
```

Espere Inicial, Historico e Versao nessa ordem. Preserve o snapshot gerado. Ele será a base da próxima comparação de modelos, mesmo quando o SQL atual tiver sido curto.

## Interprete zero linhas alteradas

O EF esperava modificar uma peça que havia carregado. Se a versão já mudou ou a linha desapareceu, a atualização pode afetar zero linhas. Trate essa condição separadamente de uma violação de índice.

**Em `src/Estoque/Debits.cs`, substitua**

```csharp
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException
```

**Por**

```csharp
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException
```

Em um pedido comum, `false` chega à rota e vira `409`. Em um dos experimentos de salvamento, a transação precisa desfazer também o comprovante daquela tentativa. Não vamos tentar reutilizar o contexto que falhou. O escopo é encerrado ao fim da operação.

**Por que não repetir o mesmo salvamento?** Imagine que a peça tinha saldo dois e outra retirada deixou uma unidade. Uma nova decisão que leia o saldo atual pode aprovar a segunda entrega. Gravar o valor calculado a partir do saldo antigo pode desfazer a baixa anterior. Uma tentativa nova precisa refazer a avaliação com dados atuais.

## Troque a exigência do laboratório

No capítulo anterior procurávamos uma falha observável. Agora a prova vai exigir quatro fatos simultâneos. Uma confirmação, saldo zero, um comprovante e uma unidade entregue.

**Em `src/Estoque/Race.cs`, substitua**

```csharp
        Console.WriteLine($"Aceitas={ok} saldo={result.Balance} retiradas={result.Count} total={result.Total}");
        if (ok != 2 || result.Balance != 0 || result.Count != 2 || result.Total != 2)
            throw new Exception("A perda esperada não foi reproduzida.");
    }
```

**Por**

```csharp
        Console.WriteLine($"Aceitas={ok} saldo={result.Balance} retiradas={result.Count} total={result.Total}");
        if (ok != 1 || result.Balance != 0 || result.Count != 1 || result.Total != 1)
            throw new Exception("Apenas uma retirada deveria ter sido confirmada.");
    }
```

```bash
# Máquina
./m race
./m sql -c 'SELECT p.id,p.balance,count(w.id) AS recibos,sum(w.quantity) AS saidas
FROM parts p JOIN withdrawals w ON w.part_id=p.id
GROUP BY p.id ORDER BY p.id DESC LIMIT 5;'
```

Encontre o novo ID no terminal. Compare as formas do SQL. Os parâmetros abaixo são ilustrativos e só têm significado na execução do EF.

```sql
UPDATE parts SET balance = @p0
WHERE id = @p1 AND xmin = @p2
RETURNING xmin;
```

`@p2` representa a versão original. `RETURNING` traz de volta a versão resultante de uma escrita aceita. Quando o segundo UPDATE procura a versão antiga, o predicado já não corresponde. O resultado do experimento deve ser o seguinte.

```text
Aceitas=1 saldo=0 retiradas=1 total=1
```

As linhas antigas com duas retiradas continuam no histórico. Acrescentar uma condição às escritas futuras não reconcilia os incidentes anteriores. Para corrigi-los seria preciso descobrir quais entregas realmente ocorreram.

## Exercício · Tire a proteção sem mexer na tabela

Guarde fora do projeto uma cópia de `Inventory.cs`. Na mesma bancada, com a migration `Versao` já aplicada, troque temporariamente a chamada `part.Property(p => p.Version).IsRowVersion();` por `part.Ignore(p => p.Version);`. Antes de executar `./m race`, diga se a coluna de sistema vai desaparecer do banco. Não gere nem aplique migrations para essa experiência. Restaure a linha original e rode de novo.

**Resposta comentada.** O PostgreSQL continua com `xmin`. O contexto deixa de utilizar essa informação ao atualizar. Com o mesmo teste espera-se a exceção “Apenas uma retirada deveria ter sido confirmada” depois de ver duas confirmações. Se a falha foi de compilação, você ainda não mostrou a regressão. Restaure a configuração e verifique a saída de uma confirmação.

## Qual mudança deveria impedir a escrita?

Hoje qualquer alteração concorrente da linha pode tornar a versão antiga. Imagine que alguém apenas corrigiu a grafia do código e o saldo continua suficiente. A política baseada em versão rejeita uma decisão antiga por segurança. Para uma baixa que depende apenas do saldo disponível, podemos formular uma condição mais específica e deixar o próprio banco fazer a subtração.

## A recusa que merece nova leitura

O banco informou que a ficha mudou desde a leitura. Isso prova que acabou o estoque? Refaça a pergunta com duas unidades no início.

**Resposta comentada.** Outra pessoa pode ter levado só uma de duas. A versão antiga diz que os dados usados na decisão envelheceram. Para tentar novamente, releia a peça e reavalie a quantidade. Reenviar apenas o saldo calculado na primeira leitura pode apagar uma retirada legítima.

**A seguir** · [Debitar e registrar na mesma transação](05%20-%20Debitar%20e%20registrar%20na%20mesma%20transa%C3%A7%C3%A3o.md)
