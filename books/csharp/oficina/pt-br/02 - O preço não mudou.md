# 2. O preço não mudou

— O cliente já aceitou os R$ 180. Posso trocar a correia pelo tensor?

Bia volta ao telefone. O cliente diz que quer ver a nova descrição antes de decidir. O preço, sozinho, não identifica o combinado.

## Leve a pergunta para a parede

Faça uma sessão curta inspirada em [EventStorming, de Alberto Brandolini](https://www.eventstorming.com/). Convide quem vende, quem repara e quem recebe o retorno da garantia. Se estiver estudando sozinho, escreva primeiro o relato de Rui e só depois o de Bia. Guarde as divergências até os dois relatos estarem visíveis.

1. Em cartões laranja, registre fatos no passado. Cada cartão deve ser algo que alguém conseguiria reconhecer como ocorrido.
2. Organize os cartões pelo tempo. Deixe espaço onde ainda não conhece a sequência.
3. Em outra cor, escreva ações que podem provocar esses fatos. Coloque ao lado o papel de quem toma a decisão.
4. Marque o ponto em que há desacordo. Pergunte qual documento permitiria resolvê-lo.

```text
Rui       Emitir proposta       → Proposta emitida
Cliente   Aceitar versão        → Cliente aceitou
Bia       Rever serviço         → Proposta revisada
Garantia  Autorizar cobertura   → Cobertura autorizada
Equipe    Iniciar o reparo      → Reparo iniciado
```

Cubra o último cartão. Onde ficou registrado que a equipe **podia** começar? Acrescente “Reparo liberado” antes de “Reparo iniciado”. Uma ordem pode passar a noite liberada porque a bancada está ocupada. O piloto vai até a liberação. O início físico é outra decisão.

A ordem dos cartões é uma hipótese. Faça a garantia responder antes do cliente. Depois faça uma mensagem da primeira proposta chegar após a revisão. Deixe um ponto de interrogação entre a revisão e a liberação. Voltaremos a ele no capítulo 6.

## Um vocabulário para a negociação

Quando Rui diz “o orçamento mudou”, queremos conseguir apontar a diferença. Chamaremos de **escopo** o par formado pelo serviço proposto e pelo valor em centavos. O piloto admite uma descrição de até 120 unidades de `string.Length`, depois de remover espaços nas pontas, e valores de um centavo a R$ 10.000. Rui confirma que uma mudança de caixa ou de pontuação ainda exige revisão humana. Não tentaremos inferir se duas frases significam a mesma coisa.

Esse vocabulário compartilhado por especialistas, exemplos e código é uma prática de [linguagem ubíqua](https://martinfowler.com/bliki/UbiquitousLanguage.html). Nesta equipe usamos nomes em português no C# e deixamos os identificadores sem acentos.

## O primeiro objeto de valor

Separe Orçamentos de Execução. Os dois projetos podem ser usados pelos testes. Nenhum conhece a implementação do outro.

**Arquivo `src/Orcamentos/Orcamentos.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
```

**Em `Oficina.slnx`, substitua**

```xml
  <Project Path="src/Execucao/Execucao.csproj" />
  <Project Path="tests/Checks/Checks.csproj" />
</Solution>
```

**Por**

```xml
  <Project Path="src/Execucao/Execucao.csproj" />
  <Project Path="tests/Checks/Checks.csproj" />
  <Project Path="src/Orcamentos/Orcamentos.csproj" />
</Solution>
```

**Em `tests/Checks/Checks.csproj`, substitua**

```xml
    <ProjectReference Include="../../src/Execucao/Execucao.csproj" />
    <PackageReference Include="xunit.v3" Version="4.0.4" />
  </ItemGroup>
</Project>
```

**Por**

```xml
    <ProjectReference Include="../../src/Execucao/Execucao.csproj" />
    <PackageReference Include="xunit.v3" Version="4.0.4" />
    <ProjectReference Include="../../src/Orcamentos/Orcamentos.csproj" />
  </ItemGroup>
</Project>
```

**Arquivo `src/Orcamentos/Escopo.cs`**

```csharp
namespace Orcamentos;

public sealed record Escopo
{
    public string Servico { get; }
    public int Centavos { get; }

    public Escopo(string servico, int centavos)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(servico);
        if (servico.Contains('\0'))
            throw new ArgumentException("A descrição contém um caractere nulo.", nameof(servico));
        if (servico.Trim().Length > 120) throw new ArgumentOutOfRangeException(nameof(servico));
        if (centavos is < 1 or > 1_000_000) throw new ArgumentOutOfRangeException(nameof(centavos));

        Servico = servico.Trim();
        Centavos = centavos;
    }
}
```

Um [objeto de valor](https://martinfowler.com/bliki/ValueObject.html) é intercambiável com outro que represente o mesmo valor. O `record` compara o conteúdo. As propriedades sem `set` nem `init` mantêm o valor construído e impedem alterar o preço sem passar pelo construtor. Para renegociar, criaremos outro escopo.

**Arquivo `tests/Checks/EscopoTests.cs`**

```csharp
using Orcamentos;
using Xunit;

public class EscopoTests
{
    [Fact]
    public void ComparaConteudo()
    {
        var combinado = new Escopo(" Trocar correia ", 18000);
        Assert.Equal(new Escopo("Trocar correia", 18000), combinado);
        Assert.NotEqual(new Escopo("Trocar tensor", 18000), combinado);
        Assert.NotEqual(new Escopo("Trocar correia", 18001), combinado);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1000000)]
    public void IncluiLimites(int valor) =>
        Assert.Equal(valor, new Escopo("Ajuste", valor).Centavos);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1000001)]
    public void RecusaValorForaDoPiloto(int valor) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new Escopo("Ajuste", valor));

    [Fact]
    public void ExigeDescricaoUtil()
    {
        Assert.Throws<ArgumentException>(() => new Escopo("  ", 500));
        Assert.Throws<ArgumentException>(() => new Escopo("Correia\0 e tensor", 500));
        var limite = new string('x', 120);
        Assert.Equal(limite, new Escopo(" " + limite + " ", 500).Servico);
        Assert.Throws<ArgumentOutOfRangeException>(() => new Escopo(new string('x', 121), 500));
    }
}
```

```bash
# Máquina
./m only EscopoTests
./m test
```

Confira sete exemplos novos e onze no conjunto. Faça uma pausa em `ComparaConteudo`. A primeira comparação retira uma diferença de digitação. As outras duas preservam diferenças que precisam voltar ao cliente.

Antes do exercício, compare os dois comprimentos em `ExigeDescricaoUtil`. Os espaços externos saem antes da contagem. Uma descrição com 120 letras `x` e um espaço de cada lado cabe. Com 121 letras, o construtor recusa o valor. O limite aqui acompanha `string.Length`, que conta unidades UTF-16. Alguns símbolos ocupam duas unidades. Se a equipe prometer ao cliente 120 símbolos visíveis, precisará combinar outro critério.

### Uma descrição, duas leituras

Imagine que o programa de Rui mostre “Correia” e a ficha de Bia diga “Correia e tensor”. Ambos abriram a mesma proposta. O caractere `\0` em C# representa um código de valor zero dentro do texto. A referência continua apontando para uma cadeia de caracteres. É diferente de receber `null`, que indica a ausência da cadeia.

O [SQLite aceita esse caractere no texto](https://www.sqlite.org/nulinstr.html), mas a função `length` conta só até ele e `quote` mostra só a parte anterior. Em `"Correia\0 e tensor"`, a primeira veria sete caracteres. A aplicação poderia comparar uma descrição bem maior. Por isso a oficina pede que Rui corrija a entrada antes de apresentar um preço. Remover o trecho posterior transformaria uma instrução duvidosa em uma autorização para um serviço diferente.

Em uma cópia, retire apenas a condição `if (servico.Contains(...))` e a linha de exceção logo abaixo. Rode `./m only EscopoTests` e procure a falta de uma exceção em `ExigeDescricaoUtil`. Restaure as duas linhas e repita. Esse teste protege uma regra do piloto. Ele não determina que dois textos visualmente parecidos são equivalentes.

## Exercício · O que o sistema deve esquecer

Rui pede para ignorar todo espaço dentro de um nome de peça. Crie dois exemplos que uma normalização tão agressiva poderia juntar. Depois retire `Trim()` apenas da atribuição a `Servico` e rode a classe.

**Resposta comentada.** Códigos fictícios como “AB 12” e “A B12” virariam “AB12”. Precisamos consultar o catálogo de peças antes de decidir se são equivalentes. Sem o ajuste das pontas, dois dos sete testes de escopo falham. `ComparaConteudo` distingue “ Trocar correia ” de “Trocar correia”. `ExigeDescricaoUtil` mostra que o objeto guardou os espaços que o construtor descontou ao medir o texto. Restaure a atribuição. A decisão sobre igualdade pertence ao vocabulário do negócio.

**A seguir** · [3. A assinatura tem endereço](03%20-%20A%20assinatura%20tem%20endere%C3%A7o.md)
