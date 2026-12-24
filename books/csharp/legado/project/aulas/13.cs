static partial class Legado
{
    sealed class Painel
    {
        int ligada;
        public void Ligar(bool valor) => Volatile.Write(ref ligada,valor ? 1 : 0);
        public bool Ativa(int id) => Volatile.Read(ref ligada) == 1 && id % 2 == 0;
    }

    public static async Task Aula13(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Migrar(db);
        var manha = await Anterior(42);
        var painel = new Painel();
        painel.Ligar(true);
        await using var app = Servidor();
        Balcao(app,Escolher(painel.Ativa,async id => (await Par(id,true)).Sombra));
        app.MapPost("/retiradas/{id:int}", async (int id) => Results.StatusCode(await Retirar(id)));
        using var tela = await Cliente(app);
        int entrega = await Pedir(tela,42);
        var defeito = await Ler(tela,42);
        painel.Ligar(false);
        var volta = erro ? manha : await Ler(tela,42);
        Console.WriteLine($"baixa={entrega} candidata={defeito.Corpo} volta={volta.Corpo}");
        if (manha != Sim || entrega != 204 || defeito != Sim || (erro && volta != manha) ||
            await Pedir(tela,42) != 409 || await Estado(db,42) != "entregue")
            throw new Exception("controle da baixa antes do recuo");
        Exigir(volta == Nao, "voltar sem ressuscitar uma retirada");
    }
}
