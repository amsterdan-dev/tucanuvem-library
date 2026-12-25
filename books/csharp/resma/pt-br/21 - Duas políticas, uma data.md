# 21. Duas políticas, uma data

Um panfleto promete um dia útil. A página de março diz dois. A escola guardou o panfleto. Antes de perguntar ao modelo, Clara precisa localizar **qual documento estava valendo**. Data de download resolveria a disputa?

## Três documentos da distribuidora

Guarde cada condição com a exceção no mesmo bloco. Usaremos uma seção por destino, um formato pequeno que conseguimos inspecionar inteiro. Os arquivos são recursos incorporados na compilação. Alterá-los exige reconstruir o programa. Isso dá à versão da aplicação controle da publicação das políticas.

**Arquivo `src/Resma.Web/Politicas/aurora1.md`**

```text
## Centro
A estimativa é de um dia útil após a entrada. De segunda a sexta, pedidos confirmados antes das 12h entram no dia. A partir das 12h ou no fim de semana entram no próximo dia útil. Não há garantia.
```

**Arquivo `src/Resma.Web/Politicas/aurora2.md`**

```text
## Centro
A estimativa é de dois dias úteis após a entrada. De segunda a sexta, pedidos confirmados antes das 12h entram no dia. A partir das 12h ou no fim de semana entram no próximo dia útil. Não há garantia.
```

**Arquivo `src/Resma.Web/Politicas/mare1.md`**

```text
## Centro
Retirada no balcão mediante confirmação. A loja não faz entregas.
```

**Em `src/Resma.Web/Resma.Web.csproj`, substitua**

```xml
  </ItemGroup>
```

**Por**

```xml
    <EmbeddedResource Include="Politicas/*.md" />
  </ItemGroup>
```

**Arquivo `src/Resma.Web/Politicas/Importador.cs`**

```csharp
using System.Security.Cryptography;
using System.Text;

public record Fonte(string Empresa, string Id, DateOnly Inicio, DateOnly? Fim,
    string Secao, string Texto, string Resumo);

public static class Importador
{
    static readonly DateOnly Virada = new(2027, 3, 1);
    public static Fonte[] Ler()
    {
        var fontes = new Dictionary<string,Fonte>();
        void Incluir(string empresa, string id, DateOnly inicio, DateOnly? fim)
        {
            using var leitor = new StreamReader(typeof(Importador).Assembly
                .GetManifestResourceStream($"Resma.Web.Politicas.{id}.md")!);
            var partes = leitor.ReadToEnd().Replace("\r", "").Trim().Split('\n', 2);
            if (partes.Length != 2 || !partes[0].StartsWith("## ") || partes[1].Length > 800)
                throw new InvalidDataException(id);
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(partes[1])));
            fontes.Add(id, new(empresa, id, inicio, fim, partes[0][3..], partes[1], hash));
        }
        Incluir("Aurora", "aurora1", new(2026,1,1), Virada);
        Incluir("Aurora", "aurora2", Virada, null);
        Incluir("Maré", "mare1", new(2026,1,1), null);
        return fontes.Values.ToArray();
    }
    public static Fonte? Obter(string empresa, string? bairro, DateOnly dia) =>
        Ler().SingleOrDefault(f => f.Empresa == empresa && f.Secao == bairro &&
            dia >= f.Inicio && (f.Fim == null || dia < f.Fim));
}
```

O resumo de integridade identifica o corpo importado depois de normalizar a quebra de linha. Ele detecta mudança, sem revelar quem aprovou a política. `SingleOrDefault` torna duas versões simultâneas um erro visível. Um `First` escolheria pela ordem de cadastro.

**Arquivo `tests/Resma.Tests/Fontes.cs`**

```csharp
public class Fontes
{
    [Fact]
    public void MeiaNoite()
    {
        DateOnly marco = new(2027,3,1);
        Assert.Equal("aurora1", Importador.Obter("Aurora","Centro",marco.AddDays(-1))?.Id);
        var atual = Importador.Obter("Aurora","Centro",marco)!;
        Assert.Equal("aurora2", atual.Id);
        Assert.Contains("12h", atual.Texto);
        Assert.Equal(Importador.Ler(), Importador.Ler());
        Assert.Null(Importador.Obter("Aurora","Norte",marco));
    }
}
```

Com `./m testar`, verifique a fronteira. Inclua temporariamente o fim da validade com `<=`. No primeiro dia de março duas políticas valem juntas e a consulta falha. Restaure `<`. Agora leia somente a primeira frase da política nova e imagine uma compra quarta às 13h. A divisão logo antes da exceção apagaria um dia de espera.

**O documento da próxima semana chegou hoje.** Quando ele deve aparecer? Guarde-o com o começo futuro e feche a versão anterior nesse mesmo limite. A pergunta de hoje ainda usa a vigente. Na próxima etapa vamos descobrir se a resposta conserva o que acabamos de selecionar.

[Sumário](Sum%C3%A1rio.md) · [Primeiro busque, depois responda](22%20-%20Primeiro%20busque%2C%20depois%20responda.md)
