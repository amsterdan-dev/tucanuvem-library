# 12. A troca de nome que quebrou o totem

As etiquetas da exposição agora vão chamar o título de “nome”. A equipe do celular consegue publicar uma atualização hoje. O totem da entrada só recebe uma visita técnica por semestre. É possível mudar o vocabulário sem deixar a parede em branco?

## Guarde o pedido antigo

Copie o documento do totem para uma constante antes de mudar qualquer tipo. Guarde também uma resposta de referência. Se atualizarmos o pedido de teste junto com a API, o teste passará e o aparelho instalado continuará enviando uma pergunta que já não existe.

O novo guia precisa de `nome`, `autoria` e `cursor`. O totem continua pedindo `titulo` com o tamanho padrão da lista. A compatibilidade inclui os valores padrão que aparecem quando alguém omite um argumento.

## Ofereça duas entradas para a mesma informação

Em `aulas/12.cs` use o ponto de extensão de `Vitrine` para acrescentar um campo antes de inicializar o esquema. O valor dos dois campos vem da mesma propriedade da obra. Marque o antigo com o motivo da descontinuação. Na variante defeituosa faça somente a troca de nome.

```csharp
static partial class Galeria
{
    const string Totem = "{ obras { titulo } }";
    const string RespostaTotem = """
        {"data":{"obras":[{"titulo":"Vento"},{"titulo":"Pátio"}]}}
        """;
    const string Guia = "{ obras(primeiras:3){ nome autoria cursor } }";
    static bool Cursores(JsonNode resposta) => resposta["errors"] == null &&
        resposta["data"]!["obras"]!.AsArray().Select(o => Codigo((string)o!["cursor"]!))
            .SequenceEqual([1, 2, 3]);
    static Schema Atual(Leituras bd, bool retirar = false) => Vitrine(bd, ajustar: tipo => {
        var anterior = tipo.GetField("titulo")!;
        if (retirar) anterior.Name = "nome";
        else
        {
            anterior.DeprecationReason = "Prefira nome";
            tipo.Field<NonNullGraphType<StringGraphType>>("nome").Resolve(c => c.Source.Titulo);
        }
    });

    public static async Task Aula12(bool erro, string[] args)
    {
        await MontarMostra();
        using var v1 = Vitrine(new Leituras());
        using var v2 = Atual(new Leituras(), erro);
        var antes = await Executar(v1, Totem);
        var agora = await Executar(v2, Totem);
        var guia = await Executar(v2, Guia);
        var referencia = JsonNode.Parse(RespostaTotem);
        Exigir(JsonNode.DeepEquals(antes, referencia) && JsonNode.DeepEquals(agora, referencia) &&
            Cursores(guia) &&
            (string)guia["data"]!["obras"]![0]!["nome"]! == "Vento",
            "preservar o pedido gravado no totem");
        var catalogo = await Executar(v2, """
            { __type(name:"Obra") { fields(includeDeprecated:true) { name isDeprecated deprecationReason } } }
            """);
        if (catalogo["errors"] != null) throw new Exception("consulta ao esquema");
        var campos = catalogo["data"]!["__type"]!["fields"]!.AsArray();
        var antigo = campos.Single(c => (string?)c!["name"] == "titulo")!;
        var novo = campos.Single(c => (string?)c!["name"] == "nome")!;
        if (!(bool)antigo["isDeprecated"]! || (string?)antigo["deprecationReason"] != "Prefira nome" ||
            (bool)novo["isDeprecated"]!)
            throw new Exception("aviso de migração");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 12 aula
docker compose run --rm -T dev bash montar 12 erro

./m aula 12
./m erro 12
docker compose run --rm -T dev bash validar 12
```

O guia funciona mesmo na variante defeituosa. Para o totem, a validação recusa `titulo` antes de consultar a gravura. Com os dois campos presentes, `DeepEquals` compara cada versão com `RespostaTotem`, onde preservamos Vento e Pátio. Se o padrão de `Vitrine` cair de duas obras para uma, as duas versões continuam iguais entre si e ambas quebram o pedido instalado. Por isso a resposta de referência fica separada da execução. A comparação considera a estrutura JSON e a ordem dos elementos da lista.

## Veja o aviso pelo lado do cliente

Encontre em `Aula12` a consulta de inspeção da variável `catalogo`. Leia a versão formatada abaixo e procure no resultado da execução os campos do tipo `Obra`. A opção `includeDeprecated:true` inclui na lista os campos que já têm um sucessor recomendado.

```graphql
{
  __type(name: "Obra") {
    fields(includeDeprecated: true) {
      name
      isDeprecated
      deprecationReason
    }
  }
}
```

Confira `isDeprecated` verdadeiro em `titulo`, o motivo `Prefira nome` e a indicação falsa em `nome`. Se a equipe apagar somente o aviso, as duas telas continuarão funcionando. Quem consulta o esquema perderá a recomendação. A prova exige os três sinais. O aviso é uma ferramenta de migração. Ele não instala uma nova versão no totem. Consulte o [contrato dos tipos](https://graphql.org/learn/schema/) antes de planejar outras mudanças, especialmente novos argumentos obrigatórios.

O guia também usa o cursor de cada peça. Decodifique os três na ordem em que aparecem. Se todos trouxerem o código 2, o título e a autoria ainda parecerão certos, mas continuar depois da primeira obra fará a segunda desaparecer. Repetiremos essa prova pela rede na última aula.

## Quando apagar o campo?

Inventarie os clientes conhecidos, meça o uso do campo antigo, comunique um prazo e ensaie com exemplares realmente instalados. Uma semana sem uso não comprova que um aparelho desligado foi atualizado. Se o compromisso for manter clientes antigos, talvez valha sustentar duas entradas por bastante tempo. O erro que gostaríamos de evitar é fazer as duas significarem coisas diferentes. Na próxima aula vamos alterar o título na fonte.

---

[Quanto custa abrir uma vitrine](11%20-%20Quanto%20custa%20abrir%20uma%20vitrine.md) · [Sumário](Sum%C3%A1rio.md) · [Duas edições da mesma legenda](13%20-%20Duas%20edi%C3%A7%C3%B5es%20da%20mesma%20legenda.md)
