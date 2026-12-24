# 8. A fila de consultas no banco

A galeria abriu três salas. O guia pede uma vez a lista de obras com autoria. Uma pessoa olhando a rede conta uma requisição. Outra, olhando o banco, conta quatro consultas. Como as duas podem estar certas?

## Conte antes de otimizar

Faça o percurso em papel. Ler as três obras custa uma consulta. A primeira traz o código de artista 7, a segunda traz 8 e a terceira traz 7 novamente. Se cada obra abrir sua própria pasta de autoria, faremos mais três consultas. Com N obras, temos **N + 1** operações.

| Seleção | Lista | Autorias individuais | Total |
| --- | --- | --- | --- |
| Título | 1 | 0 | 1 |
| Título e autoria | 1 | 3 | 4 |

## Monte a medição em aulas/08.cs

Confira `echo "$COMPOSE_PROJECT_NAME"` com a anotação do capítulo 1 e localize o serviço `db` em `docker compose ps`. Esta aula e as seguintes recriam as tabelas de estudo em cada execução.

Crie duas tabelas no banco isolado. Mantenha a obra 4 fora da leitura pública já no SQL. `Leituras` incrementa o contador logo antes de cada comando de leitura. A preparação das tabelas fica fora da medida. Use `Interlocked` porque funções irmãs podem avançar ao mesmo tempo. Cada operação toma sua própria conexão e a devolve no fim.

A consulta de artistas já aceita uma coleção. Nesta primeira rodada envie apenas um código por vez. Leia o comportamento de parâmetros em [Npgsql](https://www.npgsql.org/doc/basic-usage.html). Em `Comando`, o laço cria um parâmetro por argumento. Em `Listar`, `$1` recebe o último código já visto e `$2` recebe o limite. Em `Nomes`, `$1` recebe o vetor inteiro de identificadores distintos. Com `id = any($1)` o banco procura as linhas cujo código aparece no vetor. Os valores seguem separados do texto da instrução SQL. Observe também que ordenamos os artistas em sentido inverso para a próxima aula.

```csharp
static partial class Galeria
{
    static async Task MontarMostra()
    {
        await using var db = await Abrir();
        await Alterar(db, """
            drop table if exists obra, artista;
            create table artista(id int primary key, nome text not null);
            insert into artista values(7,'Luz'),(8,'Bia');
            create table obra(id int primary key, titulo text not null,
                artista int references artista(id) not null, publica bool not null, revisao int default 1);
            """);
        foreach (var o in obras)
            await Alterar(db, "insert into obra(id,titulo,artista,publica) values($1,$2,$3,$4)",
                o.Id, o.Titulo, o.Artista, o.Publica);
    }
    sealed class Leituras
    {
        public int Total;
        public async Task<List<Obra>> Listar(int depois = 0, int limite = 10)
        {
            await using var db = await Abrir();
            await using var cmd = Comando(db, """
                select id,titulo,artista,publica from obra
                where publica and id > $1 order by id limit $2
                """, depois, limite);
            Interlocked.Increment(ref Total);
            await using var linhas = await cmd.ExecuteReaderAsync();
            var lista = new List<Obra>();
            while (await linhas.ReadAsync())
                lista.Add(new(linhas.GetInt32(0), linhas.GetString(1), linhas.GetInt32(2), true));
            return lista;
        }

        public async Task<IDictionary<int, string>> Nomes(IEnumerable<int> ids)
        {
            await using var db = await Abrir();
            await using var cmd = Comando(db,
                "select id,nome from artista where id = any($1) order by id desc", ids.Distinct().ToArray());
            Interlocked.Increment(ref Total);
            await using var linhas = await cmd.ExecuteReaderAsync();
            var mapa = new Dictionary<int, string>();
            while (await linhas.ReadAsync()) mapa.Add(linhas.GetInt32(0), linhas.GetString(1));
            return mapa;
        }
    }

    static bool TitulosCorretos(JsonNode resposta) =>
        resposta["errors"] == null && resposta["data"]?["obras"] is JsonArray lista &&
        lista.Select(o => (string?)o?["titulo"]).SequenceEqual(["Vento", "Pátio", "Riacho"]);

    public static async Task Aula08(bool erro, string[] args)
    {
        await MontarMostra();
        var bd = new Leituras();
        var tipo = Etiqueta();
        tipo.Field<StringGraphType>("autoria").ResolveAsync(async c =>
            (await bd.Nomes([c.Source.Artista]))[c.Source.Artista]);
        var raiz = new ObjectGraphType { Name = "Consulta" };
        raiz.Field("obras", new ListGraphType(tipo)).ResolveAsync(async _ => {
            var lista = await bd.Listar();
            if (erro) await bd.Nomes(lista.Select(o => o.Artista));
            return lista;
        });
        using var esquema = new Schema { Query = raiz };
        var curta = await Executar(esquema, "{ obras { titulo } }");
        if (!TitulosCorretos(curta)) throw new Exception("lista simples incorreta");
        var curtas = bd.Total;
        bd.Total = 0;
        var r = await Executar(esquema, "{ obras { titulo autoria } }");
        Console.WriteLine($"SQL simples={curtas} com autoria={bd.Total}");
        if (!TitulosCorretos(r) || !r["data"]!["obras"]!.AsArray()
            .Select(o => (string?)o!["autoria"]).SequenceEqual(["Luz", "Bia", "Luz"]))
            throw new Exception("lista com autoria incorreta");
        Exigir(curtas == 1 && bd.Total == 4, "poupar o banco sem autoria");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 08 aula
docker compose run --rm -T dev bash montar 08 erro

./m aula 08
./m erro 08
docker compose run --rm -T dev bash validar 08
```

## Confira a fonte

```bash
docker compose exec -T db psql -U postgres -d mostra -v ON_ERROR_STOP=1 -c "select id,artista from obra where publica order by id"
./m sql -c "select id,artista from obra where publica order by id"
```

Contar comandos sem conferir o que foi entregue pode premiar uma lista errada. Primeiro procuramos Vento, Pátio e Riacho nessa ordem nas duas seleções. Na segunda, Luz, Bia e Luz precisam acompanhar as obras certas. Só então comparamos o custo.

A variante correta dá `simples=1 com autoria=4`. A falha antecipa os nomes mesmo quando o guia não os pediu, resultando em dois e cinco. Remover essa antecipação recupera a primeira economia. Ainda sobra o custo de uma consulta por obra quando alguém pede os nomes.

## Escolha o que medir em serviço

O contador registra comandos de leitura emitidos por essas funções. Ele não representa pacotes de rede, tempo na fila da conexão nem duração de cada consulta. Rodar três comandos concorrentemente pode esconder parte da espera na tela e manter a pressão no banco.

Pense em um relatório com 500 linhas. Com o mesmo desenho, quantas consultas adicionais surgiriam? Quinhentas. A próxima etapa vai conservar a liberdade de pedir ou omitir a autoria e reunir as chaves antes da segunda ida ao banco.

---

[A etiqueta que pode faltar](07%20-%20A%20etiqueta%20que%20pode%20faltar.md) · [Sumário](Sum%C3%A1rio.md) · [Uma ida para muitos artistas](09%20-%20Uma%20ida%20para%20muitos%20artistas.md)
