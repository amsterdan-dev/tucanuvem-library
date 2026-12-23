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
        ["compose.yaml", ".gitignore", "Radar/Radar.csproj", "Radar/Ambiente.cs", "Radar/Program.cs", "m"],
        ["Radar/Program.cs", "m", "Radar/Relogio.cs", "Radar/Pacotes.cs"],
        ["Radar/Program.cs", "m", "Radar/Cotacao.cs", "Radar/Diario.cs", "Radar/Feira.cs"],
        ["Radar/Program.cs", "m", "Radar/Pausa.cs"],
        ["Radar/Program.cs", "m", "Radar/Feira.cs", "Radar/Encontro.cs"],
        ["Radar/Program.cs", "m", "Radar/Divisao.cs"],
        ["Radar/Program.cs", "m", "Radar/Bancada.cs", "Radar/Falhas.cs"],
        ["Radar/Program.cs", "m", "Radar/Desistencia.cs"],
        ["Radar/Program.cs", "m", "Radar/Portaria.cs"],
        ["Radar/Program.cs", "m", "Radar/Reserva.cs"],
        ["Radar/Program.cs", "m", "Radar/Caixas.cs"],
        ["Radar/Program.cs", "m", "Radar/Trabalhadores.cs"],
        ["Radar/Program.cs", "m", "Radar/Fila.cs"],
        ["Radar/Program.cs", "m", "Radar/Cotacao.cs", "Radar/Painel.cs"],
        ["Radar/Program.cs", "m", "Radar/Plantao.cs"]
    ];
    var marcacao = new Regex(
        """^\*\*(Arquivo|Em) `([^`\n]+)`(, substitua)?\*\*\n\n```\w+\n(.*?)\n```$(?:\n\n\*\*Por\*\*\n\n```\w+\n(.*?)\n```$)?""",
        RegexOptions.Multiline | RegexOptions.Singleline, TimeSpan.FromSeconds(3));
    string[] aulas = Directory.GetFiles("/pt-br", "?? - *.md").Order().ToArray();
    if (aulas.Length != mudancas.Length) throw new Exception("Número de capítulos inesperado");
    string[] numeros = Enumerable.Range(1, aulas.Length).Select(x => x.ToString("D2")).ToArray();
    if (args.Length > 1 || (args.Length == 1 && !numeros.Contains(args[0])))
        throw new ArgumentException("Informe uma etapa de " + numeros.First() + " a " + numeros.Last());

    if (args.Length == 0)
    {
        var previstos = mudancas.SelectMany(grupo => grupo).ToHashSet();
        foreach (var fonte in Directory.EnumerateFiles("/work/Radar", "*.cs", SearchOption.AllDirectories))
        {
            var nome = Path.GetRelativePath("/work", fonte);
            if (nome.Split('/')[1] is "bin" or "obj") continue;
            if (!previstos.Contains(nome)) throw new Exception("Fonte sem capítulo: " + nome);
        }
    }

    string pasta = Directory.CreateTempSubdirectory("radar-").FullName;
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
                File.WriteAllText(arquivo, trecho + "\n");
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
        if (!processo.WaitForExit(90000))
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
        Rodar("dotnet", ["build", "Radar", "-c", "Release", "-warnaserror"], 0);

    Task<string> Cli(string parametros, int codigo, params string[] sinais) =>
        Rodar("dotnet", ["Radar/bin/Release/net10.0/Radar.dll", .. parametros.Split(' ')], codigo, sinais);

    async Task Desvio(string arquivo, string antes, string depois, string comando, int codigo,
        string falha, string sucesso)
    {
        string caminho = Path.Combine(pasta, "Radar", arquivo);
        var original = File.ReadAllBytes(caminho);
        try
        {
            Trocar(caminho, antes, depois);
            await Compilar();
            await Cli(comando, codigo, falha);
        }
        finally { File.WriteAllBytes(caminho, original); }
        await Compilar();
        await Cli(comando, 0, sucesso);
        Console.WriteLine($"  {arquivo}: desvio {codigo} confirmado e revertido");
    }

    async Task Provar(int etapa)
    {
        await Rodar("bash", ["-n", "m"], 0);
        await Rodar(Path.Combine(pasta, "m"), ["help"], 0, "dotnet", "shell", "ambiente");
        await Rodar(Path.Combine(pasta, "m"), ["invalido"], 2, "Comando desconhecido");
        await Compilar();
        int visiveis = Environment.ProcessorCount;
        await Cli($"ambiente {visiveis}", 0, $"processadores={visiveis} ", "cpu.max=");
        if (etapa == 1)
        {
            await Cli($"ambiente {visiveis + 1}", 10, $"Esperava {visiveis + 1}, encontrei {visiveis}");
            await Cli("ambiente 0", 2);
            await Cli($"ambiente {visiveis}", 0, $"processadores={visiveis} ");
            Console.WriteLine("  previsão incorreta reconhecida e corrigida");
        }
        const string pequeno = "Testados = 8, Cabem = 7, Soma = 37800";
        const string grande = "Testados = 110592000, Cabem = 6312574, Soma = 35031924984";
        if (etapa >= 2)
            await Cli("pacotes 2", 0, pequeno, "pausa parede=", "calculo parede=", "cpu=");
        if (etapa == 2)
        {
            await Cli("pacotes 0", 2);
            await Desvio("Pacotes.cs", "preco <= 5900", "preco < 5900", "pacotes 2",
                11, "Testados = 8, Cabem = 4, Soma = 20100", pequeno);
            await Cli("pacotes 480", 0, grande);
        }

        const string sul = "escolha=Sul entregue=4000";
        if (etapa >= 3)
        {
            string fila = await Cli("fila", 0, "visitas=3 pico=1 ativos=0", sul,
                "recebi Norte total=4300", "recebi Sul total=4000", "recebi Leste total=4100");
            if (!fila.Contains("recebi Norte total=4300\npedi Sul") ||
                !fila.Contains("recebi Sul total=4000\npedi Leste"))
                throw new Exception("Ordem inesperada na versão sequencial");
        }
        if (etapa == 3)
            await Desvio("Cotacao.cs", "OrderBy(o => o.Total)", "OrderBy(o => o.Livro)",
                "fila", 14, "escolha=Norte entregue=4300", sul);

        const string pronta = "chamei > entrei > retomei > voltei > usei";
        const string pendente = "chamei > entrei > voltei > vou liberar > retomei > usei";
        if (etapa >= 4)
        {
            await Cli("pausa pronta", 0, pronta, "pronta ao voltar=True total=3900");
            await Cli("pausa pendente", 0, pendente, "pronta ao voltar=False total=3900");
        }
        if (etapa == 4)
            await Desvio("Pausa.cs", "int recebido = await preco;", "int recebido = await Task.FromResult(4000);",
                "pausa pendente", 16, "pronta ao voltar=True total=3900", pendente);
        if (etapa == 5)
        {
            string erro = await Cli("encontro fila", 17, "Encontro incompleto: 1/3 (409)", "entrou Norte");
            if (erro.Contains("pedi Sul")) throw new Exception("Controle avançou antes da liberação");
            Console.WriteLine("  controle em fila interrompido no primeiro pedido");
        }
        if (etapa >= 5)
        {
            await Cli("encontro juntas", 0, "visitas=3 pico=3 ativos=0", "ativos=3", sul);
            Console.WriteLine("  três visitas em andamento e mesmo vencedor");
        }
        if (etapa == 6)
        {
            await Desvio("Divisao.cs", "Parallel.For(0, n, opcoes,", "Parallel.For(0, n - 1, opcoes,",
                "paralelo 2 2", 18, "Testados = 4, Cabem = 4, Soma = 20800", pequeno);
            await Cli("paralelo 480 0", 2);
            foreach (int grau in new[] { 1, 2 })
            {
                string saida = await Cli($"paralelo 480 {grau}", 0, $"n=480 grau={grau}",
                    "direto parede=", "fatias parede=");
                if (saida.Split('\n').Count(l => l.StartsWith("iguais ") && l.Contains(grande)) != 6)
                    throw new Exception("Faltam comparações no grau " + grau);
                Console.WriteLine($"  grau {grau}: seis comparações do lote completo");
            }
        }
        if (etapa is 7 or 15)
        {
            await Cli("falhas primeira", 20, "parcial Sul=4000", "agregadas=2 registradas=1 Norte=502");
            await Cli("falhas todas", 0, "parcial Sul=4000", "agregadas=2 registradas=2 Norte=502 Leste=503",
                "Compra suspensa.");
            if (etapa == 7)
                await Desvio("Falhas.cs", "3800, 200)),", "3800, 201)),",
                    "falhas todas", 20, "parcial Sul=4001", "parcial Sul=4000");
        }
        if (etapa is 8 or 15)
        {
            static bool Confere(string texto, params string[] linhas)
            {
                var observadas = texto.Split('\n', StringSplitOptions.RemoveEmptyEntries)
                    .Where(l => l.StartsWith("usuario=") || l.StartsWith("origem ativa=") ||
                        l.StartsWith("limpeza ativos=") ||
                        l is "desistência" or "prazo" or "causa indeterminada");
                return observadas.SequenceEqual(linhas);
            }
            foreach (var modo in new[] { "local", "usuario", "prazo" })
            {
                var texto = await Cli("cancelar " + modo, modo == "local" ? 21 : 0);
                string[] ordem = [
                    modo == "prazo" ? "usuario=False prazo=True" : "usuario=True prazo=False",
                    modo == "prazo" ? "prazo" : "desistência",
                    modo == "local" ? "origem ativa=1 canceladas=0" : "origem ativa=0 canceladas=1",
                    "limpeza ativos=0"
                ];
                if (!Confere(texto, ordem))
                    throw new Exception($"Cancelamento fora de ordem em {modo}\n{texto}");
                (ordem[2], ordem[3]) = (ordem[3], ordem[2]);
                if (Confere(texto, ordem))
                    throw new Exception("O teste aceitou medir depois de limpar.");
            }
        }
        if (etapa is 9 or 15)
        {
            const string cancelada = "na fila cancelada=True livres=0";
            await Cli("limite reter", 23, cancelada, "executadas da fila=1 livres=1");
            await Cli("limite liberar", 0, cancelada, "executadas da fila=1 livres=2");
        }
        if (etapa is 10 or 15)
        {
            await Cli("vaga ler", 25, "leituras=2 vendas=2 livres=0");
            await Cli("vaga trocar", 0, "leituras=2 vendas=1 livres=0",
                "recibos=1 saldo=0 titular correto=True");
            if (etapa == 10)
                await Desvio("Reserva.cs", "if (saldo == 0) return null;",
                    "if (saldo == 0) { titular = nome; return null; }",
                    "vaga trocar", 25, "recibos=1 saldo=0 titular correto=False",
                    "recibos=1 saldo=0 titular correto=True");
        }
        if (etapa is 11 or 15)
        {
            await Cli("caixas ciclo", 26, "esperas=2 feitos=0 livres=2");
            await Cli("caixas ordem", 0, "esperas=0 feitos=2 livres=2");
        }
        if (etapa is 12 or 15)
        {
            const string fim = "após abertura recibo=True";
            await Cli("pool bloquear", 28, "recibo=False livres=0", fim);
            await Cli("pool aguardar", 0, "recibo=True livres=", fim);
        }
        if (etapa is 13 or 15)
        {
            await Cli("canal perder", 30, "imediato=False espera=False", "drenados=1,2 fim=True");
            await Cli("canal esperar", 0, "imediato=False espera=True", "drenados=1,2,3 fim=True");
        }
        if (etapa is 14 or 15)
        {
            await Cli("painel exceder", 32, sul, "primeiro=200 segundo=200 depois=200", "rede=2 cálculo=2",
                "cálculos executados=3");
            await Cli("painel limitar", 0, sul, "primeiro=200 segundo=503 depois=200", "rede=2 cálculo=1",
                "em voo=2 avisos=2 iniciadas=2", "consultas concluídas=9", "cálculos executados=2",
                "Frete zero aceito, ausência e estouro recusados");
            if (etapa == 14)
            {
                string caminho = Path.Combine(pasta, "Radar", "Painel.cs");
                var original = File.ReadAllBytes(caminho);
                try
                {
                    Trocar(caminho, "if (!await VitrinePausada.Medir()) return 33;",
                        "for (int i = 0; i < 32; i++) if (!await VitrinePausada.Medir()) return 33;");
                    await Compilar();
                    string serie = await Cli("painel limitar", 0);
                    if (serie.Split('\n').Count(l => l == "em voo=2 avisos=2 iniciadas=2") != 32)
                        throw new Exception("Faltam ciclos de cancelamento do painel");
                    Console.WriteLine("  32 ciclos da fila cancelada conferidos");
                }
                finally { File.WriteAllBytes(caminho, original); }
                await Desvio("Painel.cs", "return Results.StatusCode(503);",
                    "{ Calcular(); return Results.StatusCode(503); }",
                    "painel limitar", 33, "cálculos executados=3", "cálculos executados=2");
                await Desvio("Painel.cs", "Portaria rede = new(2)", "Portaria rede = new(3)",
                    "painel limitar", 33, "em voo=3 avisos=3", "em voo=2 avisos=2");
                await Desvio("Painel.cs", "Cotacao.Ler(origem, loja, ct)", "Cotacao.Ler(origem, loja)",
                    "painel limitar", 33, "em voo=2 avisos=0", "em voo=2 avisos=2");
            }
        }
        if (etapa == 15)
        {
            await Cli("plantao solto", 34, "B1=503 vagas durante a pausa=0",
                "A1=200 A2=200 aceitos=2 volta=200 livres=2", "rede=2 cálculo=1",
                "A1=503 vagas durante a pausa=0", "B1=200 B2=200 aceitos=2 volta=200 livres=2");
            await Cli("plantao justo", 0, "B1=200 vagas durante a pausa=1",
                "A1=200 A2=429 aceitos=2 volta=200 livres=2", "rede=2 cálculo=1",
                "A1=200 vagas durante a pausa=1", "B1=200 B2=429 aceitos=2 volta=200 livres=2");
            await Desvio("Plantao.cs", "escolaB = new SemaphoreSlim(teto, teto)",
                "escolaB = new SemaphoreSlim(2, 2)", "plantao justo", 35, "B2=200", "B2=429");
            await Cli("plantao invalido", 2);
            Console.WriteLine("  regressão 07–15 e recuperação das duas escolas conferidas");
        }
    }
}
