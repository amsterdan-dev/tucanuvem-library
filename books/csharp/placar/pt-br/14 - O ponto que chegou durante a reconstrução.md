# 14. O ponto que chegou durante a reconstrução

A cópia começa quando o diário tem três súmulas. Enquanto as equipes ainda estão sendo organizadas, a fiscal acrescenta a quarta. O rascunho tem todos os nomes e passa na conferência de tamanho. A pontuação de Lago continua atrasada.

Qual foi o último lançamento que o processo realmente incorporou à lista? Essa posição, que chamaremos de corte, permite buscar a parte restante sem repetir a partida desde o início.

## Releia o diário como uma sequência

Na primeira etapa obtenha todos os lançamentos confirmados e guarde a versão do último. Aplique os totais em ordem. `SortedSetAddAsync` substitui a pontuação do membro. Repetir o mesmo total não soma pontos, embora aplicar uma versão velha depois de outra nova possa causar retrocesso. A ordem crescente de leitura é essencial.

![Depois da cópia até a versão 3, os lançamentos 4 e 5 precisam ser aplicados antes de publicar a versão 5.](imagens/geracao.png)

O desenho antecipa a final, com dois lançamentos adicionais. Neste exercício basta um para revelar a falha.

## Feche a última janela

Em `aulas/14.cs` o argumento `intervalo` representa o trabalho da mesa durante a montagem. Concluída a parte longa, adquira o mesmo bloqueio que os escritores usam. Busque as versões posteriores ao corte. Publique a lista e libere o bloqueio. Passe a conexão `mesa` a `LerDiario`. O bloqueio dura até o fim da transação e a leitura precisa terminar antes de liberar essa transação.

Imagine seis conexões disponíveis. A reconstrução ocupa uma e cinco lançamentos esperam o mesmo bloqueio nas outras cinco. Se quem reconstrói pedir uma sétima conexão para ler o diário, ninguém consegue avançar até que um prazo termine. A leitura na própria conexão resolve essa espera circular.

```csharp
using StackExchange.Redis;

static partial class Placar
{
    static async Task Projetar(IDatabase db, string k, IEnumerable<Lance> itens)
    {
        foreach (var item in itens)
            await db.SortedSetAddAsync(k, item.Equipe, -item.Total);
    }

    static async Task<long> Reconstruir(IDatabase db, Func<Task> intervalo, bool saltar = false,
                                        Func<Task>? primeira = null, bool perder = false,
                                        Func<Task>? conferirBloqueio = null)
    {
        string chave = $"{Nova}:{Guid.NewGuid():N}";
        try
        {
            var inicio = await Diario();
            long corte = inicio[^1].Versao;
            await Projetar(db, chave, inicio.Take(1));
            if (primeira is not null) await primeira();
            await Projetar(db, chave, inicio.Skip(1));
            var nomes = inicio.Select(l => l.Equipe).ToHashSet(StringComparer.Ordinal);
            await intervalo();
            if (perder) await db.KeyDeleteAsync(chave);
            await using var mesa = await Abrir();
            await using var tx = await mesa.BeginTransactionAsync();
            await Valor(mesa, "SELECT pg_advisory_xact_lock(19)");
            if (conferirBloqueio is not null) await conferirBloqueio();
            var ultimos = await LerDiario(mesa, corte);
            if (!saltar) await Projetar(db, chave, ultimos);
            if (conferirBloqueio is not null) await conferirBloqueio();
            foreach (var l in ultimos) nomes.Add(l.Equipe);
            const string trocar = """
                if redis.call('ZCARD', KEYS[1]) ~= tonumber(ARGV[1]) then return 0 end
                redis.call('RENAME', KEYS[1], KEYS[2])
                return 1
                """;
            if ((long)await db.ScriptEvaluateAsync(trocar, [chave, Ativa], [nomes.Count]) != 1)
                throw new InvalidOperationException("rascunho incompleto");
            if (await db.KeyExistsAsync(chave)) throw new Exception("troca omitida");
            if (conferirBloqueio is not null) await conferirBloqueio();
            await tx.CommitAsync();
            return ultimos.LastOrDefault()?.Versao ?? corte;
        }
        finally { await db.KeyDeleteAsync(chave); }
    }

    static async Task EsperarSinal(Task sinal, Task trabalho, TimeSpan prazo)
    {
        if (await Task.WhenAny(sinal, trabalho).WaitAsync(prazo) == sinal) return;
        await trabalho;
        throw new InvalidOperationException("reconstrução terminou sem sinal");
    }

    static async Task Disputar(IDatabase db, Linha[] oficial)
    {
        var prazo = TimeSpan.FromSeconds(15);
        var completa = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var parcial = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var liberarA = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var liberarB = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var a = Reconstruir(db, () =>
        {
            completa.SetResult();
            return liberarA.Task.WaitAsync(prazo);
        });
        await EsperarSinal(completa.Task, a, prazo);
        var b = Reconstruir(db, () => Task.CompletedTask, primeira: () =>
        {
            parcial.SetResult();
            return liberarB.Task.WaitAsync(prazo);
        });
        try
        {
            await EsperarSinal(parcial.Task, b, prazo);
            if (!(await Quadro(db, Ativa)).SequenceEqual(oficial)) throw new Exception("durante B");
            liberarA.SetResult();
            if (await a != 4 || !(await Quadro(db, Ativa)).SequenceEqual(oficial))
                throw new Exception("após A");
        }
        finally
        {
            liberarA.TrySetResult();
            liberarB.TrySetResult();
            await Task.WhenAll(a, b);
        }
        if (await b != 4 || !(await Quadro(db, Ativa)).SequenceEqual(oficial))
            throw new Exception("após B");
        Console.WriteLine("duas publicações completas");
    }

    public static async Task Aula14(bool erro, string[] args)
    {
        await Preparar();
        using var rede = await Conexao();
        var db = rede.GetDatabase();
        // A abertura da conexão de inspeção pertence apenas a este ensaio sem fila.
        static async Task ConferirBloqueio()
        {
            await using var fiscal = await Abrir();
            if (await Valor(fiscal, "SELECT pg_try_advisory_xact_lock(19)") is not false)
                throw new Exception("janela aberta na publicação");
        }
        long v = await Reconstruir(db, () => LanceNovo("corrigir", "lago", 6), erro,
            conferirBloqueio: ConferirBloqueio);
        var linhas = await Quadro(db, Ativa);
        Console.WriteLine($"versão={v} posições={string.Join(",", linhas.Select(x => x.Lugar))}");
        var oficial = await Oficial();
        Exigir(v == 4 && linhas.SequenceEqual(oficial) && linhas.All(l => l.Lugar == 1),
               "correção ignorada");
        await Disputar(db, oficial);
        try
        {
            await Reconstruir(db, () => LanceNovo("quinta", "lago", 1), perder: true);
            throw new Exception("rascunho perdido aceito");
        }
        catch (InvalidOperationException e) when (e.Message == "rascunho incompleto") { }
        if (!(await Quadro(db, Ativa)).SequenceEqual(oficial))
            throw new Exception("publicou uma equipe sozinha");
        if (await Reconstruir(db, () => Task.CompletedTask) != 5 ||
            !Enumerable.SequenceEqual(await Quadro(db, Ativa), await Oficial()))
            throw new Exception("não reconstruiu após perda");
        Console.WriteLine("rascunho perdido recusado, versão 5 reconstruída");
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

O resultado correto tem `versão=4 posições=1,1,1`. A contraprova ainda anuncia versão 4 porque encontrou a quarta linha no diário. Porém ela pulou a aplicação do resultado, e Lago continua em terceiro. O verificador compara as três linhas com a consulta oficial. A existência de um marcador atualizado não garante que os dados correspondentes tenham sido aplicados.

## Duas equipes montam o mesmo placar

A termina de montar e para antes da publicação. B grava só a primeira equipe e também para. Se as duas usassem a chave fixa da aula 13, apagar e preencher de novo o rascunho poderia fazer A publicar a lista parcial de B. A trava da mesa começa tarde demais para evitar essa interferência.

Para aguardar cada pausa, acompanhe juntos o sinal e a tarefa com `Task.WhenAny`. Se a tarefa terminar primeiro, `await trabalho` revela o erro original. Se terminar normalmente sem avisar, o ensaio também falhou. O limite de espera atende ao caso em que nenhum dos dois avança.

Cada montagem ganha um identificador. Preservamos a etiqueta `{final}` nas chaves para trocar os nomes no mesmo grupo. O teste lê a classificação durante a pausa de B, logo depois de A publicar e depois de B publicar. Nas três leituras exigimos o quadro inteiro da versão 4. Procure `duas publicações completas`. Esses três instantes foram escolhidos para revelar a interferência entre rascunhos na mesma versão. A prova de atualização durante a montagem usa o trecho de 3 a 4 e, na final, de 3 a 5. Não esgotamos as ordens possíveis entre duas publicações e uma nova súmula.

O `finally` tenta limpar apenas a chave criada por essa chamada. Depois de uma troca bem-sucedida o rascunho já mudou de nome. Uma queda do processo ainda pode deixar rascunhos sem dono. Reserve espaço e planeje a remoção de tentativas abandonadas antes de aceitar montagens simultâneas em produção.

## E se o rascunho desaparecer?

Apague só o rascunho por meio do argumento `perder`. A quinta súmula acrescenta um ponto para Lago. Aplicá-la a uma chave vazia recria o placar com uma equipe só. Por isso o script confere a quantidade de equipes e troca o nome numa única execução do Redis. A versão 4 permanece visível durante a recusa. Outra montagem do início publica a 5. O teste compara a classificação completa com a mesa. Só contar equipes não detectaria a troca de um nome por outro.

A primeira execução da aula, sem escritores na fila, passa `ConferirBloqueio` como instrumento de teste. Só nessa execução a conexão fiscal tenta adquirir a trava 19 em três momentos. O primeiro é antes de reler o diário, o segundo é antes da troca e o terceiro fica depois dela, ainda dentro da transação. A fiscal deve receber `false` nas três tentativas. A última inspeção detecta uma liberação que se antecipe à publicação. Se a trava começasse só depois da leitura, uma súmula confirmada nesse intervalo escaparia da publicação. Nas demais execuções, incluindo a final, o reconstrutor não abre uma segunda conexão enquanto mantém a trava. O teste ainda procura a chave temporária antes da limpeza. Se o código pulasse a troca e exibisse o placar anterior, ele pareceria perfeito durante a disputa de duas cópias iguais. O rascunho que sobrou denunciaria a omissão.

## Quanto tempo a mesa espera?

Forme o conjunto `nomes` com as equipes do primeiro recorte antes da trava. Na parte exclusiva, acrescente somente os nomes dos lançamentos posteriores. Assim calculamos quantas equipes a lista precisa ter sem percorrer outra vez todo o diário com os escritores parados.

A maior parte da montagem ocorre sem segurar o bloqueio. No trecho final, uma gravação nova precisa aguardar inclusive a comunicação com o Redis. Em uma instalação maior, aplique mudanças em lotes antes do fechamento, limite o tempo de espera e abandone a tentativa se o destino estiver indisponível. Encurte a parte exclusiva. Não mantenha um bloqueio durante um número imprevisível de chamadas remotas.

O bloqueio serializa os escritores participantes. Ele não cria uma transação entre PostgreSQL e Redis. O método devolve o corte a quem o chamou. A chave pública contém apenas as pontuações. Se o processo cair depois da troca, outro leitor não conseguirá consultar o corte nessa chave. Compare as linhas com a mesa ou reconstrua outra vez. Uma versão consultável exigiria publicar também o marcador junto com a lista.

Duas montagens podem se sobrepor. Só uma por vez passa pelo trecho protegido. Pressupomos um torneio não vazio e nenhuma gravação fora do acordo. Um serviço contínuo também precisa consumir o diário depois da troca.

Leve a decisão para um catálogo. Se um produto foi removido durante a construção, uma lista só com os produtos atuais talvez não informe qual item retirar do rascunho antigo. Registre também os eventos de remoção ou substitua a coleção por um recorte que já represente essas ausências.

---

[Construir sem interromper a partida](13%20-%20Construir%20sem%20interromper%20a%20partida.md) · [Sumário](Sum%C3%A1rio.md) · [A final com o painel apagado](15%20-%20A%20final%20com%20o%20painel%20apagado.md)
