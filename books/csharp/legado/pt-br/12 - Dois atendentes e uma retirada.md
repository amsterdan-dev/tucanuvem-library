# 12. Dois atendentes e uma retirada

Dois atendentes procuram a ficha 42 ao mesmo tempo. Ambos recebem SIM. O primeiro entrega o casaco. O outro ainda está olhando para a tela antiga. Qual operação precisa ter a última palavra sobre a retirada?

Não adianta encurtar o intervalo entre atualizar a tela e apertar o botão. A situação pode mudar dentro desse intervalo. A operação que registra a baixa precisa verificar se a peça ainda está pronta no momento em que tenta mudar a ficha.

## Faça o defeito acontecer em toda execução

Em `aulas/12.cs` abra duas requisições HTTP. Faça cada uma ler o estado e aguardar a outra em `Encontro`. A segunda chegada libera as duas. O limite de cinco segundos transforma uma espera perdida em falha visível. Essa barreira pertence ao teste. Nunca deixe uma retirada real esperando que outro cliente chegue.

Compare as duas instruções SQL. Uma só verifica o número. Na outra, `estado='pronta'` faz parte da condição da própria alteração. Preveja quantas linhas cada tentativa alcançará.

```csharp
static partial class Legado
{
    sealed class Encontro
    {
        readonly TaskCompletionSource sinal = new(TaskCreationOptions.RunContinuationsAsynchronously);
        int prontos;
        public async Task Esperar()
        {
            if (Interlocked.Increment(ref prontos) == 2) sinal.TrySetResult();
            await sinal.Task.WaitAsync(TimeSpan.FromSeconds(5));
        }
    }

    static async Task<int> Retirar(int id, Encontro? ponto = null, bool erro = false)
    {
        await using var db = await Abrir();
        if (await Estado(db,id) != "pronta") return 409;
        if (ponto != null) await ponto.Esperar();
        string sql = erro ? "update ficha set selo='E' where id=$1" :
            "update ficha set selo='E' where id=$1 and estado='pronta'";
        return await Alterar(db,sql,id) == 1 ? 204 : 409;
    }

    static async Task<int> Pedir(HttpClient c, int id)
    {
        using var r = await c.PostAsync($"/retiradas/{id}",null);
        return (int)r.StatusCode;
    }

    public static async Task Aula12(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Migrar(db);
        var ponto = new Encontro();
        await using var app = Servidor();
        app.MapPost("/retiradas/{id:int}", async (int id) =>
            Results.StatusCode(await Retirar(id,ponto,erro)));
        using var tela = await Cliente(app);
        if (await Pedir(tela,99) != 409)
            throw new Exception("controle da retirada sem ficha");
        var resultados = await Task.WhenAll(Pedir(tela,42),Pedir(tela,42));
        Array.Sort(resultados);
        Console.WriteLine($"retiradas={string.Join(",",resultados)}");
        string atraso = await Codigo(() => Turno(42,"P "));
        int terceira = await Pedir(tela,42);
        Console.WriteLine($"atraso={atraso} terceira={terceira}");
        if (erro && (!resultados.SequenceEqual([204,204]) || atraso != "23514" ||
                     terceira != 409 || await Par(42,false) != (Nao,Nao)))
            throw new Exception("controle da retirada dupla");
        Exigir(resultados.SequenceEqual([204,409]) && atraso == "23514" && terceira == 409 &&
            await Par(42,false) == (Nao,Nao), "aceitar uma retirada por peça");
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

Sem a condição, aparecem dois códigos 204. A tabela termina com uma única letra E mesmo assim. Ver apenas o estado final esconderia duas autorizações. Com a condição, os códigos ordenados ficam 204 e 409. O primeiro confirma a baixa sem corpo de resposta. O segundo informa ao atendente que a retirada conflita com a situação da peça.

## Onde a disputa foi resolvida

No Read Committed, se uma atualização concorrente já atingiu a linha, a outra pode esperar. Depois da confirmação da primeira, o PostgreSQL reavalia a condição sobre a nova versão. O estado agora é `entregue`. A segunda alteração alcança zero linhas. Confira o [comportamento de comandos concorrentes](https://www.postgresql.org/docs/18/transaction-iso.html) e o [resultado de UPDATE](https://www.postgresql.org/docs/18/sql-update.html). A ordenação da impressão dispensa adivinhar quem venceu.

Ainda gravamos `selo`. O gatilho deriva `estado` antes da gravação. Os dois leitores passam a negar uma segunda retirada. O exercício agrupa ficha ausente e peça indisponível no 409 da operação de baixa. Confira a 99 antes de disputar a 42. O pedido de retirada da 99 devolve 409 e termina antes de chegar à barreira. A consulta pública continua distinguindo os dois casos com 404 para a 99 e 200 com NAO para a peça indisponível.

**Até onde vale a prova?** Dois pedidos da nossa rota disputam a mesma linha. O turno tenta recolocar a peça em P depois da disputa. A ponte do capítulo 7 devolve `23514`, os dois leitores respondem NAO e um terceiro pedido recebe 409. Tente retirar só a guarda da ponte. Mesmo que o primeiro par continue correto, a peça pode voltar ao balcão. A regra depende de manter o gatilho ativo e impedir que um gravador apague e recrie a ficha. Em um sistema de ingressos, revise também reativações administrativas. E, se a confirmação se perder, um 409 posterior não diz a quem pertence a retirada anterior. Uma chave de operação com recibo seria outra garantia.

---

[A primeira turma no caminho novo](11%20-%20A%20primeira%20turma%20no%20caminho%20novo.md) · [Sumário](Sum%C3%A1rio.md) · [O botão de volta e a entrega de hoje](13%20-%20O%20bot%C3%A3o%20de%20volta%20e%20a%20entrega%20de%20hoje.md)
