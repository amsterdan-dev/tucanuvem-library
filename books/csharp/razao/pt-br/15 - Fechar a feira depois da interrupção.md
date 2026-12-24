# 15. Fechar a feira depois da interrupção

O último ônibus vai sair. Os caixas Norte e Sul apresentam quase juntos duas compras de sete reais contra o mesmo vale de dez. Depois da disputa, Rita compra uma água de um real. O aparelho perde a resposta. A barraca quer fechar a feira. Quanto deve receber?

## Assine a previsão antes de começar

Apenas uma das compras de sete cabe. A água custa um real mesmo que a confirmação precise viajar de novo. O caixa da feira ainda guarda dez. Sobram dois no vale e oito devidos à barraca. Esperamos três partidas, incluindo a carga, seis lados e nenhuma venda sem explicação.

![Dois caixas disputam 700. Depois da compra vencedora a tentativa final de 100 perde a resposta. A repetição pela mesma chave conserva a divisão de 1.000 em 200 e 800.](imagens/feira.png)

## Faça o fechamento em aulas/15.cs

Recupere a identidade vencedora pelas respostas dos dois atendentes. Monte a lista de vendas esperada com os valores do roteiro, sem copiá-los do diário. É uma referência controlada pelo ensaio. Em uma operação real seria preciso obter o arquivo da fonte externa e verificar sua completude. Na chamada a `Comparar`, passe `false` para `soTotal`. O fechamento exige conferir cada chave mesmo quando os totais batem.

Abra uma transação de [leitura repetível](https://www.postgresql.org/docs/18/sql-set-transaction.html) para as consultas de fechamento. Ela mantém uma visão coerente das linhas confirmadas durante a conferência. As tabelas temporárias e suas próprias alterações seguem disponíveis à sessão. Isso não sincroniza por si só uma barraca externa com o relógio do banco.

```csharp
static partial class Razao
{
    const System.Data.IsolationLevel Isolamento = System.Data.IsolationLevel.RepeatableRead;

    public static async Task Aula15(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Diario(db);
        await using (var corte = await db.BeginTransactionAsync(Isolamento))
        {
            long antes = await SaldoVale(db);
            var depois = await Pagar("tarde",100);
            long durante = await SaldoVale(db);
            await corte.CommitAsync();
            long agora = await SaldoVale(db);
            Console.WriteLine($"corte={antes},{durante} novo={agora}");
            Exigir(depois == Saida.Confirmada && antes == 1000 && durante == 1000 && agora == 900,
                "manter o mesmo corte enquanto uma venda é confirmada");
        }

        await Diario(db);
        var dupla = new Encontro();
        var vendas = await Task.WhenAll(Pagar("norte",700,dupla), Pagar("sul",700,dupla));
        Exigir(vendas.Contains(Saida.Confirmada) && vendas.Contains(Saida.SemSaldo), "conferir disputa");
        string id = vendas[0] == Saida.Confirmada ? "norte" : "sul";
        var retorno = await Recuperar("final",100,erro);
        await using var foto = await db.BeginTransactionAsync(Isolamento);
        var falhas = await Comparar(db, false, (id,700), ("final",100));
        var equilibrio = (bool)(await Valor(db, """
            select count(*)=3 and bool_and(n=2 and soma=0) from
              (select chave,count(*) n,sum(assinado) soma from pernas group by chave) pares
            """))!;
        long caixa = (long)(await Valor(db, "select sum(assinado)::bigint from pernas where conta=1"))!;
        long vale = await SaldoVale(db);
        long loja = (long)(await Valor(db, "select -sum(assinado)::bigint from pernas where conta=3"))!;
        long orfaos = await Orfaos(db);
        await foto.CommitAsync();
        Console.WriteLine($"venceu={id} retorno={retorno} caixa={caixa} vale={vale} barraca={loja} diferenças={falhas.Length}");
        Exigir(retorno == Saida.Repetida && equilibrio && falhas.Length == 0 && orfaos == 0 &&
            caixa == 1000 && vale == 200 && loja == 800 && caixa == vale + loja,
            "fechar sem perder nem duplicar a última venda");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 15 aula
docker compose run --rm -T dev bash montar 15 erro

./m aula 15
./m erro 15
docker compose run --rm -T dev bash validar 15
```

## Quem ficou do lado de fora do fechamento?

Procure `corte=1000,1000 novo=900`. No primeiro diário, a primeira leitura define o corte. A venda de 100 é confirmada por `Pagar` em outra conexão antes da segunda leitura. Como Rita pode ler mil se o pagamento já aconteceu? As duas consultas enxergam o mesmo conjunto de compromissos. Quando ela encerra a conferência, a consulta seguinte já vê 900. Troque temporariamente `RepeatableRead` por `ReadCommitted` e preveja qual dos três números muda. Restaure o isolamento para prosseguir.

Em seguida o programa recria o diário para o fechamento de Norte e Sul. Assim, o pagamento de teste não entra no extrato que você vai consultar agora.

## Confira sem o programa

Volte ao caso correto antes de abrir o terminal SQL. Na última consulta, reaproveite a janela da aula 13 diretamente sobre o diário atual. Se executar `./m aula 13`, o laboratório trocará os dados de fechamento pelos daquela aula.

```bash
./m aula 15
docker compose exec -T db psql -U postgres -d feirinha -c "select chave,count(*),sum(assinado) from pernas group by chave order by chave"
./m sql -c "select conta,sum(assinado) from pernas group by conta order by conta"
./m sql -c "select chave,-assinado,sum(-assinado) over (order by ordem rows unbounded preceding) from pernas where conta=2 order by ordem"
```

Cada chave tem duas linhas e soma zero. Por conta obtemos 1.000, -200 e -800 na convenção interna. Encontramos Norte e Sul como vencedores em execuções distintas. A decomposição do caixa permaneceu a mesma. No extrato do vale, siga os saldos de 1.000, 300 e 200. A linha do meio identifica `norte` ou `sul`. A última é `final`.

Na falha o segundo envio recebe outra identidade. O vale cai para 100, a barraca sobe para 900 e a diferença `final-outra` aparece no relatório. Mesmo essa partida extra tem dois lados que fecham. O que desmente a cobrança é o compromisso com o pedido original.

## Encerre com uma explicação

```bash
docker compose run --rm -T dev bash validar
docker compose ps -a
docker compose down
```

O primeiro comando recria os dados e testa as quinze etapas. Procure `RECUPERADA 15`. Confira na lista de contêineres se está no projeto de estudo correto antes de encerrá-lo. O último comando preserva os volumes nomeados.

Anote qual evidência responde a cada pergunta de Rita. A disputa explica a recusa. A chave da água explica a repetição. O extrato mostra os dois reais restantes. A conciliação explica por que a barraca recebe oito. Leve essa sequência consigo quando o próximo sistema disser apenas “saldo correto”.

---

[O dia em que os totais coincidiram](14%20-%20O%20dia%20em%20que%20os%20totais%20coincidiram.md) · [Sumário](Sum%C3%A1rio.md)
