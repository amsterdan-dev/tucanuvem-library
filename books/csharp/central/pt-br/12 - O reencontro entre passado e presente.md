# 12. O reencontro entre passado e presente

A atendente escreveu enquanto Bia abria a conversa. A resposta foi gravada. A ligação estava funcionando. A tela entrou na sala correta. Só quando Bia fechou e abriu de novo a frase apareceu. Não houve queda de serviço. Onde caberia a perda?

Coloque em ordem três cartões. Ler as mensagens anteriores. Gravar uma nova mensagem. Começar a receber os avisos da sala. Se a gravação ficar exatamente entre os outros dois, a leitura termina cedo e a inscrição começa tarde.

![A consulta termina com a posição 1. O servidor grava 2 e emite o sinal antes de a tela começar a ouvir.](imagens/intervalo.png)

## Prefira cobrir o mesmo instante duas vezes

Instale o receptor, faça a conexão entrar na sala e aguarde a confirmação da entrada. Só então consulte o histórico. Uma escrita anterior à entrada aparecerá na consulta. Uma escrita posterior pode aparecer no histórico e no aviso. A tela que sabe eliminar repetições tem como resolver esse excesso. Ela não tem como adivinhar uma frase que nenhuma fonte entregou.

Em `aulas/12.cs` o método `Dizer` grava o texto antes de emitir `Mudou`. O sinal não transporta a frase. `Depois` verifica a permissão e busca o lote. `Cortar` será usado exclusivamente para o incidente do próximo capítulo. Remova esse método de teste em qualquer aplicação real.

```csharp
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

    static async Task Atualizar(HubConnection c, Tela tela)
    {
        var lote = await c.InvokeAsync<Mensagem[]>("Depois", "azul", tela.Ate);
        foreach (var m in lote) tela.Receber(m);
    }

    public static async Task Aula12(bool erro, string[] args)
    {
        await Preparar();
        await Registrar("azul", "a", "Oi");
        var p = new Portaria();
        await using var app = Replica(p);
        using var http = await Cliente(app);
        await using var c = Conectar(http.BaseAddress!, p.Bia);
        var sinal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        c.On("Mudou", () => { sinal.TrySetResult(); });
        await c.StartAsync();
        var tela = new Tela("azul");
        if (!erro) await c.InvokeAsync("Entrar", "azul");
        await Atualizar(c, tela);
        await c.InvokeAsync<long>("Dizer", "azul", "b", "Cheguei");
        if (erro) await c.InvokeAsync("Entrar", "azul");
        try
        {
            await sinal.Task.WaitAsync(TimeSpan.FromSeconds(2));
            await Atualizar(c, tela);
        }
        catch (TimeoutException) { }
        Console.WriteLine($"na tela={tela.Visiveis.Count}");
        Exigir(tela.Visiveis.Select(m => m.Texto).SequenceEqual(["Oi","Cheguei"]), "janela na entrada");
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

Observe que a própria cliente provoca uma segunda escrita para controlar o instante do teste. A sala já está inscrita no caminho correto. O sinal pode chegar antes de o método de publicação retornar. O objeto que representa a espera já existe e conserva a conclusão. Ao receber o sinal, a tela volta ao banco e mostra as duas frases.

No modo de erro, a nova inscrição só ocorre depois de `Dizer` terminar. O prazo se esgota e `na tela=1` denuncia a janela. Aumentar a espera para dez segundos não cria uma segunda emissão daquele aviso.

## Troque uma única vez por um ciclo

O `TaskCompletionSource` representa um despertar no ensaio. Para continuar recebendo, mantenha um consumidor serial e um indicador de atualização pendente. Uma fila de uma posição funciona para sinais indistinguíveis de “consulte de novo”. Enquanto lê um lote, um sinal novo precisa deixar a próxima leitura pendente. Limpar o indicador depois da consulta pode apagar justamente essa novidade.

Em um histórico grande, substitua `Ler` por lotes limitados. Continue a partir do último item aplicado até alcançar o limite do recorte e processe os sinais acumulados. A autorização precisa acompanhar cada lote. Limite ainda tamanho e frequência das entradas de `Dizer` antes de expor a operação.

Uma sala de leilão exibe o maior lance. Se receber dez avisos durante a leitura, pode reuni-los em uma única nova consulta? Para exibir o maior valor, sim. Para exibir a sequência dos lances, a mesma consulta deve devolver todas as posições novas. Podemos fundir sinais quando os fatos permanecem disponíveis.

---

[A segunda instância precisa saber](11%20-%20A%20segunda%20inst%C3%A2ncia%20precisa%20saber.md) · [Sumário](Sum%C3%A1rio.md) · [O que fazer quando a conversa cai](13%20-%20O%20que%20fazer%20quando%20a%20conversa%20cai.md)
