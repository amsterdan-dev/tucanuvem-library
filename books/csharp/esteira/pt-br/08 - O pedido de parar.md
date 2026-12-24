# 8. O pedido de parar

Ao receber a terceira oferta, o comprador diz que já viu o suficiente. Desta vez a conferência acontece em outra parte do programa. Ana aperta o botão de parar e vê uma confirmação. O relatório, porém, diz que dez linhas passaram pela mesa.

No capítulo 6 quem consumia os dados podia simplesmente sair do laço. Aqui vamos manter o laço intacto e pedir que o trabalho em curso observe uma decisão tomada fora dele.

## Siga o pedido da origem até a leitura

Um `CancellationTokenSource` é a autoridade que pode pedir a interrupção. Ele entrega um `CancellationToken`, um sinal que os demais podem observar. Entregar o sinal à fonte de dados dá a ela a oportunidade de interromper uma espera. Se o sinal parar no primeiro método, as chamadas internas permanecem alheias ao pedido.

Em `aulas/08.cs` conecte o pedido ao enumerador por `WithCancellation`. Reabra `Fluxo`. O atributo `EnumeratorCancellation` identifica em qual parâmetro o iterador gerado deve incorporar o sinal passado ao enumerá-lo. A verificação no início de cada volta cobre o caso em que há dados prontos. O argumento de `ReadLineAsync` alcança a espera por dados futuros, conforme o suporte do leitor concreto.

```csharp
static partial class Esteira
{
    sealed class LeituraPendente : TextReader
    {
        public TaskCompletionSource Iniciou { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override async ValueTask<string?> ReadLineAsync(CancellationToken token)
        {
            Iniciou.TrySetResult();
            await Task.Delay(TimeSpan.FromSeconds(2), token);
            return null;
        }
    }

    static async Task CancelarDuranteLeitura()
    {
        using var arquivo = new LeituraPendente();
        using var pedido = new CancellationTokenSource();
        await using var itens = Fluxo(arquivo).GetAsyncEnumerator(pedido.Token);
        Task<bool> leitura = itens.MoveNextAsync().AsTask();
        await arquivo.Iniciou.Task.WaitAsync(TimeSpan.FromSeconds(2));
        pedido.Cancel();
        try { await leitura; }
        catch (OperationCanceledException e) when (e.CancellationToken == pedido.Token)
        {
            Console.WriteLine("leitura pendente cancelada");
            return;
        }
        throw new Exception("leitura pendente ignorou o cancelamento");
    }

    public static async Task Aula08(bool erro, string[] args)
    {
        using var pedido = new CancellationTokenSource();
        using var arquivo = new StringReader(string.Join('\n', Gerar(10)));
        int lidas = 0;
        bool interrompeu = false;
        try
        {
            var token = erro ? CancellationToken.None : pedido.Token;
            await foreach (var item in Fluxo(arquivo).WithCancellation(token))
            {
                if (++lidas == 3) pedido.Cancel();
            }
        }
        catch (OperationCanceledException e) when (e.CancellationToken == pedido.Token)
        {
            interrompeu = true;
        }
        Console.WriteLine($"cancelado={interrompeu} lidas={lidas}");
        Exigir(interrompeu && lidas == 3, "cancelamento ignorado");
        await CancelarDuranteLeitura();
    }
}
```

## E se a leitura já começou?

Faça duas previsões. No laço das dez linhas, há uma checagem antes de pedir a próxima. Se apagarmos apenas o sinal que chega a `ReadLineAsync`, essa checagem ainda interrompe o laço. Mas quem vai acordar uma leitura que já está esperando?

`LeituraPendente` simula um arquivo lento. O primeiro `MoveNextAsync` pede uma linha. Transformamos seu resultado em tarefa uma única vez com `AsTask` e guardamos a tarefa para observar o desfecho. O portão `Iniciou` avisa que o leitor recebeu o pedido. Só então cancelamos. O prazo de dois segundos limita a espera se o sinal se perder. Se a leitura terminar como um fim de arquivo normal, a prova falha.

## O instante em que a decisão vale

Trace três colunas, número da linha, situação do pedido e efeito produzido. Na terceira volta, incrementamos a contagem antes de chamar `Cancel`. A linha já chegou ao consumidor. É o pedido da quarta que deve fracassar. Uma exceção `OperationCanceledException` transporta essa decisão. O filtro compara o token, para que o teste não comemore a interrupção de uma operação sem relação com o comprador.

```bash
docker compose run --rm -T dev bash montar 08 aula
docker compose run --rm -T dev bash montar 08 erro

./m aula 08
./m erro 08
docker compose run --rm -T dev bash validar 08
```

Com `CancellationToken.None` o pedido chega à origem e fica lá. O resultado `cancelado=False lidas=10` indica exatamente onde procurar. Reencaixe o sinal e observe `cancelado=True lidas=3`. Aqui a sequência de acontecimentos é reproduzível. Um temporizador de um milissegundo poderia vencer antes da primeira leitura ou depois da décima, dependendo da máquina.

O [modelo de cancelamento cooperativo](https://learn.microsoft.com/en-us/dotnet/standard/threading/cancellation-in-managed-threads) deixa a escolha dos pontos seguros com quem realiza o trabalho. Uma vez pedido o cancelamento, ainda pode haver operações concluídas. Imagine ter enviado três comprovantes. Fechar o relatório não os recolhe da caixa de entrada de ninguém.

Na cópia de treino, troque em `aulas/06.cs` apenas `entrada.ReadLineAsync(parar)` por `entrada.ReadLineAsync(CancellationToken.None)`. Rode `./m aula 08`. A primeira previsão se confirma com três linhas. Depois aparece “leitura pendente ignorou o cancelamento”. Essa alteração manual quebra uma prova extra do modo normal. Restaure `parar` e confirme “leitura pendente cancelada” antes de seguir.

## Imponha um prazo sem apagar a causa

Se a feira também impuser um prazo, crie uma segunda fonte e ligue os dois sinais com `CreateLinkedTokenSource`. O trabalho recebe o token combinado. Ao tratar o resultado, consulte as fontes originais se for preciso distinguir desistência de prazo vencido. Defina antes o que registrar se ambos estiverem sinalizados. Descarte as fontes ao final para desfazer inscrições. Descartar uma fonte, por si só, não comunica a decisão de cancelar.

**Oficina.** Um exportador grava dez mil linhas. O cliente cancela logo após a milésima. Você marcaria mil como ponto de retomada?

**Conferência.** Descubra quantas foram gravadas de forma durável. Uma contagem na memória pode incluir dados que ainda estão num buffer. Antes de fazer a escrita sobreviver a uma parada, vamos distribuir a leitura entre mais de um trabalhador sem perder o final do arquivo.

---

[O preço conhecido no balcão](07%20-%20O%20pre%C3%A7o%20conhecido%20no%20balc%C3%A3o.md) · [Sumário](Sum%C3%A1rio.md) · [O pedaço que sobrou](09%20-%20O%20peda%C3%A7o%20que%20sobrou.md)
