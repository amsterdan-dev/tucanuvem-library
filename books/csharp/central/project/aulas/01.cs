static partial class Central
{
    public record Mensagem(string Sala, long Posicao, string Texto);
    static readonly Mensagem[] Historico = [
        new("azul", 1, "Onde ficou a caixa?"), new("azul", 2, "Na portaria."),
        new("azul", 3, "Peça a ficha 27."), new("verde", 1, "Entrega na loja.")
    ];

    public static Task Aula01(bool erro, string[] args)
    {
        var vistas = new[] { Historico[0], Historico[0], Historico[2] };
        long ate = 0;
        void Receber(Mensagem m)
        {
            if (erro || m.Posicao == ate + 1) ate = m.Posicao;
        }
        foreach (var m in vistas) Receber(m);
        Console.WriteLine($"recebidas={vistas.Length} lidas até={ate}");
        Exigir(ate == 1, "recibo adiantado");
        Receber(Historico[1]);
        Receber(Historico[2]);
        if (ate != 3) throw new Exception("recibo não avançou na releitura");
        Console.WriteLine($"após reler 2 e 3={ate}");
        return Task.CompletedTask;
    }
}
