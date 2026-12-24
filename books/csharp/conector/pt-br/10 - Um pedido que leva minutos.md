# 10. Um pedido que leva minutos

A atendente recebeu um número de protocolo e tentou abrir o relatório. A pasta ainda estava vazia. O que o protocolo deveria permitir fazer imediatamente?

## Devolva o endereço da pergunta seguinte

O acordo de exportação separa o aceite do resultado. A loja envia o pedido, recebe 202 com `Location` e passa a consultar aquele endereço. Uma resposta 200 à consulta significa que o serviço conseguiu informar o estado atual. A conclusão do trabalho é uma informação dentro desse estado.

![O pedido ganha um endereço antes do término. O arquivo só fica disponível quando a operação chega a cem por cento.](imagens/operacao.png)

Para uma janela longa de espera, o padrão [Asynchronous Request-Reply](https://learn.microsoft.com/en-us/azure/architecture/patterns/asynchronous-request-reply) descreve alternativas para orientar o cliente até o resultado. Nosso laboratório acrescenta `Retry-After` enquanto o trabalho está pendente. Combinamos que o cliente de loja espera dois segundos antes de perguntar de novo. O teste é o próprio controlador do tempo e força as transições sem dormir.

## Quando a loja deve parar de perguntar?

Retome o lote da aula 9. O pedido C é válido e recebe um número. Só o caixa 7 tem diário, então esperar mais dois segundos jamais produzirá o arquivo do caixa 9. Na bancada, essa disponibilidade é fixa. As duas consultas abaixo ainda podem ter `percentual=0` e `pronto=false`.

| O que acompanha os dois campos | Próxima ação da loja |
| --- | --- |
| `Retry-After: 2`, sem falha | Aguardar dois segundos e consultar o mesmo recibo. |
| `falha="caixa_indisponivel"`, sem prazo de espera | Encerrar a consulta e informar a falta do diário. |

Ao ler o método, procure por que uma operação conhecida e inviável ainda devolve HTTP 200 na consulta do estado. A tentativa de baixar um arquivo inexistente recebe 404. Como as aulas reiniciam as tabelas, recrie o pedido C no teste.

## Ligue o progresso ao que o parceiro pode abrir

Em `aulas/10.cs`, construa três observações. Na primeira, só o pedido existe. Na segunda, o trabalho foi assumido e marcamos metade. Na terceira, disponibilizamos o CSV e a conclusão na mesma atualização. Cada linha do arquivo tem identificação da venda e valor confirmado. O percentual representa marcos escolhidos para a aula. Cinquenta não promete metade do tempo restante.

```csharp
static partial class Conector
{
    record Operacao(int Caixa, int Percentual);
    static async Task<Operacao?> Andamento(int id, string parceiro = "padaria")
    {
        await using var db = await Abrir();
        await using var cmd = new NpgsqlCommand(
            "SELECT caixa, progresso FROM pedidos WHERE id=$1 AND parceiro=$2", db);
        cmd.Parameters.AddWithValue(id);
        cmd.Parameters.AddWithValue(parceiro);
        await using var leitor = await cmd.ExecuteReaderAsync();
        return await leitor.ReadAsync() ? new Operacao(leitor.GetInt32(0), leitor.GetInt32(1)) : null;
    }

    static async Task<bool> Avancar(int id, int progresso, int geracao, bool ignorar = false)
    {
        await using var db = await Abrir();
        const string sql = """
            UPDATE pedidos SET progresso=$2,
                resultado=CASE WHEN $2=100 THEN $5 ELSE NULL END,
                corpo_aviso=CASE WHEN $2=100 THEN $6 ELSE NULL END
            WHERE id=$1 AND caixa=7 AND progresso < $2
                AND $2 IN (50,100) AND (geracao=$3 OR $4)
            """;
        await using var cmd = new NpgsqlCommand(sql, db);
        cmd.Parameters.AddWithValue(id);
        cmd.Parameters.AddWithValue(progresso);
        cmd.Parameters.AddWithValue(geracao);
        cmd.Parameters.AddWithValue(ignorar);
        cmd.Parameters.AddWithValue(string.Join("\n", Diario.Where(v => v.Confirmada)
            .Select(v => $"{v.Id},{v.Centavos}")));
        cmd.Parameters.AddWithValue(JsonSerializer.SerializeToUtf8Bytes(new { operacao = id, pronto = true }));
        return await cmd.ExecuteNonQueryAsync() == 1;
    }

    static void Acompanhar(WebApplication app, bool antecipar = false)
    {
        app.MapGet("/resultados/{id:int}", async (int id) =>
        {
            await using var db = await Abrir();
            const string sql = "SELECT resultado FROM pedidos WHERE id=$1 AND parceiro='padaria'";
            await using var cmd = new NpgsqlCommand(sql, db);
            cmd.Parameters.AddWithValue(id);
            return await cmd.ExecuteScalarAsync() is string csv
                ? Results.Text(csv, "text/csv") : Results.NotFound();
        });
        app.MapGet("/operacoes/{id:int}", async (int id, HttpResponse resposta) =>
        {
            var pedido = await Andamento(id);
            if (pedido is null) return Results.NotFound();
            // O único diário desta bancada é o do caixa 7.
            if (pedido.Caixa != 7)
                return Results.Ok(new { percentual = 0, pronto = false, falha = "caixa_indisponivel" });
            int feito = pedido.Percentual;
            if (feito < 100) resposta.Headers.RetryAfter = "2";
            return Results.Ok(new { percentual = feito, pronto = antecipar || feito == 100 });
        });
    }

    public static async Task Aula10(bool erro, string[] args)
    {
        await Preparar();
        await using var app = Servidor();
        Solicitar(app);
        Acompanhar(app, erro);
        using var http = await Cliente(app);
        http.DefaultRequestHeaders.Add("Idempotency-Key", "manha");
        using var r = await http.PostAsJsonAsync("/exportacoes", new Pedido(7));
        if (r.StatusCode != HttpStatusCode.Accepted)
            throw new Exception($"pedido recusado com HTTP {(int)r.StatusCode}");
        var url = r.Headers.Location!;
        int id = (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        if (url?.OriginalString != $"/operacoes/{id}")
            throw new Exception("endereço de acompanhamento");
        foreach (int n in new[] { 0, 50, 100 })
        {
            if (n > 0 && !await Avancar(id, n, 0)) throw new Exception("transição");
            using var leitura = await http.GetAsync(url);
            if (leitura.StatusCode != HttpStatusCode.OK ||
                (n < 100 ? leitura.Headers.RetryAfter?.Delta != TimeSpan.FromSeconds(2)
                         : leitura.Headers.Contains("Retry-After")))
                throw new Exception("contrato da consulta");
            var estado = await leitura.Content.ReadFromJsonAsync<JsonElement>();
            Console.WriteLine(estado);
            using var arquivo = await http.GetAsync($"/resultados/{id}");
            Console.WriteLine($"estado do arquivo={(int)arquivo.StatusCode}");
            if (n == 100 ? arquivo.StatusCode != HttpStatusCode.OK ||
                           arquivo.Content.Headers.ContentType?.MediaType != "text/csv" ||
                           await arquivo.Content.ReadAsStringAsync() != "1,500\n3,210\n4,80"
                         : arquivo.StatusCode != HttpStatusCode.NotFound) throw new Exception("arquivo");
            Exigir(estado.GetProperty("pronto").GetBoolean() == (n == 100) &&
                   estado.GetProperty("percentual").GetInt32() == n, "conclusão antecipada");
        }
        if (await Avancar(id, 50, 0) || await Andamento(id, "outra") != null)
            throw new Exception("recuo ou exposição");
        // A linha C do lote foi admitida, mas não existe diário para o caixa 9.
        int semDiario = (await Guardar("padaria", "C", 9))!.Value;
        using var ausente = await http.GetAsync($"/operacoes/{semDiario}");
        if (ausente.StatusCode != HttpStatusCode.OK)
            throw new Exception($"consulta do caixa 9 recebeu HTTP {(int)ausente.StatusCode}");
        var fim = await ausente.Content.ReadFromJsonAsync<JsonElement>();
        using var semArquivo = await http.GetAsync($"/resultados/{semDiario}");
        if (ausente.Headers.RetryAfter != null ||
            fim.GetProperty("pronto").GetBoolean() || fim.GetProperty("percentual").GetInt32() != 0 ||
            fim.GetProperty("falha").GetString() != "caixa_indisponivel" ||
            semArquivo.StatusCode != HttpStatusCode.NotFound || await Avancar(semDiario, 100, 0))
            throw new Exception("operação sem diário");
        Console.WriteLine(fim);
        int alheio = (await Guardar("outra", "manha", 7))!.Value;
        if (alheio == id || !await Avancar(alheio, 100, 0)) throw new Exception("preparação");
        foreach (var rota in new[] { "operacoes", "resultados" })
        {
            using var alheia = await http.GetAsync($"/{rota}/{alheio}");
            if (alheia.StatusCode != HttpStatusCode.NotFound) throw new Exception("outra loja");
        }
    }
}
```

`Avancar` recebe um número de geração. Por enquanto usamos zero. A aula seguinte vai explicar por que um processo que volta tarde não pode usar qualquer número. Repare agora nas outras condições do `UPDATE`. A operação precisa existir, pertencer ao caixa exercitado e estar menos avançada. Uma tentativa de voltar de cem para cinquenta precisa deixar a linha intacta.

Confira primeiro se o pedido retornou 202. Só então leia o número da operação no corpo. Uma recusa 409 sem corpo não tem recibo. Tentar interpretar esse vazio como JSON esconderia o conflito que precisamos explicar à loja.

A coluna `corpo_aviso` criada na aula 8 guarda bytes. Ao atingir 100%, escrevemos na mesma atualização o CSV e os bytes que vão anunciar que ele está pronto. Se o processo parar logo depois da gravação, a próxima execução poderá ler a mensagem original. Na aula 16 vamos perder a resposta do destinatário e usar essa cópia.

Preparar a tabela em uma bancada usada revelou uma diferença importante. `CREATE TABLE IF NOT EXISTS` conserva a tabela que já existe. Se ela ainda não possuir a coluna do resultado, uma consulta nova pode falhar. Em `Preparar` usamos `ALTER TABLE ... ADD COLUMN IF NOT EXISTS` para incorporar as colunas sem depender de um volume recém-criado. Em uma aplicação real, registre migrações e a ordem de versões compatíveis. O reinício dos dados é exclusivo da bancada.

```bash
docker compose run --rm -T dev bash montar 10 aula
docker compose run --rm -T dev bash montar 10 erro

./m aula 10
./m erro 10
docker compose run --rm -T dev bash validar 10
```

O caminho com defeito já diz `pronto=true` quando `percentual` vale zero. O teste abre o endereço do resultado e espera 404 durante a preparação. No fim compara todo o conteúdo com `1,500`, `3,210` e `4,80` em linhas separadas. A ausência do papel 2 é uma condição do contrato, não um detalhe de ordenação.

## Uma pergunta que a padaria não deveria saber responder

Se o CSV de outra loja ainda estivesse em preparo, receber `404` seria o resultado de duas regras diferentes. Para separá-las, geramos o arquivo da outra loja **até o fim**. Mesmo com o arquivo pronto, os dois caminhos vistos pela padaria devem devolver `404`. A loja é fixa no exemplo. Em serviço, seria preciso identificá-la e autorizar a consulta.

Compare também os relógios. O envio recebeu `202` com um endereço ligado ao número do pedido. Cada consulta ao endereço recebe `200`. Para o caixa 7, até chegar a 100%, `Retry-After: 2` pede dois segundos antes da próxima pergunta. O teste controla as mudanças de estado e verifica o cabeçalho sem fazer o leitor esperar. Ao terminar, a dica de espera desaparece e a leitura devolve `200` e `text/csv`.

## O caso que pode ficar preso

Nossa produção de CSV acontece sob comando do teste. O laboratório não mantém um serviço permanente executando o trabalho. Um serviço contínuo precisaria encontrar pedidos pendentes, marcar falhas finais, limitar tentativas e definir a expiração dos arquivos. Para um CSV grande, gravá-lo inteiro em uma coluna também aumenta o custo das consultas e cópias. Um armazenamento separado introduziria outra fronteira de confirmação.

**Oficina.** A página de conversão de um vídeo marca cem quando termina o cálculo. O link só funciona após copiar o arquivo para outro serviço. O que a pessoa deve enxergar nesse intervalo?

**Resposta.** Se a promessa é entregar o vídeo, descreva uma etapa de publicação. Só anuncie disponibilidade quando o destinatário puder abri-lo. Agora precisamos garantir que essa última decisão pertença a quem ainda tem autoridade para concluir o trabalho.

---

[Um lote com duas recusas](09%20-%20Um%20lote%20com%20uma%20linha%20recusada.md) · [Sumário](Sum%C3%A1rio.md) · [O trabalhador que não voltou](11%20-%20O%20trabalhador%20que%20n%C3%A3o%20voltou.md)
