if (args is ["ambiente"] or ["ambiente", _])
    return Ambiente.Inspecionar(args.ElementAtOrDefault(1));

if (args is ["pacotes", var tamanho] && int.TryParse(tamanho, out int n) && n is >= 2 and <= 640)
    return Pacotes.Conferir(n);

if (args is ["fila"])
    return await Feira.Medir(Cotacao.EmFila, 1);

if (args is ["pausa", "pronta" or "pendente"])
    return await Pausa.Observar(args[1] == "pronta");

if (args is ["encontro", "fila" or "juntas"])
    return await Encontro.Provar(args[1] == "fila");

if (args is ["paralelo", var quantidade, var limite]
    && int.TryParse(quantidade, out int itens) && itens is >= 2 and <= 640
    && int.TryParse(limite, out int grau) && grau is >= 1 and <= 8)
    return Divisao.Comparar(itens, grau);

if (args is ["falhas", "primeira" or "todas"])
    return await Falhas.Executar(args[1] == "primeira");

if (args is ["cancelar", "local" or "usuario" or "prazo"])
    return await Desistencia.Executar(args[1]);

if (args is ["limite", "reter" or "liberar"])
    return await Portaria.Provar(args[1] == "reter");

if (args is ["vaga", "ler" or "trocar"])
    return await Reserva.Disputar(args[1] == "trocar");

if (args is ["caixas", "ciclo" or "ordem"])
    return await Caixas.Executar(args[1] == "ciclo");

if (args is ["pool", "bloquear" or "aguardar"])
    return Trabalhadores.Observar(args[1] == "bloquear");

if (args is ["canal", "perder" or "esperar"])
    return await Fila.Drenar(args[1] == "perder");

if (args is ["painel", "exceder" or "limitar"])
    return await Painel.Provar(args[1] == "exceder");

if (args is ["plantao", "solto" or "justo"])
    return await Plantao.Comparar(args[1] == "justo");

Console.Error.WriteLine("Uso: ambiente [esperado] | pacotes n | fila | pausa pronta|pendente | encontro fila|juntas | paralelo n grau | falhas primeira|todas | cancelar local|usuario|prazo | limite reter|liberar | vaga ler|trocar | caixas ciclo|ordem | pool bloquear|aguardar | canal perder|esperar | painel exceder|limitar | plantao solto|justo");
return 2;
