public sealed class Retorno() : Etapa(26, "3 iguais", "2 iguais")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var acertos=0;
        var regra = new BlocoIniciado();
        foreach (var m in new[]{30,31,60})
        {
            var tempo = Stopwatch.StartNew();
            var externo = await Servico.Consultar(m);
            var remoto = tempo.Elapsed.TotalMilliseconds;
            tempo.Restart();
            var local = risco ? new Piso().Centavos(m) : regra.Centavos(m);
            var interno = tempo.Elapsed.TotalMilliseconds;
            Console.WriteLine($"min={m} processo_ms={remoto:F3} local_ms={interno:F4}");
            if (local == externo) acertos++;
        }
        return $"{acertos} iguais";
    }
}
