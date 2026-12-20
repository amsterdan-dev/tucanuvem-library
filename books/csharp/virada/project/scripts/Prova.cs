using System.Diagnostics;
using System.Text.RegularExpressions;

try
{
    await Conferir(args);
}
catch (Exception erro)
{
    Console.Error.WriteLine("Falha na verificação: " + erro.Message);
    Environment.ExitCode = 1;
}

static async Task Conferir(string[] args)
{
    string[][] mudancas =
    [
        ["compose.yaml", ".gitignore", "Virada/Virada.csproj", "Virada/Identidade.cs", "Virada/Program.cs", "m"],
        ["compose.yaml", "Virada/Program.cs", "m", "Virada/Sonda.cs"],
        ["compose.yaml", "Virada/Virada.csproj", "Virada/Program.cs", "m", "db/inicio.sql", "Virada/Agenda.cs", "Virada/Ensaio.cs"],
        ["Virada/Virada.csproj", "m", "Virada/packages.lock.json"],
        ["m", "Dockerfile", ".dockerignore"],
        ["m", "compose.prova.yaml", "ci"],
        ["m", "Virada/Agenda.cs", "Virada/Program.cs", "Virada/Origem.cs", "compose.palco.yaml", "infra/nginx.conf"],
        ["m", "compose.palco.yaml", "infra/nginx.conf", "infra/emitir.sh"],
        ["m", "compose.palco.yaml", "registrar"],
        ["m", "ambiente"],
        ["Virada/Program.cs", "m", "Virada/Agenda.cs", "compose.palco.yaml", "db/expandir.sql", "Virada/Ponte.cs"],
        ["m", "compose.palco.yaml", "infra/nginx.conf", "infra/rota.sh", "trocar"],
        ["Virada/Program.cs", "m", "Virada/Agenda.cs", "compose.palco.yaml", "infra/nginx.conf", "infra/rota.sh", "Virada/Amostra.cs"],
        ["Virada/Program.cs", "m", "Virada/Agenda.cs", "compose.palco.yaml", "Virada/Pausa.cs", "drenar"],
        ["Virada/Program.cs", "m", "compose.palco.yaml", "Virada/Amostra.cs", "Virada/Plantao.cs", "virar"]
    ];
    var marcacao = new Regex(
        """^\*\*(Arquivo|Em) `([^`\n]+)`(, substitua)?\*\*\n\n```\w+\n(.*?)\n```$(?:\n\n\*\*Por\*\*\n\n```\w+\n(.*?)\n```$)?""",
        RegexOptions.Multiline | RegexOptions.Singleline, TimeSpan.FromSeconds(3));
    string[] aulas = Directory.GetFiles("/pt-br", "?? - *.md").Order().ToArray();
    if (aulas.Length != mudancas.Length) throw new Exception("Número de capítulos inesperado");
    string[] numeros = Enumerable.Range(1, aulas.Length).Select(x => x.ToString("D2")).ToArray();
    if (args.Length > 1 || (args.Length == 1 && !numeros.Contains(args[0])))
        throw new ArgumentException("Informe uma etapa de " + numeros.First() + " a " + numeros.Last());

    string pasta = Directory.CreateTempSubdirectory("virada-").FullName;
    var gerados = new HashSet<string>();
    for (int i = 0; i < aulas.Length; i++)
    {
        string numero = numeros[i];
        Console.WriteLine($"Capítulo {numero}");
        if (!Path.GetFileName(aulas[i]).StartsWith(numero + " - ", StringComparison.Ordinal))
            throw new Exception("Etapas fora de sequência");
        Montar(aulas[i], mudancas[i]);
        if (args.Length == 0)
        {
            await Provar(i + 1);
            continue;
        }
        if (numero != args[0]) continue;
        string destino = "/work/etapas/" + numero;
        if (Path.Exists(destino)) throw new Exception("Destino já existe: " + destino);
        foreach (string arquivo in gerados)
        {
            string saida = Path.Combine(destino, arquivo);
            Directory.CreateDirectory(Path.GetDirectoryName(saida)!);
            File.Copy(Path.Combine(pasta, arquivo), saida);
        }
        Console.WriteLine($"Recuperado {numero} com {gerados.Count} arquivos");
        return;
    }

    foreach (string arquivo in gerados)
    {
        var gerado = File.ReadAllBytes(Path.Combine(pasta, arquivo));
        var referencia = File.ReadAllBytes(Path.Combine("/work", arquivo));
        if (!gerado.SequenceEqual(referencia)) throw new Exception("Divergência em " + arquivo);
    }
    Console.WriteLine($"{gerados.Count} arquivos idênticos à referência");

    void Montar(string aula, string[] nomes)
    {
        var faltam = nomes.ToHashSet();
        foreach (Match m in marcacao.Matches(File.ReadAllText(aula)))
        {
            string nome = m.Groups[2].Value;
            if (!faltam.Remove(nome)) throw new Exception("Arquivo repetido ou imprevisto: " + nome);
            string arquivo = Path.Combine(pasta, nome);
            string trecho = m.Groups[4].Value;
            if (m.Groups[1].Value == "Arquivo" && !m.Groups[3].Success && !m.Groups[5].Success
                && gerados.Add(nome))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(arquivo)!);
                File.WriteAllText(arquivo, nome == "Virada/packages.lock.json" ? trecho : trecho + "\n");
            }
            else if (m.Groups[1].Value == "Em" && m.Groups[3].Success && m.Groups[5].Success
                     && gerados.Contains(nome))
                Trocar(arquivo, trecho, m.Groups[5].Value);
            else throw new Exception("Marcação inválida: " + nome);
        }
        if (faltam.Count > 0) throw new Exception("Faltam blocos: " + string.Join(", ", faltam));
        if (OperatingSystem.IsLinux())
        {
            string m = Path.Combine(pasta, "m");
            File.SetUnixFileMode(m, File.GetUnixFileMode(m) | UnixFileMode.UserExecute);
        }
    }

    static void Trocar(string arquivo, string antes, string depois)
    {
        string texto = File.ReadAllText(arquivo);
        int posicao = texto.IndexOf(antes, StringComparison.Ordinal);
        if (posicao < 0 || posicao != texto.LastIndexOf(antes, StringComparison.Ordinal))
            throw new Exception("Trecho ausente ou ambíguo: " + arquivo);
        File.WriteAllText(arquivo, texto.Replace(antes, depois, StringComparison.Ordinal));
    }

    async Task<string> Rodar(string nome, string[] argumentos, int codigo, params string[] sinais)
    {
        var info = new ProcessStartInfo(nome)
        {
            WorkingDirectory = pasta, RedirectStandardOutput = true, RedirectStandardError = true
        };
        foreach (string argumento in argumentos) info.ArgumentList.Add(argumento);
        using var processo = Process.Start(info)!;
        var saida = processo.StandardOutput.ReadToEndAsync();
        var erro = processo.StandardError.ReadToEndAsync();
        if (!processo.WaitForExit(160000))
        {
            processo.Kill(true);
            throw new TimeoutException(nome);
        }
        string texto = await saida + await erro;
        if (processo.ExitCode != codigo || sinais.Any(s => !texto.Contains(s, StringComparison.Ordinal)))
            throw new Exception($"{nome} {string.Join(' ', argumentos)} retornou {processo.ExitCode}, " +
                $"esperado {codigo} com {string.Join(", ", sinais)}\n{texto}");
        return texto;
    }

    Task<string> Compilar() =>
        Rodar("dotnet", ["build", "Virada", "-c", "Release", "-warnaserror"], 0);

    Task<string> Cli(string parametros, int codigo, params string[] sinais) =>
        Rodar("dotnet", ["Virada/bin/Release/net10.0/Virada.dll", .. parametros.Split(' ')], codigo, sinais);

    async Task Provar(int etapa)
    {
        await Rodar("bash", ["-n", "m"], 0);
        string[] acoes = ["versao", "conferir", "provar", "restaurar", "imagem", "ci",
            "palco", "https", "registrar", "ambiente", "fiscal", "trocar", "medir", "drenar", "virar"];
        var ajuda = await Rodar(Path.Combine(pasta, "m"), ["help"], 0, "dotnet", "shell", "down");
        if (!acoes.Take(etapa).All(a => ajuda.Split(" | ").Contains(a)))
            throw new Exception("Atalho ausente no capítulo " + etapa);
        await Rodar(Path.Combine(pasta, "m"), ["invalido"], 2, "./m help");
        if (etapa >= 4)
        {
            await Rodar("dotnet", ["restore", "Virada", "--locked-mode", "-p:Driver=10.0.3"], 1, "NU1004");
            await Rodar("dotnet", ["restore", "Virada", "--locked-mode", "-p:NuGetAudit=true",
                "-p:NuGetAuditMode=all", "-warnaserror"], 0);
        }
        await Compilar();
        await Cli("invalido", 2, "Uso:");
        await Cli("versao rc1", 10, "versão=dev linux=True raiz=False");
        await Cli("versao dev", 0, "versão=dev linux=True raiz=False");
        if (etapa >= 2)
            await Cli("conferir http://127.0.0.1:1 dev", 12, "Falha em /versao");
        if (etapa >= 3)
        {
            string prova = await Cli("provar", 0, "pronta=200", "esperada=dev recebida=dev",
                "repetir=200 alterar=409 inválido=400", "nome=409 instante=200 outro=409 segundo=400");
            if (!Regex.IsMatch(prova, "Bia=201 Caio=409|Bia=409 Caio=201"))
                throw new Exception("Dupla inválida");
            Console.WriteLine(prova.TrimEnd());
        }
        if (etapa == 7)
        {
            var arquivo = Path.Combine(pasta, "Virada", "Origem.cs");
            var original = File.ReadAllBytes(arquivo);
            try
            {
                Trocar(arquivo, "opcoes.KnownIPNetworks.Clear();", "");
                await Compilar();
                await Cli("provar", 28, "direta=https 192.0.2.8 autorizada=https 192.0.2.8");
            }
            finally { File.WriteAllBytes(arquivo, original); }
            await Compilar();
            await Cli("provar", 0, "direta=http 127.0.0.1 autorizada=https 192.0.2.8");
        }
        if (etapa >= 5) await Rodar(Path.Combine(pasta, "m"), ["imagem", "rc 1"], 2);
        if (etapa >= 6)
        {
            await Rodar("bash", ["-n", "ci"], 0);
            await Rodar("bash", ["ci", "invalido"], 2);
        }
        foreach (var script in new[] { "registrar", "ambiente", "trocar", "drenar", "virar" })
            if (gerados.Contains(script)) await Rodar("bash", ["-n", script], 0);
        foreach (var script in new[] { "infra/emitir.sh", "infra/rota.sh" })
            if (gerados.Contains(script)) await Rodar("sh", ["-n", script], 0);
        if (etapa >= 13) await Cli("amostra 2", 22);
        if (etapa == 15)
        {
            await Cli("criterio 10 0 0", 0);
            await Cli("criterio 10 0 1", 23);
            await Cli("criterio 10 1 2", 22);
            await Cli("criterio 9 0 0", 22);
            await Cli("criterio 10 0 11", 22);
        }
    }
}
