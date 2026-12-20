public sealed class Retorno() : Etapa(26, "3 iguais", "2 iguais")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var acertos=0;
        var regra = new BlocoIniciado();
        foreach (var m in new[]{30,31,60})
        {
            var tempo = Stopwatch.StartNew();
            var externo = await Servico.Consultar(m)
                ?? throw new InvalidOperationException($"preço indisponível em {m} min");
            var remoto = tempo.Elapsed.TotalMilliseconds;
            tempo.Restart();
            var local = risco ? new Piso().Centavos(m) : regra.Centavos(m);
            var interno = tempo.Elapsed.TotalMilliseconds;
            Console.WriteLine($"min={m} processo={externo} local={local} processo_ms={remoto:F3} local_ms={interno:F4}");
            var correto = m == 30 ? 0 : 1250;
            Mesa.Exigir(externo == correto && local == (risco && m == 31 ? 0 : correto),
                $"preço inesperado em {m} min");
            if (local == externo) acertos++;
        }
        return $"{acertos} iguais";
    }
}
