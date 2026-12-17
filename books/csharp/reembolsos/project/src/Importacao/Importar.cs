using System.Text.Json;
using System.Text.Json.Serialization;
using Aplicacao.Solicitacoes;

namespace Importacao;

public sealed record Retorno(int Numero, int? Codigo, Situacao? Resultado);

public sealed class Importar(Solicitar solicitar)
{
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    private sealed record Linha([property: JsonPropertyName("despesa")] int Despesa);

    private static readonly JsonSerializerOptions Opcoes = new() { AllowDuplicateProperties = false };

    private static int? Ler(string texto)
    {
        try
        {
            var linha = JsonSerializer.Deserialize<Linha>(texto, Opcoes);
            return linha?.Despesa > 0 ? linha.Despesa : null;
        }
        catch (JsonException) { return null; }
    }

    public IEnumerable<Retorno> Executar(TextReader arquivo, string operador)
    {
        int numero = 0;
        while (arquivo.ReadLine() is { } texto)
        {
            numero++;
            var codigo = Ler(texto);
            var resultado = codigo is int id
                ? solicitar.Executar(id, operador, Canal.Arquivo).Situacao
                : (Situacao?)null;
            yield return new Retorno(numero, codigo, resultado);
        }
    }
}
