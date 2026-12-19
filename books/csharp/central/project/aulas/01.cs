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
        foreach (var m in vistas)
            if (erro || m.Posicao == ate + 1) ate = m.Posicao;
        Console.WriteLine($"recebidas={vistas.Length} lidas até={ate}");
        Exigir(ate == 1, "recibo adiantado");
        return Task.CompletedTask;
    }
}
