# 12. A última mudança do turno

Nando acabou de voltar da cafeteria com uma mudança.

> A partir de R$ 16,00 de valor bruto no recibo, o vale passa a dar R$ 4,00 de desconto. Abaixo disso continua valendo R$ 2,00. As demais condições permanecem.

**Se já resolveu o desafio no fim do capítulo 11**, compare as escolhas com a solução abaixo. Se está começando agora, pare aqui. Antes de começar, guarde o estado `11f` fora da árvore de trabalho. Escreva o primeiro exemplo sem olhar a solução e sem editar a implementação. Rode-o. Anote o nome do teste, o esperado, o observado e a decisão que a diferença obriga a tomar. Se ele passar, explique por que o programa antigo já atende àquele caso e escolha outro. Faça a sua tentativa até chegar ao verde. Guarde-a fora do projeto para comparar com o caminho abaixo.

---

## Uma solução possível · Volte ao fim do capítulo 11

Para reproduzir esta sequência, recupere os arquivos de antes do exercício. A nossa escolha foi o valor exato da fronteira. “A partir de” inclui a igualdade. Somente o teste muda neste passo.

**Em `tests/Checks/VoucherTests.cs`, substitua**

```csharp
{
    [Theory]
    [InlineData(850, 650)]
    [InlineData(1200, 1000)]
```

**Por**

```csharp
{
    [Theory]
    [InlineData(1600, 1200)]
    [InlineData(850, 650)]
    [InlineData(1200, 1000)]
```

**Etapa `12r` · vermelho**

```bash
# Máquina
./m only VoucherTests
```

O resultado esperado é 1.200. O antigo abatimento deixa 1.400. Se você começou pelo visor, uma permanência de 101 minutos terminando ao meio-dia com o vale também distingue as versões. A vantagem do exemplo em centavos é poder discutir a mudança sem refazer a tabela de tempo.

## Primeiro verde · Qual regra ainda cabe nos exemplos

**Em `src/Tarifa/Meter.cs`, substitua**

```csharp
public readonly record struct Amount(int Cents)
{
    public Amount WithVoucher() => new(Math.Max(0, Cents - 200));
    public decimal InReais => Cents / 100m;
}
```

**Por**

```csharp
public readonly record struct Amount(int Cents)
{
    public Amount WithVoucher() => new(Math.Max(0, Cents - (Cents == 1600 ? 400 : 200)));
    public decimal InReais => Cents / 100m;
}
```

**Etapa `12g` · verde**

```bash
# Máquina
./m test
```

Quarenta e cinco casos passam. Veja como o teto diário nos induz a tratar o valor de dezesseis reais como o maior preço possível. Escreva uma estadia para a qual isso é falso.

## Vermelho · O recibo pode reunir duas diárias

**Em `tests/Checks/VoucherTests.cs`, substitua**

```csharp
{
    [Theory]
    [InlineData(1600, 1200)]
    [InlineData(850, 650)]
```

**Por**

```csharp
{
    [Theory]
    [InlineData(1599, 1399)]
    [InlineData(3200, 2800)]
    [InlineData(1600, 1200)]
    [InlineData(850, 650)]
```

**Etapa `12b` · vermelho**

```bash
# Máquina
./m only VoucherTests
```

Uma entrada ao meio-dia e uma saída ao meio-dia seguinte atingem o teto duas vezes. A cortesia vale uma vez. Esperávamos 2.800 e recebemos 3.000. O vizinho de baixo continua protegendo a política anterior, inclusive se a tabela um dia produzir um preço intermediário.

**Em `src/Tarifa/Meter.cs`, substitua**

```csharp
public readonly record struct Amount(int Cents)
{
    public Amount WithVoucher() => new(Math.Max(0, Cents - (Cents == 1600 ? 400 : 200)));
    public decimal InReais => Cents / 100m;
}
```

**Por**

```csharp
public readonly record struct Amount(int Cents)
{
    public Amount WithVoucher() => new(Math.Max(0, Cents - (Cents >= 1600 ? 400 : 200)));
    public decimal InReais => Cents / 100m;
}
```

**Etapa `12h` · verde**

```bash
# Máquina
./m test
```

## Nomeie a política e leve a prova até o visor

**Em `src/Tarifa/Meter.cs`, substitua**

```csharp
public readonly record struct Amount(int Cents)
{
    public Amount WithVoucher() => new(Math.Max(0, Cents - (Cents >= 1600 ? 400 : 200)));
    public decimal InReais => Cents / 100m;
}
```

**Por**

```csharp
public readonly record struct Amount(int Cents)
{
    private const int DoubleVoucherAt = 1600;

    public Amount WithVoucher()
    {
        var discount = Cents >= DoubleVoucherAt ? 400 : 200;
        return new(Math.Max(0, Cents - discount));
    }

    public decimal InReais => Cents / 100m;
}
```

**Etapa `12n` · refatoração**

```bash
# Máquina
./m test
```

Confirme que a mudança de nomes preservou os 47 casos. A constante do teto e a do desconto hoje valem 1.600. Imagine que a cafeteria mantenha o acordo enquanto o estacionamento aumenta a diária. Dar nomes diferentes às duas decisões evita que mudem juntas por acidente.

## Trinta e um dias cabem em quantas datas?

O teste do capítulo 7 começa e termina à meia-noite. Agora o relógio do visor marca meio-dia e a entrada aconteceu exatamente 744 horas antes. Desenhe só o primeiro dia, um dia intermediário e o último. Quantos tetos você cobraria? Aplique o vale uma vez ao recibo inteiro.

**Pista opcional.** Reduza a permanência a 24 horas de meio-dia a meio-dia. Quantas datas do pátio receberam minutos pagos?

![Do meio-dia à meia-noite há uma parcela, depois trinta datas completas e mais uma parcela até o meio-dia, totalizando 32 tetos.](imagens/datas.png)

**Conferência.** A duração máxima continua sendo 31 vezes 24 horas. Do meio-dia do primeiro dia à meia-noite, mesmo retirando a tolerância, há tempo para o teto. Seguem trinta datas completas e mais uma manhã até o meio-dia. São 32 parcelas de R$ 16,00, ou R$ 512,00. Com o vale, R$ 508,00. O teste iniciado à meia-noite continua correto com 31 parcelas. O limite controla a duração da permanência. O cálculo corta a estadia pelas datas do pátio.

**Em `tests/Checks/ApiTests.cs`, substitua**

```csharp

    [Theory]
    [InlineData(41, true, 650, "P|006,50")]
    [InlineData(10, true, 0, "L|ISENTO ")]
```

**Por**

```csharp

    [Theory]
    [InlineData(101, true, 1200, "P|012,00")]
    [InlineData(101, false, 1600, "P|016,00")]
    [InlineData(1440, true, 2800, "P|028,00")]
    [InlineData(44640, false, 51200, "P|512,00")]
    [InlineData(44640, true, 50800, "P|508,00")]
    [InlineData(41, true, 650, "P|006,50")]
    [InlineData(10, true, 0, "L|ISENTO ")]
```

**Etapa `12f` · controles de integração**

```bash
# Máquina
./m build -warnaserror
./m test
```

Chegamos a 52 casos. O visor compara o pedido com e sem vale no mesmo horário e confirma a impressão da permanência de 24 horas. Os novos exemplos de integração já entram verdes porque a regra foi implementada no valor compartilhado.

## Uma duração ainda sabe em que dia o carro entrou?

A impressora da guarita parou. Um colega quer calcular no balcão uma permanência de 36 horas. Tentou passar a duração diretamente a `Price`. O visor mostrou R$ 16,00. Você assinaria esse recibo?

Uma única data pode cobrar no máximo R$ 16,00. Para atravessar datas, precisamos saber **quando** a permanência começou. Até uma hora pode ocupar duas datas. O método que recebe só a duração serve para os exercícios de uma diária. Vamos recusar pelo menos os pedidos que sabemos que não cabem nela e orientar quem tem as duas datas a chamar `Between`.

**Arquivo `tests/Checks/EdgeTests.cs`**

```csharp
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Tarifa;
using Xunit;

public class EdgeTests
{
    [Fact]
    public void DuracaoSemDataCabeEmUmDia()
    {
        var day = TimeSpan.FromDays(1);
        Assert.Equal(1600, Meter.Price(day));
        Assert.Throws<ArgumentOutOfRangeException>(() => Meter.Price(day.Add(TimeSpan.FromTicks(1))));
        Assert.Throws<ArgumentOutOfRangeException>(() => Meter.Quote(TimeSpan.MaxValue));
    }
}
```

**Etapa `12t` · vermelho**

```bash
# Máquina
./m only EdgeTests
```

Em 24 horas ainda esperamos o teto de uma diária nesse cálculo isolado. Acrescente um tick. O preço continuou no teto e a exceção esperada não veio. Essa falha ocorre antes de o teste chegar ao maior intervalo possível. Se você amostrar só um valor extremo, corre o risco de confundir o estouro de uma multiplicação com uma recusa intencional.

**Em `src/Tarifa/Meter.cs`, substitua**

```csharp
        ArgumentOutOfRangeException.ThrowIfLessThan(stay, TimeSpan.Zero);
```

**Por**

```csharp
        ArgumentOutOfRangeException.ThrowIfLessThan(stay, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(stay, TimeSpan.FromDays(1));
```

**Etapa `12u` · verde**

```bash
# Máquina
./m test
```

Agora `Quote` também respeita a guarda porque delega a `Price`. Os 53 casos passam. `Between` continua aceitando até 31 dias.

## O recibo depende de onde o servidor está?

Chegaram dois bilhetes da mesma entrada. Um diz `02:45` do dia 18 em UTC. O outro marca `23:45` do dia 17 na guarita, três horas atrás de UTC. Avance o relógio até um segundo depois da meia-noite da guarita. Em ambos, os dez minutos livres acabam às 23h55. Restam cinco minutos de uma data e um segundo da seguinte. Quanto vai para o papel?

São dois inícios de cobrança, R$ 6,00 em cada data. E se o bilhete trouxer apenas o horário e a data, sem dizer de qual relógio vieram? Não temos como escolher. Para esse pedido decidimos devolver `400`. O cliente deve indicar UTC com `Z` ou escrever o deslocamento em horas e minutos, como `-03:00`.

Conserve o primeiro teste. Acrescente os próximos dentro da mesma classe. Enviamos a entrada como texto para controlar exatamente o que atravessa o HTTP. Pedir ao serializador que forme a data para nós esconderia justamente a ausência que queremos investigar.

**Em `tests/Checks/EdgeTests.cs`, substitua**

```csharp
        Assert.Throws<ArgumentOutOfRangeException>(() => Meter.Quote(TimeSpan.MaxValue));
    }
}
```

**Por**

```csharp
        Assert.Throws<ArgumentOutOfRangeException>(() => Meter.Quote(TimeSpan.MaxValue));
    }

    private static readonly DateTimeOffset Noon =
        new(2026, 12, 17, 15, 0, 0, TimeSpan.Zero);

    private static async Task Check(DateTimeOffset exit, string entry,
        int? cents, string? line, bool voucher = false)
    {
        var ct = TestContext.Current.CancellationToken;
        using var host = new WebApplicationFactory<Program>();
        using var app = host.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
                services.AddSingleton<TimeProvider>(new FakeTimeProvider(exit))));
        using var client = app.CreateClient();
        using var response = await client.PostAsJsonAsync("/saidas", new { entry, voucher }, ct);
        if (cents is null)
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            return;
        }
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
        Assert.Equal(cents.Value, body.GetProperty("cents").GetInt32());
        Assert.Equal(line, body.GetProperty("line").GetString());
    }

    [Fact]
    public Task ExigeDeslocamento() =>
        Check(Noon, "2026-12-17T00:00:00", null, null);

    [Theory]
    [InlineData("2026-12-17T14:50:00Z", 0, "L|ISENTO ")]
    [InlineData("2026-12-17T14:49:59.9999999Z", 600, "P|006,00")]
    [InlineData("2026-12-17T15:00:00.0000001Z", null, null)]
    [InlineData("2026-11-16T15:00:00Z", 51200, "P|512,00")]
    [InlineData("2026-11-16T14:59:59.9999999Z", null, null)]
    public Task PreservaOTick(string entry, int? cents, string? line) =>
        Check(Noon, entry, cents, line);

    [Theory]
    [InlineData("2026-12-18T02:45:00Z")]
    [InlineData("2026-12-17T23:45:00-03:00")]
    public Task MesmaEntrada(string entry) =>
        Check(new(2026, 12, 18, 3, 0, 1, TimeSpan.Zero), entry, 1200, "P|012,00");

    [Theory]
    [InlineData(0, "2026-12-16T15:00:00Z", 2800, "P|028,00")]
    [InlineData(1, "2026-12-16T15:00:01Z", 3400, "P|034,00")]
    public Task TrintaESeisHoras(int second, string entry, int cents, string line) =>
        Check(new(2026, 12, 18, 3, 0, second, TimeSpan.Zero), entry, cents, line, true);
}
```

**Etapa `12i` · vermelho**

```bash
# Máquina
./m only EdgeTests
```

Procure `ExigeDeslocamento`. O servidor aceitou a entrada sem indicação de fuso. Ao receber um `DateTimeOffset` já convertido, perdemos a chance de perceber o que estava ausente. Deixe o texto na borda da aplicação até conferir sua forma. Só depois entregue o instante ao cálculo.

**Em `src/Booth/Program.cs`, substitua**

```csharp
public record Ticket(DateTimeOffset? Entry, bool Voucher = false);
```

**Por**

```csharp
public record Ticket(string? Entry, bool Voucher = false)
{
    public bool TryGetEntry(out DateTimeOffset instant)
    {
        var text = Entry;
        if (text?.EndsWith('Z') == true) text = text[..^1] + "+00:00";
        return DateTimeOffset.TryParseExact(text,
            ["yyyy-MM-dd'T'HH:mm:sszzz", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFzzz"],
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out instant);
    }
}
```

**Em `src/Booth/Program.cs`, substitua**

```csharp
    if (ticket.Entry is not { } entry) return Invalid();
```

**Por**

```csharp
    if (!ticket.TryGetEntry(out var entry)) return Invalid();
```

**Em `src/Booth/Program.cs`, substitua**

```csharp
    Results.Problem(statusCode: 400, title: "Informe uma entrada nas últimas 744 horas.");
```

**Por**

```csharp
    Results.Problem(statusCode: 400, title: "Informe data, hora e deslocamento nas últimas 744 horas.");
```

O `Z` e o deslocamento `+00:00` indicam o mesmo instante. A troca da terminação permite usar a mesma regra de leitura para os dois. O primeiro formato aceita segundos inteiros. O segundo conserva até sete casas de fração, o suficiente para o tick que separa a saída gratuita da primeira cobrança. O horário da guarita segue definido em `SplitDays`.

**Etapa `12j` · verde**

```bash
# Máquina
./m build -warnaserror
./m test
```

Confira os 63 casos. Em `TrintaESeisHoras`, os dois carros ficam exatamente o mesmo tempo. O primeiro sai à meia-noite. O segundo entra e sai um segundo mais tarde. Só o segundo ocupa a terceira data por um segundo. Partindo dos mesmos dois tetos e do mesmo desconto de R$ 4,00, ele paga R$ 34,00 em lugar de R$ 28,00. Essa diferença explica por que pedir 36 horas a `Price` era uma pergunta incompleta.

**Um instante no futuro.** Para uma saída às 15h em UTC, a entrada `15:00:00.0000001Z` é um tick posterior. A duração é negativa. Em uma cópia do projeto, troque só a primeira guarda de `Between` por `ArgumentOutOfRangeException.ThrowIfLessThan((int)elapsed.TotalMinutes, 0);`. Rode `./m only WindowTests` e `./m only EdgeTests`. Qual das duas classes distingue a troca?

**Resposta comentada.** A entrada um minuto no futuro continua recusada. Já a fração negativa de minuto vira zero na conversão para inteiro. A API aceita o bilhete como gratuito. `PreservaOTick` detecta 200 onde exigia 400. Restaure a comparação entre durações e confirme que as duas classes passam.

**Experimento.** Imagine que o sistema de uma cancela só guarde segundos inteiros. Recebeu `14:49:59.9999999Z` e arredondou para cima. O relógio da guarita ficou em `14:50:00Z`. Com a saída às 15h, qual motorista acaba de ganhar uma cortesia?

Faça o erro aparecer em uma cópia. Antes de `var amount = desk.Now(entry)` em `src/Booth/Program.cs`, insira estas duas linhas.

```csharp
        var fraction = entry.Ticks % TimeSpan.TicksPerSecond;
        if (fraction != 0) entry = entry.AddTicks(TimeSpan.TicksPerSecond - fraction);
```

Rode `./m only EdgeTests`. Procure duas falhas em `PreservaOTick`. Um pedido que custava R$ 6,00 entrou na tolerância. Outro que já tinha ultrapassado 744 horas foi aceito. O mesmo arredondamento alterou o preço de um bilhete e a validade de outro. Retire as duas linhas, rode `./m test` e confira a recuperação antes de preparar a imagem.

## O ponto que veio sozinho

O fabricante da cancela combinou um formato com a equipe. Os segundos são obrigatórios. Se houver um ponto a seguir, deve haver de um a sete dígitos de fração. O equipamento pode escrever `Z` ou um deslocamento com sinal, duas casas de hora, dois-pontos e duas casas de minuto. Esse é o contrato desta integração. Outra API poderia aceitar mais grafias.

Há um caso específico na [seção 4.3 da RFC 3339](https://www.rfc-editor.org/rfc/rfc3339.html#section-4.3). Em `14:50:00-00:00`, conhecemos o instante em UTC, embora o remetente não informe seu deslocamento local. O Tarifa aceita esse bilhete. Para calcular o preço, o que importa é o instante e a virada de data segue o relógio fixo da guarita. Já para auditar em qual horário local o equipamento registrou a entrada, teríamos de preservar essa distinção antes de converter o texto em `DateTimeOffset`. O instante sozinho não revela o que o fabricante sabia.

O fabricante enviou `14:50:00.Z`. O que você espera de um método chamado `TryParseExact`? Antes de olhar a implementação, peça também duas grafias abreviadas de deslocamento. Mantenha todos os bilhetes dentro da janela de tempo. Assim, um `400` não virá de uma permanência longa demais.

**Em `tests/Checks/EdgeTests.cs`, substitua**

```csharp
    [Fact]
    public Task ExigeDeslocamento() =>
```

**Por**

```csharp
    [Theory]
    [InlineData("2026-12-17T14:50:00.Z", null, null)]
    [InlineData("2026-12-17T14:50:00+0000", null, null)]
    [InlineData("2026-12-17T14:50:00+0:00", null, null)]
    [InlineData("2026-12-17T14:50:00.00000000Z", null, null)]
    [InlineData("2026-12-17T14:50:00.0Z", 0, "L|ISENTO ")]
    [InlineData("2026-12-17T11:49:59.9-03:00", 600, "P|006,00")]
    public Task FormatoDoBilhete(string entry, int? cents, string? line) =>
        Check(Noon, entry, cents, line);

    [Fact]
    public Task ExigeDeslocamento() =>
```

**Etapa `12k` · vermelho**

```bash
# Máquina
./m only EdgeTests
```

Procure três respostas `OK` no lugar de `BadRequest`. No .NET 10 da bancada, o formato com `FFFFFFF` deixa passar o ponto sem dígitos e o conversor aceita tanto `+0000` quanto `+0:00`. Oito dígitos de fração já são recusados. Os [formatos personalizados de data e hora](https://learn.microsoft.com/en-us/dotnet/standard/base-types/custom-date-and-time-format-strings) descrevem os especificadores. O ensaio mostra por que ainda precisamos conferir o formato que prometemos aceitar.

Se as abreviações forem legítimas no equipamento, vale renegociar a documentação e guardar os exemplos como casos de sucesso. Aqui a equipe quer detectar um equipamento mal configurado logo na entrada. Vamos separar duas perguntas. O texto obedece ao desenho combinado? A data existe? Uma expressão regular responde à primeira. A conversão ainda responde à segunda. Por exemplo, `2026-02-30` tem a disposição correta dos caracteres, mas fevereiro não chega a esse dia.

**Em `src/Booth/Program.cs`, substitua**

```csharp
public record Ticket(string? Entry, bool Voucher = false)
{
    public bool TryGetEntry(out DateTimeOffset instant)
    {
        var text = Entry;
```

**Por**

```csharp
public partial record Ticket(string? Entry, bool Voucher = false)
{
    [System.Text.RegularExpressions.GeneratedRegex(
        @"\A[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}" +
        @"(?:\.[0-9]{1,7})?(?:Z|[+-][0-9]{2}:[0-9]{2})\z")]
    private static partial System.Text.RegularExpressions.Regex EntryShape();

    public bool TryGetEntry(out DateTimeOffset instant)
    {
        instant = default;
        var text = Entry;
        if (text is null || !EntryShape().IsMatch(text)) return false;
```

Os marcadores `\A` e `\z` exigem que a correspondência ocupe o texto inteiro. Leia o primeiro grupo `(?:...)?` como uma parte opcional. Se o ponto aparecer, `[0-9]{1,7}` exige ao menos um dígito e aceita até sete. O último grupo escolhe entre `Z` e o deslocamento completo. O [gerador de expressões regulares do .NET](https://learn.microsoft.com/en-us/dotnet/standard/base-types/regular-expression-source-generators) implementa o método parcial na compilação. Por isso o registro também passa a ser `partial`. Atribuímos `default` ao parâmetro de saída para que a recusa antecipada tenha um valor definido.

**Etapa `12l` · verde**

```bash
# Máquina
./m build -warnaserror
./m test
```

Confira os 69 casos. A linha com `.0Z` preserva o preço zero. A outra escreve o relógio do pátio e antecipa a entrada em um décimo de segundo. O valor de R$ 6,00 garante que a mudança ainda distingue os dois lados da tolerância. Eliminar toda fração resolveria os três casos vermelhos e quebraria esses controles.

## Da bancada à imagem de execução

Até aqui a fábrica usou a aplicação em memória. Vamos conferir uma compilação Release e a comunicação entre processos. O contexto de construção leva apenas os arquivos necessários para a aplicação. A primeira imagem compila, a segunda recebe o resultado e executa com o usuário da imagem indicado por `APP_UID`.

**Arquivo `.dockerignore`**

```text
**
!global.json
!src/
src/**
!src/Tarifa/
!src/Booth/
src/*/**
!src/Tarifa/*.csproj
!src/Tarifa/*.cs
!src/Booth/*.csproj
!src/Booth/*.cs
```

**Arquivo `Dockerfile`**

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /work
COPY global.json .
COPY src/Tarifa/*.csproj src/Tarifa/
COPY src/Booth/*.csproj src/Booth/
RUN dotnet restore src/Booth
COPY src/Tarifa/*.cs src/Tarifa/
COPY src/Booth/*.cs src/Booth/
RUN dotnet publish src/Booth --no-restore -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
COPY --from=build /out .
USER $APP_UID
ENTRYPOINT ["dotnet", "Booth.dll"]
```

**Arquivo `compose.rede.yaml`**

```yaml
services:
  api:
    build: .
    environment:
      ASPNETCORE_HTTP_PORTS: 8080
  client:
    build: ./dev
    depends_on: [api]
    volumes:
      - ./scripts/rede.sh:/proof/rede.sh:ro
    command: ["bash", "/proof/rede.sh"]
networks:
  default:
    internal: true
```

O cliente usa o mesmo ambiente de ferramentas do início do livro. As duas primeiras saídas simulam entradas recentes em UTC com terminações `Z` e `-00:00`. As duas devem cair na tolerância. Os horários vêm de chamadas separadas a `date`, então a prova compara a faixa de preço e a grafia aceita, sem exigir instantes idênticos. A rede interna não publica portas. O nome `api` identifica o servidor nessa rede. Iniciar dois processos em ordem não garante que o segundo já encontre o primeiro escutando. Por isso o cliente repete o pedido de prontidão se encontrar a porta fechada.

**Arquivo `scripts/rede.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail
base=http://api:8080
curl -fsS --retry 12 --retry-delay 1 --retry-connrefused --max-time 5 "$base/pronto" |
    jq -e '.service == "tarifa"'

quote() {
    local code
    code=$(curl -sS --max-time 5 -o /tmp/receipt -w '%{http_code}' -H "Content-Type: application/json" \
        -d "{\"entry\":\"$1\",\"voucher\":true}" "$base/saidas")
    if [[ $code != 200 ]]; then
        echo "Saída válida recebeu $code, esperava 200." >&2
        return 1
    fi
    cat /tmp/receipt
}

quote "$(date -u -d '1 minute ago' +%FT%TZ)" |
    jq -e '.cents == 0 and .line == "L|ISENTO "'
quote "$(date -u -d '1 minute ago' +%FT%T-00:00)" |
    jq -e '.cents == 0 and .line == "L|ISENTO "'
quote "$(date -u -d '36 hours ago' +%FT%TZ)" |
    jq -e '{
        "2800":"P|028,00", "3400":"P|034,00", "3650":"P|036,50",
        "3900":"P|039,00", "4150":"P|041,50", "4400":"P|044,00"
    } as $receipt |
    (.cents | type) == "number" and (.line | type) == "string" and
    .line == $receipt[.cents | tostring]'

code=$(curl -sS --max-time 5 -H "Content-Type: application/json" \
    -D /tmp/headers -o /tmp/problem -w '%{http_code}' -d '{}' "$base/saidas")
test "$code" = 400 || { echo "Bilhete sem entrada recebeu $code, esperava 400." >&2; exit 1; }
grep -Eiq '^Content-Type:[[:blank:]]*application/problem[+]json([;[:space:]]|$)' /tmp/headers ||
    { echo 'Confira o tipo de conteúdo do problema HTTP.' >&2; exit 1; }
jq -e '.status == 400' /tmp/problem
echo "Imagem verificada pela rede."
```

Uma resposta 201 também faria `curl -f` terminar com sucesso. O cliente guarda o corpo e compara o status com 200 antes de interpretar a tarifa. Para o bilhete sem entrada, confere o 400, o tipo `application/problem+json` e o campo `status`.

O relógio agora é real. Um minuto cabe na tolerância. Em 36 horas há tempo pago para atingir pelo menos dois tetos e, conforme a hora inicial, ocupar parte de uma terceira data. Se houver três datas, a central é completa e as duas pontas juntas têm quase doze horas pagas. Pelo menos uma ponta atinge o teto. Partimos de 3.200 menos 400 e admitimos ainda uma parcela de 600, 850, 1.100, 1.350 ou 1.600. A rede verifica se o valor e a linha formam um par permitido. Uma resposta constante de R$ 28,00 com a impressão correspondente passaria nessa amostra de 36 horas. O segundo caso de `TrintaESeisHoras`, com o relógio parado, a rejeita. Esta prova depende apenas de os dois containers usarem o mesmo relógio e de os pedidos terminarem em poucos segundos. Usamos `jq -e` para transformar uma comparação falsa em erro do processo.

O atendente poderia ver 3.650 centavos na tela e imprimir `P|034,00`. O valor está na lista permitida e a impressão começa com `P|`. Ainda assim o recibo está errado. A tabela exige o par completo e associa 3.650 a `P|036,50`. Para experimentar, troque só essa combinação num exemplo de mesa. No teste de rede a hora real pode escolher outro par.

**Experimento no cálculo.** Limite temporariamente a soma em `Between` a `31 * DailyCap` usando `Math.Min`. Compare `WindowTests` e `ApiTests`. O início à meia-noite ainda passa. A estadia de meio-dia a meio-dia denuncia a perda de uma parcela. Restaure a soma e rode o conjunto inteiro.

```bash
# Máquina
(
  set -eu
  id=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
  project="tarifa-ensaio-${id:?}"
  echo "Ensaio $project"
  trap 'docker compose -p "$project" -f compose.rede.yaml down --volumes --rmi local' EXIT
  docker compose -p "$project" -f compose.rede.yaml up --build --abort-on-container-exit --exit-code-from client
)
```

A opção `--exit-code-from client` propaga o resultado do cliente. Ao terminar, o Compose para a API. Confira a saída do bloco com `echo $?` logo em seguida. Espere zero e a mensagem “Imagem verificada pela rede.”. O `trap` remove os recursos desse ensaio, incluindo as imagens locais geradas por ele. A bancada de estudo continua de pé.

**Em `m`, substitua**

```bash
        dev dotnet test --project tests/Checks --filter-class "$1" --minimum-expected-tests 1 ;;
    watch) fixed "$@"; dev dotnet watch --project src/Booth run --no-launch-profile -- --urls http://0.0.0.0:5540 ;;
    help|-h|--help)
        cat <<'HELP'
```

**Por**

```bash
        dev dotnet test --project tests/Checks --filter-class "$1" --minimum-expected-tests 1 ;;
    watch) fixed "$@"; dev dotnet watch --project src/Booth run --no-launch-profile -- --urls http://0.0.0.0:5540 ;;
    wire) fixed "$@"
        id=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
        project="tarifa-rede-${id:?}"
        echo "Ensaio $project" >&2
        lab() { docker compose -p "$project" -f compose.rede.yaml "$@"; }
        trap 'lab down --volumes --rmi local' EXIT
        lab up --build --abort-on-container-exit --exit-code-from client ;;
    help|-h|--help)
        cat <<'HELP'
```

**Em `m`, substitua**

```bash
  only Classe         Executar uma classe e exigir pelo menos um teste
  watch               Iniciar a API com recarga na porta interna 5540
HELP
        ;;
```

**Por**

```bash
  only Classe         Executar uma classe e exigir pelo menos um teste
  watch               Iniciar a API com recarga na porta interna 5540
  wire                Conferir a imagem Release em uma rede isolada
HELP
        ;;
```

**Etapa `12p` · imagem**

```bash
# Máquina
./m help
./m wire
./m down
```

O atalho gera um identificador aleatório em um container temporário do SDK, sem rede. O nome impresso identifica o ensaio para localizar os recursos se houver uma interrupção. A função `lab` repete as opções comuns. O `trap` pede a limpeza ao sair, inclusive diante de erro normal do comando. Para retomar, use `./m up` e `./m test`. Se quiser descartar também o cache de estudo, confirme o projeto e execute `docker compose down --volumes` na raiz dele. Isso exigirá novos downloads.

## Confira sua solução

- Seu primeiro teste falhou por uma diferença de preço que você consegue explicar?
- A igualdade e um valor maior recebem o mesmo desconto? Um recibo abaixo da fronteira continua recebendo o antigo?
- O preço de quem não apresentou o vale permaneceu intacto? O papel acompanha o líquido?
- Durante a refatoração, você conseguiu deixar as expectativas quietas?

**Resposta comentada.** Quem começou em 3.200 pode ter escrito `>` e esquecido a igualdade. Quem começou em 1.600 pode ter escrito `==` e esquecido uma segunda data. Os dois primeiros passos servem. A qualidade da sequência aparece na escolha do próximo caso.

Lia voltou à guarita. Entrou às oito e saiu às oito e dez. O primeiro teste do livro continua passando. Leia-o outra vez ao lado do seu último exemplo. Agora você consegue contar duas decisões de negócio que sobreviveram à mudança de nomes, à chegada da API e à impressora antiga.

[Voltar ao sumário](Sum%C3%A1rio.md)
