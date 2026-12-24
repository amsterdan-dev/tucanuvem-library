# 4. O arquivo com a palavra assento

Lia entrega um exemplo antigo de reserva. O corpo é `{"assento":3}`. Hoje o código chama esse campo de `lugar`. Na reunião alguém propõe renomear tudo no banco. Quanto custaria testar a mudança em todas as versões do sistema que ainda podem ler esses registros?

Vamos transformar a representação antiga ao ler, técnica conhecida como *upcasting*. É possível comprovar a compatibilidade antes de subir o banco. Conserve o exemplo de Lia literalmente em um teste. Gerar o exemplo antigo com o gravador atual esconderia uma quebra de formato.

## Três números que se confundem

Na linha com versão 7, formato 1 e assento 3, o 7 ordena fatos de uma sessão, o 1 escolhe o leitor do corpo e o 3 identifica uma cadeira. A próxima linha pode ter versão 8 e formato 2. Uma atualização de formato não reinicia a contagem da sessão.

O envelope guarda a operação, a posição, o tipo e a revisão do corpo. Escolhemos nomes estáveis para os tipos, `reservada` e `liberada`. Mudar o namespace de uma classe em C# não muda os nomes persistidos.

Um identificador só de zeros também cabe no tipo `Guid`. Na bilheteria, ele não identifica uma operação. Confira esse dado do envelope ao ler qualquer formato. A aula 12 vai mostrar por que essa regra precisa valer mesmo para quem só atualiza os lugares livres.

**Arquivo `src/Api/Linha.cs`**

```csharp
using System.Text.Json;

public record Linha(int Versao, Guid Operacao, string Tipo, int Formato, string Dados)
{
    private record Antiga(int assento);
    private record Corpo(int lugar, Guid? cancelada);
    private static readonly JsonSerializerOptions Regras = new()
    {
        RespectRequiredConstructorParameters = true
    };

    public static Linha Gravar(Fato f)
    {
        string tipo = f.Cancelada is null ? "reservada" : "liberada";
        var dados = JsonSerializer.Serialize(new Corpo(f.Lugar, f.Cancelada));
        return new(f.Versao, f.Operacao, tipo, 2, dados);
    }

    public Fato Ler()
    {
        if (Operacao == Guid.Empty) throw new InvalidDataException("Operação ausente");
        var corpo = Formato switch
        {
            1 when Tipo == "reservada" =>
                new Corpo(Decodificar<Antiga>().assento, null),
            2 => Decodificar<Corpo>(),
            _ => throw new InvalidDataException("Formato desconhecido")
        };
        if (corpo.lugar is < 1 or > 4 || corpo.cancelada == Guid.Empty ||
            Tipo != (corpo.cancelada is null ? "reservada" : "liberada"))
            throw new InvalidDataException("Corpo incompatível");
        return new(Versao, Operacao, corpo.lugar, corpo.cancelada);
    }

    private T Decodificar<T>() where T : class
        => JsonSerializer.Deserialize<T>(Dados, Regras)
            ?? throw new InvalidDataException("Corpo ausente");
}
```

No formato 2, uma reserva leva `"cancelada":null`. A chave existe e declara que não há reserva desfeita. Se o campo simplesmente sumiu, perdemos informação sobre quem gravou o registro. Por isso ativamos [parâmetros de construtor obrigatórios](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/required-properties) nas opções deste leitor. Um tipo anulável aceita o valor nulo. A ausência da chave depende de o parâmetro ser opcional.

## Corpos que parecem bons

Preveja o resultado de três leituras. Uma reserva antiga com `assento` deve funcionar. Uma liberação cujo alvo é nulo deve parar. Uma linha de formato 9 precisa aguardar um programa que a compreenda. Ignorar a linha desconhecida e avançar a versão criaria uma falsa impressão de histórico completo.

**Arquivo `tests/Checks/FormatoTests.cs`**

```csharp
using Xunit;

public class FormatoTests
{
    private readonly Guid op = Guid.NewGuid();

    [Fact]
    public void Antiga()
    {
        var linha = new Linha(7, op, "reservada", 1, """{"assento":3}""");
        Assert.Equal(new Fato(7, op, 3, null), linha.Ler());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void IdaEVolta(bool soltar)
    {
        var fato = new Fato(8, op, 4, soltar ? Guid.NewGuid() : null);
        var linha = Linha.Gravar(fato);
        Assert.Equal(2, linha.Formato);
        Assert.Equal(soltar ? "liberada" : "reservada", linha.Tipo);
        Assert.Equal(fato, linha.Ler());
    }

    [Fact]
    public void Desconhecido()
        => Assert.Throws<InvalidDataException>(() => new Linha(1, op, "reservada", 9, "{}").Ler());

    [Fact]
    public void CampoFaltando()
        => Assert.Throws<System.Text.Json.JsonException>(() =>
            new Linha(1, op, "reservada", 2, """{"lugar":3}""").Ler());

    [Fact]
    public void TipoTrocado()
        => Assert.Throws<InvalidDataException>(() =>
            new Linha(1, op, "liberada", 2, """{"lugar":3,"cancelada":null}""").Ler());
}
```

```bash
# Máquina
./m only FormatoTests
./m test
```

Seis verificações novas, dezoito casos acumulados. O teste de ida e volta percorre os dois tipos. O exemplo literal cobre o formato anterior, que o gravador já não produz. A consistência entre operações distintas continua sob responsabilidade de `Escrita.Repor`.

**Experimente.** Desligue `RespectRequiredConstructorParameters`. O caso `CampoFaltando` passa a interpretar uma omissão como nulo. Restaure a opção. Se amanhã surgir um formato 3, publique primeiro leitores que o aceitem, inclusive nas ferramentas de recuperação. Só então habilite escritores novos. Para recuar, conserve uma versão que saiba ler todos os formatos já gravados.

**A seguir** · [5. Depois que o guichê fecha](05%20-%20Depois%20que%20o%20guich%C3%AA%20fecha.md)
