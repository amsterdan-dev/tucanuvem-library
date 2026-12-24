# 16. O turno da migração

São seis da tarde. O caixa antigo diz R$ 7,90, o painel novo também. A loja recebeu um alerta de relatório pronto. No Conector, a última transmissão terminou com uma falha de comunicação. O operador quer reenviar o aviso e encerrar o turno. Você autoriza?

Faça primeiro uma lista do que ainda não sabe. A igualdade dos totais não assegura que o arquivo contém os papéis corretos. Uma falha de transmissão não informa se o alerta chegou. E a loja pode ter solicitado o mesmo trabalho de novo enquanto esperava.

## Elabore seu procedimento antes de abrir a solução

Use uma folha para o emissor e outra para a loja. No emissor, associe a chave do pedido à operação, o progresso ao arquivo e a entrega ao aviso. Na loja, associe cada evento aceito ao alerta que ele gerou. Delimite nos dois papéis o instante em que a conexão cai.

| Instante | O que deve existir no emissor | O que deve existir na loja |
| --- | --- | --- |
| Aceite | Um pedido e endereço | Nenhum alerta |
| Trabalho completo | Resultado gravado e aviso ainda pendente | Nenhum alerta |
| Depois da interrupção | Entrega ainda sem confirmação | Uma entrada e um alerta |
| Depois do reenvio | Entrega confirmada | A mesma entrada e o mesmo alerta |

O defeito final deve enganar um destinatário que fez o trabalho certo no capítulo 13. Como provocar esse problema sem desativar a verificação do selo ou retirar a restrição de unicidade?

## Reúna as duas aplicações

Em `aulas/16.cs` inicie dois servidores em portas diferentes. Um recebe as requisições das lojas e mantém o pedido de exportação. O outro recebe os avisos. O teste usa tabelas separadas no mesmo PostgreSQL e transações independentes. As leituras de investigação que enxergam os dois lados servem para medir o resultado no laboratório. Não pressupomos que um parceiro real tenha acesso direto ao banco do outro.

```csharp
static partial class Conector
{
    static async Task<byte[]?> AvisoPendente(int id)
    {
        await using var db = await Abrir();
        const string sql = """
            SELECT corpo_aviso FROM pedidos WHERE id=$1 AND progresso=100
                AND resultado IS NOT NULL AND NOT avisado
            """;
        await using var cmd = new NpgsqlCommand(sql, db);
        cmd.Parameters.AddWithValue(id);
        return await cmd.ExecuteScalarAsync() as byte[];
    }

    static async Task<bool> Despachar(int id, HttpClient cliente, bool trocar)
    {
        // Libere a conexão antes de esperar a rede. O destino também consulta o banco.
        if (await AvisoPendente(id) is not byte[] corpo) return false;
        string evento = trocar ? Guid.NewGuid().ToString("N") : $"pronto{id}";
        using var envio = Mensagem(evento, DateTimeOffset.UtcNow.ToUnixTimeSeconds(), corpo);
        using var resposta = await cliente.SendAsync(envio);
        if (resposta.StatusCode != HttpStatusCode.NoContent) throw new Exception($"destino sem confirmação, HTTP {(int)resposta.StatusCode}");
        await using var db = await Abrir();
        await using var marcar = new NpgsqlCommand("UPDATE pedidos SET avisado=true WHERE id=$1", db);
        marcar.Parameters.AddWithValue(id);
        await marcar.ExecuteNonQueryAsync();
        return true;
    }

    public static async Task Aula16(bool erro, string[] args)
    {
        await Preparar();
        await MontarDestino();
        await using var emissor = Servidor();
        Portal(emissor, false);
        Solicitar(emissor);
        Acompanhar(emissor);
        using var loja = await Cliente(emissor);
        await using var destino = Servidor();
        int visitas = 0;
        Receber(destino, async (id, corpo, ctx) =>
        {
            if (!await Aplicar(id, corpo, false)) { ctx.Response.StatusCode = 409; return; }
            if (Interlocked.Increment(ref visitas) == 1) { ctx.Abort(); return; }
            ctx.Response.StatusCode = 204;
        });
        using var entrega = await Cliente(destino);
        loja.DefaultRequestHeaders.Add("Idempotency-Key", "encerramento");
        using var resposta = await loja.PostAsJsonAsync("/exportacoes", new Pedido(7));
        if (resposta.StatusCode != HttpStatusCode.Accepted)
            throw new Exception($"primeiro pedido recusado com HTTP {(int)resposta.StatusCode}");
        int id = (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        int geracao = (await Assumir(id, DateTime.UtcNow))!.Value;
        if (await Despachar(id, entrega, erro) || !await Avancar(id, 50, geracao)
            || await Despachar(id, entrega, erro) || !await Avancar(id, 100, geracao)) throw new Exception("preparação");
        try
        {
            await Despachar(id, entrega, erro);
            throw new Exception("faltou interromper");
        }
        catch (HttpRequestException) when (visitas == 1) {}
        if (await Totais() != (1, 1) || await AvisoPendente(id) is null) throw new Exception("primeira entrega");
        await ConferirPares(emissor.Urls.Single());
        using var repetir = await loja.PostAsJsonAsync("/exportacoes", new Pedido(7));
        if (repetir.StatusCode != HttpStatusCode.Accepted)
            throw new Exception($"repetição recusada com HTTP {(int)repetir.StatusCode}");
        string csv = await loja.GetStringAsync($"/resultados/{id}");
        var reenvio = await repetir.Content.ReadFromJsonAsync<JsonElement>();
        if (resposta.Headers.Location?.OriginalString != $"/operacoes/{id}" ||
            reenvio.GetProperty("id").GetInt32() != id ||
            repetir.Headers.Location != resposta.Headers.Location || csv != "1,500\n3,210\n4,80")
            throw new Exception("recibo ou linhas");
        if (!await Despachar(id, entrega, erro) || await Despachar(id, entrega, erro))
            throw new Exception("confirmação");
        var final = await Totais();
        Console.WriteLine($"visitas={visitas} eventos={final.Recebidos} alertas={final.Aplicados}");
        Exigir(visitas == 2 && final == (1, 1), "reenvio perdeu a identidade");
        await using var db = await Abrir();
        const string sql = """
            SELECT e.corpo FROM entradas e JOIN alertas a USING(evento)
            JOIN pedidos p ON e.evento='pronto' || p.id::text
            WHERE p.id=$1 AND p.progresso=100 AND p.avisado AND e.corpo=p.corpo_aviso
                AND p.parceiro='padaria' AND p.chave='encerramento' AND p.caixa=7
                AND (SELECT count(*) FROM pedidos)=1
            """;
        await using var cmd = new NpgsqlCommand(sql, db);
        cmd.Parameters.AddWithValue(id);
        if (await cmd.ExecuteScalarAsync() is not byte[] bytes) throw new Exception("alerta sem pedido");
        using var documento = JsonDocument.Parse(bytes);
        var aviso = documento.RootElement;
        if (aviso.GetProperty("operacao").GetInt32() != id || !aviso.GetProperty("pronto").GetBoolean())
            throw new Exception("conteúdo do alerta");
    }
}
```

A linha do pedido cumpre também o papel de trabalho pendente. O envio só é elegível quando há resultado, progresso de cem e falta a indicação de recebimento. Não marcamos a entrega antes da chamada HTTP. Tampouco mantemos uma transação de banco aberta durante a chamada. Siga o retorno de `AvisoPendente`. A conexão de leitura é liberada antes da espera pela rede. O destino também usa o banco. Depois do 204, outra conexão registra a confirmação. Se dois entregadores lerem a mesma pendência, a loja ainda precisa reconhecer o evento repetido.

A versão defeituosa fabrica um identificador diferente em cada tentativa. Os dois pedidos chegam assinados corretamente. O destinatário não encontra conflito porque, para ele, recebeu dois fatos diferentes. A versão correta calcula um nome estável para o único acontecimento “esta operação terminou”. Se houver várias revisões ou destinos, inclua a identidade do acontecimento e o escopo do destinatário na decisão. Não reutilize os identificadores de uma base reiniciada em um receptor que conservou o histórico.

Antes de enviar, `AvisoPendente` lê os bytes gravados na conclusão e libera a conexão. Se uma atualização do sistema inverter a ordem dos campos do JSON entre as tentativas, montar a mensagem de novo pode provocar o 409 da aula 13. Reutilize o corpo e a identidade do evento. A hora e o selo pertencem a cada tentativa.

### E se os dois recibos estiverem vazios?

Compare primeiro a resposta original com o acordo da aula 8. Dois endereços ausentes seriam iguais. Exija 202 nas duas chamadas, o caminho `/operacoes/` com o número correto e o mesmo número no corpo da repetição. O destino, por sua vez, precisa responder 204 antes de o emissor marcar a confirmação.

Mesmo devolvendo o recibo original, um servidor poderia criar um segundo pedido por engano. Conte também as linhas de `pedidos`. Na bancada deve restar uma só, da padaria, para o caixa 7 e a chave `encerramento`. Compare os bytes guardados no pedido com os recebidos.

Um alerta e uma entrada ainda poderiam pertencer a pedidos diferentes. No banco compartilhado do laboratório, siga o número da operação até o nome do evento, una a entrada ao alerta e leia os bytes guardados. O campo `operacao` precisa ser o número esperado e `pronto` deve ser o booleano verdadeiro. Esta consulta pertence à prova. Em serviços com bancos separados, compare os comprovantes de cada lado pelo mesmo identificador.

## Faça a prova de liberação

```bash
docker compose run --rm -T dev bash montar 16 aula
docker compose run --rm -T dev bash montar 16 erro

./m aula 16
./m erro 16
docker compose run --rm -T dev bash validar 16
```

O teste recusa a entrega tanto no início quanto em 50%, processa a tarefa e derruba a primeira resposta após a confirmação local da loja. Durante a dúvida consulta o mesmo relatório com os dois clientes. O programa em Go precisa ler 790 como inteiro. O programa TypeScript precisa ler os dígitos e a moeda. O pedido repetido devolve o primeiro endereço. O CSV precisa conter exatamente os papéis 1, 3 e 4 com os valores 500, 210 e 80.

No defeito, `visitas=2 eventos=2 alertas=2`. Depois da correção, `visitas=2 eventos=1 alertas=1`. Uma terceira tentativa do emissor não encontra aviso pendente. Se parou em `./m erro 16`, rode `./m aula 16` antes das consultas a seguir. A última execução de `validar 16` já deixa o estado recuperado.

```bash
./m sql -c 'SELECT id, parceiro, caixa, progresso, avisado FROM pedidos'
./m sql -c 'SELECT evento, count(*) FROM alertas GROUP BY evento'
./m sql -c 'SELECT count(*) FROM entradas'
```

## Defenda ou recuse a mudança

Eu autorizaria a convivência das duas representações para o fechamento ensaiado. O caixa antigo pode continuar funcionando e a repetição demonstrada conserva um alerta. Manteria a retirada de v1 em aberto até confirmar os parceiros remanescentes. Também não venderia uma garantia de entrega ilimitada com base em uma repetição. Nosso emissor tem um único despachante na prova, a chave de autenticação só vive no processo local, a cota é por instância e a base está sob nosso controle. Uma operação real exige trabalhadores independentes, rotação de segredos, tratamento de falhas finais e medição de atrasos.

**Última decisão.** Uma empresa de ônibus trocou o formato da passagem. O validador antigo e o novo leem o mesmo número, mas um deles permite embarcar até meia-noite em UTC e outro usa a hora da cidade. Um passageiro embarca às 22h locais e a confirmação de embarque se perde. Quais provas você exige?

**Comentário.** Fixe o fuso e um horário que atravesse a diferença de dia. Confronte a decisão de embarque dos dois validadores com a regra impressa na passagem. Depois interrompa a resposta após registrar o primeiro embarque e repita o mesmo acontecimento. Compare a vaga ocupada e o histórico de embarques. O número visível pode permanecer perfeito durante duas falhas independentes.

`validar 16` reúne o código das dezesseis aulas e executa apenas a prova final. Depois das consultas acima, rode todas as provas desde a primeira retirando o número. As aulas de gravação vão repor os dados de teste. Confira a sequência de `RECUPERADA 01` a `RECUPERADA 16`.

```bash
docker compose run --rm -T dev bash validar
```

Ao terminar, `./m down` preserva o banco. Para descartar apenas a bancada fictícia, confira o nome do projeto, `docker compose ps -a` e `docker compose config --volumes`. Use `docker compose down --volumes` somente se quiser eliminar os dados desse estudo.

---

[Um manual que faz a chamada](15%20-%20Um%20manual%20que%20faz%20a%20chamada.md) · [Sumário](Sum%C3%A1rio.md)
