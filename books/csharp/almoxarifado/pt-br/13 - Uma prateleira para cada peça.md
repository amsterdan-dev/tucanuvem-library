# 13. Uma prateleira para cada peça

A peça existe no sistema e o saldo está correto. O novato, porém, leva oito minutos para achá-la. Lia pede que cada peça tenha uma prateleira. Mauro propõe uma coluna obrigatória e uma tela para preenchê-la.

**Imagine os primeiros cinco minutos da troca.** O banco recebe a coluna hoje. Um terminal ainda trabalha com o programa de ontem. Que valor esse programa vai mandar na coluna nova? E onde vamos colocar as peças antigas cujo local ninguém conferiu?

## Primeiro aceite o que ainda não sabemos

Vamos começar com três decisões.

- Uma localização pertence à peça. Nesta versão cada peça tem no máximo uma prateleira.
- Etiquetas são normalizadas para maiúsculas sem espaços nas pontas. Uma etiqueta aceita ocupa de 1 a 24 unidades de código UTF-16 após a normalização no C#.
- `PENDENTE` é reservado para peças aguardando conferência. Enquanto o campo ainda aceitar nulos, a leitura dará esse nome também à ausência de valor.

O programa anterior continuará cadastrando peças. Antes de editar, confirme que guardou a cópia do capítulo 12.

```bash
# Máquina
docker compose exec dev test -f /work/.anterior/Estoque.dll
```

Se o comando falhar, volte à etapa anterior e guarde a versão antiga antes de seguir. Não queremos que as duas cópias conheçam a coluna.

## Separe o valor persistido da mensagem HTTP

`Shelf` dá nome ao valor usado pelo domínio. `Placement` representa a entrada e a saída HTTP. A entrada aceita uma propriedade ausente para que a rota decida o que devolver. No `PUT`, `ExecuteUpdateAsync` altera só a coluna escolhida. Uma linha alterada permite responder sem fazer uma segunda leitura.

**Arquivo `src/Estoque/Location.cs`**

```csharp
using Microsoft.EntityFrameworkCore;

sealed record Shelf(string Label);
record Placement(string? Label);

static class Location
{
    public static void MapLocation(this WebApplication app)
    {
        app.MapGet("/pecas/{id:int}/local", Read);
        app.MapPut("/pecas/{id:int}/local", Assign);
    }

    private static async Task<IResult> Read(int id, Inventory db, CancellationToken ct)
    {
        var item = await db.Parts.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id, ct);
        return item is null ? Results.NotFound()
            : Results.Ok(new Placement(item.Shelf?.Label ?? "PENDENTE"));
    }

    private static async Task<IResult> Assign(int id, Placement input, Inventory db, CancellationToken ct)
    {
        var label = input.Label?.Trim().ToUpperInvariant();
        if (label is not { Length: > 0 and <= 24 } || label.Contains('\0') || label == "PENDENTE")
            return Results.BadRequest();
        var shelf = new Shelf(label);
        var changed = await db.Parts.Where(p => p.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Shelf, shelf), ct);
        return changed == 0 ? Results.NotFound() : Results.NoContent();
    }
}
```

O novo tipo não tem identidade nem tabela própria. O conversor entrega ao provedor a etiqueta e recria o valor ao ler. No modelo desta etapa, a peça pode continuar sem prateleira.

**Em `src/Estoque/Inventory.cs`, substitua**

```csharp
    public int Balance { get; set; }
    public uint Version { get; set; }
```

**Por**

```csharp
    public int Balance { get; set; }
    public Shelf? Shelf { get; set; }
    public uint Version { get; set; }
```

**Em `src/Estoque/Inventory.cs`, substitua**

```csharp
        part.Property(p => p.Version).IsRowVersion();
```

**Por**

```csharp
        part.Property(p => p.Shelf).HasColumnName("shelf").HasMaxLength(24)
            .HasConversion(s => s!.Label, v => new Shelf(v)).IsRequired(false);
        part.Property(p => p.Version).IsRowVersion();
```

O `!` em `s!.Label` informa algo ao compilador. Não inventa uma etiqueta em tempo de execução. O EF trata os nulos sem passá-los ao [conversor de valores](https://learn.microsoft.com/en-us/ef/core/modeling/value-conversions). A permissão de nulo aparece em `Shelf?` e em `IsRequired(false)`. É a leitura HTTP que decide exibir `PENDENTE`.

**Em `src/Estoque/Program.cs`, substitua**

```csharp
app.MapPost("/pecas/{id:int}/pedidos", Receipts.Submit);
app.Run();
```

**Por**

```csharp
app.MapPost("/pecas/{id:int}/pedidos", Receipts.Submit);
app.MapLocation();
app.Run();
```

## Amplie o esquema antes de iniciar o programa novo

O novo programa já pode pedir `shelf` ao materializar uma peça. Ainda não o inicie no esquema anterior. Crie uma migration e leia o SQL que liga os dois estados.

```bash
# Máquina
./m ef migrations add Prateleira
./m ef migrations script PorPeca Prateleira --output /tmp/treze.sql
docker compose exec dev cat /tmp/treze.sql
```

Procure a instrução abaixo. Observe o que ficou de fora.

```sql
ALTER TABLE parts ADD shelf character varying(24);
```

Sem `NOT NULL` e sem valor padrão, as linhas existentes passam a apresentar `NULL`. Um cadastro que omite a coluna continua válido. A operação ainda precisa obter bloqueio para alterar a tabela. Compatibilidade dos dados e disponibilidade durante o DDL são perguntas distintas.

```bash
# Máquina
./m ef database update
./m sql -c "SELECT code,shelf IS NULL AS sem_local FROM parts WHERE code='ANEL-42';"
```

O cadastro preservado desde o capítulo 2 deve mostrar `t`. Em uma cópia iniciada diretamente nesta etapa, a tabela pode estar vazia. A prova HTTP a seguir prepara um cadastro próprio.

## Descubra se a leitura mascara uma escrita defeituosa

**Em `scripts/http.sh`, substitua**

```bash
echo 'OK — três confirmações, uma saída'
```

**Por**

```bash
echo 'OK — três confirmações, uma saída'

location="/pecas/$target/local"
call 200 "$location"
jq -e '.label=="PENDENTE"' "$dir/body" >/dev/null
call 400 "$location" -X PUT --json '{"label":" "}'
call 204 "$location" -X PUT --json '{"label":" a-07 "}'
call 200 "$location"
jq -e '.label=="A-07"' "$dir/body" >/dev/null
for label in ' ' ' pendente ' '1234567890123456789012345' 'A\u0000B'; do
    call 400 "$location" -X PUT --json "{\"label\":\"$label\"}"
    call 200 "$location"
    jq -e '.label=="A-07"' "$dir/body" >/dev/null
done
call 204 "$location" -X PUT --json '{"label":"123456789012345678901234"}'
call 200 "$location"
jq -e '.label=="123456789012345678901234"' "$dir/body" >/dev/null
call 204 "$location" -X PUT --json '{"label":"A-07"}'
call 200 "$location"
jq -e '.label=="A-07"' "$dir/body" >/dev/null
echo "OK — localização de cadastro novo e atribuição, peça $target"
```

```bash
# Máquina A
./m run
```

```bash
# Máquina B
docker compose exec dev bash scripts/http.sh http://127.0.0.1:5096
./m sql -c "SELECT id,code,shelf FROM parts WHERE shelf='A-07' ORDER BY id DESC;"
```

A peça nova começa como pendente. Uma entrada de espaços é recusada. Ao enviar `" a-07 "`, o cliente recebe `204` e pede o recurso novamente. Use essa etiqueta válida como ponto de partida. A palavra `" pendente "` só revela que é reservada depois do corte dos espaços e da conversão para maiúsculas. O próximo valor tem 25 unidades. O último traz o caractere nulo do capítulo 2. Depois de cada recusa, a leitura ainda precisa devolver `A-07`. Se a peça começasse sem local, uma implementação que apagasse a prateleira ao encontrar um erro poderia passar.

O teste também aceita a etiqueta com exatamente 24 unidades e a lê de volta. Por fim restaura `A-07` e consulta o local da mesma peça. Na saída do SQL procure o ID impresso pelo cliente. Uma linha com essa etiqueta e outro ID pode vir de uma rodada anterior. Confira a correspondência e pare A.

Neste desenho, duas atribuições concorrentes podem sobrescrever uma à outra. A atualização direta usa apenas o identificador como condição. A mudança na linha também troca seu `xmin`. Uma baixa que exija a versão original pode perceber um conflito mesmo quando a quantidade permaneceu igual. Retome essa diferença ao escolher entre as estratégias do capítulo 5.

## Exercício · Quem pode prometer uma etiqueta válida?

Uma importação externa grava três espaços diretamente na coluna. O conversor, `HasMaxLength` ou o `PUT` vão impedir essa escrita?

**Resposta comentada.** Nenhum deles. A coluna limita o tamanho, e três espaços cabem nela. O caminho externo não passou pelo manipulador da rota. Se todo escritor tiver de obedecer à regra, especifique a normalização e considere uma restrição no banco, com testes para espaços, caracteres aceitos e o marcador reservado. Tornar a coluna obrigatória, sozinho, só excluirá nulos. Antes disso temos de alcançar o estoque antigo, sem apagar as etiquetas que Lia já conferiu.

**A seguir** · [Dois programas no mesmo estoque](14%20-%20Dois%20programas%20no%20mesmo%20estoque.md)
