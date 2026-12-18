if (args is ["pontas"])
    return await Pontas.Medir();

if (args is ["eco", "tcp"] or ["eco", "curto"])
    return await Fluxo.Medir(args[1] == "curto");
if (args is ["eco", "udp"])
    return await Datagramas.Medir();

if (args is ["tcp", "feira" or "recusada" or "silencio" or "fim" or "pronta"])
    return await Cenarios.Executar(args[1]);

if (args is ["tls", "nome" or "cadeia" or "ok"])
    return await Canal.Verificar(args[1]);

if (args is ["bytes", "ok" or "corte"])
    return await Bytes.Medir(args[1] == "corte");

if (args is ["versoes"])
    return await Versoes.Comparar();

if (args is ["probe", var alvo])
    return await Relatorio.Medir(alvo);

Console.Error.WriteLine("Uso: pontas | eco tcp|curto|udp | tcp feira|recusada|silencio|fim|pronta");
Console.Error.WriteLine("     tls cadeia|nome|ok | bytes corte|ok | versoes");
Console.Error.WriteLine("     probe https://feira:8443/api/livros/42 (ou 43)");
return 2;
