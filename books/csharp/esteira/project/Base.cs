global using System.Diagnostics;
global using System.Globalization;
global using System.Runtime.CompilerServices;
global using System.Threading.Channels;
global using Npgsql;
global using NpgsqlTypes;

sealed class Prova(string motivo) : Exception(motivo);
static partial class Esteira
{
    static void Exigir(bool atende, string criterio)
    {
        if (!atende) throw new Prova(criterio);
    }
    const string Pasta = "/home/app/dados";
}
