# 4. O preço ainda não chegou

Uma loja pediu o valor dos seis pacotes de café. O fornecedor recebeu a pergunta e prometeu conferir o preço. Ana já pode responder que a compra custa zero?

Tanto uma compra gratuita quanto uma resposta pendente podem aparecer com um zero na tela se o programa esconder a diferença. Vamos introduzir uma espera que você consegue abrir com a própria mão, sem depender da velocidade de uma rede.

## Uma promessa com três finais

Em `aulas/04.cs`, faça `Total` receber o saldo e uma `Task<int>`. A segunda representa uma operação que pode entregar um inteiro no futuro. Ao terminar, ela pode ter um resultado, uma falha ou um cancelamento. Enquanto está pendente, o preço continua desconhecido.

A primeira experiência terá o preço em mãos. Na segunda, escreva num papel o que deveria ser verdade em três momentos.

| Momento | Preço | Total |
| --- | --- | --- |
| Pedido recebido | Pendente | Pendente |
| Fornecedor confirma | 790 | Já pode ser calculado |
| Cliente recebe | 790 | 4.740 |

`TaskCompletionSource<int>` separa quem espera de quem decide quando responder. Entregamos `.Task` ao cálculo. Só o fornecedor de teste conserva o objeto que pode chamar `SetResult`. Assim, medir o estado antes da resposta deixa de ser uma corrida contra o relógio.

```csharp
static partial class Esteira
{
    static async Task<int> Total(Task<int> preco, int saldo, bool errado)
    {
        if (errado && !preco.IsCompleted) return 0;
        int confirmado = await preco;
        return confirmado * saldo;
    }

    public static async Task Aula04(bool erro, string[] args)
    {
        var pronto = Total(Task.FromResult(790), 6, erro);
        if (!pronto.IsCompletedSuccessfully || await pronto != 4740)
            throw new Exception("caso imediato");

        var resposta = new TaskCompletionSource<int>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var venda = Total(resposta.Task, 6, erro);
        bool pendente = !venda.IsCompleted;
        resposta.SetResult(790);
        int centavos = await venda;
        Console.WriteLine($"pendente={pendente} centavos={centavos}");
        Exigir(pendente && centavos == 4740, "confirmação antecipada");
    }
}
```

## Acompanhe a suspensão

`async` permite ao compilador organizar os pontos em que o método pode suspender. Na primeira chamada, o preço está pronto. `await` obtém o valor e o método pode terminar ainda na chamada inicial. Na segunda, o preço falta. O método preserva o que vai precisar, inclusive o saldo, registra como prosseguir e devolve uma tarefa pendente. Quem chamou `Total` volta a executar e ainda consegue perguntar se o cálculo terminou.

Há uma transformação de código aqui. O compilador gera uma máquina de estados. Um estado representa a espera, campos guardam valores necessários depois da pausa e a continuação sabe em qual parte retomar. Consulte [o percurso do código gerado](https://devblogs.microsoft.com/dotnet/how-async-await-really-works/) depois de tentar identificar quais valores precisam sobreviver neste caso. Não presuma que cada `await` cria uma thread. Uma thread é uma linha de execução do processo. Enquanto esperamos, outra operação pode aproveitar a que deixamos disponível.

`RunContinuationsAsynchronously` evita que a continuação registrada rode de forma síncrona dentro de `SetResult`. Imagine o fornecedor respondendo enquanto ainda protege sua planilha contra outras alterações. Fazer o cálculo do cliente dentro dessa chamada prolongaria a região protegida. A opção controla esse encontro. Não obriga o caminho de preço já pronto a suspender.

```bash
docker compose run --rm -T dev bash montar 04 aula
docker compose run --rm -T dev bash montar 04 erro

./m aula 04
./m erro 04
docker compose run --rm -T dev bash validar 04
```

O defeito devolve `pendente=False centavos=0`. Ele passou pelo caso imediato. Um teste que só devolve preços com `Task.FromResult` deixaria escapar exatamente o erro que queríamos encontrar.

## Outra forma de terminar

Substitua `SetResult(790)` por `SetException(new IOException("fornecedor indisponível"))`. Qual linha recebe a exceção? Em que lugar você mostraria a opção de tentar de novo ao cliente?

**Percurso.** A espera em `Total` observa a falha e a tarefa do total termina com falha também. O chamador a encontra em `await venda`. Ele tem o contexto da venda para decidir se vale consultar de novo. Capture a exceção esperada nessa fronteira e verifique a mensagem. Restaure o caso inicial. No próximo experimento a resposta continuará correta no fim, mas alguém que nem pediu café ficará sem atendimento enquanto ela demora.

---

[Três números sem três cópias](03%20-%20Tr%C3%AAs%20n%C3%BAmeros%20sem%20tr%C3%AAs%20c%C3%B3pias.md) · [Sumário](Sum%C3%A1rio.md) · [Duas esperas e uma fila](05%20-%20Duas%20esperas%20e%20uma%20fila.md)
