# 2. Uma linha por pessoa e turno

Lia está no portão pela manhã e volta à tarde. Um atendente digitou o nome dela duas vezes no turno da manhã. A tela mostra três pessoas. O coordenador libera Rui convencido de que ainda há duas no posto.

Antes de criar a tabela, decida o que uma linha representa. Uma pessoa? Um turno? Uma presença de uma pessoa em um turno? A resposta muda o resultado de uma operação tão inocente quanto contar linhas.

## A chave é uma afirmação sobre o domínio

| Turno | Pessoa | Pode entrar? |
| --- | --- | --- |
| manha | Lia | Sim, primeira inscrição |
| tarde | Lia | Sim, outro turno |
| manha | Rui | Sim, outra pessoa |
| manha | Lia | Não, a combinação existe |

Se a chave fosse apenas o nome, proibiríamos a volta de Lia. Se fosse apenas o turno, não teríamos espaço nem para Rui. Um número artificial gerado a cada clique daria identidades distintas às duas linhas de Lia e deixaria o defeito passar. A chave composta expressa que **cada par só pode existir uma vez**.

Neste laboratório, `Lia` e `Rui` são identificadores curtos e estáveis. Não use o nome civil de uma pessoa como chave na aplicação real. Pessoas têm homônimos e trocam de nome. O mesmo vale para turno. Em uma feira de vários dias, manhã precisa incluir uma data ou ter um identificador próprio.

**Arquivo `db/tabelas.sql`**

```sql
CREATE TABLE IF NOT EXISTS presenca (
    turno text NOT NULL,
    pessoa text NOT NULL,
    ativa boolean NOT NULL DEFAULT true,
    PRIMARY KEY (turno, pessoa)
);

CREATE TABLE IF NOT EXISTS recibo (
    turno text NOT NULL,
    pessoa text NOT NULL,
    motivo text NOT NULL CHECK (btrim(motivo) <> ''),
    PRIMARY KEY (turno, pessoa),
    FOREIGN KEY (turno, pessoa) REFERENCES presenca (turno, pessoa)
);
```

A presença continua existindo quando alguém sai, com `ativa` falsa. Assim o recibo pode referenciar a inscrição original. A chave estrangeira verifica se o par existe na tabela de origem. Já a chave do próprio recibo permite no máximo um recibo por inscrição. A regra atual supõe uma única saída definitiva. Se alguém puder retornar e sair de novo, vamos precisar identificar a passagem.

A expressão `btrim(motivo) <> ''` rejeita uma justificativa formada só por espaços comuns. Uma condição `CHECK` aceita o resultado lógico desconhecido. É o `NOT NULL` que impede a ausência do motivo. Não confunda um registro bem formado com um turno bem coberto. Cada linha pode obedecer perfeitamente a todas essas regras e a coluna `ativa` ainda ser falsa para todos. A [documentação sobre restrições](https://www.postgresql.org/docs/18/ddl-constraints.html) explica por que um `CHECK` que precisa consultar outras linhas não é uma forma confiável de impor a cobertura.

## Prepare um cenário repetível

O programa precisa encontrar o SQL mesmo quando o diretório de trabalho muda. Copie o arquivo para a saída da compilação e use a pasta do executável como referência. `PreserveNewest` evita cópias desnecessárias.

**Em `Escala/Escala.csproj`, substitua**

```xml
  </ItemGroup>
```

**Por**

```xml
    <None Include="../db/tabelas.sql" Link="tabelas.sql" CopyToOutputDirectory="PreserveNewest" />
  </ItemGroup>
```

**Arquivo `Escala/Dados.cs`**

```csharp
using Npgsql;

static class Dados
{
    public static async Task<int> Gravar(NpgsqlConnection c, string sql,
        params string[] valores)
    {
        await using var cmd = new NpgsqlCommand(sql, c);
        foreach (var valor in valores) cmd.Parameters.AddWithValue(valor);
        return await cmd.ExecuteNonQueryAsync();
    }

    public static async Task<int> Contar(NpgsqlConnection c, string turno, bool recibos = false)
    {
        string sql = recibos
            ? "SELECT count(*) FROM recibo WHERE turno = $1"
            : "SELECT count(*) FROM presenca WHERE turno = $1 AND ativa";
        await using var cmd = new NpgsqlCommand(sql, c);
        cmd.Parameters.AddWithValue(turno);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    public static async Task Preparar(NpgsqlConnection c, string turno)
    {
        await using var tx = await c.BeginTransactionAsync();
        await Gravar(c, "DELETE FROM recibo WHERE turno = $1", turno);
        await Gravar(c, "DELETE FROM presenca WHERE turno = $1", turno);
        await Gravar(c, """
            INSERT INTO presenca (turno, pessoa)
            VALUES ($1, 'Lia'), ($1, 'Rui')
            """, turno);
        await tx.CommitAsync();
    }

    public static async Task<int> Inscrever(NpgsqlDataSource fonte, bool repetir)
    {
        await using var c = await fonte.OpenConnectionAsync();
        await Gravar(c, await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "tabelas.sql")));
        await Preparar(c, "manha");
        await Preparar(c, "tarde");
        bool duplicada = false;
        try
        {
            await Gravar(c, "INSERT INTO presenca (turno, pessoa) VALUES ($1, $2)",
                "manha", repetir ? "Lia" : "Bia");
        }
        catch (PostgresException erro) when (erro.SqlState == "23505")
        {
            duplicada = erro.TableName == "presenca" && erro.ConstraintName == "presenca_pkey";
            if (!duplicada) return 13;
            Console.WriteLine($"duplicada={erro.SqlState} regra={erro.ConstraintName}");
        }
        int manha = await Contar(c, "manha"), tarde = await Contar(c, "tarde");
        Console.WriteLine($"manhã={manha} tarde={tarde}");
        return (repetir, duplicada, manha, tarde) switch
        {
            (false, false, 3, 2) => 0,
            (true, true, 2, 2) => 12,
            _ => 13
        };
    }
}
```

`Gravar` devolve o número de linhas afetadas quando o comando fornece essa contagem. Os marcadores `$1` e `$2` recebem valores separados do texto SQL, na ordem em que adicionamos os parâmetros. O driver recebe nomes como dados. Já a escolha entre duas tabelas em `Contar` usa dois textos fixos. Um parâmetro de valor não vira um nome de tabela por vontade do chamador.

O `count(*)` de PostgreSQL é inteiro de 64 bits. Sabemos que cada cenário tem poucas inscrições e fazemos a conversão explícita. Um relatório de bilhões de linhas deveria manter `long`.

`Preparar` é infraestrutura de exercício. Ele apaga os recibos daquele turno antes das presenças porque há uma referência entre as tabelas. A abertura e a confirmação da transação fazem as três operações constituírem uma única mudança. Vamos testar essa propriedade na próxima aula. Os turnos `manha` e `tarde` são de uso exclusivo desta prova. Evite disparar o mesmo roteiro em duas janelas ao mesmo tempo. `IF NOT EXISTS` cria tabelas ausentes, mas não corrige uma definição antiga.

**Em `Escala/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: acesso papel");
```

**Por**

```csharp
if (args is ["inscricao", "repetir" or "nova"])
    return await Dados.Inscrever(fonte, args[1] == "repetir");

Console.Error.WriteLine("Uso: acesso papel | inscricao repetir|nova");
```

## A falha que protege a contagem

O banco da primeira aula deve estar pronto. Se parou a bancada, use `./m up`. A primeira execução instala as tabelas. Faça as previsões antes de olhar o resultado.

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Escala -c Release -- inscricao repetir
echo "$?"
docker compose run --rm -T dev dotnet run --project Escala -c Release -- inscricao nova
echo "$?"
```

```text
duplicada=23505 regra=presenca_pkey
manhã=2 tarde=2
12
manhã=3 tarde=2
0
```

`23505` é o código SQLSTATE para violação de unicidade. O 12 é uma decisão da nossa ferramenta de linha de comando. Exigimos que a falha venha da chave `presenca_pkey` na tabela `presenca`. Se o banco ignorar a duplicidade com `ON CONFLICT DO NOTHING`, as contagens continuarão em duas e duas, mas não haverá exceção. O ensaio devolverá 13. Se você trocar Lia por Ana apenas no ramo de `inscricao repetir`, o comando também devolverá 13, dessa vez com três inscrições pela manhã. Um vem do servidor, o outro é o estado que o Bash recebeu. O primeiro ensaio deixa duas pessoas na manhã. A tentativa seguinte prepara as mesmas duas e acrescenta Bia. Compare também o turno da tarde. A resposta ficaria incompleta se só verificássemos o total do dia.

Confira o resultado sem passar pelo método de contagem. Ainda é a forma extensa de executar SQL da aula anterior.

```bash
# Máquina A
docker compose exec -T db sh -ec 'export PGPASSWORD="$ESCALA_CHAVE"; exec psql -X -h 127.0.0.1 -U plantao -d feira -v ON_ERROR_STOP=1 "$@"' sh -c 'SELECT turno, pessoa, ativa FROM presenca ORDER BY turno, pessoa;'
```

Agora acrescente a ação ao despachante e repita as medições. O atalho encaminha o argumento. O tratamento de duplicidade continua no programa.

**Em `m`, substitua**

```bash
  help) echo "init | up | sql | acesso | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "init | up | sql | acesso | inscricao | dotnet | shell | down" ;;
  inscricao) escala inscricao "$@" ;;
```

```bash
# Máquina A
./m inscricao repetir
echo "$?"
./m inscricao nova
echo "$?"
```

## Sua vez

Tente incluir um recibo para alguém ausente da lista. O que precisaria mudar para esse mesmo nome ser aceito em outro turno? E se o erro fosse no motivo?

```bash
# Máquina A
./m sql -c "INSERT INTO recibo VALUES ('manha', 'Ivo', 'fim');"
echo "$?"
./m sql -c "INSERT INTO recibo VALUES ('manha', 'Lia', ' ');"
echo "$?"
./m sql -c "SELECT count(*) FROM recibo WHERE turno IN ('manha','tarde');"
```

### Depois da tentativa

O primeiro comando falha pela chave estrangeira. Não existe o par manhã e Ivo. O segundo encontra a presença, mas esbarra na condição do motivo. Os dois comandos devem ter resultado não zero. A consulta final restringe a contagem aos dois turnos preparados pelo exercício e deve devolver zero mesmo se já houver recibos de outras aulas.

Um ponto sutil para levar para casa. Um recibo de Lia com motivo preenchido passaria nessas verificações mesmo com a presença ainda ativa. Quem garante que as duas mudanças caminham juntas?

[Voltar ao sumário](Sum%C3%A1rio.md)
