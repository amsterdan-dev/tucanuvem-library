namespace Fluxo;

public sealed record Registro(Aviso Aviso, string Estado);
public sealed class IdentidadeDivergente : Exception;

public sealed partial class Banco
{
    public Registro? Consultar(Guid id)
    {
        using var db = Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT texto,seguro,estado FROM entrada WHERE id=$id";
        cmd.Parameters.AddWithValue("$id", id.ToString());
        using var linha = cmd.ExecuteReader();
        if (!linha.Read()) return null;
        var aviso = new Aviso(id, linha.GetString(0), linha.GetBoolean(1));
        return new Registro(aviso, linha.GetString(2));
    }

    public string Reservar(Aviso aviso)
    {
        using var db = Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            INSERT INTO entrada(id,texto,seguro,estado) VALUES ($id,$texto,$chave,$estado)
            ON CONFLICT(id) DO NOTHING
            """;
        cmd.Parameters.AddWithValue("$id", aviso.Id.ToString());
        cmd.Parameters.AddWithValue("$texto", aviso.Texto);
        cmd.Parameters.AddWithValue("$chave", aviso.ComChave);
        cmd.Parameters.AddWithValue("$estado", aviso.ComChave ? "enviando" : "incerto");
        if (cmd.ExecuteNonQuery() == 1) return "enviar";
        var anterior = Consultar(aviso.Id)!;
        if (anterior.Aviso != aviso) throw new IdentidadeDivergente();
        return anterior.Estado == "enviando" ? "enviar" : anterior.Estado;
    }

    public void Concluir(Guid id)
    {
        using var db = Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "UPDATE entrada SET estado='concluido' WHERE id=$id";
        cmd.Parameters.AddWithValue("$id", id.ToString());
        if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException("Reserva ausente.");
    }
}
