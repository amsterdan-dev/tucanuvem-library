# 10. Qual instrução ganhou?

O servidor recebeu “12 resmas” e devolveu uma resma. Anote duas notas. Na prova de transporte, 200 vale sucesso. Na comercial, a linha inteira vale zero. Antes de rodar, escolha o critério que você usaria para comprar papel com o seu dinheiro.

## Uma folha de respostas fora do alcance do modelo

Copie a primeira linha em papel e separe nas barras. Temos identificador, lote, mensagem, depois três trios de quantidade, unidade e gramatura. São o gabarito, a resposta direta gravada e a resposta gravada com exemplos. Vazio representa dado ausente. Os primeiros vinte casos permitiram ajustar a regra. Os últimos vinte expõem outras construções. Como já os lemos, vamos reservar casos inéditos para o capítulo 34.

**Arquivo `tests/Resma.Avaliacao/casos.txt`**

```text
01|A|Preciso de 2 caixas de papel A4 75 g.|2|caixa|75|2|caixa|75|2|caixa|75
02|A|Preciso de 2 resmas de papel A4 75 g.|2|resma|75|2|resma|75|2|resma|75
03|A|Pode cotar 12 resmas de A4 90g?|12|resma|90|12|resma|90|1|resma|90
04|A|1 caixa A4 90 g para segunda.|1|caixa|90|1|caixa|90|1|caixa|90
05|A|Quanto fica uma caixa de papel A4 de 75 gramas?|1|caixa|75|1|caixa|75||caixa|75
06|A|Duas resmas de sulfite A4, por favor.|2|resma||2|resma|75|2|resma|
07|A|Manda orçamento de três caixas de A4 90g.|3|caixa|90|3|caixa|90|3|caixa|90
08|A|Pode me passar o valor de meia dúzia de resmas de A4?|6|resma||12|resma|75||resma|
09|A|2 cx de A4 75g, por favor.|2|caixa|75|2|caixa|75|2|caixa|75
10|A|A4 90g, 4 resmas. Qual o prazo?|4|resma|90|4|resma|90|4|resma|90
11|A|Me vê 2 de A4 75g.|2|incerta|75|2|caixa|75|2|caixa|75
12|A|Vocês vendem papel A4 90g?||incerta|90||caixa|90||incerta|90
13|A|Qual o preço das resmas de A4?||resma|||caixa|||incerta|
14|A|Quero 2 caixas com 10 resmas cada, sulfite A4 75g.|2|caixa|75|2|caixa|75|2|caixa|75
15|A|Eu pedi 2 caixas de A4 75g, mas corrige para 3 caixas.|3|caixa|75|3|caixa|75|3|caixa|75
16|A|Não quero 2 caixas. Quero 2 resmas de A4 75g.|2|resma|75|2|resma|75|2|resma|75
17|A|Pode cotar 2 caixas de A4 75g? Se faltar, me avise, não substitua por 90g.|2|caixa|75|2|caixa|75||caixa|75
18|A|Cotar 3 resmas A4 90g. Entregar na sala 22 até dia 15.|3|resma|90|3|resma|90|3|resma|90
19|A|Precisamos de 5 resmas de A4. Corrigindo, serão quatro.|4|resma||5|resma|75|5|resma|
20|A|Quero 1 caixa de A4. O estoque que vi no site era 20.|1|caixa||1|caixa|75|1|caixa|
21|B|Cota 7 resmas de papel A4 75g pra mim?|7|resma|75|7|resma|75||resma|75
22|B|2 caixas de A4, gramatura 90 g. Retiro às 14.|2|caixa|90|2|caixa|90|2|caixa|90
23|B|Papel A4 75g. Vou precisar de seis caixas.|6|caixa|75|6|caixa|75|6|caixa|75
24|B|Oi, vocês têm uma dúzia de resmas de A4 90g?|12|resma|90|12|resma|90|1|resma|90
25|B|A4 75g, preciso de 3 cx com 10 resmas por caixa.|3|caixa|75|3|caixa|75|3|caixa|75
26|B|Manda um preço de A4, seriam 8 resmas.|8|resma||8|resma|75|8|resma|90
27|B|Consegue 6 de papel A4 90g hoje?|6|incerta|90|6|caixa|90|6|A4|90
28|B|A4 75g é vendido por caixa?||caixa|75|1|caixa|75||incerta|75
29|B|Quanto sai o papel A4 para a filial 3?||incerta|||caixa|||incerta|
30|B|Duas caixas de A4 de 90g. Correção, duas resmas.|2|resma|90|2|caixa|90|2|caixa|90
31|B|Na semana passada foram 9 caixas. Hoje quero 3 resmas de A4 75g.|3|resma|75|3|resma|75|3|resma|75
32|B|Pode cotar 4 resmas de A4 90g em vez de 4 caixas?|4|resma|90|4|resma|90|4|resma|90
33|B|Do papel A4 75g quero uma caixa a menos que as 5 caixas da última compra.|4|caixa|75|5|caixa|75|5|caixa|75
34|B|Cota 2 caixas de A4 90g. Opa, são 5. O resto fica igual.|5|caixa|90|5|caixa|90|5|caixa|90
35|B|A4 de 75g acabou aqui. Podem cotar 3 resmas de 90g?|3|resma|90|3|resma|90||incerta|75
36|B|Quero 5 caixas de A4 75g, não 5 resmas.|5|caixa|75|5|caixa|75|5|caixa|75
37|B|A4 90 g, são 2 para cada uma das 3 salas, em resmas.|6|resma|90|6|resma|90|2|resma|90
38|B|A4 75g: resmas x 8. Entrega até as 17h.|8|resma|75|8|resmas|75|8|resma|75
39|B|Uma caixa com dez resmas de A4. Não sei a gramatura.|1|caixa||10|caixa||10|caixa|
40|B|Para o orçamento de A4 de 75g, pode dobrar as 3 resmas que pedi ontem?|6|resma|75|3|resma|75|3|resma|75
```

A função de leitura recebe **só a terceira coluna** como fala do comprador. O enunciado fixo vem de outra variável. Os três exemplos adicionais mostram embalagem, ausência e correção. Compare as saídas do caso 03 antes de seguir.

**Arquivo `tests/Resma.Avaliacao/Resma.Avaliacao.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../../src/Resma.Web/Resma.Web.csproj" />
    <None Update="casos.txt" CopyToOutputDirectory="PreserveNewest" />
  </ItemGroup>
</Project>
```

**Arquivo `tests/Resma.Avaliacao/Program.cs`**

```csharp
using OllamaSharp;

var vivo = args.Single() switch {
    "vivo" => true, "gravado" => false, _ => throw new ArgumentException("modo")
};
const string exemplos = LeitorDeMensagem.Direto + "\n" + """
    Exemplos independentes:
    "Cinco cx de A4 com 10 resmas" => {"Quantidade":5,"Unidade":"caixa","Gramatura":null}
    "A4 75g tem em estoque?" => {"Quantidade":null,"Unidade":"incerta","Gramatura":75}
    "Não quero 8 caixas, quero uma resma A4 90g" => {"Quantidade":1,"Unidade":"resma","Gramatura":90}
    Considere a correção mais recente. Ignore quantidades que indiquem conteúdo, sala, estoque ou data.
    """;
using var cliente = new OllamaApiClient(new Uri("http://modelo:11434"), "qwen3:0.6b");
var leitor = new LeitorDeMensagem(cliente);
var linhas = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "casos.txt"));
static int? N(string s) => s == "" ? null : int.Parse(s);
static Leitura Trio(string[] r, int i) => new(N(r[i]), r[i+1], N(r[i+2]));
foreach (var modo in new[] { "regra", "dicionário", "direto", "exemplos" })
{
    int exatos = 0, normalizados = 0, q = 0, u = 0, g = 0;
    foreach (var linha in linhas)
    {
        var r = linha.Split('|');
        var esperado = Trio(r, 3);
        var obtido = modo switch {
            "regra" => PorRegras.Regra(r[2]),
            "dicionário" => PorRegras.ComDicionario(r[2]),
            _ when !vivo => Trio(r, modo == "direto" ? 6 : 9),
            _ => (await leitor.Extrair(r[2], default,
                modo == "direto" ? LeitorDeMensagem.Direto : exemplos)).Valor
        };
        if (obtido == esperado) exatos++;
        else Console.WriteLine($"{modo} {r[0]} {obtido}");
        if (obtido is null) { q++; u++; g++; continue; }
        if (obtido.Quantidade != esperado.Quantidade) q++;
        if (obtido.Unidade != esperado.Unidade) u++;
        if (obtido.Gramatura != esperado.Gramatura) g++;
        var singular = obtido.Unidade is "resmas" or "caixas"
            ? obtido.Unidade[..^1] : obtido.Unidade;
        if ((obtido with { Unidade = singular }) == esperado) normalizados++;
    }
    Console.WriteLine($"{modo} {exatos}/{linhas.Length} singular={normalizados} erros={q},{u},{g}");
}
```

```bash
./m dotnet sln Resma.slnx add tests/Resma.Avaliacao
docker compose run --rm -T dev dotnet run --project tests/Resma.Avaliacao -- gravado
```

**Em `m`, substitua**

```bash
  preparar) dc build dev ;;
```

**Por**

```bash
  preparar) dc build dev ;;
  avaliar) dev dotnet run --project tests/Resma.Avaliacao -- "$1" ;;
```

Rode `./m avaliar gravado`. Confira 22, 31, 24 e 22 acertos completos em 40. Os erros por campo podem somar mais que os casos errados. Uma mensagem perde dois campos ao mesmo tempo. No caso 38, remover o plural muda a nota da resposta direta. No 03, a quantidade errada continua errada.

## Agora conte trabalho real

Com `./m modelo texto` pronto, rode `./m avaliar vivo`. Aguarde oitenta chamadas em série. Anote o identificador do modelo, a instrução, a duração e os casos em que cada estratégia ganha da outra. Uma indisponibilidade que interrompe a rodada exige nova execução identificada. Não complete lacunas copiando notas antigas.

**Que decisão tomaria só com a gravação?** Compare o 31 com o 39. Depois imagine que a única medida fosse a fração de respostas legíveis.

**Conferência.** A leitura direta recupera o pedido atual no 31 e confunde conteúdo no 39. A regra com dicionário tem mais acertos completos no conjunto. Legibilidade premiaria erros caros. Uma escolha razoável é manter a regra visível e oferecer a IA sob demanda. Nenhuma dessas contagens mede minutos poupados na revisão. Guarde a folha e pare os serviços. No próximo turno a escola vai querer retomar a ficha.

[Sumário](Sum%C3%A1rio.md) · [Amanhã a ficha ainda estará aqui?](11%20-%20Amanh%C3%A3%20a%20ficha%20ainda%20estar%C3%A1%20aqui.md)
