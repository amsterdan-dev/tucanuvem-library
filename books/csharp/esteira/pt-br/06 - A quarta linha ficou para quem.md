# 6. A quarta linha ficou para quem

O comprador quer ver só as três primeiras ofertas. Quando ele fecha a tela, Ana pretende continuar a conferência a partir da quarta. Dois programas exibem as mesmas três. Um deles já foi até o fim do arquivo. Como descobrir qual?

## Observe a fonte depois da tela

Escreva em `aulas/06.cs` um consumidor que sai do laço depois da terceira oferta. Em seguida, leia uma linha diretamente do leitor original. Este é o detalhe importante da experiência. Contar os itens exibidos só examina o resultado que os dois programas têm em comum.

`Gerar(10)` cria uma entrada conhecida. A quarta posição tem preço 104 e saldo 4. Nesta prova usamos `StringReader` sobre um texto pequeno já montado na memória. Assim podemos inspecionar exatamente a próxima linha lógica. A experiência com arquivo em disco virá mais tarde.

```csharp
static partial class Esteira
{
    static async IAsyncEnumerable<Oferta> Fluxo(TextReader entrada,
        [EnumeratorCancellation] CancellationToken parar = default)
    {
        while (true)
        {
            parar.ThrowIfCancellationRequested();
            string? linha = await entrada.ReadLineAsync(parar);
            if (linha is null) yield break;
            yield return Ler(linha);
        }
    }

    public static async Task Aula06(bool erro, string[] args)
    {
        using var arquivo = new StringReader(string.Join('\n', Gerar(10)));
        using var copia = erro ? new StringReader(await arquivo.ReadToEndAsync()) : null;
        int vistas = 0;
        await foreach (var oferta in Fluxo(copia ?? arquivo))
            if (++vistas == 3) break;
        var proxima = arquivo.ReadLine();
        Console.WriteLine($"consumidas={vistas} próxima={proxima ?? "fim"}");
        Exigir(proxima == "4;104;4", "leitura adiantada");
    }
}
```

## Desmonte uma volta do laço

Ao chamar `Fluxo` recebemos uma sequência assíncrona de ofertas, `IAsyncEnumerable<Oferta>`. Quem percorre a sequência pede um enumerador, o objeto que sabe onde estamos. A cada passo, `await foreach` pede o avanço por meio de `MoveNextAsync`. Se houver uma leitura pendente, o consumidor pode suspender enquanto aguarda. Se houver uma linha pronta, o avanço pode terminar imediatamente.

`yield return` entrega o valor corrente e suspende o produtor naquele ponto. Ele precisa de outro pedido de avanço para voltar ao início do laço. Já `yield break` informa o fim. Ao sair com `break` o consumidor providencia o descarte assíncrono do enumerador. Quem criou o leitor continua responsável por ele. Por isso conseguimos interrogá-lo depois de sair.

Essa divisão permite deixar o tempo de leitura nas mãos de quem consome. A documentação sobre [sequências assíncronas](https://learn.microsoft.com/en-us/dotnet/csharp/asynchronous-programming/generate-consume-asynchronous-stream) detalha a passagem do pedido de cancelamento pelo enumerador. Por enquanto repare que o pedido é verificado antes da leitura e pode chegar à própria operação que espera pelos caracteres.

```bash
docker compose run --rm -T dev bash montar 06 aula
docker compose run --rm -T dev bash montar 06 erro

./m aula 06
./m erro 06
docker compose run --rm -T dev bash validar 06
```

Na versão defeituosa, a cópia chega pronta à sequência. `ReadToEndAsync` pode liberar o trabalhador enquanto espera, mas pede o texto inteiro antes de oferecer a primeira linha. O contador ainda marca três e a fonte original responde `fim`. Na outra execução, encontramos `próxima=4;104;4`. Remova a cópia e confirme de novo.

## Onde termina a garantia

Num arquivo real, o leitor pode trazer do sistema operacional um bloco com várias linhas e guardar internamente os bytes seguintes. A quarta linha continua disponível **no mesmo leitor**. A posição do disco por baixo dele talvez já tenha avançado. Guardar a posição bruta como recibo de trabalho concluído pode fazer uma retomada pular registros.

Há um segundo limite. Mesmo um leitor que entrega uma linha de cada vez pode receber uma única linha de vários gigabytes. Na feira controlamos a largura no gerador. Para fornecedores externos seria necessário impor o limite durante a leitura, antes de montar a string inteira.

## Relatório de madrugada

Um relatório só exibe dez registros, mas ordena todo o histórico por preço antes de pegar os dez primeiros. Parar o consumidor depois de dez resolve a leitura do histórico?

**Verificação.** Sem informação sobre a ordem, o último preço ainda pode ser o menor. A ordenação pode exigir percorrer tudo. Um índice que já forneça a ordem muda a decisão. Outra saída é manter só os dez melhores durante a passagem, aceitando o custo de ler até o fim. No balcão, algumas respostas podem chegar ainda mais cedo, porque conhecemos o preço antes de iniciar qualquer espera.

---

[Duas esperas e uma fila](05%20-%20Duas%20esperas%20e%20uma%20fila.md) · [Sumário](Sum%C3%A1rio.md) · [O preço conhecido no balcão](07%20-%20O%20pre%C3%A7o%20conhecido%20no%20balc%C3%A3o.md)
