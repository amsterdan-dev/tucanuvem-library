# 13. Duas edições da mesma legenda

Duas pessoas revisam a etiqueta de Vento. Uma sugere “Brisa”. Outra sugere “Sopro”. Ambas abriram a revisão 1 antes de começar. A primeira mudança confirmada leva a revisão para 2. O que deve acontecer à outra ideia?

## Separe permissão e atualidade

Só editores podem propor a mudança. Mesmo um editor precisa dizer qual versão estava vendo. Se outro trabalho tiver chegado antes, a próxima decisão deve partir do conteúdo mais recente. Um “salvo com sucesso” para as duas pessoas esconderia a perda de uma proposta.

Chamaremos a operação de escrita de [mutação](https://graphql.org/learn/mutations/). Em GraphQL, os campos da raiz de uma mesma mutação executam em sequência. Os dois editores enviam documentos separados. A execução de um documento não organiza a fila global da galeria.

## Ponha a condição dentro do UPDATE

Em `aulas/13.cs` prepare o esquema antes de disparar as operações. Entregue a autorização pelo contexto controlado pelo teste. Recuse o visitante antes de abrir a conexão. O capítulo isola a escrita num esquema do exercício. A rota pública da inauguração continuará oferecendo leitura.

Use a condição `revisao=$3` na mesma instrução que incrementa a versão. Assim, sob o comportamento padrão desta bancada PostgreSQL, a tentativa concorrente que encontra uma linha já alterada precisa satisfazer a condição sobre a versão atual. Uma linha alterada significa sucesso. Zero significa que a proposta não foi aplicada.

```csharp
static partial class Galeria
{
    public static async Task Aula13(bool erro, string[] args)
    {
        await MontarMostra();
        using var esquema = Atual(new Leituras());
        var edicao = new ObjectGraphType { Name = "Edicao" };
        var encontro = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int prontos = 0;
        edicao.Field<BooleanGraphType>("renomear")
            .Argument<NonNullGraphType<IntGraphType>>("id")
            .Argument<NonNullGraphType<IntGraphType>>("versao")
            .Argument<NonNullGraphType<StringGraphType>>("nome")
            .ResolveAsync(async c => {
                if (!(bool)c.UserContext["editor"]!) throw new ExecutionError("Acesso negado");
                await using var db = await Abrir();
                if (Interlocked.Increment(ref prontos) == 2) encontro.TrySetResult();
                await encontro.Task.WaitAsync(TimeSpan.FromSeconds(8));
                var n = await Alterar(db, """
                    update obra set titulo=$1, revisao=revisao+1
                    where id=$2 and (revisao=$3 or $4)
                    """, c.GetArgument<string>("nome"), c.GetArgument<int>("id"),
                    c.GetArgument<int>("versao"), erro);
                return n == 1;
            });
        esquema.Mutation = edicao;
        esquema.Initialize();
        async Task<bool?> Editar(string novo, bool editor)
        {
            var r = await new DocumentExecuter().ExecuteAsync(o => {
                o.Schema = esquema;
                o.Query = "mutation($n:String!){renomear(id:1,versao:1,nome:$n)}";
                o.Variables = new Inputs(new Dictionary<string, object?> { ["n"] = novo });
                o.UserContext = new Dictionary<string, object?> { ["editor"] = editor };
            });
            var json = JsonNode.Parse(new GraphQLSerializer().Serialize(r))!;
            if (!editor) Exigir(json["errors"] != null, "recusar visitante");
            return (bool?)json["data"]?["renomear"];
        }
        var visitante = await Editar("Invasão", false);
        var disputa = await Task.WhenAll(Editar("Brisa", true), Editar("Sopro", true));
        await using var origem = await Abrir();
        var v = (int)(await Valor(origem, "select revisao from obra where id=1"))!;
        var titulo = (string)(await Valor(origem, "select titulo from obra where id=1"))!;
        Console.WriteLine($"revisão={v} título={titulo}");
        Exigir(visitante == null && disputa.Order().SequenceEqual([false, true]) && v == 2 &&
            titulo == (disputa[0] == true ? "Brisa" : "Sopro"), "aceitar uma única revisão concorrente");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 13 aula
docker compose run --rm -T dev bash montar 13 erro

./m aula 13
./m erro 13
docker compose run --rm -T dev bash validar 13
```

## Faça os dois chegarem à porta

`TaskCompletionSource` segura o primeiro editor até o segundo ter uma conexão aberta. A espera tem limite para transformar uma preparação quebrada em falha visível. Um atraso fixo seria um palpite sobre a velocidade do computador. Esta barreira pertence ao teste. Retire-a do desenho da aplicação real.

O resultado válido tem uma resposta verdadeira, outra falsa e revisão final 2. O nome pode ser Brisa ou Sopro. O teste confere se o texto corresponde à proposta que venceu. A variante defeituosa ignora a revisão com o último parâmetro da instrução. As duas tentativas conseguem escrever e o número chega a 3.

## Construa a tela de conflito

Ao receber falso, consulte a versão atual, preserve a sugestão local e permita que a pessoa compare os dois textos. Evite reenviar automaticamente a mesma proposta com a nova versão. Isso produziria a sobrescrita que acabamos de impedir.

Um contrato mais rico poderia devolver um resultado tipado com revisão atual, motivo e opção de nova leitura. Antes de expor esses detalhes, decida se a pessoa pode conhecer a obra. O contexto de teste apenas simula a identidade. A integração de um provedor real fica fora da bancada.

---

[A troca de nome que quebrou o totem](12%20-%20A%20troca%20de%20nome%20que%20quebrou%20o%20totem.md) · [Sumário](Sum%C3%A1rio.md) · [A inauguração com dois clientes](14%20-%20A%20inaugura%C3%A7%C3%A3o%20com%20dois%20clientes.md)
