using Aplicacao.Solicitacoes;
using Importacao;
using Infra;

namespace Lote;

public static class Entrada
{
    public static int Main(string[] args) =>
        Rodar(args, () => new Registro(
            new Banco(Environment.GetEnvironmentVariable("ArquivoReembolsos")).Preparar()), Console.Out);

    public static int Rodar(string[] args, Func<IRegistro> criar, TextWriter saida)
    {
        if (args.Length != 2 || args[0] is not ("lia" or "rui") || string.IsNullOrEmpty(args[1]))
        {
            saida.WriteLine("Informe lia ou rui e um arquivo.");
            return 2;
        }

        try
        {
            using var arquivo = File.OpenText(args[1]);
            var importar = new Importar(new Solicitar(criar()));
            var falhou = false;
            foreach (var linha in importar.Executar(arquivo, args[0]))
            {
                var nome = linha.Resultado?.ToString() ?? "Invalida";
                saida.WriteLine($"{linha.Numero} {linha.Codigo?.ToString() ?? "-"} {nome}");
                falhou |= linha.Resultado != Situacao.Registrado;
            }
            return falhou ? 3 : 0;
        }
        catch (Exception erro) when (erro is Microsoft.Data.Sqlite.SqliteException or PagamentoAusenteException or CarimboAusenteException)
        {
            saida.WriteLine("Falha de armazenamento. Confira as linhas já processadas.");
            return 5;
        }
        catch (Exception erro) when (erro is IOException or UnauthorizedAccessException)
        {
            saida.WriteLine("Falha de acesso ao arquivo.");
            return 4;
        }
    }
}
