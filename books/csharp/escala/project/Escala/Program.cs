using Npgsql;

var config = new NpgsqlConnectionStringBuilder
{
    Host = "db", Database = "feira", Username = "plantao",
    Password = Environment.GetEnvironmentVariable("ESCALA_CHAVE"),
    Timeout = 5, CommandTimeout = 8
};
await using var fonte = NpgsqlDataSource.Create(config.ConnectionString);

if (args is ["acesso", var esperado])
{
    await using var cmd = fonte.CreateCommand("""
        SELECT current_database(), current_user, current_schema(),
               current_setting('server_version_num'), rolsuper
        FROM pg_roles WHERE rolname = current_user
        """);
    await using var leitor = await cmd.ExecuteReaderAsync();
    if (!await leitor.ReadAsync()) return 11;
    Console.WriteLine($"banco={leitor[0]} papel={leitor[1]} esquema={leitor[2]} versão={leitor[3]} super={leitor[4]}");
    return leitor.GetString(1) == esperado && !leitor.GetBoolean(4) &&
        leitor.GetString(0) == "feira" && leitor.GetString(2) == "escala" ? 0 : 10;
}

if (args is ["inscricao", "repetir" or "nova"])
    return await Dados.Inscrever(fonte, args[1] == "repetir");

if (args is ["saida", "solta" or "atomica" or "valida"])
    return await Saida.Provar(fonte, args[1]);

if (args is ["janelas", "prever" or "confirmar" or "desfazer"])
    return await Janelas.Observar(fonte, args[1]);

if (args is ["cobertura", "juntas" or "fila"])
    return await Cobertura.Comparar(fonte, args[1] == "juntas");

if (args is ["repetir", "gravacao" or "decisao"])
    return await Repeticao.Disputar(fonte, args[1] == "decisao");

if (args is ["turno", "ausente" or "fechado" or "aberto"])
    return await Turnos.Inscrever(fonte, args[1]);

if (args is ["relatorio", "movel" or "fixo"])
    return await Relatorio.Emitir(fonte, args[1] == "fixo");

if (args is ["editar", "cega" or "versao"])
    return await Edicao.Editar(fonte, args[1] == "versao");

if (args is ["fila", "errada" or "turno"])
    return await Fila.Observar(fonte, args[1] == "turno");

if (args is ["troca", "inversa" or "ordenada"])
    return await Troca.Disputar(fonte, args[1] == "ordenada");

if (args is ["lote", "ignorar" or "ponto"])
    return await Lote.Importar(fonte, args[1] == "ponto");

if (args is ["retorno", "nova" or "troca" or "mesma"])
    return await Retorno.Simular(fonte, args[1]);

if (args is ["memoria", "marcar" or "conferir"])
    return await Memoria.Medir(fonte, args[1] == "marcar");

if (args is ["api"]) return await Balcao.Servir(fonte);
if (args is ["prova", "local" or "rede"])
    return await Plantao.Testar(fonte, args[1] == "rede");

Console.Error.WriteLine("Uso: acesso papel | inscricao repetir|nova | saida solta|atomica|valida | janelas prever|confirmar|desfazer | cobertura juntas|fila | repetir gravacao|decisao | turno ausente|fechado|aberto | relatorio movel|fixo | editar cega|versao | fila errada|turno | troca inversa|ordenada | lote ignorar|ponto | retorno nova|troca|mesma | memoria marcar|conferir | api | prova local|rede");
return 2;
