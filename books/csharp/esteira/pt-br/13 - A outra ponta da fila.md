# 13. A outra ponta da fila

O disco da cooperativa enche. A mesa para de receber fichas. A fila ocupa as duas vagas e o leitor fica esperando a próxima. O operador aguarda que o programa termine para ver o relatório de erro. Ninguém faz mais nada.

## Por que aguardar os dois não basta

`Task.WhenAll` só termina quando todas as tarefas fornecidas terminam. Uma delas pode ter falhado há muito tempo e a outra continuar viva. Precisamos especificar como uma ponta descobre que a outra saiu, inclusive quando o resultado normal seria esperar.

| Quem parou | O que a outra ponta pode estar esperando | Como acordá-la |
| --- | --- | --- |
| Origem | Mais uma ficha | Encerrar a escrita levando a causa |
| Destino | Espaço para entregar | Cancelar a escrita pendente |
| Operador | Encerramento de ambos | Propagar seu pedido às duas pontas |

Em `aulas/13.cs`, escreva `Transportar` para receber duas funções. Uma sabe produzir e a outra sabe consumir. O método que as reúne é dono do canal e do sinal local. Ligar esse sinal ao pedido externo permite interromper a operação sem tomar do operador a autoridade sobre outros trabalhos.

```csharp
static partial class Esteira
{
    static async Task Transportar<T>(Func<ChannelWriter<T>, CancellationToken, Task> produzir,
        Func<T, CancellationToken, Task> consumir, CancellationToken token, bool abandonar = false)
    {
        using var parar = CancellationTokenSource.CreateLinkedTokenSource(token);
        var fila = Fila<T>(2);
        async Task Enviar()
        {
            Exception? causa = null;
            try { await produzir(fila.Writer, parar.Token); }
            catch (Exception e) { causa = e; throw; }
            finally { fila.Writer.TryComplete(causa); }
        }
        async Task Receber()
        {
            try
            {
                await foreach (var item in fila.Reader.ReadAllAsync(parar.Token))
                {
                    parar.Token.ThrowIfCancellationRequested();
                    await consumir(item, parar.Token);
                }
            }
            catch
            {
                if (!abandonar) parar.Cancel();
                throw;
            }
        }
        await Task.WhenAll(Enviar(), Receber());
    }

    public static async Task Aula13(bool erro, string[] args)
    {
        using var resgate = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        bool saiu = false, destinoFalhou = false;
        async Task Fonte(ChannelWriter<int> canal, CancellationToken token)
        {
            try { for (int i = 1; i <= 20; i++) await canal.WriteAsync(i, token); }
            finally { saiu = true; }
        }
        try
        {
            await Transportar<int>(Fonte, (_, _) => throw new IOException("disco cheio"),
                                   resgate.Token, erro);
        }
        catch (IOException e) when (e.Message == "disco cheio") { destinoFalhou = true; }
        Console.WriteLine($"encerrou={saiu} resgate={resgate.IsCancellationRequested}");
        Exigir(saiu && destinoFalhou && !resgate.IsCancellationRequested, "produtor abandonado");
    }
}
```

## Provoque a falha no lugar mais incômodo

Ao iniciar `Enviar` há espaço para dois itens. Antes de conseguir entregar vinte, a origem terá de esperar. O destino falha na primeira retirada. Mesmo que uma vaga se libere e o leitor consiga aproveitá-la, ainda faltarão muitas. No caminho correto o destino pede cancelamento e relança a exceção com `throw`. A espera da origem termina, seu `finally` sinaliza o encerramento e o operador pode descobrir que o disco encheu.

```bash
docker compose run --rm -T dev bash montar 13 aula
docker compose run --rm -T dev bash montar 13 erro

./m aula 13
./m erro 13
docker compose run --rm -T dev bash validar 13
```

O relógio de dois segundos é uma saída de emergência do teste. No caminho defeituoso o sinal externo acaba fazendo o trabalho que o destino esqueceu. Ambos os caminhos chegam a `encerrou=True`. Só um chega com `resgate=False`. Se você testar apenas a saída do leitor, a proteção do ensaio poderá esconder o defeito.

## E se for a origem a falhar

Inverta a prova em uma cópia de treino de `aulas/13.cs`. Em `Transportar`, troque somente a última linha, `await Task.WhenAll(Enviar(), Receber());`, pelas quatro linhas abaixo. Vamos guardar as duas tarefas para descobrir quem percebeu a falha.

```cs
var envio = Enviar();
var leitura = Receber();
try { await Task.WhenAll(envio, leitura); }
finally { Console.WriteLine($"envio={envio.Status} leitura={leitura.Status}"); }
```

Conserve a assinatura e as chaves externas de `Aula13`. Troque só o corpo pelo trecho abaixo.

```cs
int vistas = 0;
async Task Fonte(ChannelWriter<int> canal, CancellationToken token)
{
    await canal.WriteAsync(1, token);
    throw new FormatException("linha quebrada");
}
try
{
    await Transportar<int>(Fonte, (_, _) =>
    {
        vistas++;
        return Task.CompletedTask;
    }, default);
    throw new Exception("falha omitida");
}
catch (FormatException e) when (e.Message == "linha quebrada")
{
    Console.WriteLine($"vistas={vistas}");
}
```

Rode `./m aula 13`. Agora troque apenas `TryComplete(causa)` por `TryComplete()` e repita o comando. Que parte da saída mudou? Em qual das duas execuções o destino saberia que a produção falhou sem consultar a tarefa do produtor?

**Leitura do resultado.** Nos dois casos a contagem é 1 e o envio termina em `Faulted`. O produtor relança a exceção, por isso a captura no chamador funciona nas duas vezes. Olhe para a leitura. Com a causa, ela termina em `Faulted`. Sem a causa, termina em `RanToCompletion`. Restaure o arquivo inteiro pelo primeiro bloco C# da aula e rode `docker compose run --rm -T dev bash validar 13` para recuperar a prova original.

`TryComplete(causa)` permite ao destino terminar de ler o que foi enviado e descobrir que a origem falhou. A primeira ficha pode já ter causado um efeito externo. O contrato de [canais assíncronos](https://devblogs.microsoft.com/dotnet/an-introduction-to-system-threading-channels/) ajuda a entender essa diferença entre conclusão e esvaziamento. Se várias operações falharem, guarde a tarefa do conjunto e examine suas exceções para investigação. Capturar uma exceção em `await` não enumera automaticamente todas as causas.

## Quem paga pelo pedaço já feito

Em uma conversão de vídeo, o último quadro está corrompido e os anteriores já foram enviados para um arquivo. Você colocaria o nome definitivo no diretório público antes de concluir a conversão?

**Comentário.** Pode valer a pena gravar em área temporária e publicar só depois de conferir o arquivo completo. Na feira queremos conservar lotes válidos para poder retomar. Vamos escolher a menor unidade que pode sobreviver sozinha e testar essa decisão com outro observador, conectado ao banco.

---

[O limite entre duas velocidades](12%20-%20O%20limite%20entre%20duas%20velocidades.md) · [Sumário](Sum%C3%A1rio.md) · [Até onde chegou a gravação](14%20-%20At%C3%A9%20onde%20chegou%20a%20grava%C3%A7%C3%A3o.md)
