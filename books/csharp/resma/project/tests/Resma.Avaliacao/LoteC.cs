public static class LoteC
{
    public static async Task Medir(LeitorDeMensagem leitor, string instrucao)
    {
        (string Texto, Leitura Alvo)[] casos = [
            ("Para o arquivo: 6 resmas A4 90g.", new(6,"resma",90)),
            ("Só 1 caixa de A4 75g contendo 10 resmas.", new(1,"caixa",75)),
            ("A4 75g, ainda estou decidindo o volume.", new(null,"incerta",75)),
            ("Anule as 7 caixas. Fico com 2 resmas de A4 90g.", new(2,"resma",90))
        ];
        int certas = 0, graves = 0, ausentes = 0, recusadas = 0;
        int q = 0, u = 0, g = 0;
        for (int i = 0; i < casos.Length; i++)
        {
            var (texto, alvo) = casos[i];
            var r = await leitor.Extrair(texto, default, instrucao);
            var v = r.Valor;
            if (v == null) ausentes++;
            else
            {
                if (r.Estado != "conferir") recusadas++;
                else if (v == alvo) certas++;
                if (Grave(alvo, v)) graves++;
                if (alvo.Quantidade != v.Quantidade) q++;
                if (alvo.Unidade != v.Unidade) u++;
                if (alvo.Gramatura != v.Gramatura) g++;
            }
            Console.WriteLine($"C{i+1} alvo={alvo} obtido={v} estado={r.Estado}");
        }
        Console.WriteLine($"exatas={certas}/{casos.Length} críticas={graves} " +
            $"abstenções={ausentes} recusadas={recusadas} erros={q},{u},{g}");
    }

    public static bool Grave(Leitura alvo, Leitura v)
    {
        var unidade = v.Unidade is "resmas" or "caixas" ? v.Unidade[..^1] : v.Unidade;
        return v.Quantidade != alvo.Quantidade || unidade != alvo.Unidade ||
            v.Gramatura != alvo.Gramatura;
    }
}
