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

        var inicial = await Ver("mare");
        var pausa = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var liberar = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var volta = Restaurar("ipe", copia, () =>
        {
            pausa.SetResult();
            return liberar.Task.WaitAsync(TimeSpan.FromSeconds(20));
        });
        await pausa.Task.WaitAsync(TimeSpan.FromSeconds(10));
        bool durante;
        try
        {
            var leituras = await Task.WhenAll(Ver("ipe"), Ver("mare"));
            using var sem = await Chamar(http, "x", "ipe", "ipe");
            using var indevida = await Chamar(http, "lia", "mare", "mare", HttpMethod.Put);
            using var autorizada = await Chamar(http, "rui", "mare", "mare", HttpMethod.Put);
            string entregue = await Ver("mare");
            durante = leituras.SequenceEqual(["Engano", "Revisão"]) && (int)sem.StatusCode == 401
                && (int)indevida.StatusCode == 403 && (int)autorizada.StatusCode == 204
                && entregue == "Entregue";
            Console.WriteLine($"antes={inicial} intervalo={string.Join("/", leituras)} envio={entregue}");
        }
        finally { liberar.TrySetResult(); }
        await volta;
        string a = await Ver("ipe"), b = await Ver("mare");
        var final = Iniciais[1] with { Servico = "Entregue" };
        Console.WriteLine($"Ipê={a} Maré={b}");
        Exigir(inicial == "Revisão" && durante && a == "Pintura" && b == "Entregue"
               && (await Consultar("ipe"))!.Recibo.SequenceEqual(Recibo(Iniciais[0]))
               && (await Consultar("mare"))!.Recibo.SequenceEqual(Recibo(final)),
               "plantão inconsistente");
    }
}
```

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
| Sem identidade, tentativa de Lia na Maré, entrega por Rui | 401, 403 e 204 |
| Maré ainda dentro da pausa | Entregue |
| Depois de confirmar a troca | Pintura e Entregue |

O defeito final usa a oficina errada na leitura. As escritas podem até estar certas no banco. O programa entrega a resposta errada para a pessoa certa. Essa diferença explica por que o plantão precisa de uma conferência pela porta do cliente e outra diretamente nos dados.

```bash
docker compose exec -T db psql -U postgres -d oficinas -v ON_ERROR_STOP=1 -c "SELECT empresa,numero,servico,convert_from(anexo,'UTF8') FROM fichas ORDER BY empresa"
./m sql -c "SELECT empresa,numero,servico,convert_from(anexo,'UTF8') FROM fichas ORDER BY empresa"
```

Procure `ipe|7|Pintura` e `mare|7|Entregue`. Só convertemos para texto porque estes recibos foram criados em UTF-8. Faça a prova completa em um único contêiner e depois desligue a bancada. A parada abaixo preserva os volumes.

```bash
docker compose run --rm -T dev bash validar
docker compose down
./m down
```

## O parecer que eu levaria à reunião

A Maré concluiu uma entrega com a transação da vizinha aberta. A Ipê recebeu a versão recuperada com o recibo correspondente. Constatamos esse comportamento sob uma ordem controlada, em um servidor e com os documentos pequenos da bancada. As provas anteriores exercitam cache, fila e arquivos separadamente. No plantão a leitura vai diretamente ao banco. Com réplicas e cache ativos, inclua a geração da recuperação nas chaves e exija a confirmação de invalidação antes de declarar a troca concluída.

Antes de atender uma oficina real, ensaie a perda da conexão na confirmação, meça o tempo de recuperação com volume representativo e delimite até qual instante é aceitável perder alterações. O teste de hoje mede correção em uma janela escolhida. Ele não estabelece uma meta de disponibilidade.

Agora leve a prova para dois laboratórios com a mesma numeração de exames. Durante a correção de um laudo, faça o outro laboratório liberar um resultado. Que indício convenceria você de que ninguém recebeu o laudo alheio? Confira a identidade do destinatário, o conteúdo efetivamente entregue e a referência ao arquivo. Foi assim que duas fichas de número 7 nos ensinaram a testar mais do que uma contagem.

---

[A despedida sem apagar a vizinha](15%20-%20A%20despedida%20sem%20apagar%20a%20vizinha.md) · [Sumário](Sum%C3%A1rio.md)
