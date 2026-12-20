public sealed class Dependencias() : Etapa(30, "0", "1")
{
    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        Type[] nucleo = [typeof(Programar), typeof(Fluxo),typeof(BlocoIniciado),
            risco ? typeof(AgendaSql) : typeof(AgendaMemoria)];
        var presos = nucleo.Where(t => t.GetConstructors()
            .Any(c => c.GetParameters().Any(p => p.ParameterType == typeof(Banco)))).ToArray();
        foreach (var tipo in presos) Console.WriteLine($"depende de Banco: {tipo.Name}");
        return Task.FromResult(presos.Length.ToString());
    }
}
