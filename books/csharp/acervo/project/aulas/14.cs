static partial class Acervo
{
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
        if (pronta) await Trocar(Soltar("nova"), Ligar("antiga"));
        var rota = await Consultar();
        var ok = await Igual(db, "consulta") && await Igual(db, "nova");
        Console.WriteLine($"retorno autorizado={pronta} aponta={rota} confere={ok}");
        Exigir(pronta && rota == "antiga" && ok, "reverter com a edição da tarde");
    }
}
