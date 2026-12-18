using System.Reflection;

static class Identidade
{
    public static string Versao => typeof(Identidade).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;

    public static int Conferir(string esperada)
    {
        bool linux = OperatingSystem.IsLinux();
        if (!linux) return 11;
        var linha = File.ReadLines("/proc/self/status").First(x => x.StartsWith("Uid:"));
        var uid = linha.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)[2];
        Console.WriteLine($"versão={Versao} linux={linux} raiz={uid == "0"}");
        if (uid == "0") return 11;
        return Versao == esperada ? 0 : 10;
    }
}
