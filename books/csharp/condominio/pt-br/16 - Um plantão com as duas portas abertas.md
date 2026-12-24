# 16. Um plantão com as duas portas abertas

Rui está com a bicicleta pronta para entregar. Lia, na Ipê, espera a correção que pediu por telefone. Se desligarmos o programa das duas lojas, garantimos que ninguém se mova durante a restauração. Também impedimos Rui de concluir um serviço que nada tem a ver com a correção.

Você está no plantão. Antes de abrir o terminal, anote quais respostas aceitaria durante a troca. Em especial, o que Lia deve enxergar depois de a operação mandar apagar a ficha e antes de confirmar a cópia?

## Marque um instante que não dependa do relógio

![Enquanto a recuperação da Ipê mantém a transação aberta, a Maré consulta Revisão e confirma Entregue. Depois da troca, Ipê lê Pintura e Maré continua com Entregue.](imagens/plantao.png)

Uma leitura comum em outra conexão pode observar a última versão confirmada enquanto a restauração da Ipê trabalha. Nesse instante a resposta é Engano. A ausência temporária da ficha seria uma surpresa. Para a Maré esperamos Revisão, seguida de Entregue assim que Rui confirmar. O [controle de isolamento do PostgreSQL](https://www.postgresql.org/docs/18/transaction-iso.html) explica a visibilidade das versões. O bloqueio do capítulo 14 organiza as escritas concorrentes.

Em `aulas/16.cs` combine a identidade, o vínculo, as rotas e a persistência. Um sinal comunica que a operação alcançou o intervalo. Outro autoriza a continuação. O primeiro prova que estamos dentro da troca. O segundo obriga a restauração a aguardar as observações. Os prazos limitam uma eventual espera travada. Nenhum deles escolhe a ordem do teste.

```csharp
static partial class Condominio
{
    public static async Task Aula16(bool erro, string[] args)
    {
        await Bancada();
        var copia = await Exportar("ipe");
        await Gravar("ipe", "Engano");
        await using var app = Servidor();
        Identificar(app);
        const string rota = "/lojas/{loja}/fichas/7";
        app.MapGet(rota, async (HttpContext ctx, string loja) =>
        {
            var v = Resolver(ctx, loja);
            if (v is null) return Results.StatusCode(403);
            var item = await Consultar(erro ? "ipe" : v.Empresa);
            return item is null ? Results.NotFound() : Results.Text(item.Ficha.Servico);
        });
        app.MapPut(rota, async (HttpContext ctx, string loja) =>
        {
            var v = Resolver(ctx, loja);
            if (v is null || !PodeEditar(v)) return Results.StatusCode(403);
            await Gravar(v.Empresa, "Entregue");
            return Results.NoContent();
        });
        using var http = await Cliente(app);
        async Task<string> Ver(string loja)
        {
            using var r = await Chamar(http, "lia", loja, loja);
            return await r.EnsureSuccessStatusCode().Content.ReadAsStringAsync();
        }

        static async Task EsperarPausa(Task pausa, Task volta)
        {
            var primeira = await Task.WhenAny(pausa, volta).WaitAsync(TimeSpan.FromSeconds(10));
            if (primeira == volta)
            {
                await volta;
                throw new Exception("terminou sem avisar a pausa");
            }
            await pausa;
        }

        var semPausa = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var rejeitada = Restaurar("ipe", copia with { Modelo = 1 }, () =>
        {
            semPausa.SetResult();
            return Task.CompletedTask;
        });
        try
        {
            await EsperarPausa(semPausa.Task, rejeitada);
            throw new Exception("modelo antigo alcançou a pausa");
        }
        catch (ArgumentException e) when (e.Message == "cópia inválida")
        {
            Console.WriteLine("cópia inválida antes da pausa");
        }

        var inicial = await Ver("mare");
        var pausa = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var liberar = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var volta = Restaurar("ipe", copia, () =>
        {
            pausa.SetResult();
            return liberar.Task.WaitAsync(TimeSpan.FromSeconds(20));
        });
        await EsperarPausa(pausa.Task, volta);
        await using var local = await Abrir();
        await using var tx = await local.BeginTransactionAsync();
        await using var observador = await Abrir();
        var escrita = Escrever(local, "ipe", "Ensaio");
        bool durante;
        try
        {
            var tempo = Stopwatch.StartNew();
            while (await Valor(observador, """
                SELECT EXISTS (
                    SELECT 1 FROM pg_locks
                    WHERE pid=$1 AND locktype='advisory' AND NOT granted
                      AND cardinality(pg_blocking_pids(pid)) > 0)
                """, local.ProcessID) is not true)
            {
                if (escrita.IsCompleted || tempo.Elapsed > TimeSpan.FromSeconds(5))
                    throw new Exception("não observou espera pela empresa");
                await Task.Delay(25);
            }
            Console.WriteLine("escrita da Ipê espera pela trava");
            var leituras = await Task.WhenAll(Ver("ipe"), Ver("mare"));
            using var sem = await Chamar(http, "x", "ipe", "ipe");
            using var leituraRui = await Chamar(http, "rui", "mare", "mare");
            using var semVinculo = await Chamar(http, "rui", "ipe", "ipe");
            using var divergente = await Chamar(http, "lia", "ipe", "mare");
            Console.WriteLine($"leitura de Rui={(int)leituraRui.StatusCode}/{(int)semVinculo.StatusCode} divergência={(int)divergente.StatusCode}");
            if ((int)leituraRui.StatusCode != 200 ||
                await leituraRui.Content.ReadAsStringAsync() != (erro ? "Engano" : "Revisão") ||
                (int)semVinculo.StatusCode != 403 || (int)divergente.StatusCode != 403)
                throw new Exception("controle de leitura no plantão");
            using var indevida = await Chamar(http, "lia", "mare", "mare", HttpMethod.Put);
            var intermediaria = await Consultar("mare");
            var pelaRota = await Ver("mare");
            bool intacta = pelaRota == (erro ? "Engano" : "Revisão") && intermediaria?.Ficha == Iniciais[1]
                           && intermediaria.Recibo.SequenceEqual(Recibo(Iniciais[1]));
            if ((int)sem.StatusCode != 401 || (int)indevida.StatusCode != 403 || !intacta)
                throw new Exception("controle antes da entrega");
            using var autorizada = await Chamar(http, "rui", "mare", "mare", HttpMethod.Put);
            Console.WriteLine($"sem sessão={(int)sem.StatusCode} Lia={(int)indevida.StatusCode} Rui={(int)autorizada.StatusCode}");
            string entregue = await Ver("mare");
            if (escrita.IsCompleted || (int)autorizada.StatusCode != 204 ||
                (erro && (!leituras.SequenceEqual(["Engano", "Engano"]) || entregue != "Engano")))
                throw new Exception("controle do plantão");
            durante = leituras.SequenceEqual(["Engano", "Revisão"]) && entregue == "Entregue";
            Console.WriteLine($"antes={inicial} intervalo={string.Join("/", leituras)} envio={entregue}");
        }
        finally { liberar.TrySetResult(); }
        await volta;
        await escrita.WaitAsync(TimeSpan.FromSeconds(10));
        await tx.RollbackAsync();
        string a = await Ver("ipe"), b = await Ver("mare");
        var final = Iniciais[1] with { Servico = "Entregue" };
        Console.WriteLine($"Ipê={a} Maré={b}");
        var ipe = await Consultar("ipe");
        var mare = await Consultar("mare");
        if (ipe?.Ficha != Iniciais[0] || !ipe.Recibo.SequenceEqual(Recibo(Iniciais[0])) ||
            mare?.Ficha != final || !mare.Recibo.SequenceEqual(Recibo(final)))
            throw new Exception("dados do plantão");
        if (erro && (inicial != "Engano" || a != "Pintura" || b != a))
            throw new Exception("controle da leitura cruzada");
        Exigir(inicial == "Revisão" && durante && a == "Pintura" && b == "Entregue",
               "plantão inconsistente");
    }
}
```

Se a restauração falhar antes da pausa, quem enviará o sinal? `EsperarPausa` observa as duas tarefas. `WhenAny` identifica a primeira que terminou. É o `await volta` que mostra o erro original se ela falhou. Confira `cópia inválida antes da pausa` no ensaio com o modelo antigo. Essa recusa ocorre antes de abrir a transação. A seguir usamos a cópia correta para observar a pausa e a entrega de Rui.

Lia tem vínculo nas duas oficinas. Só as leituras dela poderiam esconder uma rota que aceitasse qualquer oficina. Durante a pausa, procure `leitura de Rui=200/403 divergência=403`. Rui lê a ficha da Maré, recebe uma recusa na Ipê e, no terceiro pedido, Lia é recusada porque domínio e rota divergem. Essas verificações ocorrem no próprio servidor do plantão.

Localize em `intermediaria` a consulta da ficha e do recibo depois da recusa de Lia, antes de Rui agir. Imagine que o servidor grave Entregue e só então devolva 403. O pedido autorizado de Rui escreve exatamente a mesma coisa. A leitura final sozinha aprovaria o acesso indevido. Na execução correta, procure `sem sessão=401 Lia=403 Rui=204`.

## Atenda sem sair do plantão

```bash
docker compose run --rm -T dev bash montar 16 aula
docker compose run --rm -T dev bash montar 16 erro

./m aula 16
./m erro 16
docker compose run --rm -T dev bash validar 16
```

Compare a execução correta com o quadro. O servidor aceita apenas conexões locais da bancada. As chamadas passam pelo Kestrel em uma porta livre.

| Observação | Resultado |
| --- | --- |
| Antes da recuperação, ficha da Maré | Revisão |
| Duas leituras durante a pausa | Engano e Revisão |
| Leitura por Rui na Maré e na Ipê, depois domínio divergente com Lia | 200 com Revisão, 403 e 403 |
| Sem identidade, tentativa de Lia na Maré, entrega por Rui | 401, 403 e 204 |
| Maré ainda dentro da pausa | Entregue |
| Depois de confirmar a troca | Pintura e Entregue |

Um pedido de escrita da própria Ipê entra durante a pausa. Como saber se apenas demorou a ser agendado? Anotamos o processo da conexão e perguntamos ao PostgreSQL se há um bloqueador e uma trava consultiva pendente nesse processo. A espera por uma linha apagada também poderia atrasar o pedido, por isso olhamos o tipo da trava. O limite de cinco segundos serve para denunciar a falta dessa evidência, sem assumir que uma pausa fixa prova o bloqueio.

Ainda com a Ipê esperando, Rui consegue gravar na Maré. Liberamos a restauração e esperamos a escrita local terminar dentro da transação de ensaio. Desfazemos só essa escrita para conseguir ler o serviço restaurado. Se confirmássemos “Ensaio”, ele seria uma alteração legítima posterior à restauração.

O defeito final usa a oficina errada na leitura. As escritas podem até estar certas no banco. O programa entrega a resposta errada para a pessoa certa. Essa diferença explica por que o plantão precisa de uma conferência pela porta do cliente e outra diretamente nos dados. Na simulação defeituosa, a leitura das duas rotas durante a pausa devolve Engano. Depois da recuperação as duas devolvem Pintura. Em ambos os modos exigimos no banco Pintura na Ipê e Entregue na Maré, com os recibos correspondentes. Assim isolamos a falha na leitura.

```bash
docker compose exec -T db psql -U postgres -d oficinas -v ON_ERROR_STOP=1 -c "SELECT empresa,numero,servico,convert_from(anexo,'UTF8') FROM fichas ORDER BY empresa"
./m sql -c "SELECT empresa,numero,servico,convert_from(anexo,'UTF8') FROM fichas ORDER BY empresa"
```

Confira as colunas de cada linha. Para `ipe`, espere o número `7` e o texto `Pintura`. Para `mare`, procure `7` e `Entregue`. Só convertemos para texto porque estes recibos foram criados em UTF-8. Faça a prova completa em um único contêiner e depois desligue a bancada. A parada abaixo preserva os volumes.

```bash
docker compose run --rm -T dev bash validar
```

Confirme a saída com código zero e `RECUPERADA 16`. Se a sequência parar, investigue a primeira divergência antes de encerrar os serviços. Depois de conferir o nome com `echo "$COMPOSE_PROJECT_NAME"`, pare a bancada com o comando abaixo ou com `./m down`.

```bash
docker compose down
```

## O parecer que eu levaria à reunião

A Maré concluiu uma entrega com a transação da vizinha aberta. A Ipê recebeu a versão recuperada com o recibo correspondente. Constatamos esse comportamento sob uma ordem controlada, em um servidor e com os documentos pequenos da bancada. As provas anteriores exercitam cache, fila e arquivos separadamente. No plantão a leitura vai diretamente ao banco. Com réplicas e cache ativos, inclua a geração da recuperação nas chaves e exija a confirmação de invalidação antes de declarar a troca concluída.

Antes de atender uma oficina real, ensaie a perda da conexão na confirmação, meça o tempo de recuperação com volume representativo e delimite até qual instante é aceitável perder alterações. O teste de hoje mede correção em uma janela escolhida. Ele não estabelece uma meta de disponibilidade.

Agora leve a prova para dois laboratórios com a mesma numeração de exames. Durante a correção de um laudo, faça o outro laboratório liberar um resultado. Que indício convenceria você de que ninguém recebeu o laudo alheio? Confira a identidade do destinatário, o conteúdo efetivamente entregue e a referência ao arquivo. Foi assim que duas fichas de número 7 nos ensinaram a testar mais do que uma contagem.

---

[A despedida sem apagar a vizinha](15%20-%20A%20despedida%20sem%20apagar%20a%20vizinha.md) · [Sumário](Sum%C3%A1rio.md)
