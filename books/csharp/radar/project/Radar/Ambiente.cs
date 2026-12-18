static class Ambiente
{
    public static int Inspecionar(string? esperado)
    {
        int visiveis = Environment.ProcessorCount;
        Console.WriteLine($"processo={Environment.ProcessId} thread={Environment.CurrentManagedThreadId}");
        Console.WriteLine($"processadores={visiveis} runtime={Environment.Version}");
        const string arquivo = "/sys/fs/cgroup/cpu.max";
        Console.WriteLine("cpu.max=" + (File.Exists(arquivo)
            ? File.ReadAllText(arquivo).Trim() : "indisponível"));

        if (esperado == null) return 0;
        if (!int.TryParse(esperado, out int n) || n < 1) return 2;
        if (visiveis == n) return 0;
        Console.Error.WriteLine($"Esperava {n}, encontrei {visiveis}");
        return 10;
    }
}
