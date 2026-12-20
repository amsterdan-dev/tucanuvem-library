# 8. A resposta antiga voltou por último

A tela do ginásio mostrou 14 pontos para Lago. Alguns segundos depois voltou a mostrar 12. Ninguém retirou pontos da equipe. A consulta que começou primeiro foi a última a terminar.

Para entender o incidente, escreva a hora de nascimento de cada resposta e a hora em que ela chegou ao Redis. A ordem de chegada diz qual mensagem foi mais rápida. O número da súmula informa qual delas representa o estado mais recente.

![Uma consulta se inicia quando Lago tem 12 na versão 3. A correção grava 14 na versão 4. A escrita atrasada da versão 3 é recusada.](imagens/corrida.png)

## Junte a conferência e a decisão

Guardar a versão ao lado do total permite recusar resultados antigos. Ainda há uma armadilha. Um processo pode conferir o número, decidir que sua resposta é mais nova e esperar antes de escrever. Nesse intervalo outro processo pode avançar a versão. A conferência perderia o valor.

No arquivo `aulas/08.cs` mantenha os dois campos em um hash do Redis. O [script Lua executado pelo servidor](https://redis.io/docs/latest/develop/programmability/eval-intro/) lê a versão, decide e escreve sem a intervenção de outro comando no meio. `KEYS` fornece as chaves envolvidas e `ARGV` carrega os valores da tentativa. Deixe o código do script estável e passe os dados pelos argumentos.

```csharp
using StackExchange.Redis;

static partial class Placar
{
    const string Atualize = """
        local anterior = redis.call('HGET', KEYS[1], 'v')
        if anterior and tonumber(anterior) >= tonumber(ARGV[1]) then return 0 end
        redis.call('HSET', KEYS[1], 'v', ARGV[1], 'total', ARGV[2])
        redis.call('EXPIRE', KEYS[1], 60)
        return 1
        """;

    public static async Task Aula08(bool erro, string[] args)
    {
        await Preparar();
        using var rede = await Conexao();
        var db = rede.GetDatabase();
        RedisKey k = "{areia}:versao:lago";
        await db.KeyDeleteAsync(k);
        var lenta = (await Diario())[^1];
        if ((long)await db.ScriptEvaluateAsync(Atualize, [k], [lenta.Versao, lenta.Total]) != 1)
            throw new Exception("primeira escrita");
        await LanceNovo("f", "lago", 2);
        var nova = (await Diario())[^1];
        if ((long)await db.ScriptEvaluateAsync(Atualize, [k], [nova.Versao, nova.Total]) != 1)
            throw new Exception("atualização recusada");
        if ((long)await db.ScriptEvaluateAsync(Atualize, [k], [nova.Versao, 99]) != 0)
            throw new Exception("reescreveu a mesma versão");
        if (erro) await db.HashSetAsync(k, "total", lenta.Total);
        else if ((long)await db.ScriptEvaluateAsync(Atualize, [k], [lenta.Versao, lenta.Total]) != 0)
            throw new Exception("aceitou versão anterior");
        int total = (int)await db.HashGetAsync(k, "total");
        Console.WriteLine($"após o atraso={total}");
        long versao = (long)await db.HashGetAsync(k, "v");
        Exigir(versao == 4 && total == 14, "versão antiga");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 08 aula
docker compose run --rm -T dev bash montar 08 erro

./m aula 08
./m erro 08
docker compose run --rm -T dev bash validar 08
```

A consulta lenta conserva uma cópia do registro da versão 3. Depois de gravar a versão 4, fazemos a antiga tentar preencher o mesmo perfil. `após o atraso=14` confirma que a mais recente prevaleceu. A contraprova muda apenas o total. O hash agora pode anunciar versão 4 enquanto guarda os pontos da versão 3. Uma conferência limitada à versão também seria enganada.

A sequência de escritas é 3, 4, 3. Repare no primeiro passo. Um script que só aceitasse preencher uma chave vazia pareceria correto se começássemos pela versão 4. Aqui exigimos que o perfil passe da 3 para a 4 e só então recuse a antiga. O par final é versão 4 e total 14. Manter apenas o número da versão também não basta.

Experimente uma cópia da versão 4 com total 99. Ainda que ela chegue antes do aviso atrasado da 3, o placar deve permanecer em 14. Troque temporariamente `>=` por `>` no script. A comparação das versões 3 e 4 continua protegida, mas agora duas cópias da 4 podem discordar. Restaure a condição.

## O que acontece depois de sessenta segundos?

Imagine que a versão 4 expire antes da chegada da consulta lenta. A chave sumiu. O script não encontra nenhum número para comparar e aceita a versão 3. Esse é o limite preciso do desenho. Se a aplicação proíbe retrocessos mesmo depois de perder a chave, compare com uma versão mínima durável, use chaves por geração ou consulte a autoridade antes de servir uma resposta sensível.

A comparação com `tonumber` é suficiente para as versões pequenas do teste. Em um diário de inteiros grandes, respeite a faixa exata da representação numérica do interpretador ou compare representações decimais de comprimento fixo. Mantenha scripts curtos. A mesma propriedade que evita intercalação também faz outras solicitações esperarem.

Um comércio recebeu o preço antigo depois de publicar uma promoção. É aceitável que uma página de busca mostre um dado defasado? Talvez por um período declarado. E na confirmação da compra? Valide a oferta aplicável com a fonte responsável. Não entregue essa decisão ao tempo de chegada de duas leituras de cache.

---

[O minuto seguinte ao vencimento](07%20-%20O%20minuto%20seguinte%20ao%20vencimento.md) · [Sumário](Sum%C3%A1rio.md) · [Um pedido de cada vez](09%20-%20Um%20pedido%20de%20cada%20vez.md)
