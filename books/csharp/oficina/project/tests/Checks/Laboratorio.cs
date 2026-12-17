using Aplicacao;
using Dados;

public sealed class Laboratorio : IDisposable
{
    private readonly string caminho = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.db");
    public Banco Banco { get; }

    public Laboratorio()
    {
        Banco = new Banco(caminho);
        Banco.Preparar();
    }

    public Recepcao Balcao() => new(new Arquivo(Banco));

    public int[] VersoesLiberadas(Guid id)
    {
        using var db = Banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT versao FROM liberacoes WHERE ordem=$id";
        cmd.Parameters.AddWithValue("$id", id.ToString());
        using var linhas = cmd.ExecuteReader();
        var lista = new List<int>();
        while (linhas.Read()) lista.Add(linhas.GetInt32(0));
        return lista.ToArray();
    }

    public void Dispose() => File.Delete(caminho);
}
