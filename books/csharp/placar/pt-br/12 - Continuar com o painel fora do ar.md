# 12. Continuar com o painel fora do ar

A mesa continua recebendo resultados, mas a conexão com o Redis parou de funcionar. O site deveria retirar a classificação inteira do ar? A resposta depende do custo de consultar a mesa e do número de pessoas que podem pedir a mesma coisa ao mesmo tempo.

No torneio da bancada há três equipes. Consultar o banco é barato. Vamos construir uma leitura alternativa e conferir se ela preserva o regulamento que a locutora quase interpretou errado.

## Escreva uma segunda implementação da regra

Em vez de confiar no total guardado em cada lançamento, some as variações do diário por equipe. A [função de janela rank do PostgreSQL](https://www.postgresql.org/docs/18/functions-window.html) atribui a mesma posição a linhas empatadas e deixa o espaço correspondente antes do próximo lugar. Dentro da janela, ordene somente pelos pontos. Colocar ali o nome de cada equipe desfaria o empate.

A ordenação final do resultado inclui o identificador, com a ordenação `C` para os nomes simples do laboratório. Assim o banco organiza a exibição sem alterar a regra de premiação. Temos agora um modo independente de conferir a conta feita pelo Redis e pelo código C#.

## Peça uma classificação onde não há Redis

Em `aulas/12.cs` crie uma rota de consulta. A porta local 1 dentro do contêiner não atende ao serviço. Usamos esse endereço controlado para provocar uma falha de conexão sem interromper o banco. A rota devolve uma indicação da fonte usada. Não imprima endereços internos nem dados de acesso para o consumidor.

```csharp
using StackExchange.Redis;

static partial class Placar
{
    static async Task<Linha[]> Oficial()
    {
        await using var db = await Abrir();
        await using var cmd = Comando(db, """
            WITH totais AS (SELECT equipe,sum(delta)::int AS pontos FROM diario GROUP BY equipe)
            SELECT equipe,pontos,rank() OVER(ORDER BY pontos DESC)
            FROM totais ORDER BY pontos DESC,equipe COLLATE "C"
            """);
        await using var r = await cmd.ExecuteReaderAsync();
        var linhas = new List<Linha>();
        while (await r.ReadAsync()) linhas.Add(new(r.GetString(0), r.GetInt32(1), r.GetInt64(2)));
        return linhas.ToArray();
    }

    static async Task<(Linha[] Linhas, string Fonte)> Consultar(Func<Task<Linha[]>> ler)
    {
        try
        {
            var linhas = await ler();
            if (linhas.Length != 0) return (linhas, "painel");
        }
        catch (RedisConnectionException) { }
        return (await Oficial(), "mesa");
    }

    public static async Task Aula12(bool erro, string[] args)
    {
        await Preparar();
        await using var app = Servidor();
        using var rede = await Conexao();
        var db = rede.GetDatabase();
        const string chave = "{areia}:ensaio-ausente";
        await db.KeyDeleteAsync(chave);
        app.MapGet("/geral", async (HttpContext ctx, bool queda = true) =>
        {
            var resultado = await Consultar(async () =>
            {
                if (!queda) return await Quadro(db, chave);
                using var inacessivel = await Conexao("127.0.0.1", 1);
                return await Quadro(inacessivel.GetDatabase(), chave);
            });
            if (queda && erro) return Results.StatusCode(503);
            ctx.Response.Headers["X-Fonte"] = resultado.Fonte;
            return Results.Ok(resultado.Linhas);
        });
        using var http = await Cliente(app);
        async Task Conferir(string fonte)
        {
            using var consulta = await http.GetAsync("/geral?queda=false");
            if (consulta.StatusCode != HttpStatusCode.OK ||
                consulta.Headers.GetValues("X-Fonte").Single() != fonte ||
                !(await consulta.Content.ReadFromJsonAsync<Linha[]>())!.SequenceEqual(Esperado))
                throw new Exception("origem ou dados");
            Console.WriteLine($"X-Fonte={fonte}");
        }
        await Conferir("mesa");
        await Montar(db, chave, Esperado);
        await Conferir("painel");
        using var r = await http.GetAsync("/geral");
        Console.WriteLine($"HTTP={(int)r.StatusCode}");
        if (erro && r.StatusCode != HttpStatusCode.ServiceUnavailable)
            throw new Exception($"esperava a falha HTTP 503 e recebi {(int)r.StatusCode}");
        Exigir(r.StatusCode == HttpStatusCode.OK && r.Headers.GetValues("X-Fonte").Single() == "mesa" &&
            (await r.Content.ReadFromJsonAsync<Linha[]>())!.SequenceEqual(Esperado), "indisponibilidade total");
        Console.WriteLine("X-Fonte=" + r.Headers.GetValues("X-Fonte").Single());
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

A resposta correta tem status 200, cabeçalho `X-Fonte` com valor `mesa` e o conjunto exato das três linhas. No defeito, a mesma falha vira 503. Isso não torna 503 uma escolha universalmente ruim. Neste cenário a fonte está disponível e combinamos que o serviço manterá a leitura.

Mantenha o Redis da bancada ligado para o preparo. A falha de conexão é simulada dentro da consulta. O modo `erro` chega a calcular a resposta pela mesa e depois devolve 503 em vez de entregá-la. Exigimos esse número antes de aceitar a falha prevista. Uma exceção que produzisse 500 também deixaria o usuário sem placar, mas indicaria outro defeito.

O caminho de erro captura especificamente a indisponibilidade da conexão. Um erro na consulta ou uma classificação impossível deve aparecer na investigação. A criação do multiplexador dentro da rota facilita provocar uma tentativa inicial controlada. Não leve esse ciclo de vida à API de produção. Uma conexão mantida pela aplicação pode ficar indisponível depois de iniciada e produzir também falhas por tempo excedido.

## O painel abriu e não havia lista

A mesma classificação aparece em três situações. Sem conexão, a mesa responde. Com conexão e chave ausente, a mesa também responde. Com a lista montada, deve responder o painel. Ler só os pontos deixaria passar uma solução que sempre consulta o banco. O cliente confere o cabeçalho `X-Fonte`. Na execução correta procure, em ordem, `X-Fonte=mesa`, `X-Fonte=painel`, `HTTP=200` e `X-Fonte=mesa`. Na defeituosa a última requisição termina em `HTTP=503`. A opção `queda` pertence ao ensaio local e escolhe o caminho de leitura.

Esta competição começa com três equipes. Por isso podemos interpretar uma lista vazia como uma cópia ausente. Em torneios que aceitam zero inscritas, registre separadamente se a publicação terminou. O controle trata falha de conexão. Há outros motivos para uma consulta falhar, como demora, formato inválido e erro na mesa.

## Faça o orçamento da emergência

O site recebe 500 consultas por segundo e a mesa suporta mais 20 sem prejudicar os fiscais. Enviar toda a torcida para o banco multiplicaria por 25 o orçamento livre. Limite as consultas concorrentes, reúna pedidos equivalentes, considere uma fotografia recente com horário e rejeite o excedente quando necessário. Observe o tempo das escritas oficiais durante o incidente.

O exemplo comprova a resposta correta para um pedido. Não mede esse limite de capacidade. Agora que sabemos como observar a classificação por outro caminho, podemos reconstruir a cópia rápida sem exibir um torneio pela metade.

---

[Muitas chamadas, uma viagem de rede](11%20-%20Muitas%20chamadas%2C%20uma%20viagem%20de%20rede.md) · [Sumário](Sum%C3%A1rio.md) · [Construir sem interromper a partida](13%20-%20Construir%20sem%20interromper%20a%20partida.md)
