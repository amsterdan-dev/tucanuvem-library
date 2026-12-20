if (args is ["versao", var esperada]) return Identidade.Conferir(esperada);
if (args is ["conferir", var origem, var alvo]) return await Sonda.Conferir(origem, alvo);
if (args is ["pronta", var url]) return await Ensaio.Pronta(url);
if (args is ["provar", var destino]) return await Ensaio.Provar(destino);

if (args is ["id"]) { Console.WriteLine(Guid.NewGuid()); return 0; }
if (args is ["carga", var lab]) return await Plantao.Carga(Guid.Parse(lab));
if (args is ["auditar", var lote, var cor] && cor is "azul" or "verde")
    return await Plantao.Auditar(Guid.Parse(lote), cor);
if (args is ["comparar", var oficina]) return await Amostra.Medir(10, Guid.Parse(oficina));
if (args is ["criterio", var pares, var a, var b] && int.TryParse(pares, out int total)
    && int.TryParse(a, out int errosA) && int.TryParse(b, out int errosB))
    return Amostra.Decidir(total, errosA, errosB);
if (args is ["demorar"]) return await Pausa.Testar();
if (args is ["amostra", var tamanho] && int.TryParse(tamanho, out int n))
    return await Amostra.Medir(n, Guid.NewGuid());
if (args is ["ponte", var de, var para]) return await Ponte.Verificar(de, para);

if (args is ["servir"])
{
    await using var app = Agenda.Criar("http://0.0.0.0:8080");
    await app.RunAsync();
    return 0;
}

if (args is ["provar"])
{
    if (!await Origem.Conferir()) return 28;
    await using var app = Agenda.Criar("http://127.0.0.1:0");
    await app.StartAsync();
    try
    {
        var local = app.Urls.Single();
        if (await Ensaio.Pronta(local) != 0) return 14;
        if (await Sonda.Conferir(local, Identidade.Versao) != 0) return 13;
        return await Ensaio.Provar(local);
    }
    finally { await app.StopAsync(); }
}

Console.Error.WriteLine("Uso: versao valor | servir | conferir origem alvo | pronta origem | provar [origem]");
Console.Error.WriteLine("ponte de para | demorar | amostra n | criterio n errosA errosB");
Console.Error.WriteLine("id | carga oficina | comparar oficina | auditar oficina cor");
return 2;
