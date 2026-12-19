# 12. A última mudança do turno

Nando acabou de voltar da cafeteria com uma mudança.

> A partir de R$ 16,00 de valor bruto no recibo, o vale passa a dar R$ 4,00 de desconto. Abaixo disso continua valendo R$ 2,00. As demais condições permanecem.

**Pare aqui.** Escreva o primeiro exemplo sem olhar a solução e sem editar a implementação. Rode-o. Anote o nome do teste, o esperado, o observado e a decisão que a diferença obriga a tomar. Se ele passar, explique por que o programa antigo já atende àquele caso e escolha outro. Faça a sua tentativa até chegar ao verde. Guarde-a fora do projeto para comparar com o caminho abaixo.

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

Aplique a mudança de nomes e rode os 47 casos. A constante do teto e a do desconto hoje valem 1.600. Imagine que a cafeteria mantenha o acordo enquanto o estacionamento aumenta a diária. Dar nomes diferentes às duas decisões evita que mudem juntas por acidente.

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

**Etapa `12f` · refatoração**

```bash
# Máquina
./m build -warnaserror
./m test
```

Fechamos com 52 casos. O visor compara o pedido com e sem vale no mesmo horário e confirma a impressão da permanência de 24 horas. Os novos exemplos de integração já entram verdes porque a regra foi implementada no valor compartilhado.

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

O cliente usa o mesmo ambiente de ferramentas do início do livro. A rede interna não publica portas. O nome `api` identifica o servidor nessa rede. Iniciar dois processos em ordem não garante que o segundo já encontre o primeiro escutando. Por isso o cliente repete o pedido de prontidão se encontrar a porta fechada.

**Arquivo `scripts/rede.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail
base=http://api:8080
curl -fsS --retry 12 --retry-delay 1 --retry-connrefused --max-time 5 "$base/pronto" |
    jq -e '.service == "tarifa"'

quote() {
    curl -fsS --max-time 5 -H "Content-Type: application/json" \
        -d "{\"entry\":\"$1\",\"voucher\":true}" "$base/saidas"
}

quote "$(date -u -d '1 minute ago' +%FT%TZ)" |
    jq -e '.cents == 0 and .line == "L|ISENTO "'
quote "$(date -u -d '36 hours ago' +%FT%TZ)" |
    jq -e '{
        "2800":"P|028,00", "3400":"P|034,00", "3650":"P|036,50",
        "3900":"P|039,00", "4150":"P|041,50", "4400":"P|044,00"
    } as $receipt |
    (.cents | type) == "number" and (.line | type) == "string" and
    .line == $receipt[.cents | tostring]'

code=$(curl -sS --max-time 5 -H "Content-Type: application/json" \
    -o /tmp/problem -w '%{http_code}' -d '{}' "$base/saidas")
test "$code" = 400
jq -e '.status == 400' /tmp/problem
echo "Imagem verificada pela rede."
```

O relógio agora é real. Um minuto cabe na tolerância. Em 36 horas há tempo pago para atingir pelo menos dois tetos e, conforme a hora inicial, ocupar parte de uma terceira data. Se houver três datas, a central é completa e as duas pontas juntas têm quase doze horas pagas. Pelo menos uma ponta atinge o teto. Partimos de 3.200 menos 400 e admitimos ainda uma parcela de 600, 850, 1.100, 1.350 ou 1.600. A tabela exata com horário fixo permanece na suíte. Esta prova depende apenas de os dois containers usarem o mesmo relógio e de os pedidos terminarem em poucos segundos. Usamos `jq -e` para transformar uma comparação falsa em erro do processo.

O atendente poderia ver 3.650 centavos na tela e imprimir `P|034,00`. O valor está na lista permitida e a impressão começa com `P|`. Ainda assim o recibo está errado. A tabela exige o par completo e associa 3.650 a `P|036,50`. Para experimentar, troque só essa combinação num exemplo de mesa. No teste de rede a hora real pode escolher outro par.

**Experimento no cálculo.** Limite temporariamente a soma em `Between` a `31 * DailyCap` usando `Math.Min`. Compare `WindowTests` e `ApiTests`. O início à meia-noite ainda passa. A estadia de meio-dia a meio-dia denuncia a perda de uma parcela. Restaure a soma e rode o conjunto inteiro.

```bash
# Máquina
docker compose -p tarifa-ensaio -f compose.rede.yaml up --build --abort-on-container-exit --exit-code-from client
docker compose -p tarifa-ensaio -f compose.rede.yaml down --volumes --rmi local
```

Reserve esse nome para o ensaio. O primeiro comando propaga o código do cliente e para a API ao terminar. Procure “Imagem verificada pela rede.” e saída zero. O segundo retira os recursos desse ensaio, incluindo as imagens locais geradas por ele. A bancada de estudo continua de pé.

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
        lab() { docker compose -p "tarifa-rede-$$" -f compose.rede.yaml "$@"; }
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

O atalho inclui o identificador do processo no nome do projeto. A função `lab` repete as opções comuns. O `trap` pede a limpeza ao sair, inclusive diante de erro normal do comando. Para retomar, use `./m up` e `./m test`. Se quiser descartar também o cache de estudo, confirme o projeto e execute `docker compose down --volumes` na raiz dele. Isso exigirá novos downloads.

## Confira sua solução

- Seu primeiro teste falhou por uma diferença de preço que você consegue explicar?
- A igualdade e um valor maior recebem o mesmo desconto? Um recibo abaixo da fronteira continua recebendo o antigo?
- O preço de quem não apresentou o vale permaneceu intacto? O papel acompanha o líquido?
- Durante a refatoração, você conseguiu deixar as expectativas quietas?

**Resposta comentada.** Quem começou em 3.200 pode ter escrito `>` e esquecido a igualdade. Quem começou em 1.600 pode ter escrito `==` e esquecido uma segunda data. Os dois primeiros passos servem. A qualidade da sequência aparece na escolha do próximo caso.

Lia voltou à guarita. Entrou às oito e saiu às oito e dez. O primeiro teste do livro continua passando. Leia-o outra vez ao lado do seu último exemplo. Agora você consegue contar duas decisões de negócio que sobreviveram à mudança de nomes, à chegada da API e à impressora antiga.

[Voltar ao sumário](Sum%C3%A1rio.md)
