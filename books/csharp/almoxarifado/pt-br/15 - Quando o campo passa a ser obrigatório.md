# 15. Quando o campo passa a ser obrigatório

Terminou o preenchimento. A equipe conferiu a contagem e encontrou zero nulos. Antes da alteração definitiva, um terminal antigo recebeu uma caixa. O cadastro passou sem prateleira.

**Qual das duas instruções sobreviverá à mudança?** Uma omite a coluna. A outra envia `NULL`. Vamos descobrir por que a distinção decide qual versão pode ficar de reserva.

## Simule a última chegada

Pare as APIs e faça a última passagem do preenchimento. Com o esquema do capítulo 14 ainda aplicado, crie uma peça pelo caminho que omite a coluna. Faça a inserção uma vez.

```bash
# Máquina
./m fill
./m sql -c "INSERT INTO parts(code,balance) VALUES ('ATRASADA',1);"
./m sql -c "SELECT code,shelf IS NULL AS sem_local FROM parts WHERE code='ATRASADA';"
```

Espere `t`. Vamos conservar essa linha para que a atualização do banco precise lidar com a exceção. Suspenda as escritas até aplicar a migration. Em um serviço real, planeje a transição dos escritores, a janela de alteração e um caminho de recuperação já testado antes de começar.

## Expresse a mesma regra em três lugares

**Em `src/Estoque/Inventory.cs`, substitua**

```csharp
    public int Balance { get; set; }
    public Shelf? Shelf { get; set; }
    public uint Version { get; set; }
```

**Por**

```csharp
    public int Balance { get; set; }
    public Shelf Shelf { get; set; } = new("PENDENTE");
    public uint Version { get; set; }
```

**Em `src/Estoque/Inventory.cs`, substitua**

```csharp
        part.Property(p => p.Shelf).HasColumnName("shelf").HasMaxLength(24)
            .HasConversion(s => s!.Label, v => new Shelf(v)).IsRequired(false);
        part.Property(p => p.Version).IsRowVersion();
```

**Por**

```csharp
        part.Property(p => p.Shelf).HasColumnName("shelf").HasMaxLength(24)
            .HasConversion(s => s.Label, v => new Shelf(v))
            .IsRequired().HasDefaultValue(new Shelf("PENDENTE"));
        part.Property(p => p.Version).IsRowVersion();
```

O inicializador fornece um valor a uma peça criada em C#. `IsRequired` declara a obrigatoriedade no modelo. `HasDefaultValue` permite ao banco completar uma inserção que omita a coluna. Passamos um `Shelf` ao mapeamento porque esse é o tipo do modelo. O conversor o traduz para texto.

Quando a migration estiver aplicada, o leitor poderá confiar na coluna obrigatória. Tire a compensação que só existia para a transição.

**Em `src/Estoque/Location.cs`, substitua**

```csharp
        return item is null ? Results.NotFound()
            : Results.Ok(new Placement(item.Shelf?.Label ?? "PENDENTE"));
    }
```

**Por**

```csharp
        return item is null ? Results.NotFound()
            : Results.Ok(new Placement(item.Shelf.Label));
    }
```

## Leia as instruções na ordem em que vão rodar

Ao gerar `LocalObrigatorio`, o EF pode avisar que a mudança pode causar perda de dados. Pare antes de atualizar o banco. Imagine que alguém queira descobrir amanhã quais peças estavam sem prateleira hoje. Depois de preencher os campos vazios, como essa pessoa vai distinguir um valor preenchido pela mudança de um `PENDENTE` que já estava lá?

O primeiro comando cria os arquivos da migration. Os dois seguintes permitem inspecionar o SQL sem aplicá-lo. Se você precisa preservar essa distinção, registre antes quais linhas estavam sem localização e confira a cópia. Neste exercício, a equipe decidiu tratar os dois casos do mesmo modo.

```bash
# Máquina
./m ef migrations add LocalObrigatorio
./m ef migrations script Prateleira LocalObrigatorio --output /tmp/quinze.sql
docker compose exec dev cat /tmp/quinze.sql
```

O SQL gerado nesta versão do provedor contém as três operações abaixo. Compare a sua saída antes de aplicar.

```sql
UPDATE parts SET shelf = 'PENDENTE' WHERE shelf IS NULL;
ALTER TABLE parts ALTER COLUMN shelf SET NOT NULL;
ALTER TABLE parts ALTER COLUMN shelf SET DEFAULT 'PENDENTE';
```

Encontre `ATRASADA` mentalmente em cada passo. A primeira instrução preenche o valor que já faltava. A segunda passa a rejeitar nulos. A terceira define como completar uma escrita futura. Colocar só o valor padrão teria deixado a peça antiga com o mesmo problema.

Por que trabalhamos em lotes se a própria migration faz um `UPDATE`? A diferença está no volume residual. O `UPDATE` final pode precisar examinar a tabela, mas deve encontrar poucas linhas para reescrever. `SET NOT NULL` também pode verificar a tabela e exigir bloqueio forte. Um escritor que entre no intervalo errado pode até fazer a alteração falhar. Numa base grande, investigue bloqueios e duração em uma cópia comparável. Para reduzir o trabalho na etapa crítica, estude as condições em que uma restrição `CHECK` validada permite evitar nova varredura no [ALTER TABLE do PostgreSQL](https://www.postgresql.org/docs/18/sql-altertable.html).

```bash
# Máquina
./m ef database update
./m sql -c "SELECT code,shelf FROM parts WHERE code='ATRASADA' OR shelf='B-09';"
./m sql -c "SELECT count(*) FROM parts WHERE shelf IS NULL;"
./m fill
./m coexist
```

Procure `ATRASADA` com `PENDENTE`, as etiquetas `B-09` preservadas, zero nulos e zero preenchimentos adicionais. A última prova executa de novo o cadastro pela versão 12, agora contra o esquema obrigatório.

## Comprove o que o padrão cobre

Execute cada comando separadamente. O segundo deve falhar. Usamos uma transação em cada sessão e não queremos conservar nenhuma das peças.

```bash
# Máquina
./m sql -c "BEGIN; INSERT INTO parts(code,balance) VALUES ('SEM-CAMPO',1) RETURNING shelf; ROLLBACK;"
```

```bash
# Máquina
./m sql -c "BEGIN; INSERT INTO parts(code,balance,shelf) VALUES ('FALHA-NULL',1,NULL); ROLLBACK;"
echo $?
```

No primeiro caso aparece `PENDENTE`. No segundo o PostgreSQL recusa o valor nulo, o cliente sai com código diferente de zero e o encerramento da sessão desfaz a transação interrompida.

| Escritor | Comportamento com a coluna obrigatória |
| --- | --- |
| Versão 12 | Omite a coluna desconhecida e recebe o padrão |
| Versões 13 e 14 | Podem enviar nulo explicitamente ao cadastrar uma peça |
| Versão 15 | Inicializa o valor no modelo e conhece o padrão do banco |

Retire de circulação os escritores intermediários que ainda possam enviar nulos antes de impor a regra. Um programa mais antigo pode ser uma reserva melhor do que a versão imediatamente anterior. A prova de convivência testa a dupla que realmente pretendemos usar.

## Exercício · Voltar o programa ou voltar os dados?

A tela nova ficou lenta. Alguém sugere desfazer a migration para voltar à versão 12. Antes de seguir a sugestão, peça ao EF apenas o SQL de retorno.

```bash
# Máquina
./m ef migrations script LocalObrigatorio Prateleira
```

**Resposta comentada.** Invertemos origem e destino para inspecionar o caminho de volta, sem executá-lo. Retirar a obrigatoriedade e o padrão não informa quais linhas já eram `PENDENTE` e quais eram nulas. Voltar ainda mais e remover a coluna perderia as etiquetas. Já verificamos a versão 12 com o esquema atual. Podemos recuar o programa nessa combinação e investigar a lentidão, preservando os dados. A [orientação do EF sobre scripts de migration](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying) ajuda a revisar origem, destino e risco de perda. Para demonstrar recuperação de dados, falta outra prova.

**A seguir** · [O dia em que precisaremos da cópia](16%20-%20O%20dia%20em%20que%20precisaremos%20da%20c%C3%B3pia.md)
