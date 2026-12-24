# 11. Quem devolve a vaga

A cooperativa tem duas mesas para receber lotes. O terceiro fornecedor espera. Uma das entregas é recusada. No fim do turno ninguém está sendo atendido, mas o painel mostra apenas uma mesa livre. O que ficou para trás?

## Conte direitos de entrar

Uma autorização de entrada tem tempo de vida diferente do trabalhador que a usa. Enquanto o comprador aguarda uma ligação, a thread pode atender outra coisa. A mesa continua ocupada pelo processo de conferência daquela entrega. Precisamos limitar atendimentos em andamento mesmo durante uma suspensão.

`SemaphoreSlim(2, 2)` nasce com duas permissões disponíveis e capacidade máxima de duas. `WaitAsync` consome uma quando possível ou entrega uma espera pendente. `Release` devolve a permissão. O [contrato do semáforo](https://learn.microsoft.com/en-us/dotnet/api/system.threading.semaphoreslim) deixa essa contabilidade com quem o utiliza. Estabelecer o máximo ajuda a encontrar devoluções em excesso.

## Desenhe a saída antes da entrada

Em `aulas/11.cs`, abra o bloco `try` **depois** de conseguir a permissão. Escreva primeiro o `finally` que devolve a vaga. Só depois implemente o trecho que pode falhar. Essa ordem de escrita ajuda a detectar um erro sutil. Se uma espera cancelada antes de entrar também atravessasse a devolução, o programa criaria uma autorização que nunca teve.

```csharp
static partial class Esteira
{
    public static async Task Aula11(bool erro, string[] args)
    {
        using var vagas = new SemaphoreSlim(2, 2);
        var soltar = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int entradas = 0;
        async Task Atender(bool recusar)
        {
            await vagas.WaitAsync();
            try
            {
                Interlocked.Increment(ref entradas);
                await soltar.Task;
                if (recusar) throw new IOException("lote recusado");
            }
            finally
            {
                if (!(erro && recusar)) vagas.Release();
            }
        }
        var primeiro = Atender(true);
        var segundo = Atender(false);
        var terceiro = Atender(false);
        bool respeitouLimite = entradas == 2 && vagas.CurrentCount == 0 && !terceiro.IsCompleted;
        soltar.SetResult();
        try { await Task.WhenAll(primeiro, segundo, terceiro).WaitAsync(TimeSpan.FromSeconds(5)); }
        catch (IOException e) when (e.Message == "lote recusado") {}
        if (!respeitouLimite || entradas != 3) throw new Exception("admissão");
        Console.WriteLine($"livres={vagas.CurrentCount}");
        Exigir(primeiro.IsFaulted && terceiro.IsCompletedSuccessfully && vagas.CurrentCount == 2,
                "permissão perdida");
    }
}
```

Faça um risco para cada entrada logo após obter a vaga. Usamos `Interlocked.Increment`, visto no capítulo anterior, para que dois riscos não se sobreponham. Antes de abrir o portão deve haver dois. O terceiro atendimento também estaria pendente se tivesse entrado sem permissão e parado no mesmo portão. Por isso olhamos quantos entraram além de conferir se a tarefa terminou.

Os dois primeiros atendimentos avançam até o mesmo portão. O terceiro encontra o limite. Ao abrir o portão, exigimos que o primeiro lance uma exceção de entrada e saída. O segundo libera sua vaga e o terceiro consegue terminar, inclusive no modo defeituoso. Justamente por isso, conferir apenas se os três saíram não encontra a perda de capacidade. No final exigimos três entradas e duas vagas livres. A primeira conta detecta uma entrada que faltou. A segunda detecta uma devolução esquecida.

```bash
docker compose run --rm -T dev bash montar 11 aula
docker compose run --rm -T dev bash montar 11 erro

./m aula 11
./m erro 11
docker compose run --rm -T dev bash validar 11
```

No fim, `livres=1` denuncia a devolução esquecida. Em um processo de longa duração, outra recusa poderia consumir a última vaga. Um reinício devolveria a capacidade e a impressão de que o problema desapareceu. Em uma investigação real, compare quantas permissões foram concedidas e devolvidas até o momento em que todas as operações conhecidas já terminaram.

## O limite que falta

O contador de vagas é uma fotografia. Ler `CurrentCount` e decidir entrar depois permite que outra chamada consuma a última vaga no intervalo. Aqui só usamos essa propriedade em pontos que controlamos. Também não fizemos promessa de ordem rígida de chegada. Se a regra de negócio exigir ordem, precisaremos registrá-la.

Suponha que enviemos cem mil atendimentos de uma vez e só dois consigam entrar. Para cada um dos demais ainda pode existir uma tarefa pendente, o lote original e os dados necessários para retomar. Limitar o trabalho ativo deixa em aberto quanto trabalho pode aguardar.

**Decisão para um cliente de banco.** Há seis conexões e duas precisam ficar disponíveis para consultas. Um semáforo de quatro permissões em cada uma de três réplicas atende à regra?

**Conferência.** Cada processo protege seu conjunto local. Juntos podem tentar doze importações. Considere a capacidade conjunta, o agrupamento de conexões por processo e a reserva para outras operações. No próximo passo vamos mexer em outra fila, a de lotes já prontos para os quais ninguém ainda conseguiu uma mesa.

---

[Dois fiscais e um único total](10%20-%20Dois%20fiscais%20e%20um%20%C3%BAnico%20total.md) · [Sumário](Sum%C3%A1rio.md) · [O limite entre duas velocidades](12%20-%20O%20limite%20entre%20duas%20velocidades.md)
