# 9. O plantão em que trocamos as chaves

Às nove Ana entrou no serviço. Às nove e dez a operação criou uma chave de proteção. Às nove e onze ela ainda conseguia baixar seu recibo. Um colega concluiu que a rotação falhou. Outro pediu para apagar a chave anterior. Antes de aprovar qualquer ação, separe os prazos que estão em jogo.

**Se estiver montando à mão**, salve agora os arquivos de “Arquivos da etapa”, no fim da página, em `aulas/09/`. Mantenha as etapas anteriores.

## Faça um inventário por consumidor

| Material | Quem precisa dele | O que muda quando trocamos |
| --- | --- | --- |
| Senha de Ana | Verificador de novos logins | A senha anterior deve deixar de validar |
| Cookie de sessão | Esquema de autenticação | Um bilhete já emitido pode continuar dentro do prazo |
| Anel de proteção | API que protege bilhetes e recibos | Leituras antigas ainda dependem de material anterior |
| Credencial do PostgreSQL | Conexões do serviço | Novas conexões precisam conseguir entrar durante a migração |

A palavra rotação costuma esconder quatro operações diferentes. A equipe pode estar tentando limitar a vida de um segredo, substituir uma credencial exposta, retirar uma sessão específica ou migrar dados antigos. Escreva o efeito esperado antes de escolher o comando.

## O leitor que chega depois

Abra `aulas/09/Program.cs`. A bancada obtém `IKeyManager` do contêiner de serviços. `GetAllKeys` mede o estado inicial. `CreateNewKey` acrescenta uma chave com ativação solicitada para agora e vencimento em noventa dias. No laboratório há um escritor por vez. Não há relógios de máquinas diferentes para coordenar.

```csharp
var anel = new DirectoryInfo("/chaves");
var segundo = DataProtectionProvider.Create(anel, o => o.SetApplicationName("Cofre.Lab"));
var acesso = segundo.CreateProtector("Cofre.Recibo.v1", id.ToString("N"));
```

O segundo provedor acaba de chegar. Ele abre o conteúdo que o primeiro protegeu antes da mudança. Depois produz outro envelope que o primeiro precisa abrir. A leitura nos dois sentidos controla uma hipótese enganosa. O primeiro processo poderia parecer saudável apenas por ter material antigo na memória. A segunda abertura consulta o anel compartilhado com o mesmo nome de aplicação e a mesma finalidade.

Pela [gestão de chaves do ASP.NET Core 10](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/implementation/key-management?view=aspnetcore-10.0), uma chave expirada pode continuar útil para abrir dados anteriores. Revogar altera a aceitação. Excluir pode tornar dados irrecuperáveis. Criar uma chave também não reescreve automaticamente os objetos guardados. A prova observa o aumento do anel e a leitura cruzada. Ela não identifica qual chave cada réplica usaria para todas as novas escritas durante uma propagação real.

## Uma senha nova e um bilhete antigo

Agora abra a nova versão de `Identidade.cs`. `Renovar` gera uma credencial nova e substitui o registro de verificação na conta fictícia. `Conferir` testa os dois segredos sem imprimi-los. Para evitar que o limite da aula anterior mascare o resultado, esta comparação usa diretamente o verificador. O caminho HTTP que vem depois reutiliza o cookie já emitido.

```bash
docker compose run --rm -T dev bash montar 09 aula
```

Pelo atalho, `./m aula 09` executa a mesma prova. Procure `OK 09 · anel ampliado, leitura cruzada e sessão anterior` e saída zero.

A antiga senha falha, a nova passa e o cookie anterior ainda permite ler o documento. Isso é coerente com bilhetes autossuficientes. Se a troca foi motivada por suspeita de uso indevido, trinta minutos podem ser demais. Uma alternativa é guardar uma versão da sessão por conta, incluí-la no bilhete e conferi-la na validação da identidade. Alterá-la invalida bilhetes antigos depois que a mudança chega ao verificador. Orce o custo da consulta e a duração de caches antes de prometer invalidação imediata.

`./m erro 09` exige duas chaves novas depois de uma única criação. A falha `regra rotacao` precisa aparecer sem apagar chave alguma. Repita `./m aula 09`. O anel pode crescer entre execuções. Por isso comparamos uma diferença, sem supor um total inicial fixo.

## Oficina de credenciais

Faça a prova da troca simétrica. A rotação de Ana não deve trocar o verificador de Bia. Adicione a linha abaixo logo após “senha renovada” em `Program.cs` da aula 09.

```csharp
Exigir(identidade.Conferir("bia", senhaBia), "conta preservada");
```

Esse controle é barato e tem outro significado. Os testes de Ana comparam dois instantes da mesma conta. O de Bia pergunta se o alcance da operação coincide com a decisão administrativa.

## O que fazer com o segredo do banco

A senha de `preparar` é gerada quando falta o arquivo no volume. O PostgreSQL usa o segredo inicial durante a criação da base. Editar o arquivo depois não implica mudar uma conta já criada. Para uma troca planejada, em um ambiente de operação separado, prepare uma segunda identidade com as permissões necessárias, distribua a nova referência ao serviço, valide uma conexão nova e uma operação representativa, deixe as antigas drenarem e só então retire a anterior. Revise conexões abertas e o plano de retorno. Esse roteiro não foi executado na bancada. Nenhuma senha real pertence a estes exercícios.

## O relógio de Ana

Preveja o que acontece às 9h31, sem renovação deslizante. Depois considere duas réplicas às 9h11. Uma reconhece o bilhete e outra pede login. Que comparação faria primeiro?

**Comentário.** Às 9h31 o prazo de trinta minutos do bilhete inicial passou. Esperamos 401 ao exigir autenticação. Esse é um raciocínio sobre configuração, sem avançar o relógio no teste. Às 9h11 compare o mesmo bilhete nas duas réplicas, mantendo horário, esquema, nome de aplicação e finalidade sob controle. Verifique se ambas enxergam o anel certo antes de forçar outra troca de senha. Quem preserva chaves precisa também provar que os objetos e seus registros ainda correspondem. É o chamado que chega no último plantão.

## Arquivos da etapa

Conte as chaves antes da troca e depois dela. A comparação com dois acréscimos em vez de um altera a expectativa. Observe qual evidência deixa de bater.

Guarde estes arquivos em `aulas/09/`. O arquivo `defeito` é entrada de `montar`. Não o execute contra os originais.

### Arquivo `aulas/09/Identidade.cs`

```csharp
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Antiforgery;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using static Checar;

public record Entrada(string Nome, string Senha);

public sealed class Identidade
{
    readonly PasswordHasher<string> hasher = new();
    readonly Dictionary<string,string> contas = new();

    public void Configurar(WebApplicationBuilder builder)
    {
        builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo("/chaves"))
            .SetApplicationName("Cofre.Lab");
        builder.Services.AddAuthentication("sessao").AddCookie("sessao", o => {
            o.Cookie.Name = "__Host-cofre";
            o.Cookie.HttpOnly = true;
            o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            o.Cookie.SameSite = SameSiteMode.Strict;
            o.ExpireTimeSpan = TimeSpan.FromMinutes(30);
            o.SlidingExpiration = false;
            o.Events.OnRedirectToLogin = c => { c.Response.StatusCode = 401; return Task.CompletedTask; };
        });
        builder.Services.AddAuthorization();
        builder.Services.AddAntiforgery(o => {
            o.HeaderName = "X-Cofre";
            o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        });
    }

    public string Cadastrar(string nome)
    {
        var senha = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        contas.Add(nome, hasher.HashPassword(nome, senha));
        return senha;
    }

    public bool Conferir(string nome, string segredo) =>
        hasher.VerifyHashedPassword(nome, contas[nome], segredo) != PasswordVerificationResult.Failed;

    public string Renovar(string nome)
    {
        var nova = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        contas[nome] = hasher.HashPassword(nome, nova);
        return nova;
    }

    public async Task<IResult> Entrar(HttpContext c, Entrada dados)
    {
        if (string.IsNullOrEmpty(dados.Nome) || string.IsNullOrEmpty(dados.Senha))
            return Results.Unauthorized();
        var existe = contas.TryGetValue(dados.Nome, out var hash);
        var resultado = hasher.VerifyHashedPassword(hash is null ? "ana" : dados.Nome,
            hash ?? contas["ana"], dados.Senha);
        if (!existe || resultado == PasswordVerificationResult.Failed) return Results.Unauthorized();
        var identidade = new ClaimsIdentity([new Claim(ClaimTypes.Name, dados.Nome)], "sessao");
        await c.SignInAsync("sessao", new ClaimsPrincipal(identidade));
        return Results.NoContent();
    }

    public static async ValueTask<object?> Origem(EndpointFilterInvocationContext ctx,
        EndpointFilterDelegate proximo)
    {
        var c = ctx.HttpContext;
        var defesa = c.RequestServices.GetRequiredService<IAntiforgery>();
        if (!await defesa.IsRequestValidAsync(c)) return Results.BadRequest();
        return await proximo(ctx);
    }

    public static async Task<string> Login(HttpClient cliente, string nome, string senha)
    {
        var token = await Http(cliente, "GET", "/ficha", 200, "ficha");
        await Http(cliente, "POST", "/entrar", 204, "entrada",
            JsonSerializer.Serialize(new Entrada(nome, senha)), token);
        return await Http(cliente, "GET", "/ficha", 200, "nova ficha");
    }
}
```

### Arquivo `aulas/09/Program.cs`

```csharp
using static Checar;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.RateLimiting;

using var lab = new Laboratorio();
var builder = lab.Config;
var identidade = new Identidade();
identidade.Configurar(builder);
var senhaAna = identidade.Cadastrar("ana");
var senhaBia = identidade.Cadastrar("bia");
builder.Services.AddCors(o => o.AddPolicy("painel", p => p
    .WithOrigins("https://painel.exemplo.test").WithMethods("GET").AllowCredentials()));
await using var banco = new Banco();
await banco.Abrir();
builder.Services.AddRateLimiter(o => {
    o.RejectionStatusCode = 429;
    o.AddFixedWindowLimiter("entradas", janela => {
        janela.PermitLimit = 4;
        janela.Window = TimeSpan.FromMinutes(5);
        janela.QueueLimit = 0;
    });
});
await using var app = builder.Build();
app.UseCors("painel");
app.UseAuthentication();
app.UseAuthorization();
var provedor = app.Services.GetRequiredService<IDataProtectionProvider>();
await using var objetos = new Objetos(provedor);
await objetos.Abrir();
app.UseRateLimiter();
app.MapGet("/pronto", () => Results.NoContent());
app.MapGet("/ficha", (HttpContext c, IAntiforgery a) => Results.Text(a.GetAndStoreTokens(c).RequestToken!));
var entrar = app.MapPost("/entrar", identidade.Entrar).AddEndpointFilter(Identidade.Origem);
app.MapGet("/quem", (HttpContext c) => Results.Text(c.User.Identity!.Name!)).RequireAuthorization();
app.MapPost("/confirmar", () => Results.NoContent())
    .RequireAuthorization().AddEndpointFilter(Identidade.Origem);
app.MapPost("/validar", (Recibo r) => r.Aceitavel() ? Results.NoContent() : Results.UnprocessableEntity())
    .RequireAuthorization().AddEndpointFilter(Identidade.Origem);
app.MapGet("/documentos/{codigo:guid}", async Task<IResult> (Guid codigo, HttpContext c) => {
    var titulo = await banco.Titulo(codigo, c.User.Identity!.Name!);
    if (titulo == null) return Results.NotFound();
    var conteudo = System.Text.Encoding.UTF8.GetBytes(await objetos.Ler(codigo));
    c.Response.Headers["X-Content-Type-Options"] = "nosniff";
    c.Response.Headers.CacheControl = "private, no-store";
    return Results.File(conteudo, "text/plain; charset=utf-8", "recibo.txt");
}).RequireAuthorization();
entrar.RequireRateLimiting("entradas");
var deposito = new Deposito(banco, objetos);
app.MapPost("/documentos", deposito.Enviar)
    .RequireAuthorization().AddEndpointFilter(Identidade.Origem);
await app.StartAsync();
try
{
    using var ana = lab.Cliente();
    using var bia = lab.Cliente();
    await Http(ana, "GET", "/pronto", 204, "pulso");
    await Http(bia, "GET", "/quem", 401, "anonima");
    var inicial = await Http(bia, "GET", "/ficha", 200, "antes");
    await Http(bia, "POST", "/entrar", 401, "credencial", """{"nome":"bia","senha":"outra"}""", inicial);
    var ta = await Identidade.Login(ana, "ana", senhaAna);
    var tb = await Identidade.Login(bia, "bia", senhaBia);
    Exigir(await Http(ana, "GET", "/quem", 200, "ana") == "ana", "sessao");
    Exigir(await Http(bia, "GET", "/quem", 200, "bia") == "bia", "sessao bia");
    await Http(ana, "POST", "/confirmar", 400, "sem ficha");
    await Http(ana, "POST", "/confirmar", 400, "ficha trocada", token: tb);
    await Http(ana, "POST", "/confirmar", 204, "confirmacao", token: ta);
    foreach (var origem in new[] { "https://painel.exemplo.test", "https://outro.exemplo.test" })
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, "/quem");
        req.Headers.Add("Origin", origem);
        using var r = await ana.SendAsync(req);
        Exigir(r.IsSuccessStatusCode, "cliente direto");
        var permitido = origem == "https://painel.exemplo.test";
        var presente = r.Headers.TryGetValues("Access-Control-Allow-Origin", out var lista);
        Exigir(permitido ? presente && lista!.Single() == origem : !presente, "origem");
    }
    var bom = """{"titulo":"D'Ávila","texto":"lote 31 recebido"}""";
    var extra = """{"titulo":"via","texto":"copia","dona":"bia"}""";
    var remoto = """{"titulo":"via","texto":"copia","url":"https://exemplo.test"}""";
    string Corpo(int n) => System.Text.Json.JsonSerializer.Serialize(new Recibo("via", new string('á', n)));
    await Http(ana, "POST", "/validar", 204, "exato", Corpo(512), ta);
    await Http(ana, "POST", "/validar", 422, "bytes", Corpo(513), ta);
    var umAMais = System.Text.Json.JsonSerializer.Serialize(new Recibo("via", new string('á', 512) + "a"));
    await Http(ana, "POST", "/validar", 422, "byte excedente", umAMais, ta);
    await Http(ana, "POST", "/validar", 400, "campo", extra, ta);
    var duplo = """{"titulo":"via","texto":"lote 31","texto":"lote 32"}""";
    await Http(ana, "POST", "/validar", 400, "texto duplo", duplo, ta);
    await Http(ana, "POST", "/validar", 400, "url", remoto, ta);
    await Http(ana, "POST", "/validar", 413, "transporte", Corpo(17000), ta);
    await Http(ana, "POST", "/validar", 204, "titulo literal", bom, ta);
    var id = Guid.NewGuid();
    await using (var conexao = await banco.Fonte.OpenConnectionAsync())
    await using (var tx = await conexao.BeginTransactionAsync())
    {
        await Banco.Registrar(conexao, id, "ana", "D'Ávila");
        Exigir(await banco.Titulo(id, "ana") == null, "ainda privado");
        await tx.CommitAsync();
    }
    Exigir(await banco.Titulo(id, "ana") == "D'Ávila", "titulo");
    Exigir(await banco.Titulo(id, "bia") == null, "escopo SQL");
    Exigir(await banco.Contar() == (1L, 0L), "uma linha");
    await objetos.Gravar(id, "lote 31 recebido");
    var bruto = await objetos.Bruto(id);
    Exigir(!bruto.Contains("lote 31 recebido"), "objeto opaco");
    Exigir(await objetos.Ler(id) == "lote 31 recebido", "objeto recuperado");
    try
    {
        provedor.CreateProtector("Cofre.OutraFinalidade").Unprotect(bruto);
        Exigir(false, "finalidade");
    }
    catch (System.Security.Cryptography.CryptographicException) { }
    Exigir(await objetos.Contar() == 1, "balde");
    using var anonima = lab.Cliente();
    var rota = $"/documentos/{id}";
    await Http(anonima, "GET", rota, 401, "sem sessao");
    var alheio = await Http(bia, "GET", rota, 404, "outra pessoa");
    var ausente = await Http(bia, "GET", $"/documentos/{Guid.NewGuid()}", 404, "ausente");
    Exigir(alheio == ausente && alheio.Length == 0, "mesma resposta");
    using var leitura = await ana.GetAsync(rota);
    Exigir(leitura.StatusCode == System.Net.HttpStatusCode.OK && await leitura.Content.ReadAsStringAsync() == "lote 31 recebido", "leitura");
    Exigir(leitura.Content.Headers.ContentType?.MediaType == "text/plain" &&
        leitura.Content.Headers.ContentDisposition?.DispositionType == "attachment" &&
        leitura.Headers.TryGetValues("X-Content-Type-Options", out var opcoes) &&
        opcoes.SequenceEqual(new[] { "nosniff" }) &&
        leitura.Headers.CacheControl is { Private: true, NoStore: true }, "saida");
    await Http(ana, "POST", "/documentos", 400, "campo gravacao", extra, ta);
    await Http(ana, "POST", "/documentos", 400, "texto duplo gravacao", duplo, ta);
    await Http(ana, "POST", "/documentos", 400, "origem gravacao", bom);
    await Http(ana, "POST", "/documentos", 422, "tamanho gravacao", Corpo(513), ta);
    await Http(ana, "POST", "/documentos", 422, "byte excedente gravacao", umAMais, ta);
    Exigir(await banco.Contar() == (1L, 0L) && await objetos.Contar() == 1, "recusas");
    async Task<int> Disputar()
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, "/documentos");
        req.Headers.Add("X-Cofre", ta);
        req.Content = new StringContent(bom, System.Text.Encoding.UTF8, "application/json");
        using var r = await ana.SendAsync(req);
        return (int)r.StatusCode;
    }
    var disputa = await Task.WhenAll(Disputar(), Disputar());
    Exigir(disputa.Order().SequenceEqual(new[] { 201, 409 }), "ultima vaga");
    await Http(ana, "POST", "/documentos", 409, "cota", bom, ta);
    Exigir(await banco.Contar() == (2L, 1L) && await objetos.Contar() == 2, "depois da cota");
    var passe = await Http(anonima, "GET", "/ficha", 200, "passe");
    var erro = """{"nome":"bia","senha":"incorreta"}""";
    await Http(anonima, "POST", "/entrar", 401, "quarta", erro, passe);
    await Http(anonima, "POST", "/entrar", 429, "quinta", erro, passe);
    var gestor = app.Services.GetRequiredService<Microsoft.AspNetCore.DataProtection.KeyManagement.IKeyManager>();
    var agora = DateTimeOffset.UtcNow;
    var antes = gestor.GetAllKeys().Count;
    var nova = gestor.CreateNewKey(agora, agora.AddDays(90));
    Exigir(gestor.GetAllKeys().Count == antes + 1 && !nova.IsRevoked, "rotacao");
    var anel = new DirectoryInfo("/chaves");
    var segundo = DataProtectionProvider.Create(anel, o => o.SetApplicationName("Cofre.Lab"));
    var acesso = segundo.CreateProtector("Cofre.Recibo.v1", id.ToString("N"));
    Exigir(acesso.Unprotect(bruto) == "lote 31 recebido", "chave anterior");
    var depois = acesso.Protect("novo lote");
    Exigir(provedor.CreateProtector("Cofre.Recibo.v1", id.ToString("N")).Unprotect(depois) == "novo lote", "nova escrita");
    var novaSenha = identidade.Renovar("ana");
    Exigir(!identidade.Conferir("ana", senhaAna) && identidade.Conferir("ana", novaSenha), "senha renovada");
    Exigir(await Http(ana, "GET", rota, 200, "sessao anterior") == "lote 31 recebido", "rotacao e sessao");
    Console.WriteLine("OK 09 · anel ampliado, leitura cruzada e sessão anterior");
}
catch (InvalidOperationException e) when (e.Message.StartsWith("regra "))
{
    Console.Error.WriteLine(e.Message);
    return 42;
}
finally { await app.StopAsync(); }
return 0;
```

### Arquivo `aulas/09/defeito`

```bash
sed -i 's/antes + 1/antes + 2/' "$1/Program.cs"
```

---

[Duas entregas para a última vaga](08%20-%20Duas%20entregas%20para%20a%20%C3%BAltima%20vaga.md) · [Sumário](Sum%C3%A1rio.md) · [Uma caixa a mais no inventário](10%20-%20Uma%20caixa%20a%20mais%20no%20invent%C3%A1rio.md)
