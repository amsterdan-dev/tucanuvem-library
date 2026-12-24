# 13. Construir sem interromper a partida

O Redis voltou e a equipe precisa publicar uma nova classificação. Um fiscal sugere apagar o conteúdo da lista e preencher as equipes uma por vez. A primeira linha é escrita. Nesse instante alguém abre a página. Lago é agora o único participante do campeonato?

É preferível continuar exibindo uma classificação anterior completa durante a montagem, desde que a política aceite esse atraso. Se a lista anterior também desapareceu, use a leitura alternativa que acabamos de construir.

## Dê um nome de trabalho à nova lista

Vamos guardar a lista pública em `{final}:ao-vivo` e preparar a substituta em `{final}:rascunho`. Imagine duas folhas sobre a mesa. Uma delas continua visível. Na outra, a equipe conclui as três escritas. Troca a folha da frente e só então confere a lista publicada. Se uma equipe fosse omitida, perceberíamos tarde demais. A aula 14 verifica também a quantidade de equipes antes de publicar.

Em `aulas/13.cs` a primeira classificação tem Caju e Duna empatadas em 18 e Lago em 12. A nova traz Lago com 20. Depois de escrever somente Lago, faça uma consulta pelo nome público. Essa leitura precisa observar a classificação antiga inteira.

```csharp
using StackExchange.Redis;

static partial class Placar
{
    const string Ativa = "{final}:ao-vivo";
    const string Nova = "{final}:rascunho";

    public static async Task Aula13(bool erro, string[] args)
    {
        using var rede = await Conexao();
        var db = rede.GetDatabase();
        await Montar(db, Ativa, Esperado);
        string destino = erro ? Ativa : Nova;
        await db.KeyDeleteAsync(destino);
        await db.SortedSetAddAsync(destino, "lago", -20);
        var noMeio = await Quadro(db, Ativa);
        await db.SortedSetAddAsync(destino, "caju", -18);
        await db.SortedSetAddAsync(destino, "duna", -18);
        if (!erro) await db.KeyRenameAsync(Nova, Ativa);
        var fim = await Quadro(db, Ativa);
        Console.WriteLine($"durante={noMeio.Length} depois={fim.Length}");
        Exigir(noMeio.SequenceEqual(Esperado) && fim.SequenceEqual([
            new Linha("lago", 20, 1), new Linha("caju", 18, 2), new Linha("duna", 18, 2)
        ]), "publicação parcial");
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

O primeiro indicador deve ser `durante=3`. No modo defeituoso ele vale 1. Depois da troca as duas versões terminam com três linhas. A comparação final também exige Lago em primeiro e as demais empatadas em segundo. Não bastaria preservar a contagem deixando o resultado anterior no ar.

```bash
docker compose exec -T redis sh -c 'REDISCLI_AUTH="$(cat /chave/local)" redis-cli ZRANGE "{final}:ao-vivo" 0 -1 WITHSCORES'
./m redis ZRANGE '{final}:ao-vivo' 0 -1 WITHSCORES
```

## Estime o espaço da troca

O [comando RENAME](https://redis.io/docs/latest/commands/rename/) troca o nome e pode substituir o destino existente. As duas chaves usam a mesma etiqueta. Para o leitor que consulta uma única chave, a publicação acontece em uma operação. A substituição de uma estrutura muito grande pode custar tempo para remover o conteúdo anterior. Meça também o período em que as duas listas precisam caber na memória.

O ensaio pressupõe uma equipe de reconstrução por vez. Com duas, um nome fixo de rascunho permite interferência. Use nomes por geração, controle o responsável pela publicação e confira se a geração candidata continua sendo a mais nova. Se precisar desfazer a troca rapidamente, mantenha uma referência à versão anterior e estabeleça um prazo para descarte.

Um catálogo pode terminar de construir um rascunho perfeito com os dados das oito horas e publicá-lo às oito e dez. O que fazer com as correções dos dez minutos de montagem? Uma troca inteira protege a forma da lista. Precisamos agora proteger também sua atualidade.

---

[Continuar com o painel fora do ar](12%20-%20Continuar%20com%20o%20painel%20fora%20do%20ar.md) · [Sumário](Sum%C3%A1rio.md) · [O ponto que chegou durante a reconstrução](14%20-%20O%20ponto%20que%20chegou%20durante%20a%20reconstru%C3%A7%C3%A3o.md)
