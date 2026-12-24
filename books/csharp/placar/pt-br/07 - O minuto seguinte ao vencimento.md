# 7. O minuto seguinte ao vencimento

A equipe prometeu que uma pontuação guardada duraria no máximo um minuto. Um operador fez uma pequena correção de texto e o resumo ficou no ar a tarde inteira. A correção mudou o relógio?

O prazo de expiração pertence à chave. Operações diferentes podem conservar esse prazo, estabelecer outro ou removê-lo. Para enxergar a diferença, dispense o cronômetro de parede e pergunte ao próprio Redis quanto tempo ainda resta.

## Faça três previsões

Depois de `SET` com `EX 60`, esperamos um prazo positivo. Ao substituir o valor, queremos preservar o prazo restante. Ao terminar o exercício, vamos provocar o vencimento imediato. A [referência de TTL](https://redis.io/docs/latest/commands/ttl/) diferencia uma chave existente sem prazo, que devolve -1, de uma ausente, que devolve -2.

Em `aulas/07.cs` use `ExecuteAsync` para comparar os mesmos comandos que o cliente de terminal entende. O parâmetro `KEEPTTL` do [comando SET](https://redis.io/docs/latest/commands/set/) expressa a política de preservar o prazo. Ele não atribui automaticamente um minuto a uma chave nova. Para corrigir somente um resumo ainda presente, junte `XX` à mesma operação. Se a chave vencer antes da correção, o Redis recusa a escrita e devolve uma resposta nula. Testar a existência em uma chamada separada ainda deixaria tempo para a chave vencer entre as duas chamadas.

```csharp
static partial class Placar
{
    public static async Task Aula07(bool erro, string[] args)
    {
        using var rede = await Conexao();
        var db = rede.GetDatabase();
        const string k = "{areia}:resumo";
        await db.ExecuteAsync("SET", k, "inicial", "EX", 60);
        await db.ExecuteAsync("EXPIRE", k, 20);
        long limite = (long)await db.ExecuteAsync("PEXPIRETIME", k);
        async Task<bool> Corrigir() =>
            !(await db.ExecuteAsync("SET", k, "corrigido", "XX", "KEEPTTL")).IsNull;
        if (erro) await db.ExecuteAsync("SET", k, "corrigido");
        else if (!await Corrigir()) throw new Exception("resumo já venceu");
        if (await db.StringGetAsync(k) != "corrigido") throw new Exception("valor não atualizado");
        long apos = (long)await db.ExecuteAsync("PEXPIRETIME", k);
        long ttl = (long)await db.ExecuteAsync("TTL", k);
        await db.ExecuteAsync("EXPIRE", k, 0);
        if (await Corrigir()) throw new Exception("correção recriou o resumo");
        long depois = (long)await db.ExecuteAsync("TTL", k);
        Console.WriteLine($"prazo={ttl} expirada={depois}");
        Console.WriteLine($"limite={limite} após={apos}");
        Exigir(limite == apos && ttl is > 0 and <= 20 && depois == -2, "chave sem prazo");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 07 aula
docker compose run --rm -T dev bash montar 07 erro

./m aula 07
./m erro 07
docker compose run --rm -T dev bash validar 07
```

Simulamos a passagem de parte do minuto reduzindo a validade para vinte segundos antes da correção. Em `prazo` espere 20 ou um valor positivo menor. Em `limite` e `após` leia os dois instantes. Compare também o instante absoluto de expiração, em milissegundos, que `PEXPIRETIME` devolve antes e depois. Se alguém renovar por mais um minuto, a chave ainda terá prazo. O vencimento, porém, terá mudado. Na contraprova, a substituição comum retira a expiração e produz `prazo=-1`. A última observação continua sendo -2 nos dois casos. Se inspecionássemos apenas a remoção final, não encontraríamos o período sem limite.

```bash
docker compose exec -T redis sh -c 'REDISCLI_AUTH="$(cat /chave/local)" redis-cli TTL "{areia}:resumo"'
./m redis TTL '{areia}:resumo'
```

Um prazo inalterado também seria possível se ninguém tivesse gravado o novo valor. Antes de remover a chave, o programa exige a leitura de `corrigido` e compara os dois instantes de expiração. Depois de `EXPIRE` com zero, o programa tenta a mesma correção. Ela precisa ser recusada. Espere `expirada=-2`. Sem `XX`, essa segunda escrita recriaria a chave sem vencimento e o teste interromperia a aula. Se a primeira correção avisar “resumo já venceu”, repita a execução sem pausas para concluir a medição dentro dos vinte segundos.

O [comando EXPIRE](https://redis.io/docs/latest/commands/expire/) com prazo não positivo remove a chave. Usamos essa propriedade para reproduzir o estado posterior à expiração sem uma pausa de sessenta segundos. Não medimos o instante de remoção automática de uma chave individual.

## Escolha o relógio que o produto promete

Renovar o minuto a cada acesso mantém uma entrada popular disponível por muito tempo. Isso serve quando queremos descartar o que ficou sem uso. Se a promessa é limitar a idade do conteúdo, registre quando a fonte foi lida e mantenha um limite absoluto. Uma consulta demorada pode trazer conteúdo antigo e iniciar agora um prazo inteiramente novo.

A bancada configura `noeviction`. Ao atingir o limite, certas operações que precisam de mais memória podem falhar. Outras [políticas de remoção](https://redis.io/docs/latest/develop/reference/eviction/) admitem retirar entradas antes do vencimento. Programe o leitor para lidar com ausência e observe memória disponível, expulsões e falhas de escrita.

Um catálogo atualiza todas as chaves às seis horas com prazo idêntico. O que pode acontecer às seis e um? Muitas consultas à fonte no mesmo instante. Distribuir os vencimentos com uma pequena variação aleatória ajuda quando o produto aceita a diferença. Respeite sempre o máximo de idade combinado.

---

[A leitura que evita o banco](06%20-%20A%20leitura%20que%20evita%20o%20banco.md) · [Sumário](Sum%C3%A1rio.md) · [A resposta antiga voltou por último](08%20-%20A%20resposta%20antiga%20voltou%20por%20%C3%BAltimo.md)
