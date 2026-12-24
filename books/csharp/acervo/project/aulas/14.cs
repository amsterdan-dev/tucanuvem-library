static partial class Acervo
{
    static async Task<bool> Voltar(NpgsqlConnection db)
    {
        await using var tx = await db.BeginTransactionAsync();
        await Alterar(db, "LOCK TABLE diario IN SHARE MODE");
        await using (var sonda = await Abrir())
        await using (var tentativa = await sonda.BeginTransactionAsync())
        {
            try
            {
                await Alterar(sonda, "LOCK TABLE diario IN ROW EXCLUSIVE MODE NOWAIT");
                throw new Exception("diário livre durante a troca");
            }
            catch (PostgresException e) when (e.SqlState == "55P03")
            {
                await tentativa.RollbackAsync();
            }
        }
        if (!await Igual(db, "antiga")) return false;
        await Trocar(Soltar("nova"), Ligar("antiga"));
        await tx.CommitAsync();
        return true;
    }

    public static async Task Aula14(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Preparar(db);
        await Trocar(Ligar("antiga"));
        Exigir(await Igual(db, "nova"), "cópia divergente");
        await Trocar(Soltar("antiga"), Ligar("nova"));
        await Registrar(db, 6, bairro[1] with { titulo = "Mercado Municipal" });
        await Copiar(db, "nova", 5, 6);
        if (!erro) await Copiar(db, "antiga", 5, 6);
        bool pronta = await Igual(db, "antiga");
        if (erro)
        {
            var anterior = await Enviar("GET", "antiga/_doc/F-02");
            if (pronta || (long)anterior["_version"]! != 2 || !MesmoConteudo(anterior["_source"], bairro[1]))
                throw new Exception("controle da edição da tarde");
        }
        if (pronta)
        {
            await Registrar(db, 7, bairro[0] with { descricao = "Feira no domingo" });
            await Copiar(db, "nova", 6, 7);
            if (await Voltar(db) || await Consultar() != "nova")
                throw new Exception("trocou com revisão pendente");
            await Copiar(db, "antiga", 6, 7);
            pronta = await Voltar(db);
        }
        var rota = await Consultar();
        var ok = await Igual(db, "consulta") && await Igual(db, "nova");
        Console.WriteLine($"retorno autorizado={pronta} aponta={rota} confere={ok}");
        if (!pronta && (rota != "nova" || !ok))
            throw new Exception("retorno indevido");
        Exigir(pronta && rota == "antiga" && ok, "reverter com a edição da tarde");
        async Task<int[]> Posicoes(string nome)
        {
            var resultado = new List<int>();
            foreach (var (termo, alvo) in new[] { ("pracas","F-01"), ("mercado","F-02"), ("ponte","M-03") })
            {
                var lista = await Buscar(nome, new { query = Publicas(Pedido(termo)),
                    size = 3, sort = new[] { "_score", "codigo" } });
                resultado.Add(lista.Select(Id).ToList().IndexOf(alvo) + 1);
            }
            return resultado.ToArray();
        }
        var volta = await Posicoes("consulta");
        var nova = await Posicoes("nova");
        Console.WriteLine($"consulta={string.Join(",", volta)} nova={string.Join(",", nova)}");
        if (!volta.SequenceEqual([0,1,1]) || !nova.SequenceEqual([1,1,1]))
            throw new Exception("efeito da volta");
    }
}
