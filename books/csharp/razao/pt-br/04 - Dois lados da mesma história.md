# 4. Dois lados da mesma história

Rita gasta sete reais. Sem trocar uma moeda de lugar, o caixa passa a dever menos a Rita e mais à barraca. Como registrar essa mudança de maneira que outra pessoa possa reconstruí-la amanhã?

## Olhe pela janela da organização

O dinheiro que a feira guarda é um recurso dela sob o modelo deste exercício. As quantias a entregar a Rita ou à barraca são obrigações. Vamos dar uma conta a cada posição. Usaremos **débito** e **crédito** como nomes dos dois lados de uma partida. Para o caixa, um lançamento a débito aumenta a posição. Para as obrigações que escolhemos, um lançamento a crédito aumenta o que devemos.

| Acontecimento | Débito | Crédito | Centavos |
| --- | --- | --- | --- |
| Carga | Caixa | Vale | 1.000 |
| Compra | Vale | Barraca | 700 |

Essa é uma aplicação pequena da [representação por débitos e créditos](https://docs.tigerbeetle.com/concepts/debit-credit/). Toda partida da feira contém duas contas diferentes e um único valor positivo. Um lançamento composto com vários destinos exigiria um modelo mais amplo.

![A carga aumenta o caixa e a obrigação com o vale. A venda reduz a obrigação do vale e cria a obrigação com a barraca.](imagens/partida.png)

## Escolha um sinal para calcular

Em `aulas/04.cs` represente o lado de débito com sinal positivo e o de crédito com sinal negativo. Essa é uma convenção interna para verificar a soma. O saldo apresentado ao titular de uma conta credora precisará de outra leitura.

```csharp
static partial class Razao
{
    const int Caixa = 1, Vale = 2, Barraca = 3;
    record Partida(int Debito, int Credito, long Valor);
    static long Liquido(Partida p, int conta) =>
        (p.Debito == conta ? p.Valor : 0) - (p.Credito == conta ? p.Valor : 0);

    public static Task Aula04(bool erro, string[] args)
    {
        var entrada = new Partida(Caixa, Vale, 1000);
        var gasto = erro ? new Partida(Barraca, Vale, 700) : new Partida(Vale, Barraca, 700);
        long Saldo(int c) => Liquido(entrada, c) + Liquido(gasto, c);
        Console.WriteLine($"caixa={Saldo(Caixa)} vale={Saldo(Vale)} barraca={Saldo(Barraca)}");
        Exigir(Saldo(Caixa) + Saldo(Vale) + Saldo(Barraca) == 0, "desequilíbrio");
        Exigir(Saldo(Vale) == -300 && Saldo(Barraca) == -700, "respeitar o sentido da compra");
        return Task.CompletedTask;
    }
}
```

```bash
docker compose run --rm -T dev bash montar 04 aula
docker compose run --rm -T dev bash montar 04 erro

./m aula 04
./m erro 04
docker compose run --rm -T dev bash validar 04
```

O caminho correto imprime `1000, -300, -700` nas três posições. A soma vale zero. A falha inverte os lados da segunda partida. O caixa continua em 1.000, o vale vai para -1.700 e a barraca para 700. A soma também vale zero.

## Escreva dois testes diferentes

O primeiro pergunta se cada valor encontrou contrapartida. O segundo pergunta se o negócio descrito pela partida foi mesmo uma compra. Sem o segundo, o programa poderia registrar uma devolução e anunciar sucesso.

Transfira para um estoque. Mover dez itens da prateleira A para a B ou no sentido contrário conserva a quantidade global. Só conferir o total do prédio não explica por que alguém encontrou a prateleira errada vazia.

Guardaremos agora as contas no PostgreSQL. A partir daí uma pessoa poderá verificar os registros sem precisar acreditar na última linha impressa pelo programa.

---

[A divisão que deixou um resto](03%20-%20A%20divis%C3%A3o%20que%20deixou%20um%20resto.md) · [Sumário](Sum%C3%A1rio.md) · [As contas da feira](05%20-%20As%20contas%20da%20feira.md)
