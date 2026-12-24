# 12. Voltar sem perder a coluna

A equipe quer entregar a revisão do preço em cada item. O banco ainda não tem essa coluna. Se o novo leitor entrar primeiro, a consulta falha. Se voltarmos o código após a migração, o leitor antigo ainda consegue buscar?

## Expanda antes de depender

Adicione uma coluna com valor padrão para as linhas existentes e para quem ainda escreve no formato antigo. O prazo de aquisição do bloqueio impede que a operação fique esperando indefinidamente pela tabela. O roteiro será aplicado só no ambiente descartável. O comando de inicialização do capítulo 4 continua representando o banco antigo.

**Arquivo `db/expandir.sql`**

```sql
BEGIN;
SET LOCAL lock_timeout = '2s';
ALTER TABLE produto ADD COLUMN IF NOT EXISTS revisao int NOT NULL DEFAULT 1;
COMMIT;
```

`IF NOT EXISTS` permite repetir a instrução quando a coluna já existe. Ele não verifica se uma coluna preexistente tem o tipo e a semântica esperados. Confira o esquema ao investigar uma divergência.

O modo antigo omite `revisao` do JSON. O novo passa a ler a coluna e isolamos sua representação no cache. `Colunas` escolhe entre duas expressões fixas do programa. Os valores recebidos do usuário continuam parametrizados.

**Em `src/Api/Busca.cs`, substitua**

```csharp
public sealed record Item(int Codigo, int Centavos);

public interface IBusca
```

**Por**

```csharp
public sealed record Item(int Codigo, int Centavos)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition =
        System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int? Revisao { get; init; }
}

public record Edicao(bool Nova)
{
    public string Colunas => Nova ? "codigo, centavos, revisao" : "codigo, centavos";
    public string Prefixo(string banco) => Nova ? banco + ":nova" : banco;
}

public interface IBusca
```

**Em `src/Api/Catalogo.cs`, substitua**

```csharp
using Npgsql;

public sealed class Catalogo(NpgsqlDataSource fonte, Sinais? sinais = null) : IBusca
{
    public static NpgsqlDataSource Abrir(string banco, int limite = 8) =>
```

**Por**

```csharp
using Npgsql;

public sealed class Catalogo(NpgsqlDataSource fonte, Sinais? sinais = null, Edicao? edicao = null) : IBusca
{
    public static NpgsqlDataSource Abrir(string banco, int limite = 8) =>
```

**Em `src/Api/Catalogo.cs`, substitua**

```csharp
        await using var cmd = conexao.CreateCommand();
        cmd.CommandText = """
            SELECT codigo, centavos FROM produto
            WHERE loja = $1 ORDER BY codigo LIMIT 5
            """;
```

**Por**

```csharp
        await using var cmd = conexao.CreateCommand();
        var formato = edicao ?? new Edicao(false);
        cmd.CommandText = $"""
            SELECT {formato.Colunas} FROM produto
            WHERE loja = $1 ORDER BY codigo LIMIT 5
            """;
```

**Em `src/Api/Catalogo.cs`, substitua**

```csharp
        var itens = new List<Item>(5);
        while (await linhas.ReadAsync(ct))
            itens.Add(new Item(linhas.GetInt32(0), linhas.GetInt32(1)));
        return itens.ToArray();
    }
```

**Por**

```csharp
        var itens = new List<Item>(5);
        while (await linhas.ReadAsync(ct))
            itens.Add(new Item(linhas.GetInt32(0), linhas.GetInt32(1))
            {
                Revisao = formato.Nova ? linhas.GetInt32(2) : null
            });
        return itens.ToArray();
    }
```

A sonda deve experimentar a projeção da versão em uso. Caso contrário a implantação poderia passar na verificação e falhar na primeira busca.

**Em `src/Api/Prontidao.cs`, substitua**

```csharp
using Npgsql;

public sealed class Prontidao(NpgsqlDataSource fonte, IHostApplicationLifetime vida) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext contexto,
```

**Por**

```csharp
using Npgsql;

public sealed class Prontidao(NpgsqlDataSource fonte, IHostApplicationLifetime vida, Edicao edicao) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext contexto,
```

**Em `src/Api/Prontidao.cs`, substitua**

```csharp
    {
        if (vida.ApplicationStopping.IsCancellationRequested) return HealthCheckResult.Unhealthy();
        await using var cmd = fonte.CreateCommand("SELECT centavos FROM produto WHERE loja=1 AND codigo=1");
        return await cmd.ExecuteScalarAsync(ct) is int
            ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy();
```

**Por**

```csharp
    {
        if (vida.ApplicationStopping.IsCancellationRequested) return HealthCheckResult.Unhealthy();
        await using var cmd = fonte.CreateCommand(
            $"SELECT {edicao.Colunas} FROM produto WHERE loja=1 AND codigo=1");
        return await cmd.ExecuteScalarAsync(ct) is int
            ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy();
```

**Em `src/Api/Program.cs`, substitua**

```csharp
{
    builder.Services.AddSingleton(_ => Catalogo.Abrir(banco));
    builder.Services.AddSingleton<Catalogo>();
    builder.Services.AddSingleton<IEstoque, Simulador>();
```

**Por**

```csharp
{
    builder.Services.AddSingleton(_ => Catalogo.Abrir(banco));
    var edicao = new Edicao(builder.Configuration.GetValue<bool>("Nova"));
    builder.Services.AddSingleton(edicao);
    builder.Services.AddSingleton<Catalogo>();
    builder.Services.AddSingleton<IEstoque, Simulador>();
```

**Em `src/Api/Program.cs`, substitua**

```csharp
        "off" => s.GetRequiredService<Oferta>(),
        "local" or "redis" => new Guardada(s.GetRequiredService<Oferta>(),
            s.GetRequiredService<HybridCache>(), banco, TimeSpan.FromSeconds(5)),
        _ => throw new InvalidOperationException("Modo de cache desconhecido.")
    });
```

**Por**

```csharp
        "off" => s.GetRequiredService<Oferta>(),
        "local" or "redis" => new Guardada(s.GetRequiredService<Oferta>(),
            s.GetRequiredService<HybridCache>(), edicao.Prefixo(banco), TimeSpan.FromSeconds(5)),
        _ => throw new InvalidOperationException("Modo de cache desconhecido.")
    });
```

## Prove que a inversão de ordem falha

Os testes continuam usando `provas` com o esquema inicial. A versão nova sem a coluna precisa retornar 503 na prontidão. O contrato antigo deve continuar sem a propriedade e os dois formatos precisam de espaços separados no cache.

**Arquivo `tests/Checks/EdicaoTests.cs`**

```csharp
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

public class EdicaoTests
{
    [Fact]
    public async Task SemMigracao()
    {
        using var host = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            b.UseSetting("Dados", "provas").UseSetting("Nova", "true"));
        using var http = host.CreateClient();
        using var r = await http.GetAsync("/pronto", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, r.StatusCode);
    }

    [Fact]
    public void ContratosSeparados()
    {
        var v1 = new Edicao(false);
        var v2 = new Edicao(true);
        Assert.NotEqual(v1.Prefixo("loja"), v2.Prefixo("loja"));
        var item = new Item(1, 1001);
        var opcoes = JsonSerializerOptions.Web;
        Assert.False(JsonSerializer.SerializeToElement(item, opcoes).TryGetProperty("revisao", out _));
        var novo = item with { Revisao = 2 };
        Assert.Equal(2, JsonSerializer.SerializeToElement(novo, opcoes).GetProperty("revisao").GetInt32());
    }
}
```

```bash
# Máquina
./m only EdicaoTests
./m test
```

Espere 43 casos. Se `SemMigracao` recebe 200, confira a projeção usada pela sonda e se o teste foi desviado para um banco já migrado.

## Faça a candidata falhar por um motivo conhecido

A imagem contém os dois caminhos. `Nova` controla o contrato e `Lote` controla a estratégia de estoque. Vamos mudar a configuração e recriar o contêiner em cada implantação. Essa escolha permite reproduzir o rollback com uma imagem local. A troca pode interromper o atendimento por alguns instantes.

**Em `compose.rede.yaml`, substitua**

```yaml
      BANCO_CHAVE: ${BANCO_CHAVE:-}
      Dados: vitrine
      Cache: "off"
      Lote: ${LOTE:-true}
```

**Por**

```yaml
      BANCO_CHAVE: ${BANCO_CHAVE:-}
      Dados: vitrine
      Nova: ${NOVA:-false}
      Cache: "off"
      Lote: ${LOTE:-true}
```

Uma resposta com cinco valores iguais a 1 ainda seria compatível com um programa que ignorasse a coluna e escrevesse uma constante. Depois de expandir a tabela, marque apenas o produto 2 da loja 1 com revisão 4 e o produto 4 com revisão 7. São dados da prova. Os demais continuam na revisão 1. Na leitura nova, `jq` vai comparar os cinco objetos completos em ordem. No recuo, a primeira versão deve continuar sem o campo, mesmo com a coluna preenchida.

Agora confira também as respostas durante a carga. Se a loja 2 perder a revisão, os cinco preços ainda podem estar certos. Para descobrir esse erro, o gerador precisa saber qual contrato está em uso. Na loja 1, `j` começa em zero e escolhe a revisão pelo índice. Na loja 2, todos os itens devem trazer 1. Depois do recuo, a propriedade deve estar ausente. No JavaScript, receber `null` nesse campo é diferente de ler `undefined` por ausência.

**Em `carga/busca.js`, substitua**

```js
      itens.every((p, j) => p.codigo === j + 1 && p.centavos === loja * 1000 + j + 1)
```

**Por**

```js
      itens.every((p, j) => p.codigo === j + 1 && p.centavos === loja * 1000 + j + 1 &&
        (__ENV.NOVA === 'true'
          ? p.revisao === (loja === 1 ? [1, 4, 1, 7, 1][j] : 1)
          : p.revisao === undefined))
```

A opção `-e` passa o valor de `NOVA` ao gerador. Compare-o com o segundo argumento de `implantar`, definido logo adiante.

**Em `scripts/rede.sh`, substitua**

```bash
    saida=$(lab run --rm --no-deps -T carga) || rc=$?
```

**Por**

```bash
    saida=$(lab run --rm --no-deps -T -e NOVA="$NOVA" carga) || rc=$?
```

**Em `scripts/rede.sh`, substitua**

```bash
}
implantar() {
    export LOTE="$1"
    lab up -d --no-deps --force-recreate api
    sonda curl -fsS --retry 30 --retry-delay 1 --retry-connrefused \
```

**Por**

```bash
}
implantar() {
    export LOTE="$1" NOVA="$2"
    lab up -d --no-deps --force-recreate api
    sonda curl -fsS --retry 30 --retry-delay 1 --retry-connrefused \
```

**Em `scripts/rede.sh`, substitua**

```bash
lab build api sonda
lab up -d --wait db sonda
implantar false
medir 99
implantar true
medir 0
id=$(lab ps -q api)
```

**Por**

```bash
lab build api sonda
lab up -d --wait db sonda
sql() { lab exec -T db psql -X -v ON_ERROR_STOP=1 -U aluno -d vitrine "$@"; }
formato() {
    sonda curl -fsS http://api:8080/busca/1 | sonda jq -e "$1"
}
implantar true false
sql <db/expandir.sql
sql -c 'UPDATE produto SET revisao=CASE codigo WHEN 2 THEN 4 ELSE 7 END WHERE loja=1 AND codigo IN (2,4)'
formato '. == [range(1;6) as $i | {codigo:$i,centavos:(1000+$i)}]'
implantar false true
formato '. == [range(1;6) as $i | {codigo:$i,centavos:(1000+$i),revisao:([1,4,1,7,1][$i-1])}]'
medir 99
echo "Recuando com a coluna preservada"
implantar true false
formato '. == [range(1;6) as $i | {codigo:$i,centavos:(1000+$i)}]'
medir 0
implantar true true
formato '. == [range(1;6) as $i | {codigo:$i,centavos:(1000+$i),revisao:([1,4,1,7,1][$i-1])}]'
medir 0
id=$(lab ps -q api)
```

Se só o segundo produto vier com a revisão, basta olhar o primeiro? No recuo, comparamos os cinco objetos do contrato antigo com a resposta inteira. Um campo a mais no produto 2 já deve reprovar o recuo. Ao voltar à versão nova, a sequência das revisões também precisa ser a esperada. O valor 4 pertence ao segundo produto, o 7 ao quarto.

Antes de executar, escreva em que ponto você esperaria que a coluna desaparecesse. Observe o papel do segundo argumento de `implantar`.

```bash
# Máquina
./m wire
```

| Etapa | Lote | Nova | Evidência |
| --- | --- | --- | --- |
| Aplicar a migração com a versão antiga ativa | Sim | Não | A resposta ainda omite a revisão |
| Implantar a candidata lenta | Não | Sim | Revisões 1, 4, 1, 7 e 1 na loja 1 e reprovação por latência |
| Voltar à configuração anterior | Sim | Não | Sem revisão no JSON e carga aprovada |
| Implantar a configuração corrigida | Sim | Sim | As mesmas cinco revisões na loja 1 e carga aprovada |

A coluna permanece em todas as etapas depois da migração. O recuo altera quem lê os dados. O cenário é programado para exigir a falha conhecida. Se a falha for outra, o ensaio para e limpa o ambiente. Em operação real, mantenha uma versão estável disponível, compare uma pequena parcela do tráfego e defina condições para interromper a promoção. O [capítulo sobre canários do Google SRE](https://sre.google/workbook/canarying-releases/) detalha essa comparação.

**Desafio.** Se também precisássemos renomear `centavos`, em qual implantação você removeria a coluna anterior?

**Resposta comentada.** Criaria a nova representação, sincronizaria as escritas, preencheria o histórico e compararia leituras. Só removeria a coluna original depois de aposentar os leitores e escritores antigos e encerrar a janela de rollback. Este exercício implementa a expansão. A remoção depende de evidências sobre todos os consumidores.

**A seguir** · [13. O preço que sobreviveu à restauração](13%20-%20O%20pre%C3%A7o%20que%20sobreviveu%20%C3%A0%20restaura%C3%A7%C3%A3o.md)
