public sealed class Disputa() : Etapa(3, "1 de 16", "2 de 16")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var tarefas = Enumerable.Range(0, 16).Select(i =>
            mesa.Post("/reservas", new Pedido(risco ? 4 + i % 2 : 4, $"D{i}", "Lua")));
        var codigos = await Task.WhenAll(tarefas);
        Mesa.Exigir(codigos.All(c => c is 201 or 409), "resposta inesperada");
        var linhas = await mesa.Db.Ler("select count(*) from agenda where carga like 'D%'");
        Mesa.Exigir(int.Parse(linhas) == codigos.Count(c => c == 201), "promessa sem linha");
        return $"{linhas} de {codigos.Length}";
    }
}
