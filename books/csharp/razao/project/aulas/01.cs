static partial class Razao
{
    public static Task Aula01(bool erro, string[] args)
    {
        long recebido = 1000, compra = 700;
        long vale = recebido - compra;
        long barraca = erro ? 0 : compra;
        Console.WriteLine($"recebido={recebido} vale={vale} barraca={barraca}");
        Exigir(vale == 300 && barraca == 700 && recebido == vale + barraca,
            "explicar os mil centavos");
        return Task.CompletedTask;
    }
}
