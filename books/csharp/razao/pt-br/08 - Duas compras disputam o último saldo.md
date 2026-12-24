# 8. Duas compras disputam o último saldo

Restam dez reais no vale. Dois caixas recebem pedidos distintos de sete reais quase juntos. O primeiro olha e vê dez. O segundo também. Cada compra é válida se olharmos apenas para o que seu atendente viu.

## Monte a sequência que causa o prejuízo

Em papel, faça os dois lerem o saldo antes de qualquer compra. Confirme as duas partidas. A conta agora dá `1000 - 700 - 700 = -400`. Cada partida tem débito e crédito iguais. Cada recibo tem seu movimento. A nova falha está na decisão de usar o mesmo saldo duas vezes.

## Escolha algo estável para travar

O saldo é uma soma sobre linhas que podem crescer. Um bloqueio sobre as partidas antigas não impediria necessariamente a criação de outra. Todos os compradores desta feira passam pela linha permanente da conta do vale. Vamos exigir que cada escritor a bloqueie antes de consultar a disponibilidade.

![Primeiro caixa bloqueia o vale e gasta 700. Depois da confirmação, o segundo obtém o bloqueio, lê 300 e recusa a venda.](imagens/disputa.png)

Em [Read Committed](https://www.postgresql.org/docs/18/transaction-iso.html), usado explicitamente aqui, a consulta seguinte pode enxergar alterações confirmadas enquanto o escritor esperava. Separe `SELECT ... FOR UPDATE` da leitura do saldo. Deixe o bloqueio viver até o fim da transação. Os retornos sem confirmação descartam a transação aberta e desfazem o recibo provisório.

## Controle a corrida em aulas/08.cs

Em `Pagar`, observe as saídas `Repetida` e `Conflito`. Hoje as duas compras usam chaves distintas e disputam o mesmo saldo. Na próxima aula vamos repetir uma chave para descobrir por que precisamos distinguir os dois resultados antes de consultar o saldo.

`Encontro` é uma barreira do laboratório. Na versão ruim, reúna os dois escritores depois da leitura. Na boa, reúna-os antes do bloqueio. Se o primeiro segurasse a trava enquanto esperava o segundo atravessá-la, o próprio teste impediria o encontro.

```csharp
static partial class Razao
{
    enum Saida { Confirmada, Repetida, Conflito, SemSaldo }
    sealed class Encontro
    {
        int chegaram;
        readonly TaskCompletionSource liberar = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public async Task Aguardar()
        {
            if (Interlocked.Increment(ref chegaram) == 2) liberar.TrySetResult();
            await liberar.Task.WaitAsync(TimeSpan.FromSeconds(10));
        }
    }

    static async Task<Saida> Pagar(string chave, long valor, Encontro? dupla = null, bool livre = false)
    {
        if (valor <= 0 || string.IsNullOrWhiteSpace(chave)) throw new ArgumentException();
        await using var db = await Abrir();
        await using var tx = await db.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
        if (!livre)
        {
            if (dupla != null) await dupla.Aguardar();
            await Valor(db, "select id from conta where id=2 for update");
        }
        if (await Recibo(db, chave, valor) == 0)
        {
            var anterior = await Valor(db, """
                select valor from movimento where chave=$1 and debito=2 and credito=3
                """, chave);
            return anterior is long v && v == valor ? Saida.Repetida : Saida.Conflito;
        }
        var saldo = await SaldoVale(db);
        if (livre && dupla != null) await dupla.Aguardar();
        if (saldo < valor) return Saida.SemSaldo;
        await Compra(db, chave, valor);
        await tx.CommitAsync();
        return Saida.Confirmada;
    }

    public static async Task Aula08(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Diario(db);
        var limite = new Encontro();
        var exatas = await Task.WhenAll(Pagar("pao",700,limite), Pagar("suco",300,limite));
        var extra = await Pagar("doce",1);
        Exigir(exatas.All(x => x == Saida.Confirmada) && extra == Saida.SemSaldo &&
            await SaldoVale(db) == 0 && await Orfaos(db) == 0, "poder gastar o último centavo");
        Console.WriteLine("700 + 300 aceitos, mais 1 recusado");

        await Diario(db);
        var dupla = new Encontro();
        var r = await Task.WhenAll(Pagar("a",700,dupla,erro), Pagar("b",700,dupla,erro));
        long saldo = await SaldoVale(db);
        Console.WriteLine($"a={r[0]} b={r[1]} vale={saldo}");
        Exigir(r.Count(x => x == Saida.Confirmada) == 1 && r.Contains(Saida.SemSaldo)
            && saldo == 300 && await Orfaos(db) == 0, "impedir o segundo gasto sem saldo");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 08 aula
docker compose run --rm -T dev bash montar 08 erro

./m aula 08
./m erro 08
docker compose run --rm -T dev bash validar 08
```

Antes da corrida da figura, divida os mesmos mil centavos em 700 e 300. Qual das compras deve ser recusada? Nenhuma. A compra que chega por último tem dinheiro **exatamente** para pagar. Troque `saldo < valor` por `saldo <= valor` por um instante. A corrida da figura ainda poderia passar, mas agora o suco ou o pão fica no balcão. Restaure a comparação e veja o centavo do doce ser recusado sem deixar recibo solto. O programa prepara de novo o diário para a segunda disputa.

O modo livre confirma ambos e imprime -400. Na recuperação um recebe `Confirmada` e outro `SemSaldo`. Tivemos execuções com vencedores diferentes e saldo 300 nas duas. O teste não adivinha o vencedor.

## Onde termina essa proteção?

Um programa que grave diretamente em `movimento` e ignore a regra de bloqueio pode quebrar o acordo. Em uma implantação real, limite os escritores e concentre a operação autorizada. Para transferir entre dois saldos disputados, estabeleça uma ordem estável para adquirir os [bloqueios](https://www.postgresql.org/docs/18/explicit-locking.html) e trate abortos de transação. Esperar em uma ordem diferente por caixa pode criar uma espera circular.

No exercício cada vale é uma única zona de disputa. Criar um bloqueio para a feira inteira também reduziria as corridas, mas faria clientes independentes esperar uns pelos outros. Defina a menor unidade que ainda protege a decisão.

---

[O recibo e o lançamento](07%20-%20O%20recibo%20e%20o%20lan%C3%A7amento.md) · [Sumário](Sum%C3%A1rio.md) · [A encomenda entregue duas vezes](09%20-%20A%20encomenda%20entregue%20duas%20vezes.md)
