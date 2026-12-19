#!/usr/bin/env bash
set -euo pipefail
# Executar a partir do pacote extraído. O programa de teste substitui só o ponto de entrada.
bancada=$(mktemp -d)
DESTINO="$bancada" bash montar 16 preparar
cd "$bancada"
cat >Program.cs <<'CS'
await Esteira.Oficinas();
static partial class Esteira
{
    public static async Task Oficinas()
    {
        Exigir(!Ler("1;0;5").Valida && !Ler("2;1;-1").Valida && Ler("3;1;0").Valida,
                "limiares do recibo");
        try { Ler("37;34;9;7"); throw new Exception("aceitou quatro campos"); }
        catch (FormatException) {}
        int vistas = 0;
        try
        {
            await Transportar<int>(async (canal, token) =>
            {
                await canal.WriteAsync(1, token);
                throw new FormatException("linha quebrada");
            }, (n, _) => { vistas += n; return Task.CompletedTask; }, default);
            throw new Exception("falha omitida");
        }
        catch (FormatException e) when (e.Message == "linha quebrada") {}
        Exigir(vistas == 1, "primeiro efeito");
        await using var db = await Abrir();
        await Preparar(db);
        foreach (int n in new[] { 0, 1, Tamanho, Tamanho + 1, Tamanho * 2 })
        {
            using var entrada = new StringReader(string.Join('\n', Gerar(n)));
            await Importar(db, n, "limites", entrada, default);
            Exigir(await Contar(db, n) == n && await Ultima(db, n, "limites") == n, "lotes");
        }
        Console.WriteLine("Oficinas 01, 03, 13 e 16 conferidas");
    }
}
CS
dotnet build -c Release --no-restore --disable-build-servers -v:q
dotnet bin/Release/net10.0/Esteira.dll
