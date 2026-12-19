# 16. Da linha ao lote confirmado

A remessa desta manhã tem 4.099 linhas. A mesa acomoda 4.096 de cada vez. O funcionário fecha a primeira caixa com facilidade. As três fichas restantes nunca serão suficientes para fechar outra pelo mesmo critério. Qual acontecimento precisa substituir a caixa cheia?

## Reúna as peças

O arquivo termina. Esse é o segundo motivo legítimo para enviar uma caixa, desde que haja algo nela. Se a leitura falhar, a situação é diferente. Uma sequência interrompida por dano não autoriza publicar o pedaço incompleto como se o fornecedor tivesse terminado.

Em `aulas/16.cs` escreva o produtor com duas saídas de lote. Antes de cada inclusão, confira a posição mesmo no trecho que vai pular. Ao retomar uma remessa, percorremos o início de novo sem reenviar as posições confirmadas. Isso custa leitura e conversão, mas nos poupa de confundir a posição do disco com uma fronteira de linha.

![A leitura forma lotes. Duas vagas separam a origem do gravador. A conferência do lote precede a transação e o próximo marco.](imagens/esteira.png)

```csharp
static partial class Esteira
{
    const int Tamanho = 4096;

    static async Task Importar(NpgsqlConnection db, int feira, string origem, TextReader arquivo,
        CancellationToken token, Action<int>? confirmar = null, bool perderFim = false, int atraso = 0)
    {
        int marco = await Ultima(db, feira, origem, token);
        async Task Produzir(ChannelWriter<Oferta[]> destino, CancellationToken parar)
        {
            var lote = new List<Oferta>(Tamanho);
            int numero = 0;
            await foreach (var item in Fluxo(arquivo, parar))
            {
                if (item.Numero != ++numero) throw new InvalidDataException("posição");
                if (numero <= marco) continue;
                lote.Add(item);
                if (lote.Count == Tamanho)
                {
                    await destino.WriteAsync(lote.ToArray(), parar);
                    lote.Clear();
                }
            }
            if (numero < marco) throw new InvalidDataException("arquivo incompleto");
            if (lote.Count > 0 && !perderFim) await destino.WriteAsync(lote.ToArray(), parar);
        }
        async Task Consumir(Oferta[] lote, CancellationToken parar)
        {
            if (atraso > 0) await Task.Delay(atraso, parar);
            await Gravar(db, feira, origem, lote, parar);
            confirmar?.Invoke(lote[^1].Numero);
        }
        await Transportar<Oferta[]>(Produzir, Consumir, token);
    }

    public static async Task Aula16(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Preparar(db);
        using var arquivo = new StringReader(string.Join('\n', Gerar(Tamanho + 3)));
        await Importar(db, 16, "turno", arquivo, default, n => Console.WriteLine($"marco={n}"), erro);
        long total = await Contar(db, 16);
        Exigir(total == Tamanho + 3 && await Ultima(db, 16, "turno") == total, "lote final perdido");
        using var quebrado = new StringReader("1;790;6\n3;250;0");
        try { await Importar(db, 160, "falta", quebrado, default); throw new Exception("salto"); }
        catch (InvalidDataException e) when (e.Message == "posição") {}
        if (await Contar(db, 160) != 0) throw new Exception("lote inválido");
    }
}
```

## A quem pertence o vetor

O produtor tem uma lista mutável que reutiliza a cada caixa. `ToArray` cria uma cópia com as ofertas daquele momento. Depois que a escrita termina, `Clear` libera a lista para receber o próximo lote. Se passássemos a própria lista para um consumidor que ainda não começou a processar, ele poderia encontrar uma lista vazia ou os preços do lote seguinte. O preço da cópia compra uma regra de propriedade simples.

Agora faça uma estimativa. A oferta contém três inteiros de quatro bytes. Um vetor de 4.096 ofertas ocupa cerca de 48 KiB só em valores. Podem coexistir dois vetores no canal, um em gravação, um aguardando entrada e o armazenamento da lista. Essa parcela chega à ordem de 240 KiB. Acrescente o vetor de decisões, as linhas e os buffers da leitura, o driver, o servidor e o runtime. A conta explica por que essa parcela independe do comprimento do arquivo. A medição real precisa incluir as outras.

## Verifique a mudança de escala

```bash
docker compose run --rm -T dev bash montar 16 aula
docker compose run --rm -T dev bash montar 16 erro

./m aula 16
./m erro 16
docker compose run --rm -T dev bash validar 16
```

Na versão defeituosa, só aparece `marco=4096`. Na correta, a segunda chamada registra `marco=4099`. Há outra prova no fim da aula. Uma entrada pula da posição 1 para a 3. Esperamos um erro de posição e nenhuma oferta daquela feira. A primeira linha ainda estava na lista local quando apareceu o buraco.

```bash
./m sql -c 'SELECT feira, count(*), count(*) FILTER (WHERE NOT aceita) FROM ofertas GROUP BY feira'
```

Devem aparecer 4.099 posições, quatro delas recusadas. Essa consulta torna visível a distinção entre uma oferta com preço negativo e uma sequência quebrada. A primeira merece uma decisão registrada. A segunda põe em dúvida a relação entre posições e recibo.

## Mude uma única coisa

Troque a entrada de 4.099 linhas por 8.192 e ajuste a expectativa. A versão defeituosa ainda falha? Faça sua previsão antes de executar. Restaure o ensaio original ao terminar.

**Resposta.** Com dois lotes exatos, nenhum resto precisa de envio. O teste deixa de distinguir os programas. Em uma migração de clientes eu incluiria também zero, uma linha, um lote exato e um lote mais uma linha. Agora temos uma importação completa por processo. Falta decidir o que fazer quando dois pedidos tentam iniciá-la juntos.

---

[O número escrito no recibo](15%20-%20O%20n%C3%BAmero%20escrito%20no%20recibo.md) · [Sumário](Sum%C3%A1rio.md) · [Dois pedidos para a mesma feira](17%20-%20Dois%20pedidos%20para%20a%20mesma%20feira.md)
