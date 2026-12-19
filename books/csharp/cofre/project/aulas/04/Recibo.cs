using System.Text;
using System.Text.Json.Serialization;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record Recibo(string Titulo, string Texto)
{
    public bool Aceitavel() =>
        !string.IsNullOrWhiteSpace(Titulo) && Titulo.Length <= 60 &&
        !Titulo.Any(char.IsControl) &&
        !string.IsNullOrWhiteSpace(Texto) && Encoding.UTF8.GetByteCount(Texto) <= 1024 &&
        !Texto.Any(c => char.IsControl(c) && c != '\n');
}
