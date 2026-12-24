using System.Security.Cryptography;

static partial class Condominio
{
    static string Pasta(string empresa)
    {
        if (!Bases.ContainsKey(empresa)) throw new ArgumentException("oficina");
        return Path.Combine("/home/app/dados", empresa);
    }

    static byte[] Recibo(Ficha f) => Encoding.UTF8.GetBytes($"{f.Empresa}|{f.Numero}|{f.Servico}");

    static string Impressao(byte[] dados) => Convert.ToHexString(SHA256.HashData(dados));

    static async Task<string> Guardar(Ficha f, bool falha = false)
    {
        var pasta = Pasta(falha ? "ipe" : f.Empresa);
        Directory.CreateDirectory(pasta);
        var arquivo = Path.Combine(pasta, "recibo.txt");
        await File.WriteAllBytesAsync(arquivo, Recibo(f));
        return arquivo;
    }

    public static async Task Aula09(bool erro, string[] args)
    {
        var a = await Guardar(Iniciais[0], erro);
        var b = await Guardar(Iniciais[1], erro);
        string ia = Impressao(await File.ReadAllBytesAsync(a));
        string ib = Impressao(await File.ReadAllBytesAsync(b));
        Console.WriteLine($"dois caminhos={a != b} conteúdos distintos={ia != ib}");
        if (erro && (a != b || ia != ib || ib != Impressao(Recibo(Iniciais[1]))))
            throw new Exception("controle do caminho");
        Exigir(a != b && ia == Impressao(Recibo(Iniciais[0])) &&
               ib == Impressao(Recibo(Iniciais[1])), "anexo trocado");
    }
}
