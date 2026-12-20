using Npgsql;
using System.Globalization;

static class Plantao
{
    public static async Task<int> Carga(Guid oficina)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(6) };
        var inicio = new DateTimeOffset(2030, 1, 6, 0, 0, 0, TimeSpan.Zero);
        int finais = 0;
        for (int i = 0; i < 600; i++)
        {
            bool terminar = File.Exists("/sinais/fim");
            var a = new Pedido(oficina, Guid.NewGuid(), "Ivo", inicio.AddMinutes(2 * i));
            var b = new Pedido(oficina, Guid.NewGuid(), "Ana", a.Horario.AddMinutes(1));
            var par = await Task.WhenAll(Amostra.Enviar(http, a, "controle"),
                Amostra.Enviar(http, b, "piloto"));
            if (par[0].Status != 201 || par[1].Status is not (201 or 503)) return 26;
            if (i == 2)
            {
                Console.WriteLine("EM CURSO");
                Console.Out.Flush();
            }
            if (terminar)
            {
                var alvo = File.ReadAllText("/sinais/fim").Trim();
                if (par.Any(x => x != (alvo, 201))) return 26;
                if (++finais == 3)
                {
                    Console.WriteLine($"CARGA {2 * (i + 1)}");
                    return 0;
                }
            }
            await Task.Delay(200);
        }
        return 26;
    }

    public static async Task<int> Auditar(Guid oficina, string final)
    {
        var aceitos = new Dictionary<Guid, (string Nome, DateTime Hora, string Canal)>();
        var todos = new HashSet<Guid>();
        var pendentes = new Dictionary<Guid, (string Cliente, string Hora)>();
        const int tentativasDaAmostra = 2 * 10;
        int carga = 0;
        int recusas = 0;
        while (await Console.In.ReadLineAsync() is string linha)
        {
            if (linha.StartsWith("CARGA "))
            {
                if (carga != 0 || !int.TryParse(linha[6..], out carga)
                    || carga is < 6 or > 1200 || carga % 2 != 0) return 27;
                continue;
            }
            if (linha.StartsWith("TENTATIVA "))
            {
                var t = linha.Split(' ');
                if (t.Length != 4 || !Guid.TryParseExact(t[1], "D", out var chave) ||
                    chave == Guid.Empty || todos.Contains(chave) ||
                    !pendentes.TryAdd(chave, (t[2], t[3]))) return 27;
                continue;
            }
            if (!linha.StartsWith("PEDIDO ")) continue;
            var c = linha.Split(' ');
            if (c.Length != 6 || c[4] is not ("azul" or "verde")) return 27;
            if (!Guid.TryParseExact(c[1], "D", out var id) || id == Guid.Empty || !todos.Add(id))
                return 27;
            if (!DateTimeOffset.TryParseExact(c[3], "O", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var hora)) return 27;
            if (!pendentes.Remove(id, out var enviada) || enviada != (c[2], c[3]))
            {
                Console.WriteLine("Resposta sem tentativa correspondente");
                return 27;
            }
            if (c[5] == "503" && c[4] == "verde") { recusas++; continue; }
            if (c[5] != "201") return 27;
            aceitos.Add(id, (c[2], hora.UtcDateTime, c[4] == "azul" ? "balcao" : "web"));
        }
        if (pendentes.Count != 0 || carga == 0 || todos.Count != carga + tentativasDaAmostra)
        {
            Console.WriteLine("Total de pedidos divergente");
            return 27;
        }
        if (aceitos.Count == 0 || (final == "verde" && recusas > 0) || (final == "azul" && recusas == 0)) return 27;
        var config = new NpgsqlConnectionStringBuilder("GSS Encryption Mode=Disable")
        {
            Host = "db", Database = "oficina", Username = "balcao",
            Password = File.ReadAllText("/chaves/api").Trim(),
            Timeout = 3, CommandTimeout = 5
        };
        await using var db = NpgsqlDataSource.Create(config.ConnectionString);
        await using var consulta = db.CreateCommand("""
            SELECT pedido, cliente, horario, canal FROM agenda WHERE oficina = $1
            """);
        consulta.Parameters.AddWithValue(oficina);
        await using var linhas = await consulta.ExecuteReaderAsync();
        int total = 0;
        while (await linhas.ReadAsync())
        {
            var dados = (linhas.GetString(1), linhas.GetDateTime(2), linhas.GetString(3));
            if (!aceitos.Remove(linhas.GetGuid(0), out var esperado) || esperado != dados)
                return 27;
            total++;
        }
        Console.WriteLine($"aceitos={todos.Count - recusas} recusas={recusas} linhas={total} faltam={aceitos.Count}");
        return aceitos.Count == 0 ? 0 : 27;
    }
}
