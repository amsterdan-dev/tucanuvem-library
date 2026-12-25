using System.Text.Json;

public static class Atendimento
{
    record Alvo(int Mensagem, string Marca, string[] Titulos, int Q, string Unidade, int? Conteudo, int? Gramas);

    public static async Task Medir(Separador leitor)
    {
        string[] leve = ["papel", "papel a4", "papel a4 75g", "papel a4 75 g"];
        string[] pesado = ["papel", "papel a4", "papel a4 90g", "papel a4 90 g"];
        string[] caneta = ["caneta azul", "canetas azuis"];
        (string[] Falas, Alvo[] Itens, string? Pergunta)[] casos = [
            (["3 resmas de papel A4 75g.", "2 caixas de canetas azuis.", "Chega sexta?"],
                [new(1,"papel",leve,3,"resma",null,75), new(2,"canetas",caneta,2,"caixa",null,null)], "sexta"),
            (["7 caixas de papel A4.", "Cancele as caixas. Só 2 resmas de papel A4 90g."],
                [new(2,"papel",pesado,2,"resma",null,90)], null),
            (["1 caixa de papel A4 75g com 10 resmas."], [new(1,"papel",leve,1,"caixa",10,75)], null)
        ];
        int exatas = 0, ausentes = 0;
        foreach (var (falas, itens, pergunta) in casos)
        {
            Console.WriteLine(string.Join(" / ", falas));
            using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(40));
            JsonElement r;
            try { r = JsonSerializer.SerializeToElement(await leitor.Ler(falas, prazo.Token)); }
            catch (Exception e) when (e is OperationCanceledException or HttpRequestException or JsonException)
            {
                Console.WriteLine(e.GetType().Name);
                ausentes++;
                continue;
            }
            if (!r.TryGetProperty("itens", out var lista))
            {
                Console.WriteLine("Leitura incompleta");
                ausentes++;
                continue;
            }
            var faltam = itens.ToList();
            int extras = 0, titulos = 0, q = 0, u = 0, c = 0, g = 0, origem = 0;
            foreach (var linha in lista.EnumerateArray())
            {
                var p = linha.GetProperty("proposta").Deserialize<Palpite>()!;
                var apoio = linha.GetProperty("apoio").Deserialize<Apoio>()!;
                Console.WriteLine($"Item sugerido · {p.Descricao} · {p.Quantidade} {p.Unidade} · " +
                    $"conteúdo {p.ConteudoInformado} · gramatura {p.Gramatura} · " +
                    $"mensagem {apoio.Mensagem} · trecho «{p.Trecho}»");
                var candidatos = faltam.Where(a =>
                    p.Trecho.Contains(a.Marca, StringComparison.OrdinalIgnoreCase)).ToArray();
                if (candidatos.Length != 1) { extras++; continue; }
                var alvo = candidatos[0];
                faltam.Remove(alvo);
                if (!alvo.Titulos.Contains(p.Descricao?.Trim(), StringComparer.OrdinalIgnoreCase))
                    titulos++;
                if (apoio.Inicio == null || apoio.Mensagem != alvo.Mensagem) origem++;
                if (alvo.Q != p.Quantidade) q++;
                if (alvo.Unidade != p.Unidade) u++;
                if (alvo.Conteudo != p.ConteudoInformado) c++;
                if (alvo.Gramas != p.Gramatura) g++;
            }
            var perguntas = r.GetProperty("Perguntas").Deserialize<string[]>()!;
            if (perguntas.Length == 0) Console.WriteLine("Nenhuma pergunta sugerida.");
            foreach (var sugestao in perguntas) Console.WriteLine("Pergunta sugerida · " + sugestao);
            bool ok = pergunta == null ? perguntas.Length == 0 :
                perguntas.Length == 1 && perguntas[0].Contains(pergunta, StringComparison.OrdinalIgnoreCase);
            if (ok && faltam.Count + extras + titulos + q + u + c + g + origem == 0) exatas++;
            Console.WriteLine($"faltam={faltam.Count} extras={extras} títulos={titulos} origem={origem} " +
                $"quantidade={q} unidade={u} conteúdo={c} gramatura={g} perguntasOk={ok}");
        }
        Console.WriteLine($"conversas={exatas}/{casos.Length} abstenções={ausentes}");
    }
}
