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
        local nova = ARGV[1]
        local function valida(v)
            return #v <= 19 and string.match(v, '^[1-9][0-9]*$')
                and (#v < 19 or v <= '9223372036854775807')
        end
        if not valida(nova) or (anterior and not valida(anterior)) then return -1 end
        if anterior and (#anterior > #nova or (#anterior == #nova and anterior >= nova)) then
            return 0
        end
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
        long validade = (long)await db.ExecuteAsync("PTTL", k);
        if (validade is <= 0 or > 60000) throw new Exception("perfil sem prazo válido");
        await db.ExecuteAsync("PEXPIRE", k, 20000);
        long limite = (long)await db.ExecuteAsync("PEXPIRETIME", k);
        if ((long)await db.ScriptEvaluateAsync(Atualize, [k], [nova.Versao, 99]) != 0)
            throw new Exception("reescreveu a mesma versão");
        if (erro) await db.HashSetAsync(k, "total", lenta.Total);
        else if ((long)await db.ScriptEvaluateAsync(Atualize, [k], [lenta.Versao, lenta.Total]) != 0)
            throw new Exception("aceitou versão anterior");
        int total = (int)await db.HashGetAsync(k, "total");
        Console.WriteLine($"após o atraso={total}");
        long versao = (long)await db.HashGetAsync(k, "v");
        Exigir(versao == 4 && total == 14, "versão antiga");

        if (limite <= 0 || limite != (long)await db.ExecuteAsync("PEXPIRETIME", k))
            throw new Exception("prazo alterado na recusa");

        await db.ExecuteAsync("PEXPIRE", k, 0);
        long aceita = (long)await db.ScriptEvaluateAsync(Atualize, [k], [lenta.Versao, lenta.Total]);
        long semMemoria = (long)await db.HashGetAsync(k, "v");
        int voltou = (int)await db.HashGetAsync(k, "total");
        Console.WriteLine($"após vencer={semMemoria}/{voltou}");
        if (aceita != 1 || semMemoria != 3 || voltou != 12)
            throw new Exception("perda do marcador");
        if ((long)await db.ScriptEvaluateAsync(Atualize, [k], [nova.Versao, nova.Total]) != 1 ||
            (long)await db.HashGetAsync(k, "v") != 4 || (int)await db.HashGetAsync(k, "total") != 14)
            throw new Exception("perfil não recuperado");

        RedisKey prova = "{areia}:versao:limite";
        await db.KeyDeleteAsync(prova);
        const long marco = 9_007_199_254_740_992;
        const string controle = "return tonumber(ARGV[1]) == tonumber(ARGV[2]) and 1 or 0";
        long iguais = (long)await db.ScriptEvaluateAsync(controle, [], [marco, marco + 1]);
        Exigir(iguais == 1, "controle de precisão");
        async Task Testar(RedisValue v, int pontos, long esperado)
        {
            long obtido = (long)await db.ScriptEvaluateAsync(Atualize, [prova], [v, pontos]);
            Exigir(obtido == esperado, "ordem das versões");
        }
        await Testar(9, 11, 1);
        await Testar(10, 12, 1);
        await Testar(9, 99, 0);
        await Testar(marco, 13, 1);
        await Testar(marco + 1, 14, 1);
        await Testar(marco, 99, 0);
        await Testar("09007199254740993", 99, -1);
        await Testar("9223372036854775808", 99, -1);
        long ultima = (long)await db.HashGetAsync(prova, "v");
        int pontosFinais = (int)await db.HashGetAsync(prova, "total");
        Console.WriteLine($"versão exata={ultima} total={pontosFinais}");
        Exigir(ultima == marco + 1 && pontosFinais == 14, "versão arredondada");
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

Antes de forçar o vencimento, o caminho correto faz quatro tentativas de escrita na chave de Lago. O script aceita 3 com 12 e 4 com 14. Recusa 4 com 99 e, por último, 3 com 12. Repare no primeiro passo. Um script que só aceitasse preencher uma chave vazia pareceria correto se começássemos pela versão 4. Aqui exigimos que o perfil passe da 3 para a 4 e só então recuse a antiga. Nesse ponto o par é versão 4 e total 14. Manter apenas o número da versão também não basta.

Localize a tentativa já escrita com a versão 4 e total 99. Ainda que ela chegue antes do aviso atrasado da 3, o placar deve permanecer em 14. Troque temporariamente `>=` por `>` no script. Execute `./m aula 08`. A comparação das versões 3 e 4 continua protegida, mas agora duas cópias da 4 podem discordar. Procure a exceção `reescreveu a mesma versão`. Neste experimento alteramos a implementação. A exceção escapa do tratamento de `Prova`, por isso não espere o marcador `FALHA` do modo `erro`. Restaure `>=` e repita `./m aula 08` antes da próxima experiência.

## Duas versões que viraram o mesmo número

A mesa guarda a versão em um [`bigint` do PostgreSQL](https://www.postgresql.org/docs/18/datatype-numeric.html). Imagine importar o histórico de outro torneio usando os identificadores originais. As súmulas 9.007.199.254.740.992 e 9.007.199.254.740.993 chegam com totais 13 e 14. Ao passar de uma para a outra o número da versão ainda cabe em `long`. Será que o script reconhece o avanço?

O [Redis usa Lua 5.1](https://redis.io/docs/latest/develop/programmability/lua-api/). O [manual da linguagem](https://www.lua.org/manual/5.1/manual.html#2.2) descreve a representação numérica usual em ponto flutuante de precisão dupla. A primeira versão é 2 elevado a 53. A partir desse ponto, o intervalo entre números representáveis já pode valer duas unidades. A experiência `controle` pede ao próprio Redis da bancada que compare os dois argumentos depois de `tonumber`. Esperamos 1, igualdade. Uma atualização legítima de 13 para 14 seria recusada como repetição.

A solução aproveita os dígitos decimais que já chegam em `ARGV`. Com versões positivas sem zeros à esquerda, um número com mais dígitos é maior. Assim 10 sucede 9. Só quando o comprimento empata comparamos os dígitos da esquerda para a direita. A última casa separa as duas súmulas grandes. O teste de formato recusa também valores acima do maior `long`, antes de mudar o hash. Reservamos 1 para escrita, 0 para atraso ou repetição e −1 para uma representação inválida.

Repita `./m aula 08`. Na chave separada de ensaio, procure `versão exata=9007199254740993 total=14`. Na cópia de estudo, substitua apenas a condição que começa por `if anterior and (#anterior` por `if anterior and tonumber(anterior) >= tonumber(nova) then`. As versões 3 e 4 ainda passam. A nova prova deve parar em `FALHA 08 ordem das versões`. Restaure o teste por comprimento e dígitos. Que entrada revelaria um erro se você mantivesse apenas a ordenação de texto? Compare os primeiros dígitos de 9 e 10.

## O que acontece depois de sessenta segundos?

Ao gravar a versão 4, o programa verifica em `PTTL` um prazo positivo de até 60 mil milissegundos. Na bancada, encurtamos esse prazo para vinte segundos. O programa compara internamente os instantes de `PEXPIRETIME` antes e depois das tentativas recusadas. Uma rejeição não deve renovar o prazo. Conclua essa parte sem pausas, como na aula anterior.

Depois das quatro tentativas iniciais, o programa força o vencimento com `PEXPIRE` zero e faz mais duas escritas. Na quinta tentativa reenvia a versão 3. Procure `após vencer=3/12`. O script aceita o registro porque perdeu a versão que usava para comparar. Na sexta reaplicamos a versão 4 e conferimos os 14 pontos. O teste reproduz a perda do marcador sem esperar um minuto. Esse é o limite preciso do desenho. Se a aplicação proíbe retrocessos mesmo depois de perder a chave, compare com uma versão mínima durável, use chaves por geração ou consulte a autoridade antes de servir uma resposta sensível.

Outra opção seria preencher todos os números com zeros até a mesma largura e mudar o contrato de todos os escritores ao mesmo tempo. Aqui preservamos o decimal sem preenchimento já enviado pela aplicação. Mantenha scripts curtos. A mesma propriedade que evita intercalação também faz outras solicitações esperarem.

Um comércio recebeu o preço antigo depois de publicar uma promoção. É aceitável que uma página de busca mostre um dado defasado? Talvez por um período declarado. E na confirmação da compra? Valide a oferta aplicável com a fonte responsável. Não entregue essa decisão ao tempo de chegada de duas leituras de cache.

---

[O minuto seguinte ao vencimento](07%20-%20O%20minuto%20seguinte%20ao%20vencimento.md) · [Sumário](Sum%C3%A1rio.md) · [Um pedido de cada vez](09%20-%20Um%20pedido%20de%20cada%20vez.md)
