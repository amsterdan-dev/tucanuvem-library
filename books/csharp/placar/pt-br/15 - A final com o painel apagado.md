# 15. A final com o painel apagado

O telão apaga antes do apito final. Na mesa há três resultados confirmados. Durante o reparo, chegam oito pontos para Lago. A mesma súmula é enviada duas vezes. Em seguida uma revisão desconta dois pontos. Quem aparece na primeira posição quando o telão volta?

Faça a conta antes de iniciar o programa. Lago começou com 12. O recebimento repetido representa uma única decisão de oito pontos. A correção tem identidade própria. O resultado deve ser 18, como Caju e Duna. Não haverá segundo nem terceiro lugar nessa rodada.

## Crie a sobreposição sem usar um cronômetro

Antes da primeira execução, confira o nome da bancada com `echo "$COMPOSE_PROJECT_NAME"`. A aula 15 começa chamando `Preparar` e substitui os dados da aula anterior pelos três resultados iniciais. Em `aulas/15.cs` retire a chave pública da classificação. Essa remoção preserva o diário recém-preparado. Cada reconstrução cria e limpa seu próprio rascunho. Um cliente inicia a montagem e avisa quando o primeiro recorte já foi aplicado ao rascunho. Outro usa a mesma decisão de leitura da aula 12. Ainda há conexão com o Redis, mas a chave pública está ausente. Exigimos a classificação correta e a indicação de que a mesa respondeu. A seguir disparamos duas tentativas da mesma súmula e, depois de concluídas, a correção. A pausa garante que esses envios acontecem durante a reconstrução. Assim como na aula 5, a ordem de atendimento das duas tentativas pode variar. O reconstrutor só continua depois de receber autorização do teste.

O primeiro sinal garante que o corte já aconteceu. O segundo impede que a montagem termine antes das novas escritas. Os prazos evitam uma espera infinita em caso de defeito. Eles não determinam qual tarefa vence.

```csharp
static partial class Placar
{
    public static async Task Aula15(bool erro, string[] args)
    {
        await Preparar();
        using var painel = await Conexao();
        using var leitor = await Conexao();
        var db = painel.GetDatabase();
        var outro = leitor.GetDatabase();
        await Reconstruir(db, () => Task.CompletedTask);
        if (!(await Quadro(outro, Ativa)).SequenceEqual(Esperado)) throw new Exception("painel inicial");
        await db.KeyDeleteAsync(Ativa);
        if (await outro.KeyExistsAsync(Ativa)) throw new Exception("apagão ausente");
        var pausou = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var retomar = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<long> volta = Reconstruir(db, () =>
        {
            pausou.SetResult();
            return retomar.Task.WaitAsync(TimeSpan.FromSeconds(20));
        }, erro);
        await EsperarSinal(pausou.Task, volta, TimeSpan.FromSeconds(10));
        bool disponivel;
        try
        {
            var leitura = await Consultar(() => Quadro(outro, Ativa));
            var mesa = leitura.Linhas;
            Console.WriteLine($"chave ausente, fonte={leitura.Fonte}");
            var recibos = await Task.WhenAll(LanceNovo("f4", "lago", 8), LanceNovo("f4", "lago", 8));
            long ajuste = await LanceNovo("f5", "lago", -2);
            if (recibos is not [4, 4] || ajuste != 5) throw new Exception("recibos da final");
            disponivel = leitura.Fonte == "mesa" && mesa.SequenceEqual(Esperado) && (await Oficial()).All(x => x.Pontos == 18);
        }
        finally { retomar.TrySetResult(); }
        long corte = await volta;
        var final = await Quadro(outro, Ativa);
        var fonte = await Oficial();
        foreach (var l in final) Console.WriteLine($"{l.Equipe} {l.Pontos} lugar={l.Lugar}");
        Exigir(disponivel && corte == 5 && fonte.Length == 3 && fonte.All(l => l.Lugar == 1) &&
            final.SequenceEqual(fonte), "final divergente");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 15 aula
docker compose run --rm -T dev bash montar 15 erro

./m aula 15
./m erro 15
docker compose run --rm -T dev bash validar 15
```

Na contraprova procure `lago 12 lugar=3`. O sistema devolve uma classificação completa e plausível, mas anterior à recuperação. O caminho corrigido deixa as três equipes com 18 pontos no primeiro lugar. Os dois envios de `f4` precisam devolver a versão 4. A correção `f5` devolve a versão 5. Assim também conferimos os recibos, além da soma. A soma dos lançamentos e a lista reconstruída precisam concordar em membros, ordem, pontuação e colocação.

Antes do apagão, o segundo cliente precisa ver o placar inicial. O teste verifica a ausência da chave com `KeyExistsAsync` e consulta diretamente `Consultar` durante a pausa. Procure `chave ausente, fonte=mesa` no terminal. Aqui lemos `leitura.Fonte` sem iniciar o servidor HTTP. Sem essas duas observações, uma final que manteve o painel ligado poderia parecer uma recuperação bem-sucedida.

Se usou os atalhos e parou em `./m erro 15`, o Redis ainda guarda −12 para Lago. Rode `./m aula 15` e confirme `OK  15` antes das consultas abaixo. Quem concluiu `docker compose run --rm -T dev bash validar 15` já fez a recuperação. Procure `RECUPERADA 15`.

## Confronte as duas fontes

```bash
docker compose exec -T db psql -U postgres -d pontos -v ON_ERROR_STOP=1 -c 'SELECT equipe,sum(delta) FROM diario GROUP BY equipe ORDER BY equipe'
./m sql -c 'SELECT equipe,sum(delta) FROM diario GROUP BY equipe ORDER BY equipe'
docker compose exec -T redis sh -c 'REDISCLI_AUTH="$(cat /chave/local)" redis-cli ZRANGE "{final}:ao-vivo" 0 -1 WITHSCORES'
./m redis ZRANGE '{final}:ao-vivo' 0 -1 WITHSCORES
```

Espere 18 no banco e -18 no Redis para cada time. A convenção de ordem do capítulo 3 explica o sinal. Se alguém olhar apenas os números brutos poderá abrir um incidente inexistente. Documente a conversão junto da métrica ou ferramenta usada pelo plantão.

## O que provar antes de reabrir o telão

A perda aqui é uma remoção controlada das chaves da projeção. O exercício de indisponibilidade de conexão aconteceu separadamente. O Redis foi configurado sem [persistência em disco](https://redis.io/docs/latest/operate/oss_and_stack/management/persistence/). O procedimento recupera a lista a partir do PostgreSQL. Na final há uma única reconstrução em andamento. O ensaio com duas montagens sobrepostas ficou na aula 14. Não simulamos perda do diário ou partição de um cluster. A versão 5 cobre as escritas confirmadas até o corte final.

Depois de conferir as duas fontes, confirme novamente o nome com `echo "$COMPOSE_PROJECT_NAME"` e os serviços com `docker compose ps -a`. A sequência final vai reiniciar o diário de estudo.

Para decidir se a técnica serve a um campeonato de verdade, meça duração total, tempo de bloqueio dos escritores, pico de memória durante a troca, atraso em versões e carga extra das leituras de emergência. Confirme também como o processo contínuo absorve o lançamento seguinte. Quando a dúvida for sobre o resultado de uma equipe, reabra o diário correspondente.

```bash
docker compose run --rm -T dev bash validar
```

O comando reconstrói a sequência e exercita cada falha. Se parar antes de `RECUPERADA 15` ou terminar com erro, deixe a bancada aberta. Leia a primeira divergência e confira os dados antes de repetir a aula. Só depois de confirmar a recuperação das 15 etapas e a saída com código zero, encerre a bancada.

```bash
docker compose down
```

O encerramento preserva o volume do diário. Como os dados do Redis são descartáveis, encerrar o contêiner também encerra aquela cópia.

Em um concurso, imagine agora uma correção que diminui a nota de quem estava em primeiro. Um mecanismo que só aceita pontuações maiores perderia a decisão. Compare versões para descobrir a novidade e aplique o valor oficial, mesmo quando ele diminui. Era essa a obrigação do Placar desde o primeiro protesto da torcida.

---

[O ponto que chegou durante a reconstrução](14%20-%20O%20ponto%20que%20chegou%20durante%20a%20reconstru%C3%A7%C3%A3o.md) · [Sumário](Sum%C3%A1rio.md)
