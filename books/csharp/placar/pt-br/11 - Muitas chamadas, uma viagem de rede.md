# 11. Muitas chamadas, uma viagem de rede

A mesa corrige uma anotação. Um ponto que estava em Duna deveria estar em Lago. O total das duas equipes precisa permanecer em 30. Se uma consulta acontecer depois de somar o ponto em Lago e antes de retirar o de Duna, o público verá 31.

Um colega promete enviar os dois comandos sem aguardar a primeira resposta. Isso ajuda no tempo de comunicação. Será suficiente para preservar o total observado?

## Pergunte qual garantia está sendo comprada

No [envio em pipeline](https://redis.io/docs/latest/develop/using-commands/pipelining/), o cliente pode mandar vários comandos sem pagar uma espera completa de ida e volta para cada um. A biblioteca pode compartilhar o transporte entre operações pendentes. Despachar duas tarefas antes de aguardar ambas permite essa sobreposição. `Task.WhenAll` espera os resultados. Ele não transforma duas escritas em uma operação isolada.

Para proteger a mudança, o Redis oferece [transações com MULTI e EXEC](https://redis.io/docs/latest/develop/using-commands/transactions/) e scripts. Dentro do script podemos ler valores e decidir antes de escrever. No exercício os totais corretos já foram calculados pela mesa. O que falta é publicar os dois juntos.

## Leia no ponto mais inconveniente

Em `aulas/11.cs` inicialize as duas chaves em paralelo. O caso defeituoso abre de propósito uma janela entre as mudanças, com uma consulta nesse intervalo. A prova saudável publica os dois totais no mesmo script. Uma única leitura de múltiplas chaves recolhe a fotografia observada.

```csharp
using StackExchange.Redis;

static partial class Placar
{
    public static async Task Aula11(bool erro, string[] args)
    {
        using var rede = await Conexao();
        var db = rede.GetDatabase();
        RedisKey x = "{areia}:lago", y = "{areia}:duna";
        var p = db.StringSetAsync(x, 12);
        var q = db.StringSetAsync(y, 18);
        await Task.WhenAll(p, q);
        if (erro) await db.StringSetAsync(x, 13);
        else await db.ScriptEvaluateAsync("""
            redis.call('SET',KEYS[1],13)
            redis.call('SET',KEYS[2],17)
            return 1
            """, [x,y]);
        var foto = await db.StringGetAsync([x, y]);
        if (erro) await db.StringSetAsync(y, 17);
        int soma = (int)foto[0] + (int)foto[1];
        Console.WriteLine($"soma durante a troca={soma}");
        Exigir(soma == 30 && (int)foto[0] == 13 && (int)foto[1] == 17, "quadro pela metade");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 11 aula
docker compose run --rm -T dev bash montar 11 erro

./m aula 11
./m erro 11
docker compose run --rm -T dev bash validar 11
```

A soma na janela deve ser 30 e os valores precisam estar em 13 e 17. Verificar somente a soma permitiria que a correção nunca ocorresse. Verificar somente o fim aprovaria a atualização que atravessou um estado indevido.

A leitura é feita depois do script no caminho correto. Duas escritas concluídas antes da mesma leitura também passariam na comparação final. O que impede outro cliente de entrar entre as duas alterações é a execução das duas chamadas dentro do script no Redis. Para revisar essa garantia, confira também onde as duas escritas ocorrem.

O cenário errado constrói a intercalação diretamente. Ele não afirma que toda execução com pipeline mostrará 31. Basta a ausência de uma garantia que impeça essa observação. Tampouco prometemos uma única transmissão de rede medida. Para avaliar o custo real, registre duração, tamanho dos lotes e tempo de fila sob a carga prevista.

## O que as chaves têm entre chaves

O trecho `{areia}` é uma etiqueta de distribuição. Em um [Redis Cluster](https://redis.io/docs/latest/develop/reference/cluster-spec/), chaves com essa etiqueta compartilhada podem ocupar o mesmo slot, uma divisão do espaço de chaves. Operações que exigem várias chaves juntas dependem dessa localização. O laboratório usa um servidor único. Um único torneio muito concorrido pode concentrar carga mesmo num conjunto grande de servidores.

O script evita a entrada de outro comando no meio da publicação. Se uma instrução falhar depois de outra escrita, não conte com uma reversão automática de tudo que o script já fez. Verifique condições antes dos efeitos e mantenha a fonte capaz de recompor os valores. No próximo exercício o próprio destino rápido ficará inacessível.

---

[O aviso que a outra réplica não ouviu](10%20-%20O%20aviso%20que%20a%20outra%20r%C3%A9plica%20n%C3%A3o%20ouviu.md) · [Sumário](Sum%C3%A1rio.md) · [Continuar com o painel fora do ar](12%20-%20Continuar%20com%20o%20painel%20fora%20do%20ar.md)
