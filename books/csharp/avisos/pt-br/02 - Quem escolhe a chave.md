# 2. Quem escolhe a chave

Nina recebe duas ligações. Na primeira, o atendente quer saber se pode repetir o envio de ontem. Na segunda, precisa mandar outro aviso com exatamente a mesma frase. Se a chave for o texto, qual pedido ficará pelo caminho?

O primeiro deve reutilizar o identificador original. O segundo precisa de outro ID. Vamos passar essa decisão ao cliente HTTP e descobrir se ela chega ao servidor.

## Dê uma identidade à intenção

Crie `Fluxo` para reunir a comunicação da central. A referência ao conjunto do ASP.NET Core disponibiliza a fábrica de clientes e a injeção de dependências no ambiente que já preparamos. Inclua a biblioteca nos testes e na solução.

**Arquivo `src/Fluxo/Fluxo.csproj`**

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
  </ItemGroup>
</Project>
```

**Em `tests/Checks/Checks.csproj`, substitua**

```xml
  <ItemGroup>
    <ProjectReference Include="../../src/Provedor/Provedor.csproj" />
    <PackageReference Include="xunit.v3" Version="4.0.4" />
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.0.16" />
```

**Por**

```xml
  <ItemGroup>
    <ProjectReference Include="../../src/Provedor/Provedor.csproj" />
    <ProjectReference Include="../../src/Fluxo/Fluxo.csproj" />
    <PackageReference Include="xunit.v3" Version="4.0.4" />
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.0.16" />
```

**Em `Avisos.slnx`, substitua**

```xml
  <Project Path="src/Provedor/Provedor.csproj" />
  <Project Path="tests/Checks/Checks.csproj" />
</Solution>
```

**Por**

```xml
  <Project Path="src/Provedor/Provedor.csproj" />
  <Project Path="tests/Checks/Checks.csproj" />
  <Project Path="src/Fluxo/Fluxo.csproj" />
</Solution>
```

O chamador entrega `Aviso` com um ID estável. `ComChave` descreve o contrato escolhido com o fornecedor. Na clínica simulada, a mesma URL aceita dois modos. Em um sistema aberto ao público, a aplicação deve controlar essa escolha a partir do contrato de cada destino.

## Siga uma chamada

`Transporte` recebe uma [IHttpClientFactory](https://learn.microsoft.com/en-us/dotnet/core/extensions/httpclient-factory). A fábrica permite nomear os clientes, compartilhar configurações e reaproveitar os manipuladores de conexão. Criaremos `simples` e `seguro`. Hoje diferem no uso que o transporte faz deles. No próximo capítulo terão políticas distintas.

**Arquivo `src/Fluxo/Transporte.cs`**

```csharp
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;

namespace Fluxo;

public sealed record Aviso(Guid Id, string Texto, bool ComChave);

public static class Rede
{
    public static IServiceCollection AdicionarEnvio(this IServiceCollection servicos, Uri baseUri)
    {
        servicos.AddHttpClient("simples", c => c.BaseAddress = baseUri);
        servicos.AddHttpClient("seguro", c => c.BaseAddress = baseUri);
        servicos.AddSingleton<Transporte>();
        return servicos;
    }
}

public sealed class Transporte(IHttpClientFactory fabrica)
{
    public async Task Enviar(Aviso aviso, CancellationToken ct)
    {
        using var http = fabrica.CreateClient(aviso.ComChave ? "seguro" : "simples");
        using var pedido = new HttpRequestMessage(HttpMethod.Post, $"envios/{aviso.Id}")
        {
            Content = JsonContent.Create(new { aviso.Texto })
        };
        if (aviso.ComChave)
            pedido.Headers.Add("Idempotency-Key", aviso.Id.ToString());
        using var resposta = await http.SendAsync(pedido, ct);
        resposta.EnsureSuccessStatusCode();
        if (resposta.StatusCode != System.Net.HttpStatusCode.OK)
            throw new HttpRequestException("Envio sem confirmação final.", null, resposta.StatusCode);
    }
}
```

Leia `Enviar` de baixo para cima. `EnsureSuccessStatusCode` transforma uma resposta de insucesso em exceção. Mesmo um código de sucesso pode ser insuficiente. Um 202 indica que o pedido foi aceito para processamento. Neste contrato só um 200 confirma o envio. Os demais sucessos geram uma exceção para que a central não grave uma conclusão prematura. `SendAsync` recebe o token do chamador. O cabeçalho fica na mensagem, restrito àquela operação. A barra final do endereço base preserva o último segmento quando acrescentamos um caminho relativo.

`await` devolve o controle ao chamador durante a espera. A tarefa só indica sucesso quando a operação termina. Ignorar a tarefa impediria o atendente de distinguir uma resposta 409 de uma entrega aceita.

## Verifique o que saiu da central

Troque a parte que abriria a conexão por um manipulador ligado ao servidor de teste. Conservamos o código de serialização, a rota e a leitura de cabeçalhos. `http://local/` funciona aqui porque a chamada passa por esse manipulador. O capítulo final exercitará a rede.

Neste teste, o que aconteceria se o cliente repetisse o envio enquanto contamos os efeitos? Seria difícil distinguir o segundo envio que pedimos de uma tentativa automática. `RedeDeTeste` liga os dois clientes diretamente ao servidor de teste. Assim, `PropagaIdentidade` mede a relação entre chave e efeito. No próximo capítulo, vamos usar a configuração real de `AdicionarEnvio` em `ResilienciaTests` para medir separadamente repetição, tempo limite e abertura do circuito.

**Arquivo `tests/Checks/TransporteTests.cs`**

```csharp
using System.Net.Http.Json;
using Fluxo;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

internal static class RedeDeTeste
{
    public static ServiceProvider Ligar(WebApplicationFactory<Program> host)
    {
        var servicos = new ServiceCollection();
        foreach (var nome in new[] { "simples", "seguro" })
            servicos.AddHttpClient(nome, c => c.BaseAddress = new Uri("http://local/"))
                .ConfigurePrimaryHttpMessageHandler(() => host.Server.CreateHandler());
        servicos.AddSingleton<Transporte>();
        return servicos.BuildServiceProvider();
    }
}

public class TransporteTests
{
    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 2)]
    public async Task PropagaIdentidade(bool chave, int efeitos)
    {
        using var host = new WebApplicationFactory<Program>();
        using var escopo = RedeDeTeste.Ligar(host);
        var envio = escopo.GetRequiredService<Transporte>();
        var aviso = new Aviso(Guid.NewGuid(), "Sala 7", chave);
        var ct = TestContext.Current.CancellationToken;
        await envio.Enviar(aviso, ct);
        await envio.Enviar(aviso, ct);
        using var http = host.CreateClient();
        var h = await http.GetFromJsonAsync<Historico>($"/historico/{aviso.Id}", ct);
        Assert.Equal(chave, h!.ComChave);
        Assert.Equal(efeitos, h.Efeitos);
        Assert.Equal("Sala 7", h.Texto);
    }

    [Fact]
    public async Task CancelamentoChegaAoCliente()
    {
        using var host = new WebApplicationFactory<Program>();
        using var escopo = RedeDeTeste.Ligar(host);
        var envio = escopo.GetRequiredService<Transporte>();
        using var limite = new CancellationTokenSource();
        limite.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            envio.Enviar(new Aviso(Guid.NewGuid(), "Oi", false), limite.Token));
    }
}
```

```bash
# Máquina
./m build -warnaserror
./m only TransporteTests
./m test
```

Espere três casos novos e oito no conjunto. Se “Sala 7” chega corretamente mas `ComChave` aparece invertido, procure pelo `if` do cabeçalho. Se uma chamada tenta resolver o nome `local`, verifique se registrou o cliente com o nome exato.

**Desafio.** Um cancelamento chega enquanto o servidor grava o envio. O teste `CancelamentoChegaAoCliente` permite informar à clínica que nada aconteceu?

**Resposta comentada.** O teste começa com um token já cancelado. Mesmo uma interrupção durante a espera só descreve o que o cliente conseguiu observar. O provedor pode ter concluído. Guarde a chave original até descobrir o resultado.

**A seguir** · [3. Quantas vezes tentar](03%20-%20Quantas%20vezes%20tentar.md)
