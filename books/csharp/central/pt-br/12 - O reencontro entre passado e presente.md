# 12. O reencontro entre passado e presente

A atendente escreveu enquanto Bia abria a conversa. A resposta foi gravada. A ligação estava funcionando. A tela entrou na sala correta. Só quando Bia fechou e abriu de novo a frase apareceu. Não houve queda de serviço. Onde caberia a perda?

Coloque em ordem três cartões. Ler as mensagens anteriores. Gravar uma nova mensagem. Começar a receber os avisos da sala. Se a gravação ficar exatamente entre os outros dois, a leitura termina cedo e a inscrição começa tarde.

![A consulta termina com a posição 1. O servidor grava 2 e emite o sinal antes de a tela começar a ouvir.](imagens/intervalo.png)

## Prefira cobrir o mesmo instante duas vezes

Instale o receptor, faça a conexão entrar na sala e aguarde a confirmação da entrada. Só então consulte o histórico. Uma escrita anterior à entrada aparecerá na consulta. Uma escrita posterior pode aparecer no histórico e no aviso. A tela que sabe eliminar repetições tem como resolver esse excesso. Ela não tem como adivinhar uma frase que nenhuma fonte entregou.

Em `aulas/12.cs` o método `Dizer` grava o texto antes de emitir `Mudou`. O sinal não transporta a frase. `Depois` verifica a permissão e busca o lote. `Cortar` será usado nos incidentes das aulas 13 e 14. Remova esse método de teste em qualquer aplicação real.

```csharp
using System.Threading.Channels;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;

static partial class Central
{
    public sealed class Conversa(Portaria p) : Atendente(p)
    {
        public async Task<Mensagem[]> Depois(string sala, long posicao)
        {
            Autorizar(sala);
            return await Ler(sala, posicao);
        }

        public async Task<long> Dizer(string sala, string pedido, string texto)
        {
            Autorizar(sala);
            long posicao = await Registrar(sala, pedido, texto);
            await Clients.Group(sala).SendAsync("Mudou");
            return posicao;
        }

        public string Ligacao() => Context.ConnectionId;
        public void Cortar() => Context.GetHttpContext()!.Abort();
    }

    static WebApplication Replica(Portaria p)
    {
        var app = AbrirHub(s => s.AddSingleton(p));
        app.MapHub<Conversa>("/sala");
        return app;
    }

    static async Task<Mensagem[]> Atualizar(HubConnection c, Tela tela)
    {
        var lote = await c.InvokeAsync<Mensagem[]>("Depois", "azul", tela.Ate);
        foreach (var m in lote) tela.Receber(m);
        return lote;
    }

    public static async Task Aula12(bool erro, string[] args)
    {
        await Preparar();
        await Registrar("azul", "a", "Oi");
        var p = new Portaria();
        await using var app = Replica(p);
        using var http = await Cliente(app);
        await using var c = Conectar(http.BaseAddress!, p.Bia);
        var sinais = Channel.CreateBounded<bool>(1);
        var tres = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int avisos = 0;
        c.On("Mudou", () =>
        {
            sinais.Writer.TryWrite(true);
            if (Interlocked.Increment(ref avisos) == 3) tres.TrySetResult();
        });
        await c.StartAsync();
        var tela = new Tela("azul");
        if (!erro) await c.InvokeAsync("Entrar", "azul");
        await Atualizar(c, tela);
        await c.InvokeAsync<long>("Dizer", "azul", "b", "Cheguei");
        if (erro) await c.InvokeAsync("Entrar", "azul");
        using var espera = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        try { await sinais.Reader.ReadAsync(espera.Token); }
        catch (OperationCanceledException) when (erro && espera.IsCancellationRequested)
        {
            if (tela.Ate != 1 || !(await Ler("azul", 1)).SequenceEqual([new Mensagem("azul", 2, "Cheguei")]))
                throw new Exception("controle da inscrição");
            Console.WriteLine($"na tela={tela.Visiveis.Count}");
            throw new Prova("janela na entrada");
        }
        if (erro) throw new Exception("aviso inesperado antes da entrada");
        var lote = await c.InvokeAsync<Mensagem[]>("Depois", "azul", tela.Ate);
        // A leitura terminou no servidor. A tela ainda não aplicou o lote.
        await c.InvokeAsync<long>("Dizer", "azul", "c", "Preciso de ajuda");
        await c.InvokeAsync<long>("Dizer", "azul", "d", "Pedido 7");
        await tres.Task.WaitAsync(TimeSpan.FromSeconds(5));
        foreach (var m in lote) tela.Receber(m);
        if (tela.Ate != 2 || !sinais.Reader.TryRead(out _) || sinais.Reader.TryRead(out _))
            throw new Exception("não agrupou os avisos");
        await Atualizar(c, tela);
        Console.WriteLine($"na tela={tela.Visiveis.Count}");
        if (!tela.Visiveis.Select(m => m.Texto).SequenceEqual(["Oi","Cheguei","Preciso de ajuda","Pedido 7"]))
            throw new Exception("lote incompleto");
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

A função `Atualizar` entrega as mensagens à tela e devolve o lote original. O próximo passo precisa da tela preenchida. Na troca de instância da aula 14 também vamos examinar o que chegou pela rede, inclusive as repetições que a tela sabe esconder.

A própria cliente escreve “Cheguei”. O aviso pode chegar antes de a chamada terminar. O canal de uma posição, criado antes da conexão, conserva esse aviso até a leitura. Depois de retirar o sinal, buscamos o lote, mas ainda não o aplicamos à tela. Nesse intervalo chegam “Preciso de ajuda” e “Pedido 7”.

No modo de erro, a nova inscrição só ocorre depois de `Dizer` terminar. Só o modo de erro espera o primeiro aviso até o fim dos dois segundos e trata esse cancelamento como a contraprova. Antes de acusar `janela na entrada`, o programa confirma que “Cheguei” está no diário na posição 2 e que a tela parou na 1. Procure `na tela=1`. Aumentar a espera para dez segundos não cria uma segunda emissão daquele aviso.

## Troque uma única vez por um ciclo

No caminho correto, o `TaskCompletionSource` comprova a chegada dos três avisos no total. Se a espera pelo terceiro exceder cinco segundos, o teste relata o tempo esgotado. A falha não pode ser atribuída à inscrição inicial, pois o primeiro aviso já chegou. As duas últimas mensagens chegaram enquanto a cliente ainda tratava o lote anterior. `TryWrite` encontra espaço uma vez e falha na segunda tentativa. Continuamos com uma consulta pendente. Depois de aplicar o primeiro lote, a tela está na posição 2. Uma nova busca por posição recupera os dois textos, na ordem. Confira `na tela=4`.

Em um consumidor contínuo, uma única rotina pode esperar sinais e aplicar cada lote antes de consultar de novo. A contraprova move a entrada para depois da gravação. Se você a deslocar para depois da consulta, mas ainda antes da gravação, o ensaio também pode passar. Ele só observa a janela quando alguém escreve dentro dela. O canal transporta apenas o pedido de consulta. Se contivesse os textos, descartar o sinal excedente teria perdido a quarta fala. E se nenhum aviso chegar, ainda será preciso consultar o histórico na retomada ou em intervalos previstos.

Em um histórico grande, substitua `Ler` por lotes limitados. Continue a partir do último item aplicado até alcançar o limite do recorte e processe os sinais acumulados. A autorização precisa acompanhar cada lote. Limite ainda tamanho e frequência das entradas de `Dizer` antes de expor a operação.

Uma sala de leilão exibe o maior lance. Se receber dez avisos durante a leitura, pode reuni-los em uma única nova consulta? Para exibir o maior valor, sim. Para exibir a sequência dos lances, a mesma consulta deve devolver todas as posições novas. Podemos fundir sinais quando os fatos permanecem disponíveis.

---

[A segunda instância precisa saber](11%20-%20A%20segunda%20inst%C3%A2ncia%20precisa%20saber.md) · [Sumário](Sum%C3%A1rio.md) · [O que fazer quando a conversa cai](13%20-%20O%20que%20fazer%20quando%20a%20conversa%20cai.md)
