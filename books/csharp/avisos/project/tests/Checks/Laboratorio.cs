using Fluxo;

public sealed class Laboratorio : IDisposable
{
    public string Caminho { get; } = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.db");
    public Banco Banco { get; }
    public Laboratorio() => Banco = new Banco(Caminho).Preparar();
    public Aviso Novo(bool chave = true) => new(Guid.NewGuid(), "Consulta às nove", chave);
    public void Dispose() => File.Delete(Caminho);
}
