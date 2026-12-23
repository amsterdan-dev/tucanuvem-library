# 12. Quanto custa mudar um recibo

Paulo coloca um recibo na mesa e circula “4280 centavos”.

— A contabilidade pediu “R$ 42,80”. Vai ser preciso mudar a importação?

Antes de olhar a solução, liste os arquivos que espera tocar. Separe produção, testes e ferramentas de estudo. Depois faça uma segunda previsão. Se o importador puder consultar o SQLite diretamente, qual teste vai impedir a primeira referência indevida?

## Troque uma implementação

Guarde o emissor anterior. O contrato continua sendo texto. Use centavos inteiros, divida por cem para obter reais e formate o resto com dois algarismos. Os valores das despesas são positivos. `FormattableString.Invariant` deixa a saída independente da cultura configurada no computador.

**Arquivo `src/Infra/DecimalBrasileiro.cs`**

```csharp
using Aplicacao.Comprovantes;
using Dominio;

namespace Infra;

public sealed class DecimalBrasileiro : IEmissor
{
    public string Formatar(Lancamento item) => FormattableString.Invariant(
        $"Despesa {item.Codigo} | R$ {item.Centavos / 100},{item.Centavos % 100:00}");
}
```

**Em `src/Api/Program.cs`, substitua**

```csharp
builder.Services.AddScoped<Extrato>();
builder.Services.AddScoped<IFonte, Pagamentos>();
builder.Services.AddSingleton<IEmissor, Simples>();
builder.Services.AddScoped<Emitir>();
var app = builder.Build();
```

**Por**

```csharp
builder.Services.AddScoped<Extrato>();
builder.Services.AddScoped<IFonte, Pagamentos>();
builder.Services.AddSingleton<IEmissor, DecimalBrasileiro>();
builder.Services.AddScoped<Emitir>();
var app = builder.Build();
```

Faça a troca no serviço e rode `./m only EmitirTests` antes de mexer no teste. O pedido de Rui continua valendo 15.500 centavos. A comparação do recibo por HTTP agora falha porque a frase entregue ao leitor mudou. Ajuste essa expectativa. A prova que instancia o emissor antigo diretamente ainda espera centavos e deve continuar passando.

**Em `tests/Checks/EmitirTests.cs`, substitua**

```csharp
        Assert.Equal("Despesa 42 | 15500 centavos", await outro.GetStringAsync(deRui, ct));
```

**Por**

```csharp
        Assert.Equal("Despesa 42 | R$ 155,00", await outro.GetStringAsync(deRui, ct));
```

**Arquivo `tests/Checks/FormatoTests.cs`**

```csharp
using Dominio;
using Infra;
using Xunit;

public class FormatoTests
{
    [Theory]
    [InlineData(1, "0,01")]
    [InlineData(100, "1,00")]
    [InlineData(101, "1,01")]
    public void PreservaDuasCasas(int valor, string esperado)
    {
        var texto = new DecimalBrasileiro().Formatar(new Lancamento(41, valor));
        Assert.Equal($"Despesa 41 | R$ {esperado}", texto);
    }

    [Fact]
    public async Task HostEscolheuNovoFormato()
    {
        using var host = new Cenario();
        using var http = host.Cliente();
        var ct = TestContext.Current.CancellationToken;
        using var r = await http.PostAsync("/despesas/41/reembolsos", null, ct);
        r.EnsureSuccessStatusCode();
        var texto = await http.GetStringAsync("/meus-reembolsos/41/comprovante", ct);
        Assert.Equal("Despesa 41 | R$ 42,80", texto);
    }
}
```

```bash
# Máquina
./m only FormatoTests
./m only EmitirTests
```

A comparação das duas etapas mostra dois arquivos de produção em `src`. Entrou `DecimalBrasileiro.cs` e mudou uma ligação em `Program.cs`. A classe de teste nova protege tanto o formato quanto a implementação escolhida pela API. `Simples` continua testado. Quem pede a segunda via percebe a mudança. Se um consumidor interpretasse a frase automaticamente, precisaríamos tratar a compatibilidade desse consumidor.

## Verifique as setas

**Arquivo `tests/Checks/MapaTests.cs`**

```csharp
using System.Xml.Linq;
using Aplicacao.Solicitacoes;
using Dominio;
using Importacao;
using Xunit;

public class MapaTests
{
    [Theory]
    [InlineData("Dominio", "")]
    [InlineData("Aplicacao", "../Dominio/Dominio.csproj")]
    [InlineData("Importacao", "../Aplicacao/Aplicacao.csproj")]
    public void DeclaracoesDoProjeto(string nome, string esperado)
    {
        var pasta = new DirectoryInfo(AppContext.BaseDirectory);
        while (pasta is not null && !File.Exists(Path.Combine(pasta.FullName, "Reembolsos.slnx")))
            pasta = pasta.Parent;
        Assert.NotNull(pasta);
        var xml = XDocument.Load(Path.Combine(pasta.FullName, "src", nome, nome + ".csproj"));
        Assert.Equal("Microsoft.NET.Sdk", xml.Root!.Attribute("Sdk")?.Value);
        var referencias = xml.Descendants("ProjectReference")
            .Select(elemento => elemento.Attribute("Include")!.Value);
        Assert.Equal(esperado, string.Join(",", referencias));
        Assert.Empty(xml.Descendants("FrameworkReference"));
        Assert.Empty(xml.Descendants("PackageReference"));
    }

    [Theory]
    [InlineData(typeof(Despesa))]
    [InlineData(typeof(Solicitar))]
    [InlineData(typeof(Importar))]
    public void DependenciasUsadas(Type amostra)
    {
        var nome = amostra.Assembly.GetName().Name;
        var referencias = amostra.Assembly.GetReferencedAssemblies();
        Assert.All(referencias, referencia =>
        {
            var alvo = referencia.Name!;
            var permitido = alvo.StartsWith("System.", StringComparison.Ordinal)
                || nome == "Aplicacao" && alvo == "Dominio"
                || nome == "Importacao" && alvo is "Aplicacao" or "Dominio";
            Assert.True(permitido, $"{nome} usa {alvo}");
        });
    }
}
```

O primeiro teste examina as declarações nos três projetos protegidos. Ele encontra até referências que ninguém ainda usou. O segundo examina as dependências presentes nos assemblies compilados. Também permite alguns tipos que chegam por referência transitiva. Uma regra aplicada só ao XML não detectaria todo uso que o compilador permite.

A lista de dependências é uma decisão local. Um pacote novo no núcleo exige revisar a lista. A inspeção do XML cobre declarações diretas deste repositório e pressupõe uma pasta com a solução acima dos binários. Ela não avalia todas as importações possíveis do MSBuild. A reflexão tampouco prova que duas pessoas não copiaram a mesma regra em classes diferentes.

```bash
# Máquina
docker compose exec dev dotnet test --project tests/Checks --filter-class MapaTests --output Detailed --minimum-expected-tests 6
./m test
```

`Detailed` permite ver os três projetos em cada grupo de verificações. Exigimos os seis casos. Com os quatro de formato, a suíte chega a 67.

## Compare duas formas de organizar o trabalho

```text
Por camada, seguindo a solicitação
Api/Program → Aplicacao/Solicitacoes → Dominio/Despesa
             Infra/Registro implementa IRegistro

Por funcionalidade, seguindo o comprovante
Aplicacao/Comprovantes/Emitir
    IFonte   ← Infra/Pagamentos
    IEmissor ← Infra/Simples ou Infra/DecimalBrasileiro
```

No primeiro percurso, partimos da entrada e procuramos a responsabilidade de cada camada. No segundo, começamos pela mudança de produto e reunimos os contratos que pertencem a ela. O projeto combina os dois critérios. A aplicação já separa `Solicitacoes` e `Comprovantes`. Infraestrutura e HTTP ainda reúnem várias funcionalidades.

Compare [as arquiteturas web apresentadas pela Microsoft](https://learn.microsoft.com/en-us/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures) com [a organização por fatias verticais de Jimmy Bogard](https://www.jimmybogard.com/vertical-slice-architecture/). Uma equipe que altera relatórios toda semana poderia colocar o contrato, a consulta e seus testes perto uns dos outros. Pode preservar um projeto independente para a decisão de reembolso. Proximidade no editor e direção de dependência respondem a perguntas diferentes.

## Depure com dois terminais

Use os mesmos valores de Compose nos dois terminais. Para repetir a história do zero sem tocar em dados anteriores, escolha um novo nome de projeto e uma porta livre nos dois, como no capítulo 1. Rode `./m up` na cópia escolhida. O terminal A ficará ocupado.

```bash
# Máquina A
docker compose exec dev dotnet watch --project src/Api run --no-launch-profile -- --urls http://0.0.0.0:5570
```

`watch` acompanha as edições. Dispensamos o perfil da IDE. Depois de `--`, a aplicação recebe o endereço em que deve escutar dentro do container. Na bancada Linux, o SDK informou que não conseguiu ler `staticwebassets.development.json`. Esta API só serve dados. Confira o sucesso da compilação, a resposta HTTP e a mudança ao salvar. Para depurar um erro no formato, rode `./m only FormatoTests` e compare o valor de entrada com a primeira diferença da saída. Se o teste do emissor passa e o do servidor falha, confira a ligação de `IEmissor` antes de alterar o cálculo. Se a primeira chamada falhar, volte ao log de partida antes de investigar a recarga.

```bash
# Máquina B
docker compose exec dev bash
```

## O que já estava pago?

Preveja o resultado antes de fazer o POST. Num banco novo, o celular de Lia registra a 41 e recebe 200. No volume em que o arquivo do capítulo 7 já pagou a corrida, a resposta será 409. Como conferir o valor se o conflito vier sem corpo?

```bash
# dev
(
  set -eo pipefail
  base=http://localhost:5570
  corpo=$(mktemp)
  trap 'rm -f -- "$corpo"' EXIT
  status=$(curl -sS -o "$corpo" -w '%{http_code}' -X POST \
      -H 'X-Operador: lia' "$base/despesas/41/reembolsos")
  echo "HTTP $status"
  case "$status" in
    200) jq -e '.codigo == 41 and .centavos == 4280' "$corpo" ;;
    409) curl -fsS -H 'X-Operador: lia' "$base/meus-reembolsos" |
           jq -e '[.[] | select(.codigo == 41)] | length == 1 and .[0].centavos == 4280' ;;
    *) echo "Resposta inesperada" >&2; exit 1 ;;
  esac
)
exit
```

`-X POST` escolhe o método e `-H` informa a identidade simulada. `-o` separa o corpo do código exibido por `-w`. Se vier 200, confira o próprio lançamento. Se vier 409, procure a 41 no extrato. Nos dois casos, espere `true`. O conflito sozinho nada diz sobre o valor.

Por que tanto cuidado? Com `curl -f` o conflito faz o cliente falhar. Sem dados para processar, `jq` pode terminar normalmente. O último programa pode fazer a sequência parecer bem-sucedida com o terminal vazio. `pipefail` torna a falha do primeiro programa visível e `jq -e` recusa uma comparação falsa. Os parênteses limitam essas opções ao ensaio e o `trap` retira o arquivo temporário ao sair.

## Compare o lote com a resposta do celular

Fora do contêiner, processe o arquivo. Se a 41 voltar a aparecer como nova, confira se a API e o lote enxergam o mesmo `ArquivoReembolsos`.

```bash
# Máquina B
./m lote lia "amostras/turno A.jsonl"
echo $?
./m shell
```

A primeira linha deve trazer `Repetido`. A quinta traz `Registrado` se a 43 estava em aberto e `Repetido` se já entrou pelo arquivo do capítulo 7. Espere saída 3. A nova sessão precisa definir `base` outra vez.

```bash
# dev
base=http://localhost:5570
curl -sS -X POST -H 'X-Operador: lia' -o /dev/null -w '%{http_code}\n' "$base/despesas/43/reembolsos"
curl -fsS -H 'X-Operador: lia' "$base/meus-reembolsos/43/comprovante"
```

A primeira chamada descarta o corpo e mostra o 409 esperado. A segunda devolve “Despesa 43 | R$ 8,70”. No editor, troque “Despesa ” por “Gasto ” somente em `DecimalBrasileiro.cs`. Aguarde a recarga e repita o último GET. Desfaça a edição e consulte novamente. Você deve ver a palavra mudar e voltar sem alterar os centavos.

Saia com `exit` em B e interrompa o acompanhamento com Ctrl+C em A. Guarde os dois atalhos das operações recém-experimentadas.

**Em `m`, substitua**

```bash
        [ "$#" -eq 2 ] || { echo 'Use ./m lote pessoa arquivo' >&2; exit 2; }
        dev dotnet run --project src/Lote -- "$@" ;;
    help|-h|--help)
        cat <<'HELP'
```

**Por**

```bash
        [ "$#" -eq 2 ] || { echo 'Use ./m lote pessoa arquivo' >&2; exit 2; }
        dev dotnet run --project src/Lote -- "$@" ;;
    mapa) fixed "$@"; dev dotnet test --project tests/Checks --filter-class MapaTests --output Detailed --minimum-expected-tests 6 ;;
    watch) fixed "$@"; dev dotnet watch --project src/Api run --no-launch-profile -- --urls http://0.0.0.0:5570 ;;
    help|-h|--help)
        cat <<'HELP'
```

**Em `m`, substitua**

```bash
  only Classe         Executar uma classe e exigir pelo menos um teste
  lote pessoa arquivo  Processar um arquivo JSON Lines
HELP
        ;;
```

**Por**

```bash
  only Classe         Executar uma classe e exigir pelo menos um teste
  lote pessoa arquivo  Processar um arquivo JSON Lines
  mapa                 Verificar as fronteiras internas
  watch                Executar a API com recarga na porta interna 5570
HELP
        ;;
```

```bash
# Máquina
./m help
./m mapa
```

Use `./m watch` quando precisar reabrir o servidor. Encerre-o antes de editar os arquivos de projeto.

## Exercício · Uma referência ainda sem uso

Dentro do `ItemGroup` de `src/Importacao/Importacao.csproj`, acrescente temporariamente a linha abaixo. Rode `./m mapa`. Descubra qual das duas famílias de verificações acusa o erro.

```xml
<ProjectReference Include="../Infra/Infra.csproj" />
```

**Resposta comentada.** O adaptador agora pode chamar a infraestrutura diretamente. Ainda não fez isso. A referência aparece nas declarações mesmo quando o assembly compilado não a utiliza. O teste `DeclaracoesDoProjeto` encontra a diferença. Retire a linha, rode `./m mapa` e confirme os 67 casos com `./m test`.

**A seguir** · [13. O fechamento do turno](13%20-%20O%20fechamento%20do%20turno.md)
