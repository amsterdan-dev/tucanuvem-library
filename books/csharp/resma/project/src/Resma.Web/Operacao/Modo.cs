public record Modo(string Nome)
{
    public bool Assistido => Nome == "assistido";
    public bool Regras => Nome is "regras" or "assistido";
}
