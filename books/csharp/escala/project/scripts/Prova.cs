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
        ["compose.yaml", "db/inicio.sql", ".gitignore", "Escala/Escala.csproj", "Escala/Program.cs", "m"],
        ["Escala/Escala.csproj", "Escala/Program.cs", "m", "db/tabelas.sql", "Escala/Dados.cs"],
        ["Escala/Program.cs", "m", "Escala/Saida.cs"],
        ["Escala/Program.cs", "m", "Escala/Janelas.cs"],
        ["Escala/Program.cs", "m", "Escala/Cobertura.cs"],
        ["Escala/Program.cs", "m", "Escala/Repeticao.cs"],
        ["Escala/Escala.csproj", "Escala/Program.cs", "m", "db/turnos.sql", "Escala/Turnos.cs"],
        ["Escala/Program.cs", "m", "Escala/Relatorio.cs"],
        ["Escala/Program.cs", "m", "db/versao.sql", "Escala/Edicao.cs"],
        ["Escala/Program.cs", "m", "Escala/Fila.cs"],
        ["Escala/Program.cs", "m", "Escala/Troca.cs"],
        ["Escala/Program.cs", "m", "Escala/Lote.cs"],
        ["Escala/Program.cs", "m", "db/pedidos.sql", "Escala/Pedidos.cs", "Escala/Retorno.cs"],
        ["Escala/Program.cs", "m", "Escala/Memoria.cs"],
        ["compose.yaml", "Escala/Escala.csproj", "Escala/Program.cs", "m", "Escala/Balcao.cs", "Escala/Plantao.cs", "Dockerfile", ".dockerignore"]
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
        foreach (string pastaFonte in new[] { "Escala", "db" })
        {
            bool codigo = pastaFonte == "Escala";
            foreach (string fonte in Directory.EnumerateFiles("/work/" + pastaFonte,
                codigo ? "*.cs" : "*.sql", codigo ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly))
            {
                string nome = Path.GetRelativePath("/work", fonte);
                if (codigo && nome.Split('/')[1] is "bin" or "obj") continue;
                if (!previstos.Contains(nome)) throw new Exception("Fonte sem capítulo: " + nome);
            }
        }
    }

    string pasta = Directory.CreateTempSubdirectory("escala-").FullName;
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
        Rodar("dotnet", ["build", "Escala", "-c", "Release", "-warnaserror"], 0);

    Task<string> Cli(string parametros, int codigo, params string[] sinais) =>
        Rodar("dotnet", ["Escala/bin/Release/net10.0/Escala.dll", .. parametros.Split(' ')], codigo, sinais);

    async Task Provar(int etapa)
    {
        await Rodar("bash", ["-n", "m"], 0);
        string[] acoes = ["acesso", "inscricao", "saida", "janelas", "cobertura", "repetir",
            "turno", "relatorio", "editar", "fila", "troca", "lote", "retorno", "memoria", "prova"];
        var ajuda = await Rodar(Path.Combine(pasta, "m"), ["help"], 0, "init", "up", "sql", "dotnet", "shell", "down");
        if (!ajuda.Split(" | ").Contains(acoes[etapa - 1]))
            throw new Exception("Atalho ausente no capítulo " + etapa);
        await Rodar(Path.Combine(pasta, "m"), ["invalido"], 2, "./m help");
        await Compilar();
        await Cli("invalido", 2, "Uso:");
        await Cli("acesso postgres", 10, "banco=feira papel=plantao", "super=False");
        await Cli("acesso plantao", 0, "esquema=escala versão=180007 super=False");
        if (etapa < 2) return;
        await Cli("inscricao repetir", 12, "duplicada=23505 regra=presenca_pkey", "manhã=2 tarde=2");
        await Cli("inscricao nova", 0, "manhã=3 tarde=2");
        if (etapa == 2)
        {
            var caminho = Path.Combine(pasta, "Escala", "Dados.cs");
            var intacto = File.ReadAllBytes(caminho);
            try
            {
                Trocar(caminho, "VALUES ($1, $2)", "VALUES ($1, $2) ON CONFLICT DO NOTHING");
                await Compilar();
                await Cli("inscricao repetir", 13, "manhã=2 tarde=2");
                File.WriteAllBytes(caminho, intacto);
                Trocar(caminho, "repetir ? \"Lia\"", "repetir ? \"Ana\"");
                await Compilar();
                await Cli("inscricao repetir", 13, "manhã=3 tarde=2");
            }
            finally { File.WriteAllBytes(caminho, intacto); }
            await Compilar();
            await Cli("inscricao repetir", 12, "duplicada=23505 regra=presenca_pkey");
            Console.WriteLine("Inscrição ignorada detectada e conflito recuperado");
        }
        if (etapa < 3) return;
        await Cli("saida solta", 14, "motivo rejeitado=23514", "ativas=1 recibos=0");
        await Cli("saida atomica", 0, "motivo rejeitado=23514", "ativas=2 recibos=0");
        await Cli("saida valida", 0, "ativas=1 recibos=1");
        if (etapa == 3)
        {
            var caminho = Path.Combine(pasta, "Escala", "Saida.cs");
            var intacto = File.ReadAllBytes(caminho);
            try
            {
                Trocar(caminho, "bool falhou = false;",
                    "bool falhou = false;\n" +
                    "        await Dados.Gravar(c, \"ALTER TABLE presenca ADD CONSTRAINT teste CHECK (ativa) NOT VALID\");");
                await Compilar();
                await Cli("saida atomica", 15, "Restrição inesperada=presenca.teste");
                File.WriteAllBytes(caminho, intacto);
                Trocar(caminho, "SET ativa = false", "SET ativa = ativa");
                await Compilar();
                await Cli("saida valida", 15, "Baixa sem a transição esperada", "ativas=2 recibos=0");
            }
            finally { File.WriteAllBytes(caminho, intacto); }
            await Compilar();
            await Cli("saida atomica", 0, "motivo rejeitado=23514", "ativas=2 recibos=0");
            await Cli("saida valida", 0, "ativas=1 recibos=1");
            Console.WriteLine("Restrição alheia detectada e falha do recibo recuperada");
        }
        if (etapa < 4) return;
        await Cli("janelas prever", 16, "A=1 B_antes=2 B_depois=1 recibos=1");
        await Cli("janelas confirmar", 0, "A=1 B_antes=2 B_depois=1 recibos=1");
        await Cli("janelas desfazer", 0, "A=1 B_antes=2 B_depois=2 recibos=0");
        if (etapa == 4)
        {
            var caminho = Path.Combine(pasta, "Escala", "Janelas.cs");
            var intacto = File.ReadAllBytes(caminho);
            try
            {
                Trocar(caminho, "else await tx.CommitAsync();", "else await tx.RollbackAsync();");
                await Compilar();
                await Cli("janelas prever", 17, "A=1 B_antes=2 B_depois=2 recibos=0");
            }
            finally { File.WriteAllBytes(caminho, intacto); }
            await Compilar();
            await Cli("janelas prever", 16, "A=1 B_antes=2 B_depois=1 recibos=1");
            Console.WriteLine("Reversão indevida detectada e confirmação recuperada");
        }
        if (etapa < 5) return;
        await Cli("cobertura juntas", 18, "Lia viu=2 Rui viu=2", "cobertura=0 recibos=2");
        await Cli("cobertura fila", 0, "Lia viu=2 Rui viu=1", "cobertura=1 recibos=1");

        if (etapa == 5)
        {
            var caminho = Path.Combine(pasta, "Escala", "Saida.cs");
            var intacto = File.ReadAllBytes(caminho);
            try
            {
                Trocar(caminho, "turno, pessoa, motivo);", "turno, \"Rui\", motivo);");
                await Compilar();
                await Cli("cobertura fila", 19, "cobertura=1 recibos=1", "pares incorretos=2");
            }
            finally { File.WriteAllBytes(caminho, intacto); }
            await Compilar();
            await Cli("cobertura fila", 0, "cobertura=1 recibos=1");
        }
        if (etapa < 6) return;
        await Cli("repetir gravacao", 18, "tentativa=1 conflito=40001",
            "tentativa=2 base=2 autorizada=True", "cobertura=0 recibos=2");
        await Cli("repetir decisao", 0, "tentativa=1 conflito=40001",
            "tentativa=2 base=1 autorizada=False", "cobertura=1 recibos=1");

        if (etapa < 7) return;
        await Cli("turno ausente", 21, "recusa=23503 regra=turno_ausente", "noite=0");
        await Cli("turno fechado", 22, "recusa=23514 regra=turno_aberto", "noite=0");
        await Cli("turno aberto", 0, "noite=1");
        if (etapa == 7)
        {
            var caminho = Path.Combine(pasta, "db", "turnos.sql");
            var intacto = File.ReadAllBytes(caminho);
            try
            {
                Trocar(caminho, "ERRCODE = '23503'", "ERRCODE = '23514'");
                await Compilar();
                await Cli("turno ausente", 23, "recusa=23514 regra=turno_ausente", "noite=0");
            }
            finally { File.WriteAllBytes(caminho, intacto); }
            await Compilar();
            await Cli("turno ausente", 21, "recusa=23503 regra=turno_ausente", "noite=0");
            Console.WriteLine("SQLSTATE trocado detectado e turno recuperado");
        }
        if (etapa < 8) return;
        await Cli("relatorio movel", 24, "cabeçalho=2 lista=[Rui] agora=[Rui]");
        await Cli("relatorio fixo", 0, "cabeçalho=2 lista=[Lia, Rui] agora=[Rui]");
        if (etapa < 9) return;
        await Cli("editar cega", 26, "A=1 B=1 fim=16 mudou=True");
        await Cli("editar versao", 0, "A=1 B=0 fim=17 mudou=True");
        if (etapa < 10) return;
        await Cli("fila errada", 28, "bloqueada=False B=viu-2 releitura=1");
        await Cli("fila turno", 0, "bloqueada=True B=55P03 releitura=1",
            "criação=23503 regra=turno_ausente",
            "esperou=True fechou=True inscritas=0", "esperou=True fechou=False inscritas=1");
        if (etapa < 11) return;
        await Cli("troca inversa", 30, "impasses=1 confirmadas=1", "norte=[Ivo, Rui] sul=[Bia, Lia]");
        await Cli("troca ordenada", 0, "impasses=0 confirmadas=2", "norte=[Ivo, Rui] sul=[Bia, Lia]");
        if (etapa < 12) return;
        await Cli("lote ignorar", 32, "duplicada=23505", "continuação=25P02 lista=[Lia, Rui]");
        await Cli("lote ponto", 0, "duplicada=23505", "continuação=parcial lista=[Ana, Lia, Rui, Zeca]");
        if (etapa < 13) return;
        await Cli("retorno nova", 34, "cliente=sem-resposta", "resposta=inativa repetida=False pedidos=2",
            "cobertura=1 recibos=1");
        await Cli("retorno troca", 35, "resposta=chave-incompativel repetida=False pedidos=1",
            "cobertura=1 recibos=1");
        await Cli("retorno mesma", 0, "última=23514 ativas=[Lia, Rui] recibos=0 pedidos=0",
            "resposta=liberada repetida=True pedidos=1",
            "cobertura=1 recibos=1");
        if (etapa == 13)
        {
            var caminho = Path.Combine(pasta, "Escala", "Pedidos.cs");
            var intacto = File.ReadAllBytes(caminho);
            try
            {
                Trocar(caminho, "turno, chave, pessoa, resultado);",
                    "turno, chave == \"\" ? \"preenchida\" : chave, pessoa, chave == \"\" ? \"invalido\" : resultado);");
                await Compilar();
                await Cli("retorno mesma", 36, "Restrição inesperada=pedido.pedido_resultado_check");
            }
            finally { File.WriteAllBytes(caminho, intacto); }
            await Compilar();
            await Cli("retorno mesma", 0, "última=23514 ativas=[Lia, Rui] recibos=0 pedidos=0",
                "resposta=liberada repetida=True pedidos=1");
            Console.WriteLine("Restrição de resultado detectada e teste da chave recuperado");
        }
        if (etapa < 14) return;
        await Cli("memoria marcar", 0, "reiniciou=False fsync=on synchronous_commit=on tipo=p", "cobertura=1 recibos=1");
        await Cli("memoria conferir", 37, "reiniciou=False", "cobertura=1 recibos=1");
        if (etapa == 14)
        {
            var caminho = Path.Combine(pasta, "Escala", "Memoria.cs");
            var intacto = File.ReadAllBytes(caminho);
            try
            {
                Trocar(caminho, "await tx.RollbackAsync();",
                    "await tx.RollbackAsync();\n" +
                    "            await Dados.Gravar(c, \"INSERT INTO pedido VALUES ('memoria','extra','Lia','inativa')\");");
                await Compilar();
                await Cli("memoria marcar", 38, "reiniciou=False");

                File.WriteAllBytes(caminho, intacto);
                Trocar(caminho, "await tx.RollbackAsync();",
                    "await tx.RollbackAsync();\n" +
                    "            await Dados.Gravar(c, \"DELETE FROM recibo WHERE turno='memoria'; " +
                    "UPDATE presenca SET pessoa='Bia' WHERE turno='memoria' AND pessoa='Lia'; " +
                    "INSERT INTO recibo VALUES ('memoria','Bia','fim');\");");
                await Compilar();
                await Cli("memoria marcar", 38, "reiniciou=False");
            }
            finally { File.WriteAllBytes(caminho, intacto); }
            await Compilar();
            await Cli("memoria marcar", 0, "reiniciou=False", "cobertura=1 recibos=1");
            Console.WriteLine("Pedido extra e titular trocado detectados, recuperação conferida");
        }
        if (etapa < 15) return;
        {
            var caminho = Path.Combine(pasta, "Escala", "Pedidos.cs");
            var intacto = File.ReadAllBytes(caminho);
            try
            {
                Trocar(caminho, "turno, chave, pessoa, resultado);",
                    "turno, chave, pessoa, resultado == \"inativa\" ? \"liberada\" : resultado);");
                await Compilar();
                await Cli("prova local", 45, "decisões de Eva");

                File.WriteAllBytes(caminho, intacto);
                Trocar(caminho, "if (anterior is not null)\n        {",
                    "if (anterior is not null)\n        {\n" +
                    "            if (anterior.Value.Pessoa != pessoa) await Dados.Gravar(c, " +
                    "\"UPDATE pedido SET chave='outra' WHERE turno=$1 AND chave=$2\", turno, chave);");
                await Compilar();
                await Cli("prova local", 44, "decisão divergente após a troca recusada");
            }
            finally { File.WriteAllBytes(caminho, intacto); }
            Console.WriteLine("Recusa gravada como liberação e chave trocada detectadas");
        }
        {
            var caminho = Path.Combine(pasta, "Escala", "Saida.cs");
            var intacto = File.ReadAllBytes(caminho);
            try
            {
                Trocar(caminho, "turno, pessoa, motivo);",
                    "turno, pessoa == \"Eva\" ? \"Rui\" : pessoa, motivo);");
                await Compilar();
                await Cli("prova local", 45, "decisões de Eva");
            }
            finally { File.WriteAllBytes(caminho, intacto); }
            await Compilar();
            Console.WriteLine("Recibo de Eva trocado por Rui detectado");
        }
        await Cli("prova local", 0, "U+0000=400,400 Eva=404,404 nova=200 inativa=409", "balcões=A,B inválida=400 espera=503",
            "fila=2 HTTP=200,409 repetições=2 troca=409", "pedidos=2 ficou=", "cobertura=1 recibos=1");
    }
}
