sealed class Diario
{
    readonly object chave = new();
    int ativos, pico, visitas;

    public void Entrar(string loja)
    {
        lock (chave)
        {
            visitas++;
            ativos++;
            pico = Math.Max(pico, ativos);
            Console.WriteLine($"entrou {loja} ativos={ativos}");
        }
    }

    public void Sair()
    {
        lock (chave) ativos--;
    }

    public bool Conferir(int esperado)
    {
        lock (chave)
        {
            Console.WriteLine($"visitas={visitas} pico={pico} ativos={ativos}");
            return visitas == 3 && pico == esperado && ativos == 0;
        }
    }
}
