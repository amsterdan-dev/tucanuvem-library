# 8. Quem pode repetir o pedido

A padaria pediu um arquivo com as vendas do caixa 7. Antes de receber a resposta, o computador perdeu a conexão. A atendente está com o dedo sobre o botão pela segunda vez. Criar outro arquivo custa processamento. Como distinguir a repetição do pedido anterior de um pedido novo?

## Faça uma etiqueta antes da primeira tentativa

Escolha uma chave para a intenção de exportar. A mesma intenção mantém a chave mesmo se a resposta sumir. Uma intenção nova ganha outra. O [RFC 9110](https://www.rfc-editor.org/rfc/rfc9110.html#section-9.2.2) chama de idempotente um método cujo efeito pretendido se mantém após várias requisições idênticas. POST não oferece essa garantia por padrão. Vamos combiná-la para esta operação com o campo `Idempotency-Key`.

| Parceiro | Chave | Caixa | Decisão |
| --- | --- | ---: | --- |
| Padaria | turno7 | 7 | Aceitar e registrar o pedido |
| Padaria | turno7 | 7 | Retornar a mesma operação |
| Padaria | turno7 | 8 | Recusar o conflito |
| Outra loja | turno7 | 7 | Intenção independente |

Vamos conferir as três primeiras linhas por HTTP nesta aula. O endereço em `Location` é um recibo. A rota que permite consultá-lo só entra na aula 10 com `Acompanhar`. Lá também conferimos a última regra da tabela com a chave `manha` e dois parceiros. Mesmo com o mesmo caixa e a mesma chave, as lojas recebem números diferentes.

Nosso exemplo identifica a padaria no servidor. O contrato completo precisaria extrair a loja de uma identidade já verificada. Deixar o chamador escolher livremente o parceiro destruiria a separação que a chave composta pretende oferecer.

## Faça o banco arbitrar a chegada

No terminal da pasta do projeto, rode `echo "$COMPOSE_PROJECT_NAME"` e compare com o nome anotado na aula 1. Confira os serviços dessa bancada com `docker compose ps`. Se o nome estiver vazio ou diferente, volte à configuração da aula 1 antes de gravar. Todas as cópias chamam o banco de `relatorios`.

Confira o destino da ligação antes de executar. As aulas de gravação usam o PostgreSQL descartável do Compose. `Preparar` esvazia a tabela do ensaio e reinicia a numeração. Não use esse procedimento em uma base compartilhada com outras pessoas.

```bash
docker compose up -d --wait db
docker compose exec -T db psql -U postgres -d relatorios -v ON_ERROR_STOP=1 -c 'SELECT current_database()'
./m sql -c 'SELECT current_database()'
```

`exec` abre o cliente do banco no serviço que já está de pé. O parâmetro `-d` escolhe a base. `ON_ERROR_STOP` faz o cliente sinalizar o erro de um comando. A aplicação usa o [Npgsql](https://www.npgsql.org/doc/basic-usage.html) com a variável `PG` informada pelo Compose.

Em `aulas/08.cs`, comece pela regra `UNIQUE(parceiro,chave)`. Consultar primeiro e inserir depois deixaria um intervalo no qual duas chamadas poderiam receber a mesma resposta “ainda não existe”. A restrição torna impossível conservar duas linhas para o mesmo par.

```csharp
static partial class Conector
{
    record Pedido(int Caixa);
    static async Task<NpgsqlConnection> Abrir()
    {
        var db = new NpgsqlConnection(Environment.GetEnvironmentVariable("PG"));
        await db.OpenAsync();
        return db;
    }

    static async Task Preparar()
    {
        await using var db = await Abrir();
        const string sql = """
            CREATE TABLE IF NOT EXISTS pedidos (
                id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                parceiro text NOT NULL, chave text NOT NULL, caixa integer NOT NULL,
                progresso int NOT NULL DEFAULT 0, geracao int NOT NULL DEFAULT 0,
                ate timestamptz, UNIQUE(parceiro,chave));
            ALTER TABLE pedidos ADD COLUMN IF NOT EXISTS resultado text;
            ALTER TABLE pedidos ADD COLUMN IF NOT EXISTS corpo_aviso bytea;
            ALTER TABLE pedidos ADD COLUMN IF NOT EXISTS avisado boolean NOT NULL DEFAULT false;
            TRUNCATE pedidos RESTART IDENTITY
            """;
        await using var cmd = new NpgsqlCommand(sql, db);
        await cmd.ExecuteNonQueryAsync();
    }

    static async Task<int?> Guardar(string parceiro, string chave, int caixa, bool confundir = false)
    {
        await using var db = await Abrir();
        const string sql = """
            INSERT INTO pedidos(parceiro,chave,caixa) VALUES ($1,$2,$3)
            ON CONFLICT (parceiro,chave) DO UPDATE SET chave=excluded.chave
            WHERE pedidos.caixa=excluded.caixa OR $4 RETURNING id
            """;
        await using var cmd = new NpgsqlCommand(sql, db);
        cmd.Parameters.AddWithValue(parceiro);
        cmd.Parameters.AddWithValue(chave);
        cmd.Parameters.AddWithValue(caixa);
        cmd.Parameters.AddWithValue(confundir);
        return (int?)await cmd.ExecuteScalarAsync();
    }

    static void Solicitar(WebApplication app, bool confundir = false)
    {
        app.MapPost("/exportacoes", async (Pedido pedido, HttpRequest req) =>
        {
            string chave = req.Headers["Idempotency-Key"].ToString();
            if (chave.Length is < 1 or > 80 || chave.Any(c => !char.IsAsciiLetterOrDigit(c)))
                return Results.BadRequest();
            if (pedido.Caixa is < 1 or > 99) return Results.BadRequest();
            var id = await Guardar("padaria", chave, pedido.Caixa, confundir);
            return id is int n ? Results.Accepted($"/operacoes/{n}", new { id = n })
                               : Results.Conflict();
        });
    }

    public static async Task Aula08(bool erro, string[] args)
    {
        await Preparar();
        await using var app = Servidor();
        Solicitar(app, erro);
        using var http = await Cliente(app);
        http.DefaultRequestHeaders.Add("Idempotency-Key", "turno7");
        var par = await Task.WhenAll(http.PostAsJsonAsync("/exportacoes", new Pedido(7)),
                                     http.PostAsJsonAsync("/exportacoes", new Pedido(7)));
        using var a = par[0];
        using var b = par[1];
        if (a.StatusCode != HttpStatusCode.Accepted || b.StatusCode != HttpStatusCode.Accepted ||
            a.Headers.Location is null || a.Headers.Location != b.Headers.Location)
            throw new Exception("repetição");
        int id = (await a.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        int repetido = (await b.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        if (id != repetido || a.Headers.Location.OriginalString != $"/operacoes/{id}")
            throw new Exception("identificadores divergentes");
        using var outro = await http.PostAsJsonAsync("/exportacoes", new Pedido(8));
        Console.WriteLine($"recibo={a.Headers.Location} conflito={(int)outro.StatusCode}");
        Exigir(outro.StatusCode == HttpStatusCode.Conflict, "chave ambígua");
    }
}
```

Para observar o banco, use o percurso com `./m` abaixo, uma linha por vez. O código 42 da execução defeituosa é esperado. Leia o resultado do primeiro `SELECT` antes de recuperar o comportamento.

Em [INSERT com ON CONFLICT](https://www.postgresql.org/docs/18/sql-insert.html), a tentativa concorrente encontra o mesmo par. A atualização só é permitida se o caixa combinado for o mesmo. `RETURNING` devolve o identificador da linha inserida ou atualizada. Se a condição impedir a atualização, a consulta não devolve identificador. É o conflito 409. Atualizar a chave para o próprio valor simplifica obter o identificador, mas ainda custa escrita e pode acionar gatilhos. Com repetição frequente, compare com um caminho que leia o registro existente e trate disputas explicitamente.

```bash
docker compose run --rm -T dev bash montar 08 aula
docker compose run --rm -T dev bash montar 08 erro

./m aula 08
./m erro 08
./m sql -c 'SELECT id, parceiro, chave, caixa FROM pedidos'
./m aula 08
./m sql -c 'SELECT id, parceiro, chave, caixa FROM pedidos'
docker compose run --rm -T dev bash validar 08
```

As duas primeiras requisições são disparadas antes de esperar o conjunto. Ambas precisam receber 202 com o mesmo endereço e o mesmo número no corpo. O número também precisa encerrar o caminho indicado em `Location`. A terceira muda o caixa e conserva a chave. No defeito ela recebe 202 e o recibo alheio. Logo após `./m erro 08` e de novo após `./m aula 08`, compare o código da terceira chamada com a linha preservada no banco. Espere 202 no defeito e 409 na recuperação. Cada rodada limpa e repõe os dados. A ordem das duas requisições concorrentes pode variar. Compare o número do recibo com o da linha da mesma rodada, sem exigir que comece em 1. Uma única linha pode ocultar uma resposta errada à terceira chamada.

## Qual igualdade prometemos

Aqui a intenção só depende do caixa. Se amanhã ela incluir intervalo, formato e fuso horário, compare todos os campos relevantes normalizados. Não basta comparar os bytes de documentos JSON se o acordo permite trocar a ordem dos campos. Defina também por quanto tempo a chave fica guardada e quanto o parceiro pode esperar para tentar de novo.

**Oficina.** Um site de cursos usa o código da turma como chave global de inscrição. O que acontece quando a segunda pessoa se inscreve?

**Conferência.** Duas intenções independentes colidem. Delimite quem pede, o que deseja e a vida da chave. Na próxima aula uma única chamada transportará várias intenções. Precisaremos saber qual delas foi recusada.

---

[O último dia da versão antiga](07%20-%20O%20%C3%BAltimo%20dia%20da%20vers%C3%A3o%20antiga.md) · [Sumário](Sum%C3%A1rio.md) · [Um lote com duas recusas](09%20-%20Um%20lote%20com%20uma%20linha%20recusada.md)
