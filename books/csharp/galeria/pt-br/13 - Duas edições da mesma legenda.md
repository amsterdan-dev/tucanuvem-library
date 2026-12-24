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
        int prontos = 0, acessos = 0;
        async Task<NpgsqlConnection> ParaEditor(bool editor)
        {
            if (!editor) throw new ExecutionError("Acesso negado");
            Interlocked.Increment(ref acessos);
            return await Abrir();
        }
        var ficha = new ObjectGraphType<(string Nome, int Revisao)> { Name = "FichaEditorial" };
        ficha.Field<StringGraphType>("nome").Resolve(c => c.Source.Nome);
        ficha.Field<IntGraphType>("revisao").Resolve(c => c.Source.Revisao);
        ((ObjectGraphType)esquema.Query).Field("ficha", ficha)
            .Argument<NonNullGraphType<IntGraphType>>("id").ResolveAsync(async c => {
                await using var db = await ParaEditor((bool)c.UserContext["editor"]!);
                await using var cmd = Comando(db, "select titulo,revisao from obra where id=$1",
                    c.GetArgument<int>("id"));
                await using var r = await cmd.ExecuteReaderAsync();
                if (!await r.ReadAsync()) return null;
                return (r.GetString(0), r.GetInt32(1));
            });
        edicao.Field<BooleanGraphType>("renomear")
            .Argument<NonNullGraphType<IntGraphType>>("id")
            .Argument<NonNullGraphType<IntGraphType>>("versao")
            .Argument<NonNullGraphType<StringGraphType>>("nome")
            .ResolveAsync(async c => {
                await using var db = await ParaEditor((bool)c.UserContext["editor"]!);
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
        async Task<JsonNode> Pedir(string consulta, bool editor, string? novo = null, int? versao = null, int id = 1)
        {
            var r = await new DocumentExecuter().ExecuteAsync(o => {
                o.Schema = esquema;
                o.Query = consulta;
                o.Variables = new Inputs(new Dictionary<string, object?> { ["n"] = novo, ["v"] = versao, ["id"] = id });
                o.UserContext = new Dictionary<string, object?> { ["editor"] = editor };
            });
            var json = JsonNode.Parse(new GraphQLSerializer().Serialize(r))!;
            if (!editor)
                Exigir((string?)json["errors"]?[0]?["message"] == "Acesso negado" &&
                       acessos == 0 && prontos == 0, "recusar visitante");
            else if (json["errors"] != null)
                throw new Exception(novo == null ? "falha ao ler ficha" : $"falha ao propor {novo} na revisão {versao}");
            return json;
        }
        async Task<bool?> Editar(string novo, int versao, bool editor, int id = 1)
        {
            var json = await Pedir("mutation($n:String!,$v:Int!,$id:Int!){renomear(id:$id,versao:$v,nome:$n)}",
                editor, novo, versao, id);
            return (bool?)json["data"]?["renomear"];
        }
        var visitante = await Editar("Invasão", 1, false);
        const string consulta = "{ ficha(id:1){ nome revisao } }";
        await Pedir(consulta, false);
        var inicial = (await Pedir(consulta, true))["data"]!["ficha"]!;
        if ((int)inicial["revisao"]! != 1 || (string)inicial["nome"]! != "Vento")
            throw new Exception("leitura inicial");
        int lida = (int)inicial["revisao"]!;
        var disputa = await Task.WhenAll(Editar("Brisa", lida, true), Editar("Sopro", lida, true));
        var atual = (await Pedir(consulta, true))["data"]!["ficha"]!;
        await using var origem = await Abrir();
        var v = (int)(await Valor(origem, "select revisao from obra where id=1"))!;
        var titulo = (string)(await Valor(origem, "select titulo from obra where id=1"))!;
        Console.WriteLine($"disputa revisão={v} título={titulo}");
        Exigir((string)atual["nome"]! == titulo && (int)atual["revisao"]! == v &&
            visitante == null && disputa.Order().SequenceEqual([false, true]) && v == 2 &&
            titulo == (disputa[0] == true ? "Brisa" : "Sopro"), "aceitar uma única revisão concorrente");
        var nova = await Editar("Ar", (int)atual["revisao"]!, true);
        var depois = (await Pedir(consulta, true))["data"]!["ficha"]!;
        if (nova != true ||
            (int)depois["revisao"]! != 3 || (string)depois["nome"]! != "Ar")
            throw new Exception("a revisão atual precisa permitir outra edição");
        Console.WriteLine($"edição seguinte revisão={depois["revisao"]} título={depois["nome"]}");

        const string par = "{ primeira:ficha(id:1){nome revisao} segunda:ficha(id:2){nome revisao} }";
        var segunda = (await Pedir(par, true))["data"]!["segunda"]!;
        if ((string)segunda["nome"]! != "Pátio" || (int)segunda["revisao"]! != 1 ||
            await Editar("Sol", (int)segunda["revisao"]!, true, id: 2) != true)
            throw new Exception("editar a segunda obra");
        var final = (await Pedir(par, true))["data"]!;
        if (!JsonNode.DeepEquals(final["primeira"], depois) ||
            (string)final["segunda"]!["nome"]! != "Sol" || (int)final["segunda"]!["revisao"]! != 2)
            throw new Exception("a edição precisa preservar a outra obra");
        Console.WriteLine("obra 1: Ar (3), obra 2: Sol (2)");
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

O resultado válido tem uma resposta verdadeira, outra falsa e revisão 2 logo após a disputa. O nome pode ser Brisa ou Sopro. O teste confere se o texto corresponde à proposta que venceu. A variante defeituosa ignora a revisão com o último parâmetro da instrução. As duas tentativas conseguem escrever e o número chega a 3.

Uma espera de oito segundos também poderia terminar em erro. Como garantir que o visitante foi barrado? Tanto na leitura da ficha quanto na mudança do nome, procuramos “Acesso negado” e verificamos que nenhuma tentativa de abrir a conexão nem de chegar ao encontro dos editores foi contada. A identidade vem do contexto de teste.

Se o servidor sempre comparasse com a revisão 1, a disputa ainda passaria. Os dois pedidos originais enviaram exatamente esse valor. Para descobrir o engano, o teste simula a retomada de quem perdeu. As duas propostas usam a revisão de `inicial`. Depois da disputa, o editor consulta `atual` e envia `Ar` com o valor lido da ficha, agora 2. A variável `$v` leva essa revisão até a mutação. Dessa vez o servidor precisa aceitar a alteração. A última leitura mostra `Ar` na revisão 3. Compare com a variante defeituosa, que chega a 3 pelas duas escritas sobre a revisão inicial.

Separe os dois momentos na saída. No caminho correto, `disputa revisão=2` vem com o nome vencedor. A linha `edição seguinte revisão=3 título=Ar` registra a nova tentativa. Na falha, é a própria disputa que imprime revisão 3 e o programa para antes de gravar Ar.

Até aqui todas as alterações atingiram o código 1. O que aconteceria se o comando de escrita ignorasse o código enviado? Para descobrir, consulte também a ficha 2, Pátio na revisão 1. Envie o código 2 na variável `$id` e mude o nome para Sol usando a revisão lida. Com os apelidos `primeira` e `segunda`, confira as duas fichas na mesma resposta.

Depois de `./m aula 13` e antes da próxima aula, confirme o estado final no banco. Espere Ar na revisão 3 para a obra 1 e Sol na revisão 2 para a obra 2.

```bash
./m sql -c 'SELECT id, titulo, revisao FROM obra WHERE id IN (1, 2) ORDER BY id'
```

## Construa a tela de conflito

A pergunta de quem edita é `{ ficha(id:1){ nome revisao } }`. O servidor lê os dois campos na mesma consulta para evitar mostrar um nome antigo ao lado de uma versão nova. A ficha inicial informa Vento e revisão 1. Logo após a disputa e antes de enviar Ar, quem perdeu pode comparar a proposta com o nome vencedor na revisão 2. Esse é o instante da leitura guardada em `atual`, que conferimos com o registro salvo. Ao terminar a aula, uma nova consulta à ficha 1 já devolve Ar na revisão 3.

Ao receber falso, consulte a versão atual, preserve a sugestão local e permita que a pessoa compare os dois textos. Evite reenviar automaticamente a mesma proposta com a nova versão. Isso produziria a sobrescrita que acabamos de impedir.

Um contrato mais rico poderia devolver um resultado tipado com revisão atual, motivo e opção de nova leitura. Antes de expor esses detalhes, decida se a pessoa pode conhecer a obra. O contexto de teste apenas simula a identidade. A integração de um provedor real fica fora da bancada.

---

[A troca de nome que quebrou o totem](12%20-%20A%20troca%20de%20nome%20que%20quebrou%20o%20totem.md) · [Sumário](Sum%C3%A1rio.md) · [A inauguração com dois clientes](14%20-%20A%20inaugura%C3%A7%C3%A3o%20com%20dois%20clientes.md)
