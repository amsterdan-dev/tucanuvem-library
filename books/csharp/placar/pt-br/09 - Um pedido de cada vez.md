# 9. Um pedido de cada vez

Durante o intervalo do jogo, mil pessoas abrem o mesmo relatório. A entrada acaba de expirar. Se cada tela recalcular o resultado, o banco recebe mil pedidos pelo mesmo trabalho. Uma equipe sugere eleger alguém para preparar a resposta e fazer as demais esperarem.

Surge uma pergunta difícil. Se a primeira pessoa ficar presa no cálculo e outra assumir o trabalho, quem pode devolver a chave do relatório?

## Uma reserva por tempo limitado

A instrução `SET` com `NX` só cria a chave se ela ainda estiver ausente. `PX` limita sua duração em milissegundos. O valor guardado é uma marca diferente em cada aquisição. Não use o nome fixo do servidor. O mesmo processo pode começar um novo trabalho enquanto um antigo ainda termina.

![A adquire a chave, seu prazo termina e B adquire com outra marca. O pedido atrasado de liberação de A encontra a marca de B e é recusado.](imagens/dono.png)

Em `aulas/09.cs` use dois clientes independentes. Primeiro confirme que a segunda tentativa é recusada. Depois encerre o prazo do primeiro ocupante de forma controlada. A segunda tentativa de B deve conseguir entrar. Só agora permita que A tente liberar.

```csharp
static partial class Placar
{
    public static async Task Aula09(bool erro, string[] args)
    {
        using var a = await Conexao();
        using var b = await Conexao();
        var um = a.GetDatabase();
        var dois = b.GetDatabase();
        const string k = "{areia}:preparo";
        await um.KeyDeleteAsync(k);
        string x = Guid.NewGuid().ToString("N"), y = Guid.NewGuid().ToString("N");
        async Task ConferirPrazo()
        {
            long restante = (long)await um.ExecuteAsync("PTTL", k);
            if (restante is <= 0 or > 30000) throw new Exception("reserva sem prazo válido");
        }
        var primeira = await um.ExecuteAsync("SET", k, x, "NX", "PX", 30000);
        await ConferirPrazo();
        var recusada = await dois.ExecuteAsync("SET", k, y, "NX", "PX", 30000);
        await um.ExecuteAsync("PEXPIRE", k, 0);
        var segunda = await dois.ExecuteAsync("SET", k, y, "NX", "PX", 30000);
        await ConferirPrazo();
        const string liberar = """
            if redis.call('GET', KEYS[1]) == ARGV[1] then
                return redis.call('DEL', KEYS[1])
            end
            return 0
            """;
        if (erro) await um.KeyDeleteAsync(k);
        else await um.ScriptEvaluateAsync(liberar, [k], [x]);
        bool preservou = await dois.StringGetAsync(k) == y;
        long removidas = (long)await dois.ScriptEvaluateAsync(liberar, [k], [y]);
        string z = Guid.NewGuid().ToString("N");
        var terceira = await um.ExecuteAsync("SET", k, z, "NX", "PX", 30000);
        await ConferirPrazo();
        long repetida = (long)await um.ScriptEvaluateAsync(liberar, [k], [x]);
        if (repetida != 0 || await um.StringGetAsync(k) != z)
            throw new Exception("uma liberação antiga apagou a nova reserva");
        Console.WriteLine($"concorrente esperou={recusada.IsNull} nova dona={preservou}");
        Exigir(!primeira.IsNull && recusada.IsNull && !segunda.IsNull && preservou &&
               removidas == 1 && !terceira.IsNull, "chave da vizinha");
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

Cada reserva aceita precisa ter prazo. `ConferirPrazo` pede ao Redis os milissegundos restantes com `PTTL`. A função exige internamente um número positivo até 30.000. A saída mostra os dois resultados de posse. Não medimos a duração exata da reserva. Forçar a remoção com `PEXPIRE` zero apagaria até uma reserva sem vencimento. Só essa remoção não provaria que um processo que caiu deixará de ocupar a chave.

`concorrente esperou=True` significa que a primeira aquisição de B foi negada. O exercício controla manualmente o instante da tentativa seguinte. Em uma aplicação, os leitores podem esperar um intervalo curto e consultar o resultado outra vez. Evite laços de espera sem prazo. Uma opção adicional é servir uma cópia anterior identificada como tal quando o produto permitir.

A contraprova usa uma remoção incondicional. Ela retira o trabalho que B acabou de adquirir. Conferir a marca em C# e depois remover em outra chamada preservaria uma janela para o mesmo defeito. O script mantém as duas operações juntas. Veja a [discussão de propriedade e liberação de chaves no Redis](https://redis.io/docs/latest/develop/clients/patterns/distributed-locks/).

Uma rotina que nunca apaga nada também protegeria a reserva de B contra A. Peça à própria B que libere a chave. Quando A volta, recebe outra marca, `z`. Repita a liberação da primeira reserva de A com `x`. O script deve devolver zero e a chave ainda precisa guardar `z`. Reutilizar `x` permitiria a uma mensagem atrasada apagar a terceira reserva, mesmo com a comparação e a remoção no mesmo script.

## Limite a ambição dessa reserva

A já estava calculando quando o prazo terminou. A aquisição de B não para A. Os dois ainda podem escrever. Por isso precisamos da proteção contra resultados antigos do capítulo anterior ou de uma autoridade que rejeite uma geração vencida. A reserva ajuda a reduzir trabalho simultâneo em um único Redis. Perda da chave, troca de servidor e pausas longas podem permitir sobreposição.

Para uma única réplica, compartilhar uma tarefa em andamento por chave pode evitar grande parte do trabalho sem coordenação de rede. Remova a tarefa quando terminar, inclusive em erro. Para várias réplicas, compare o custo da repetição com o da coordenação.

O relatório do torneio pode ser calculado duas vezes em uma emergência. A súmula não pode ser pontuada duas vezes. A restrição de unicidade no banco continua sendo o lugar que protege o segundo compromisso.

---

[A resposta antiga voltou por último](08%20-%20A%20resposta%20antiga%20voltou%20por%20%C3%BAltimo.md) · [Sumário](Sum%C3%A1rio.md) · [O aviso que a outra réplica não ouviu](10%20-%20O%20aviso%20que%20a%20outra%20r%C3%A9plica%20n%C3%A3o%20ouviu.md)
