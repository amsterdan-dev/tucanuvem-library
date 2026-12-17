# 8. Um segundo que custa seis reais

Às 23h45 uma van entrou no pátio. À meia-noite o motorista pediu uma simulação. Um segundo depois, pediu outra. Devemos mostrar o mesmo valor? Faça a conta no papel. Os últimos cinco minutos antes da virada abrem uma faixa. O primeiro segundo depois da virada abre outra. O atendente precisa ver o orçamento mudar enquanto olha para a mesma placa.

Já sabemos calcular qualquer um dos dois recibos. Falta descobrir **quem escolhe a saída**. Um medidor que consultasse o relógio a cada segmento poderia observar instantes diferentes no mesmo recibo. Vamos dar essa tarefa ao balcão, `Desk`. O medidor continuará recebendo dois instantes.

## Vermelho · Passe o tempo com a mão

Esboce primeiro o uso. Queremos criar um balcão, pedir o preço para uma entrada, avançar um segundo e repetir a pergunta. Evite esperar até a próxima madrugada. Esperar um segundo de verdade também deixa o horário de início a cargo da máquina.

O pacote de testes traz o [FakeTimeProvider](https://learn.microsoft.com/en-us/dotnet/core/extensions/timeprovider-testing). O pacote fica na suíte. O tipo que o balcão recebe, `TimeProvider`, já faz parte do .NET. Essa separação nos permite simular o passar do tempo sem oferecer ao código do balcão a capacidade de adiantar o relógio de teste.

**Em `tests/Checks/Checks.csproj`, substitua**

```xml
    <ProjectReference Include="../../src/Tarifa/Tarifa.csproj" />
    <PackageReference Include="xunit.v3" Version="4.0.4" />
  </ItemGroup>
</Project>
```

**Por**

```xml
    <ProjectReference Include="../../src/Tarifa/Tarifa.csproj" />
    <PackageReference Include="xunit.v3" Version="4.0.4" />
    <PackageReference Include="Microsoft.Extensions.TimeProvider.Testing" Version="10.11.1" />
  </ItemGroup>
</Project>
```

**Arquivo `tests/Checks/DeskTests.cs`**

```csharp
using Microsoft.Extensions.Time.Testing;
using Tarifa;
using Xunit;

public class DeskTests
{
    [Fact]
    public void ReciboMudaDepoisDaVirada()
    {
        var midnight = new DateTimeOffset(2026, 12, 18, 3, 0, 0, TimeSpan.Zero);
        var clock = new FakeTimeProvider(midnight);
        var desk = new Desk(clock);
        var entry = midnight.AddMinutes(-15);
        Assert.Equal(600, desk.Now(entry).Cents);

        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(1200, desk.Now(entry).Cents);
    }
}
```

Repare em `03:00` UTC. Na referência do pátio é meia-noite. Cada teste é dono do seu relógio. Um teste que avance o tempo não deve mudar o resultado de outro.

Agora implemente a primeira sugestão do caixa. Calcule quantos minutos o veículo ficou e passe essa duração à cotação do capítulo 5.

**Arquivo `src/Tarifa/Desk.cs`**

```csharp
namespace Tarifa;

public sealed class Desk(TimeProvider clock)
{
    public Amount Now(DateTimeOffset entry)
    {
        var elapsed = clock.GetUtcNow() - entry;
        return Meter.Quote(elapsed);
    }
}
```

**Etapa `08r` · vermelho**

```bash
# Máquina
./m build -warnaserror
./m only DeskTests
```

A primeira asserção passa. A segunda recebe 600 em vez de 1.200. Para testar sua hipótese, aumente mentalmente o avanço para dois segundos. O erro persistiria? A supressão da data acontece na subtração, bem antes de qualquer arredondamento.

## Verde · Passe os dois instantes

**Em `src/Tarifa/Desk.cs`, substitua**

```csharp
public sealed class Desk(TimeProvider clock)
{
    public Amount Now(DateTimeOffset entry)
    {
        var elapsed = clock.GetUtcNow() - entry;
        return Meter.Quote(elapsed);
    }
}
```

**Por**

```csharp
public sealed class Desk(TimeProvider clock)
{
    public Amount Now(DateTimeOffset entry) =>
        Meter.Between(entry, clock.GetUtcNow());
}
```

**Etapa `08g` · verde**

```bash
# Máquina
./m only DeskTests
./m test
```

O preço passou de seis para doze reais durante o teste. A suíte tem 28 casos. A mudança acrescentou um ponto de entrada de uma linha ao sistema. Compare o custo dessa linha ao de configurar um relógio global e desfazer cada mudança ao final de cada teste.

## Até onde levar o relógio

Um colega quer verificar quantas vezes `GetUtcNow` foi chamado. O contrato até aqui descreve o preço apresentado. Uma contagem exata faria um futuro registro de horário para diagnóstico quebrar a suíte mesmo se os recibos permanecessem corretos. Guardamos exemplos de preço. Se o próximo requisito exigir que o horário impresso e o da cotação coincidam, exponha os dois efeitos e faça o tempo avançar entre possíveis leituras.

## Exercício · O controle negativo

Mude a entrada para cinco minutos antes da virada. Que duas expectativas passam pelo código correto **e** pela versão defeituosa? Experimente em uma cópia e depois restaure o caso de quinze minutos.

**Resposta comentada.** Zero e zero. Cinco minutos e um segundo ainda cabem na tolerância única, mesmo atravessando duas datas. Esse par verifica gratuidade, mas não distingue as operações `Quote` e `Between`. A escolha da entrada faz parte do poder do teste.

**A seguir** · [O teste que aceitou um preço fixo](09%20-%20O%20teste%20que%20aceitou%20um%20pre%C3%A7o%20fixo.md)
