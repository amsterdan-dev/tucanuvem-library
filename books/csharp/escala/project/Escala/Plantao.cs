using System.Diagnostics;
using System.Net.Http.Json;
using Npgsql;

static class Plantao
{
    record Leitura(int Status, Resposta? Corpo);

    static async Task<Leitura> Enviar(HttpClient cliente, string url, Solicitacao pedido)
    {
        using var res = await cliente.PostAsJsonAsync(url + "/turnos/final/saidas", pedido);
        int status = (int)res.StatusCode;
        var corpo = status is 200 or 404 or 409
            ? await res.Content.ReadFromJsonAsync<Resposta>() : null;
        return new Leitura(status, corpo);
    }

    static async Task<bool> Observar(NpgsqlConnection fiscal)
    {
        var tempo = Stopwatch.StartNew();
        while (tempo.ElapsedMilliseconds < 1500)
        {
            await using var cmd = new NpgsqlCommand("""
                SELECT count(*) FROM pg_stat_activity
                WHERE datname=current_database() AND usename=current_user
                  AND state='active' AND wait_event_type='Lock'
                  AND query LIKE 'SELECT nome FROM turno WHERE nome=%FOR UPDATE%'
                  AND cardinality(pg_blocking_pids(pid)) > 0
                """, fiscal);
            if (Convert.ToInt32(await cmd.ExecuteScalarAsync()) == 2) return true;
            await Task.Delay(20);
        }
        return false;
    }

    public static async Task<int> Testar(NpgsqlDataSource fonte, bool rede)
    {
        await Pedidos.Preparar(fonte, "final");
        if (rede) return await Provar(fonte, "http://api-a:8080", "http://api-b:8080");
        await using var a = Balcao.Criar(fonte, "A", "http://127.0.0.1:0");
        await using var b = Balcao.Criar(fonte, "B", "http://127.0.0.1:0");
        await a.StartAsync();
        await b.StartAsync();
        try
        {
            return await Provar(fonte, a.Urls.Single(), b.Urls.Single());
        }
        finally
        {
            await a.StopAsync();
            await b.StopAsync();
        }
    }

    static async Task<bool> ConferirDecisao(NpgsqlDataSource fonte, HttpClient http,
        string a, string b)
    {
        var eva = new Solicitacao("Eva", "pedido-eva");
        if ((await Enviar(http, a, eva with { Pessoa = "E\0va" })).Status != 400 ||
            (await Enviar(http, b, eva with { Chave = "p\0" })).Status != 400) return false;
        await using var c = await fonte.OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand("SELECT count(*) FROM pedido WHERE turno='final'", c);
        if (Convert.ToInt32(await cmd.ExecuteScalarAsync()) != 0 ||
            await Dados.Contar(c, "final", true) != 0 ||
            await Relatorio.Lista(c, "final") != "Lia, Rui") return false;
        var inicial = await Enviar(http, a, eva);
        await Dados.Gravar(c, "INSERT INTO presenca(turno,pessoa) VALUES ('final','Eva')");
        var deNovo = await Enviar(http, b, eva);
        if (inicial != new Leitura(404, new Resposta("ausente", false)) ||
            deNovo != new Leitura(404, new Resposta("ausente", true)) ||
            await Dados.Contar(c, "final") != 3 ||
            Convert.ToInt32(await cmd.ExecuteScalarAsync()) != 1) return false;
        var novo = await Enviar(http, b, eva with { Chave = "nova-eva" });
        if (novo != new Leitura(200, new Resposta("liberada", false)) ||
            Convert.ToInt32(await cmd.ExecuteScalarAsync()) != 2 ||
            await Dados.Contar(c, "final", true) != 1 ||
            await Relatorio.Lista(c, "final") != "Lia, Rui") return false;
        var saiu = await Enviar(http, a, eva with { Chave = "depois-eva" });
        if (saiu != new Leitura(409, new Resposta("inativa", false)) ||
            Convert.ToInt32(await cmd.ExecuteScalarAsync()) != 3 ||
            await Dados.Contar(c, "final", true) != 1 ||
            await Relatorio.Lista(c, "final") != "Lia, Rui") return false;
        Console.WriteLine("U+0000=400,400 Eva=404,404 nova=200 inativa=409");
        return true;
    }

    static async Task<int> Provar(NpgsqlDataSource fonte, string a, string b)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        foreach (var (url, id) in new[] { (a, "A"), (b, "B") })
        {
            for (int i = 0; ; i++)
            {
                try
                {
                    if (await http.GetStringAsync(url + "/pronto") != id) return 39;
                    break;
                }
                catch (HttpRequestException) when (i < 30) { await Task.Delay(200); }
            }
        }
        if (!await ConferirDecisao(fonte, http, a, b)) return 45;
        await Pedidos.Preparar(fonte, "final");
        var lia = new Solicitacao("Lia", "pedido-1");
        var rui = new Solicitacao("Rui", "pedido-2");
        var sem = await Enviar(http, a, lia with { Chave = "" });
        await using var guarda = await fonte.OpenConnectionAsync();
        await using var fiscal = await fonte.OpenConnectionAsync();
        await using var tx = await guarda.BeginTransactionAsync();
        await Fila.Travar(guarda, "final");
        var limite = await Enviar(http, a, lia);
        Console.WriteLine($"balcões=A,B inválida={sem.Status} espera={limite.Status}");
        if (sem.Status != 400 || limite.Status != 503) return 40;

        var primeira = Enviar(http, a, lia);
        var segunda = Enviar(http, b, rui);
        bool juntas = await Observar(fiscal);
        await tx.CommitAsync();
        var par = await Task.WhenAll(primeira, segunda);
        var ok = new Leitura(200, new Resposta("liberada", false));
        var conflito = new Leitura(409, new Resposta("sem-cobertura", false));
        if (!juntas || !par.Contains(ok) || !par.Contains(conflito))
        {
            Console.WriteLine($"fila={juntas} A={par[0]} B={par[1]}");
            return 41;
        }

        var outra = await Enviar(http, b, lia);
        var volta = await Enviar(http, a, rui);
        var troca = await Enviar(http, b, lia with { Pessoa = "Rui" });
        if (outra != new Leitura(par[0].Status, new Resposta(par[0].Corpo!.Resultado, true)) ||
            volta != new Leitura(par[1].Status, new Resposta(par[1].Corpo!.Resultado, true)) ||
            troca != new Leitura(409, new Resposta("chave-incompativel", false))) return 42;
        Console.WriteLine("fila=2 HTTP=200,409 repetições=2 troca=409");

        string ficou = par[0] == ok ? "Rui" : "Lia";
        if (await Relatorio.Lista(fiscal, "final") != ficou) return 43;
        await using var cmd = new NpgsqlCommand("""
            SELECT count(*),count(*) FILTER (WHERE p.resultado='liberada' AND r.pessoa IS NOT NULL),
                   count(*) FILTER (WHERE p.resultado='sem-cobertura' AND r.pessoa IS NULL)
            FROM pedido p LEFT JOIN recibo r USING (turno,pessoa) WHERE turno='final'
            """, fiscal);
        await using var leitor = await cmd.ExecuteReaderAsync();
        await leitor.ReadAsync();
        if (leitor.GetInt64(0) != 2 || leitor.GetInt64(1) != 1 || leitor.GetInt64(2) != 1)
            return 44;
        Console.WriteLine($"pedidos=2 ficou={ficou}");
        return await Cobertura.Auditar(fonte, "final");
    }
}
