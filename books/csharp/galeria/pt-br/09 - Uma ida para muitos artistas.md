# 9. Uma ida para muitos artistas

A voluntária encontrou um jeito de economizar viagens. Antes de caminhar até o arquivo de artistas, recolhe os pedidos de toda a sala. Recebe três papéis, com os números 7, 8 e 7. Volta com apenas duas pastas.

## O perigo está na volta

O banco entrega 8 e depois 7. A primeira obra é da artista 7. Se emparelharmos as duas listas pela posição, Bia receberá crédito por Vento e ainda faltará um nome no fim.

Monte uma tabela por chave. Em 8 guarde Bia. Em 7 guarde Luz. Volte aos pedidos originais e leia em voz alta os nomes na ordem 7, 8, 7.

![Uma leitura devolve três obras. A segunda devolve duas artistas em ordem inversa. O mapa por identificador recompõe Luz, Bia e Luz.](imagens/lote.png)

## Entregue uma promessa em aulas/09.cs

O [DataLoader do GraphQL.NET](https://graphql-dotnet.github.io/docs/guides/dataloader/) permite que o resolver registre uma chave e devolva uma representação do resultado pendente. O executor avança pelas funções daquele nível e pode despachar o grupo. Se uma função bloqueasse esperando seu próprio resultado antes de registrar as outras, perderíamos a oportunidade de juntar os pedidos.

Em `UserContext` guarde um carregador para a duração da operação. A região protegida por `lock` inclui só a obtenção ou criação da instância. O acesso ao PostgreSQL fica de fora. Use o identificador da artista em `LoadAsync`. Compare isso com criar uma instância por obra.

```csharp
static partial class Galeria
{
    static ObjectGraphType<Obra> ComAutoria(Leituras bd, bool separar = false)
    {
        var tipo = Etiqueta();
        tipo.Field<StringGraphType>("autoria").Resolve(c => {
            var chave = separar ? "autoria:" + c.Source.Id : "autoria";
            BatchDataLoader<int, string> lote;
            lock (c.UserContext)
            {
                if (!c.UserContext.TryGetValue(chave, out var existente))
                    c.UserContext[chave] = existente =
                        new BatchDataLoader<int, string>((ids, ct) => bd.Nomes(ids));
                lote = (BatchDataLoader<int, string>)existente!;
            }
            return lote.LoadAsync(c.Source.Artista);
        });
        return tipo;
    }

    public static async Task Aula09(bool erro, string[] args)
    {
        await MontarMostra();
        var bd = new Leituras();
        var raiz = new ObjectGraphType { Name = "Consulta" };
        raiz.Field("obras", new ListGraphType(ComAutoria(bd, erro)))
            .ResolveAsync(async _ => await bd.Listar());
        using var esquema = new Schema { Query = raiz };
        var r = await Executar(esquema, "{ obras { titulo autoria } }");
        if (!TitulosCorretos(r)) throw new Exception("lista em lote incorreta");
        var nomes = r["data"]!["obras"]!.AsArray().Select(o => (string?)o!["autoria"]);
        Console.WriteLine($"SQL={bd.Total}");
        Exigir(bd.Total == 2 && nomes.SequenceEqual(["Luz", "Bia", "Luz"]),
            "resolver três autorias com dois comandos");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 09 aula
docker compose run --rm -T dev bash montar 09 erro

./m aula 09
./m erro 09
docker compose run --rm -T dev bash validar 09
```

## Confira as duas promessas

Reaproveite `TitulosCorretos` antes de comparar as autorias. Se alguém trocar os títulos de Vento e Riacho, ambas as pontas ainda mostrarão Luz. O contador cai de quatro para dois. A sequência permanece Luz, Bia, Luz. O defeito usa uma chave diferente para cada instância do carregador. As pessoas continuam vendo os mesmos nomes, mas voltamos a quatro comandos. O teste de conteúdo isolado deixaria a regressão passar.

Imagine que alguém proponha uma instância estática para reunir pedidos de todos os visitantes. Além de guardar resultados antigos, poderíamos reutilizar uma resposta calculada com outra permissão. Um carregador por operação delimita a reutilização. Se dentro da operação houver visões diferentes por idioma ou permissão, inclua essa diferença na chave ou separe os carregadores.

## Compare com uma junção

Para uma tela fixa que sempre pede artista, uma consulta com `JOIN` pode resolver tudo em uma ida. Aqui queremos conservar o caso de títulos sem autoria e estudar o trabalho originado por campos independentes. Em uma lista muito grande, dois comandos também podem devolver dados demais. Antes de declarar vitória, vamos limitar quantas obras podem atravessar a porta.

---

[A fila de consultas no banco](08%20-%20A%20fila%20de%20consultas%20no%20banco.md) · [Sumário](Sum%C3%A1rio.md) · [O último quadro da página](10%20-%20O%20%C3%BAltimo%20quadro%20da%20p%C3%A1gina.md)
