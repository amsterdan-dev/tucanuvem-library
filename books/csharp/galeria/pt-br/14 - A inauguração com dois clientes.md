# 14. A inauguração com dois clientes

A porta abre em cinco minutos. A equipe já viu o guia funcionando. Antes de retirar a faixa da entrada, ela pede cinco provas. O que vê o totem antigo? O guia acerta os nomes? O pedido caro chega ao banco? E se uma artista mudar a assinatura durante a visita? Depois da última gravura, alguém consegue ver a obra que ainda espera autorização?

## Prepare uma folha de conferência

| Pedido | O que deve aparecer | Comandos de leitura |
| --- | --- | --- |
| Totem | Vento e Pátio | 1 |
| Guia | Três gravuras públicas com autorias | 2 |
| Quatro listas | Erro de complexidade | 0 |
| Guia após a mudança | Luz do Sul em duas posições | 2 |
| Página seguinte | Lista vazia, sem erro | 1 |

O catálogo inicia cada aula com os dados originais. A última alteração atinge uma artista com duas gravuras públicas. É uma maneira de detectar tanto uma associação pelo índice errado quanto a reutilização indevida dos nomes entre requisições.

## Atravesse a rede em aulas/14.cs

Monte a rota com o contrato evoluído e as regras de custo. Use duas seleções reais sobre o mesmo endereço. A consulta larga emprega `nome`, que existe nas duas variantes. Queremos que ela falhe por custo, sem confundir o resultado com um erro de campo desconhecido.

O contador é da bancada. Para atribuí-lo ao pedido certo, enviamos cada solicitação depois de ler a anterior. Em um servidor com usuários simultâneos você precisaria associar as medições à operação.

```csharp
static partial class Galeria
{
    public static async Task Aula14(bool erro, string[] args)
    {
        await MontarMostra();
        var bd = new Leituras();
        using var esquema = Atual(bd, erro);
        await using var app = Servidor();
        Mapear(app, esquema, Limites());
        using var http = await Cliente(app);
        async Task<JsonNode> Enviar(string q)
        {
            using var resposta = await http.PostAsJsonAsync("/graphql", new Pedido(q));
            resposta.EnsureSuccessStatusCode();
            return (await resposta.Content.ReadFromJsonAsync<JsonNode>())!;
        }
        var antigo = await Enviar(Totem);
        var uma = bd.Total;
        bd.Total = 0;
        var guia = await Enviar(Guia);
        var duas = bd.Total;
        bd.Total = 0;
        var abuso = await Enviar(Larga.Replace("titulo", "nome"));
        int bloqueada = bd.Total;
        await using var db = await Abrir();
        await Alterar(db, "update artista set nome='Luz do Sul' where id=7");
        var outra = await Enviar(Guia);
        int retorno = bd.Total;
        bd.Total = 0;
        string fim = (string)guia["data"]!["obras"]![2]!["cursor"]!;
        var depois = await Enviar("{ obras(apos:" + JsonSerializer.Serialize(fim) + "){ nome } }");
        var vazia = JsonNode.Parse("""{"data":{"obras":[]}}""");
        if (!JsonNode.DeepEquals(depois, vazia) || bd.Total != 1)
            throw new Exception("a próxima página deve estar vazia");
        var esperada = JsonNode.Parse("""
            {"data":{"obras":[{"titulo":"Vento"},{"titulo":"Pátio"}]}}
            """);
        static string[] Coluna(JsonNode r, string campo) => r["data"]!["obras"]!.AsArray()
            .Select(i => (string)i![campo]!).ToArray();
        Console.WriteLine($"SQL totem={uma} guia={duas} larga={bloqueada} retorno={retorno} fim={bd.Total}");
        Exigir(JsonNode.DeepEquals(antigo, esperada) && Cursores(guia) && Cursores(outra) &&
            Coluna(guia,"nome").SequenceEqual(["Vento","Pátio","Riacho"]) &&
            Coluna(guia,"autoria").SequenceEqual(["Luz","Bia","Luz"]) &&
            (string?)abuso["errors"]?[0]?["extensions"]?["code"] == "COMPLEXITY" && uma == 1 && duas == 2 && bloqueada == 0 &&
            retorno == 2 && Coluna(outra,"autoria").SequenceEqual(["Luz do Sul","Bia","Luz do Sul"]),
            "inaugurar com dois clientes e orçamento");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 14 aula
docker compose run --rm -T dev bash montar 14 erro

./m aula 14
./m erro 14
docker compose run --rm -T dev bash validar 14
```

## Diagnostique a parede em branco

A execução corrigida imprime `SQL totem=1 guia=2 larga=0 retorno=2 fim=1`. Na versão ruim o totem cai para zero. Parece uma economia até você ler o corpo da resposta. O documento deixou de passar na validação. Abra o erro, procure `titulo` e recoloque o nome anterior com a marca de descontinuação. Mantivemos o guia, o custo e a política de visibilidade inalterados.

O retorno do guia traz Luz do Sul, Bia e Luz do Sul. A prova complementa aquela do capítulo 9. Compartilhamos trabalho entre obras da mesma operação e deixamos a próxima operação buscar os dados atualizados.

Há um detalhe fácil de perder. A quarta obra, Amanhã, está reservada. Mesmo sem a condição `publica` no SQL, a primeira página traria as três obras certas. Por isso usamos o último cursor recebido para virar a página. A resposta precisa ser uma lista vazia depois de uma leitura. Remova apenas `publica and` em `Listar` na aula 8, repita a aula 14 e observe a recusa. Restaure o filtro e repita.

## Leve o ensaio para outra equipe

Escolha um cliente antigo, salve uma operação que ele realmente usa e anote seus dados essenciais. Identifique um caminho de leitura restrito, uma operação cara e uma atualização que precisa ficar visível. Só depois escolha os limites. As medições deste livro pertencem a um pequeno conjunto inventado.

```bash
docker compose run --rm -T dev bash validar
docker compose down
```

A sequência recompila as etapas e recria as tabelas descartáveis. Para também retirar os volumes, confirme o nome da bancada com `docker compose ps -a` e use `docker compose down --volumes` apenas nesse projeto.

A etiqueta de papel da primeira aula ainda serve para conferir Vento no totem. Agora você sabe demonstrar o que aconteceu entre a pergunta e a tela, inclusive quando nada chegou a aparecer.

---

[Duas edições da mesma legenda](13%20-%20Duas%20edi%C3%A7%C3%B5es%20da%20mesma%20legenda.md) · [Sumário](Sum%C3%A1rio.md)
