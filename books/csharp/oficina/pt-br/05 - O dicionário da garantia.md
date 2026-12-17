# 5. O dicionário da garantia

— Recebi um AUT — diz Rui.

— Ótimo. De qual orçamento? — pergunta Bia.

Na tela da garantia aparecem “referência”, “edição” e “código”. No formulário de Rui aparecem “proposta”, “versão” e “aceite”. Quem precisa saber que AUT existe?

## Duas perguntas para desenhar o mapa

**Onde vale investir em conhecimento próprio?** Imagine que esta rede de oficinas conquista clientes por reduzir a espera de reparos cobertos sem iniciar um serviço indevido. Coordenar a liberação é o subdomínio central. Preparar propostas padronizadas dá suporte à operação. A identificação dos funcionários pode usar uma solução genérica. Para uma empresa que vende software de precificação, a mesma classificação provavelmente mudaria.

**Até onde cada palavra tem o mesmo sentido?** Delimite um [contexto](https://martinfowler.com/bliki/BoundedContext.html) onde as pessoas possam usar um modelo coerente. Dentro de Orçamentos, “aceita” encerra a dúvida de Rui sobre o cliente. Dentro de Execução, ainda pode faltar a cobertura. No contexto externo, a garantia decide segundo o contrato dela.

A [análise de subdomínios](https://learn.microsoft.com/en-us/azure/architecture/microservices/model/domain-analysis) ajuda a distribuir esforço. O mapa de contextos registra relações entre modelos e equipes. Um arquivo de projeto pode ajudar a impor essas fronteiras. O compilador sozinho não descobre nenhuma delas.

```text
Orçamentos  ── ClienteAceitou ──┐
           └─ PropostaRevisada ─┤
                               ├→ Aplicação → Execução
Garantia    ── Parecer ─────────┘
```

As setas mostram o caminho da informação. Orçamentos e Garantia fornecem informações a Execução. Com a equipe de Rui podemos negociar o formato do evento. A garantia define o próprio contrato. A aplicação vai traduzir ambos e coordenar a revisão no próximo capítulo. Os dois domínios locais continuam no mesmo processo.

## Acorde o significado antes de traduzir

Cada proposta do piloto tem uma única ordem. Geramos o mesmo `Guid` para correlacioná-las e pedimos que a garantia devolva essa referência no formato com hífens. Se passarmos a emitir três ordens para uma proposta, precisaremos representar essa associação e saber quais peças cada autorização cobre.

**Arquivo `src/Aplicacao/Aplicacao.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../Orcamentos/Orcamentos.csproj" />
    <ProjectReference Include="../Execucao/Execucao.csproj" />
  </ItemGroup>
</Project>
```

**Em `Oficina.slnx`, substitua**

```xml
  <Project Path="tests/Checks/Checks.csproj" />
  <Project Path="src/Orcamentos/Orcamentos.csproj" />
</Solution>
```

**Por**

```xml
  <Project Path="tests/Checks/Checks.csproj" />
  <Project Path="src/Orcamentos/Orcamentos.csproj" />
  <Project Path="src/Aplicacao/Aplicacao.csproj" />
</Solution>
```

**Em `tests/Checks/Checks.csproj`, substitua**

```xml
    <PackageReference Include="xunit.v3" Version="4.0.4" />
    <ProjectReference Include="../../src/Orcamentos/Orcamentos.csproj" />
  </ItemGroup>
</Project>
```

**Por**

```xml
    <PackageReference Include="xunit.v3" Version="4.0.4" />
    <ProjectReference Include="../../src/Orcamentos/Orcamentos.csproj" />
    <ProjectReference Include="../../src/Aplicacao/Aplicacao.csproj" />
  </ItemGroup>
</Project>
```

**Arquivo `src/Aplicacao/Fronteira.cs`**

```csharp
using Execucao;
using Orcamentos;

namespace Aplicacao;

public sealed record Parecer(string? Referencia, int Edicao, string? Codigo);
public sealed class MensagemInvalida : ArgumentException;

public static class Fronteira
{
    public static Confirmacao Traduzir(ClienteAceitou fato) =>
        new(fato.PropostaId, fato.Versao, Origem.Cliente);

    public static Confirmacao? Traduzir(Parecer externo, Guid ordemId, int versao)
    {
        if (!Guid.TryParseExact(externo.Referencia, "D", out var id) ||
            id == Guid.Empty || externo.Edicao <= 0)
            throw new MensagemInvalida();
        if (id != ordemId || externo.Edicao != versao)
            throw new ReferenciaIncompativel();

        return externo.Codigo switch
        {
            "AUT" => new Confirmacao(id, externo.Edicao, Origem.Garantia),
            "PEN" or "NEG" => null,
            _ => throw new MensagemInvalida()
        };
    }
}
```

Esta é uma pequena [camada anticorrupção](https://learn.microsoft.com/en-us/azure/architecture/patterns/anti-corruption-layer). Ela impede que os códigos externos ditem o vocabulário de `Ordem`.

| Parecer | Significado combinado | Efeito |
| --- | --- | --- |
| AUT | Cobertura autorizada | Registrar a confirmação |
| PEN | Em análise | Nenhuma confirmação nova |
| NEG | Solicitação negada | Nenhuma confirmação nova |
| Outro | Contrato desconhecido | Recusar a mensagem |

A garantia deste exercício não revoga autorizações. NEG permite uma nova solicitação e não encerra o atendimento. Se uma negativa puder cancelar uma autorização, o modelo precisará de uma nova transição. Para guardar o motivo da negativa também precisaríamos de outro dado.

**Arquivo `tests/Checks/TraducaoTests.cs`**

```csharp
using Aplicacao;
using Execucao;
using Orcamentos;
using Xunit;

public class TraducaoTests
{
    private readonly Guid id = Guid.NewGuid();

    [Fact]
    public void PreservaOrigemERevisao()
    {
        Assert.Equal(new Confirmacao(id, 3, Origem.Cliente),
            Fronteira.Traduzir(new ClienteAceitou(id, 3)));
        Assert.Equal(new Confirmacao(id, 3, Origem.Garantia),
            Fronteira.Traduzir(new Parecer(id.ToString(), 3, "AUT"), id, 3));
    }

    [Theory]
    [InlineData("NEG")]
    [InlineData("PEN")]
    public void SemAutorizacaoNaoHaFatoPositivo(string codigo) =>
        Assert.Null(Fronteira.Traduzir(new Parecer(id.ToString(), 1, codigo), id, 1));

    [Theory]
    [InlineData("APROVADO")]
    [InlineData("aut")]
    [InlineData(null)]
    public void NaoAdivinhaCodigos(string? codigo) =>
        Assert.Throws<MensagemInvalida>(() =>
            Fronteira.Traduzir(new Parecer(id.ToString(), 1, codigo), id, 1));

    [Fact]
    public void DistingueErroDeFormatoDeConflito()
    {
        Assert.Throws<MensagemInvalida>(() =>
            Fronteira.Traduzir(new Parecer("x", 1, "AUT"), id, 1));
        Assert.Throws<ReferenciaIncompativel>(() =>
            Fronteira.Traduzir(new Parecer(id.ToString(), 1, "AUT"), id, 2));
        Assert.Throws<ReferenciaIncompativel>(() =>
            Fronteira.Traduzir(new Parecer(Guid.NewGuid().ToString(), 1, "AUT"), id, 1));
    }
}
```

```bash
# Máquina
./m only TraducaoTests
./m test
```

Espere sete casos novos e 29 no total. Compare uma referência ilegível com outra bem formada que pertence a um carro diferente. A primeira exige correção da mensagem. A segunda exige conferir o atendimento.

## Exercício · Um parceiro prestativo

O parceiro oferece trocar AUT por APROVADO. Aceitaria automaticamente? Experimente também devolver `new Confirmacao(id, versao, Origem.Garantia)` na linha de PEN e NEG.

**Resposta comentada.** O contrato atual rejeita APROVADO. Peça um exemplo de cada significado antes de combinar a migração. A segunda alteração transforma espera e negativa em cobertura. Os dois exemplos de `SemAutorizacaoNaoHaFatoPositivo` falham. Desfaça a experiência.

**A seguir** · [6. A mensagem de ontem](06%20-%20A%20mensagem%20de%20ontem.md)
