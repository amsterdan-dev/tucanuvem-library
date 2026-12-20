# 10. Dois fiscais e um único total

Dois fiscais leem o zero na mesma folha. Um precisa acrescentar 790 centavos e o outro, 250. Cada um calcula o valor correto a partir do zero. Por que a folha pode terminar com menos de R$ 10,40?

## Construa uma corrida que sempre aparece

Somar a um campo exige ler, calcular e escrever. Se ambos lerem antes da primeira escrita, a segunda escrita substituirá a primeira. O resultado depende de como as operações se intercalam. Chamamos esse defeito de condição de corrida. Em vez de repetir o teste até ter azar, vamos escolher uma ordem permitida que o exponha.

| Fiscal A | Fiscal B | Folha |
| --- | --- | ---: |
| Copia 0 |  | 0 |
| Aguarda | Copia 0 | 0 |
|  | Escreve 250 | 250 |
| Escreve 790 |  | 790 |

Em `aulas/10.cs` faça as duas chamadas guardarem a leitura inicial antes de liberar qualquer cálculo. O contador de chegadas usa `Interlocked.Increment`. A operação indivisível devolve o novo número. Somente o segundo a chegar abre o portão. Se o próprio contador usasse a soma vulnerável, a prova teria dois defeitos e talvez nem chegasse ao fim.

```csharp
using System.Collections.Concurrent;

static partial class Esteira
{
    public static async Task Aula10(bool erro, string[] args)
    {
        System.Threading.Lock porta = new();
        int saldo = 0, processadas = 0;
        var totais = new ConcurrentDictionary<int, int>();
        var juntos = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        void Creditar(int centavos)
        {
            lock (porta) saldo += centavos;
        }
        async Task Somar(int centavos)
        {
            int anterior = saldo;
            if (Interlocked.Increment(ref processadas) == 2) juntos.SetResult();
            await juntos.Task;
            if (erro) saldo = anterior + centavos;
            else Creditar(centavos);
            totais.AddOrUpdate(1, centavos, (_, soma) => soma + centavos);
        }
        await Task.WhenAll(Somar(790), Somar(250));
        Console.WriteLine($"linhas={processadas} saldo={saldo} conferência={totais[1]}");
        Exigir(processadas == 2 && saldo == 1040 && totais[1] == saldo, "atualização perdida");
    }
}
```

## O tamanho da região protegida

`lock` só deixa um participante por vez entrar na região protegida pelo mesmo objeto. Lá dentro precisamos reler o valor **e** incrementá-lo. Experimente proteger somente `saldo = anterior + centavos`. A escrita fica ordenada e o defeito permanece, pois o número antigo já saiu da folha. Guarde o objeto de coordenação fora de `Somar`. Criar uma porta particular para cada fiscal permitiria duas entradas ao mesmo tempo.

No .NET 10, declare a porta como `System.Threading.Lock`. Desde o C# 13, o [compilador reconhece esse tipo](https://learn.microsoft.com/dotnet/csharp/language-reference/statements/lock) e usa `EnterScope`. Ao sair do bloco, até por exceção, o código gerado libera a porta. Se você guardar a mesma instância em uma variável do tipo `object`, a instrução `lock` sobre essa variável usará o mecanismo de `Monitor`. Misturar as duas formas pode deixar um fiscal entrar enquanto o outro ainda soma.

A função local `Creditar` delimita um trecho síncrono depois da espera. Para somar um inteiro isolado, `Interlocked.Add` também resolveria. Agora imagine que a folha guarde o total e o número de pagamentos. Um leitor que precise ver os dois juntos deve usar a mesma proteção que envolve as duas atualizações. Duas operações atômicas separadas deixam um instante em que apenas um dos campos mudou.

O código também mantém uma soma por balcão em `ConcurrentDictionary`. Para a chave 1, `AddOrUpdate` introduz o primeiro valor ou calcula um novo a partir do que encontrou. A [documentação da operação](https://learn.microsoft.com/en-us/dotnet/api/system.collections.concurrent.concurrentdictionary-2.addorupdate) alerta que a função de atualização pode rodar várias vezes em caso de disputa. A soma é pura. Se ela também enviasse o comprovante, alguém poderia recebê-lo duas vezes.

```bash
docker compose run --rm -T dev bash montar 10 aula
docker compose run --rm -T dev bash montar 10 erro

./m aula 10
./m erro 10
docker compose run --rm -T dev bash validar 10
```

Procure `linhas=2` nas duas versões. A falha pode deixar 790 ou 250, conforme a última escrita, e o valor independente é 1.040. O teste exige a soma correta, em vez de esperar um vencedor específico. Em um serviço com vários processos, cada instância teria seu próprio objeto de exclusão. Uma regra sobre o mesmo saldo entre instâncias precisa de coordenação no recurso comum.

## Duas vagas, uma reserva

Agora há uma vaga e duas pessoas. O código consulta se há lugar, aguarda o pagamento e só depois diminui o número de vagas. Usar `Interlocked.Decrement` no fim basta?

**Resposta.** O contador pode chegar corretamente a menos um. A condição e a reserva precisam formar uma única decisão. Reserve sob proteção curta, solte a proteção antes da espera e defina como devolver a vaga se o pagamento falhar. C# não permite `await` dentro de `lock`. Para limitar quantos atendimentos podem permanecer em andamento, o próximo capítulo usa uma ferramenta própria para essa espera.

---

[O pedaço que sobrou](09%20-%20O%20peda%C3%A7o%20que%20sobrou.md) · [Sumário](Sum%C3%A1rio.md) · [Quem devolve a vaga](11%20-%20Quem%20devolve%20a%20vaga.md)
