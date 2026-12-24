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
        int certas = 0, graves = 0;
        for (int i = 0; i < casos.Length; i++)
        {
            var (texto, alvo) = casos[i];
            var valor = (await leitor.Extrair(texto, default, instrucao)).Valor;
            if (valor == alvo) certas++;
            if (Grave(alvo, valor)) graves++;
            Console.WriteLine($"C{i+1} alvo={alvo} obtido={valor}");
        }
        Console.WriteLine($"exatas={certas} críticas={graves}");
    }

    public static bool Grave(Leitura alvo, Leitura? v) =>
        v != null && (v.Quantidade != null && v.Quantidade != alvo.Quantidade ||
            v.Unidade == "caixa" && alvo.Unidade != "caixa" ||
            v.Unidade == "resma" && alvo.Unidade != "resma");
}
