# 12. Cancelar também é uma operação

A viação confirmou que não há lugar. Agora sabemos que Nina não vai embarcar. Na tela do caixa o valor ainda aparece como pago. A agência pode marcar o pacote como cancelado?

A resposta depende da promessa feita ao passageiro. Neste exercício, “cancelada” significa que a obrigação de devolver o valor foi cumprida e o quarto foi liberado. Antes disso o atendimento precisa conseguir dizer o que ainda falta.

## Corrigir uma decisão que já aconteceu

Se uma transação de banco ainda está aberta, uma reversão pode descartar suas mudanças. A confirmação do hotel e o pagamento pertencem a transações já concluídas. Para mudar o resultado comercial, precisamos solicitar operações novas. O padrão de [transação compensatória](https://learn.microsoft.com/en-us/azure/architecture/patterns/compensating-transaction) trata justamente da coordenação desses efeitos.

Na nossa política fictícia, primeiro resolvemos o valor de Nina e depois o quarto. Essa ordem mantém o quarto ocupado em caso de demora do caixa. É uma escolha com custo. Se a tarifa variasse durante a espera, a agência poderia preferir liberar o quarto em paralelo e acompanhar as duas pendências separadamente.

## Introduza uma segunda falha

| Viagem | Pergunta para acompanhar a recuperação |
| --- | --- |
| V7 | Após a recusa, o caixa está fora do ar. A agência espera ou libera o quarto ainda devendo o estorno? |
| V8 | Como continuar se o estorno ou a liberação já ocorreu e a central ficou para trás? |
| V9 | Sem registro de pagamento, que prova autoriza considerar o estorno pronto? |
| V10 | Se um colega já conseguiu estornar, qual etapa vale para quem ficou sem resposta? |
| V11 | Ao liberar o quarto, qual das respostas 404, 202 e 204 confirma a conclusão? |

Em `aulas/12.cs` o argumento `fora` representa um caixa indisponível antes de registrar o estorno. Uma falha nesse ponto precisa preservar `estornar` no registro da central. Em uma tentativa saudável, a mudança do caixa só vale se ainda estiver `pago`. Se já estiver `estornado`, a recuperação pode prosseguir sem produzir outro efeito.

```csharp
static partial class Viagem
{
    static async Task<string> Compensar(HttpClient hotel, string id, bool fora, bool erro = false,
                                         bool pararAntesDeRegistrar = false, Func<Task>? semCaixa = null)
    {
        ConferirId(id);
        string de = await Estado("central", id);
        if (de == "estornar")
        {
            if (fora && !erro)
            {
                if (semCaixa is not null) await semCaixa();
                return await Estado("central", id);
            }
            if (!fora)
            {
                await Mudar("caixa", id, "pago", "estornado");
                if (await Estado("caixa", id) != "estornado") return await Estado("central", id);
            }
            if (pararAntesDeRegistrar) return await Estado("central", id);
            await Mudar("central", id, de, "liberar");
        }
        else if (de == "liberar")
        {
            using var r = await hotel.DeleteAsync("/quartos/" + id);
            if (r.StatusCode == HttpStatusCode.NoContent && !pararAntesDeRegistrar)
                await Mudar("central", id, de, "cancelada");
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
        try
        {
            await Compensar(hotel, "V7?extra", false);
            throw new Exception("aceitou uma chave ambígua na compensação");
        }
        catch (ArgumentException ex) when (ex.ParamName == "id") {}
        string pausa = await Compensar(hotel, "V7", true, erro);
        await Compensar(hotel, "V7", false);
        await Compensar(hotel, "V7", false);
        string fim = await Compensar(hotel, "V7", false);
        for (int i = 0; i < 3; i++) await Avancar(hotel, onibus.Urls.Single(), "V8");
        if (await Compensar(hotel, "V8", false, pararAntesDeRegistrar: true) != "estornar" ||
            await Estado("central", "V8") != "estornar" || await Estado("caixa", "V8") != "estornado" ||
            await Estado("hotel", "V8") != "reservado") throw new Exception("após o estorno");
        if (await Compensar(hotel, "V8", false) != "liberar" ||
            await Compensar(hotel, "V8", false, pararAntesDeRegistrar: true) != "liberar" ||
            await Estado("central", "V8") != "liberar" || await Estado("hotel", "V8") != "livre")
            throw new Exception("após a liberação");
        if (await Compensar(hotel, "V8", false) != "cancelada" ||
            await Estado("hotel", "V8") != "livre" || await Estado("caixa", "V8") != "estornado")
            throw new Exception("retomada incompleta");
        await Iniciar("hotel", "V9", "reservado");
        await Iniciar("central", "V9", "estornar");
        if (await Compensar(hotel, "V9", false) != "estornar" ||
            await Estado("central", "V9") != "estornar" || await Estado("caixa", "V9") != "ausente" ||
            await Estado("hotel", "V9") != "reservado") throw new Exception("estorno sem registro");
        for (int i = 0; i < 3; i++) await Avancar(hotel, onibus.Urls.Single(), "V10");
        string? colega = null;
        var retorno = await Compensar(hotel, "V10", true,
            semCaixa: async () => { colega = await Compensar(hotel, "V10", false); });
        Console.WriteLine($"estorno em paralelo={colega}/{retorno}");
        if (colega != "liberar" || retorno != colega || await Estado("central","V10") != colega ||
            await Estado("caixa","V10") != "estornado" || await Estado("hotel","V10") != "reservado")
            throw new Exception("etapa antiga após o estorno");
        await Iniciar("caixa","V11","estornado");
        await Iniciar("central","V11","liberar");
        await using var fila = HotelEmEspera();
        using var espera = await Cliente(fila);
        if (await Compensar(hotel,"V11",false) != "liberar" || await Estado("central","V11") != "liberar" ||
            await Estado("hotel","V11") != "ausente") throw new Exception("liberação sem quarto");
        await Iniciar("hotel","V11","reservado");
        if (await Compensar(espera,"V11",false) != "liberar" || await Estado("central","V11") != "liberar" ||
            await Estado("hotel","V11") != "reservado") throw new Exception("liberação ainda em fila");
        if (await Compensar(hotel,"V11",false) != "cancelada" || await Estado("central","V11") != "cancelada" ||
            await Estado("hotel","V11") != "livre") throw new Exception("liberação após conferência");
        var caixa = await Estado("caixa", "V7");
        Console.WriteLine($"pausa={pausa} fim={fim} caixa={caixa}");
        if (await Estado("onibus","V7") != "recusada" || await Estado("central","V7") != fim ||
            (erro && (pausa != "liberar" || fim != "cancelada" || caixa != "pago" ||
                      await Estado("hotel","V7") != "livre")))
            throw new Exception("controle do estorno");
        Exigir(pausa == "estornar" && fim == "cancelada" && caixa == "estornado" &&
               await Estado("hotel", "V7") == "livre", "dívida escondida");
    }
}
```

Compare V8 e V9 quando o caixa atualiza zero linhas. Em V8 já existe um estorno. Em V9 falta o registro inteiro. Sem prova da devolução, o hotel ainda não deve liberar o quarto. A pendência da V9 exige investigação. A liberação usa a mesma chave do pedido de hospedagem. Confira o formato antes de compensar. A agência deve recusar `V7?extra` antes de enviar qualquer ordem ao hotel.

```bash
docker compose run --rm -T dev bash montar 12 aula
docker compose run --rm -T dev bash montar 12 erro

./m aula 12
./m erro 12
docker compose run --rm -T dev bash validar 12
```

A saída correta inclui `pausa=estornar fim=cancelada caixa=estornado`. A contraprova deixa a agência avançar mesmo quando a devolução não foi realizada. Ao fim, ela exibe cancelada e o caixa continua pago. A beleza da palavra “cancelada” na tela não altera o valor devido.

Acompanhe agora a segunda interrupção já montada para V8, entre mudar o caixa e atualizar a central. Ao recomeçar, `Mudar` encontrará zero linhas porque o pagamento já está estornado. A leitura seguinte reconhece a situação alcançada. Se removêssemos essa leitura e tratássemos toda atualização de zero linhas como fracasso definitivo, a viagem poderia esperar eternamente por um estorno que já ocorreu.

## O caixa terminou, mas a agência não anotou

Na viagem V8, pare no instante em que o estorno já existe e a central ainda tem `estornar` no caderno. Quem ler apenas o caderno pode pensar que o dinheiro ainda não voltou. Na repetição, a mudança de `pago` para `estornado` não afeta outra linha. A consulta ao caixa confirma o resultado já alcançado. Agora é seguro avançar.

Repita o corte no hotel. O quarto já está livre, embora a central ainda mostre `liberar`. O segundo `DELETE` encontra o quarto livre e confirma o resultado para a mesma viagem. Pare aqui e confira o capítulo 3. Qual condição impede que a repetição libere o quarto de outra pessoa? Na V11 o estorno já foi registrado. Sem quarto, o hotel devolve 404. A central mantém `liberar`. A prova recompõe a reserva na bancada para representar o resultado de uma conferência. O hotel de espera devolve 202 e a pendência continua. Só com a confirmação 204 do hotel a central registra `cancelada`. Num atendimento real, investigue o 404 antes de qualquer correção.

Usamos um retorno antecipado para separar os efeitos da anotação na central. O teste controla a ordem desses dois pontos. Ainda não encerramos o processo de verdade. Na V10 o primeiro atendente encontra o caixa indisponível. Antes de ele responder, `semCaixa` deixa um colega concluir o estorno e registrar `liberar`. A primeira chamada relê a central. Espere `estorno em paralelo=liberar/liberar`. O quarto continua reservado até a próxima etapa.

## Até onde confiar na simulação?

A bancada usa um único estado por viagem para visualizar a sequência. Uma integração de pagamento real precisa da identidade da operação no fornecedor, de registros históricos e de conciliação. Alterar uma palavra no banco da agência seria insuficiente para devolver qualquer valor. Não há dinheiro real, tarifas, lançamentos contábeis ou promessa de prazo financeiro neste projeto.

Em um pedido de entrega, o caminhão já partiu quando o cliente cancela. É possível desfazer a partida? Talvez seja preciso emitir uma ordem de retorno ou combinar uma devolução futura. Descreva o resultado possível e suas provas antes de programar qual será a próxima operação.

---

[Quem sabe onde a viagem parou](11%20-%20Quem%20sabe%20onde%20a%20viagem%20parou.md) · [Sumário](Sum%C3%A1rio.md) · [Uma segunda tentativa em outro processo](13%20-%20Uma%20segunda%20tentativa%20em%20outro%20processo.md)
