# 12. Cancelar também é uma operação

A viação confirmou que não há lugar. Agora sabemos que Nina não vai embarcar. Na tela do caixa o valor ainda aparece como pago. A agência pode marcar o pacote como cancelado?

A resposta depende da promessa feita ao passageiro. Neste exercício, “cancelada” significa que a obrigação de devolver o valor foi cumprida e o quarto foi liberado. Antes disso o atendimento precisa conseguir dizer o que ainda falta.

## Corrigir uma decisão que já aconteceu

Se uma transação de banco ainda está aberta, uma reversão pode descartar suas mudanças. A confirmação do hotel e o pagamento pertencem a transações já concluídas. Para mudar o resultado comercial, precisamos solicitar operações novas. O padrão de [transação compensatória](https://learn.microsoft.com/en-us/azure/architecture/patterns/compensating-transaction) trata justamente da coordenação desses efeitos.

Na nossa política fictícia, primeiro resolvemos o valor de Nina e depois o quarto. Essa ordem mantém o quarto ocupado em caso de demora do caixa. É uma escolha com custo. Se a tarifa variasse durante a espera, a agência poderia preferir liberar o quarto em paralelo e acompanhar as duas pendências separadamente.

## Introduza uma segunda falha

Em `aulas/12.cs` o argumento `fora` representa um caixa indisponível antes de registrar o estorno. Uma falha nesse ponto precisa preservar `estornar` no registro da central. Em uma tentativa saudável, a mudança do caixa só vale se ainda estiver `pago`. Se já estiver `estornado`, a recuperação pode prosseguir sem produzir outro efeito.

```csharp
static partial class Viagem
{
    static async Task<string> Compensar(HttpClient hotel, string id, bool fora, bool erro = false)
    {
        string de = await Estado("central", id);
        if (de == "estornar")
        {
            if (fora && !erro) return de;
            if (!fora)
            {
                await Mudar("caixa", id, "pago", "estornado");
                if (await Estado("caixa", id) != "estornado") return de;
            }
            await Mudar("central", id, de, "liberar");
        }
        else if (de == "liberar")
        {
            using var r = await hotel.DeleteAsync("/quartos/" + id);
            if (r.IsSuccessStatusCode) await Mudar("central", id, de, "cancelada");
        }
        return await Estado("central", id);
    }

    public static async Task Aula12(bool erro, string[] args)
    {
        await Preparar();
        await using var h = Hotel();
        using var hotel = await Cliente(h);
        await using var onibus = await Terminal(true);
        for (int i = 0; i < 3; i++) await Avancar(hotel, onibus.Urls.Single(), "V7");
        string pausa = await Compensar(hotel, "V7", true, erro);
        await Compensar(hotel, "V7", false);
        await Compensar(hotel, "V7", false);
        string fim = await Compensar(hotel, "V7", false);
        var caixa = await Estado("caixa", "V7");
        Console.WriteLine($"pausa={pausa} fim={fim} caixa={caixa}");
        Exigir(pausa == "estornar" && fim == "cancelada" && caixa == "estornado" &&
               await Estado("hotel", "V7") == "livre", "dívida escondida");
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

A saída correta inclui `pausa=estornar fim=cancelada caixa=estornado`. A contraprova deixa a agência avançar mesmo quando a devolução não foi realizada. Ao fim, ela exibe cancelada e o caixa continua pago. A beleza da palavra “cancelada” na tela não altera o valor devido.

Troque a interrupção por outra situada entre mudar o caixa e atualizar a central. Ao recomeçar, `Mudar` encontrará zero linhas porque o pagamento já está estornado. A leitura seguinte reconhece a situação alcançada. Se removêssemos essa leitura e tratássemos toda atualização de zero linhas como fracasso definitivo, a viagem poderia esperar eternamente por um estorno que já ocorreu.

## Até onde confiar na simulação?

A bancada usa um único estado por viagem para visualizar a sequência. Uma integração de pagamento real precisa da identidade da operação no fornecedor, de registros históricos e de conciliação. Alterar uma palavra no banco da agência seria insuficiente para devolver qualquer valor. Não há dinheiro real, tarifas, lançamentos contábeis ou promessa de prazo financeiro neste projeto.

Em um pedido de entrega, o caminhão já partiu quando o cliente cancela. É possível desfazer a partida? Talvez seja preciso emitir uma ordem de retorno ou combinar uma devolução futura. Descreva o resultado possível e suas provas antes de programar qual será a próxima operação.

---

[Quem sabe onde a viagem parou](11%20-%20Quem%20sabe%20onde%20a%20viagem%20parou.md) · [Sumário](Sum%C3%A1rio.md) · [Uma segunda tentativa em outro processo](13%20-%20Uma%20segunda%20tentativa%20em%20outro%20processo.md)
