# 6. Uma obra ainda em segredo

A equipe cobre uma gravura com um pano. A inauguração da sala surpresa será amanhã. Hoje o catálogo mostra três trabalhos. Um visitante ainda tem o endereço da quarta peça que circulou por engano. O que acontece se ele abrir a ficha?

## Procure todas as entradas

Escreva o caminho pela lista e o caminho pelo código. Os dois chegam à mesma coleção. Se a regra morar apenas dentro da lista, conhecer o código basta para passar por fora dela.

Comece pela decisão em palavras. A equipe pode ver as quatro obras. Uma pessoa do público só pode ver as que já foram liberadas. Para essa pessoa, consultar o número reservado deve ter a mesma aparência de consultar um número ausente. Não informe o título nem ofereça confirmação de que o número pertence à surpresa.

## Aplique a decisão antes de procurar

Em `aulas/06.cs` escreva `Visiveis`. Faça a lista e o detalhe selecionarem a partir dela. Depois construa uma variante em que o detalhe começa pelas quatro obras para testar a fronteira que acabamos de desenhar.

No mesmo pedido peça a lista e o detalhe com o apelido `reservada`. Assim conseguimos observar um eventual desacordo com a mesma identidade de teste e a mesma coleção.

```csharp
static partial class Galeria
{
    static IEnumerable<Obra> Visiveis(bool equipe) => obras.Where(o => equipe || o.Publica);

    static Schema Exposicao(bool equipe, bool atalho, ObjectGraphType<Obra> tipo)
    {
        var raiz = new ObjectGraphType { Name = "Consulta" };
        raiz.Field("obras", new ListGraphType(tipo)).Resolve(c => Visiveis(equipe));
        raiz.Field("obra", tipo).Argument<NonNullGraphType<IntGraphType>>("id")
            .Resolve(c => (atalho ? obras : Visiveis(equipe))
                .SingleOrDefault(o => o.Id == c.GetArgument<int>("id")));
        return new Schema { Query = raiz };
    }

    public static async Task Aula06(bool erro, string[] args)
    {
        const string q = "{ obras { id } reservada:obra(id:4){ titulo } }";
        using var publico = Exposicao(false, erro, Etiqueta());
        using var interno = Exposicao(true, false, Etiqueta());
        var fora = await Executar(publico, q);
        var dentro = await Executar(interno, q);
        var a = fora["data"]!.AsObject();
        var b = dentro["data"]!.AsObject();
        static int[] Ids(JsonObject dados) => dados["obras"]!.AsArray()
            .Select(o => (int)o!["id"]!).Order().ToArray();
        Exigir(fora["errors"] == null && dentro["errors"] == null &&
            Ids(a).SequenceEqual([1, 2, 3]) && Ids(b).SequenceEqual([1, 2, 3, 4]) &&
            a.ContainsKey("reservada") && a["reservada"] == null
            && (string)b["reservada"]!["titulo"]! == "Amanhã", "respeitar o embargo também pelo código");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 06 aula
docker compose run --rm -T dev bash montar 06 erro

./m aula 06
./m erro 06
docker compose run --rm -T dev bash validar 06
```

## Não confunda a prova com identificação de pessoas

Nosso programa constrói uma instância de teste para o público e outra para a equipe. O booleano `equipe` vem da preparação controlada pelo servidor. A tela não tem um argumento que a transforme em curadora. Um servidor compartilhado precisa derivar a autorização da identidade verificada de cada requisição, mantendo dados da pessoa fora de qualquer esquema compartilhado entre visitantes.

A [orientação de autorização do GraphQL](https://graphql.org/learn/authorization/) ajuda a decidir onde manter a regra quando surgem outros caminhos, como uma aplicação interna ou uma exportação. Vamos usar uma condição de visibilidade também no SQL. Restringir o conjunto perto dos dados evita levar material desnecessário para a aplicação.

A lista pública poderia trazer as obras 1, 2 e 4. Ela teria o tamanho esperado e mostraria a peça em embargo. Conferimos os códigos de cada lista. Para o detalhe público exigimos que a resposta traga o apelido `reservada` com valor nulo e nenhuma falha de execução. Um erro de servidor que apagasse o detalhe também seria um resultado ruim.

## Teste o que parece protegido

Na falha a lista pública continua perfeita. O detalhe entrega “Amanhã”. Confira `reservada` tanto com a identidade de visitante quanto com a da equipe. Se alguém simplesmente retirar a obra da memória, o controle positivo da equipe também falhará.

Transfira a experiência para arquivos de duas equipes. Liste busca, detalhe, recomendação, exportação e acesso por um campo aninhado. Para cada caminho escolha um arquivo da equipe certa e outro da equipe vizinha. Um teste que só verifica a negação deixa passar uma implementação que esconde tudo.

---

[Variáveis, apelidos e erros](05%20-%20Vari%C3%A1veis%2C%20apelidos%20e%20erros.md) · [Sumário](Sum%C3%A1rio.md) · [A etiqueta que pode faltar](07%20-%20A%20etiqueta%20que%20pode%20faltar.md)
