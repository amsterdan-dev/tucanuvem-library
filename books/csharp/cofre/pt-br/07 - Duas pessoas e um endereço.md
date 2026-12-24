# 7. Duas pessoas e um endereço

A mensagem chegou a Bia por engano. Ela conhece o endereço inteiro de um recibo que realmente existe. Ana abre o mesmo endereço em outra mesa. Escolha o resultado para cada pessoa. Em que ponto o pedido de Bia deveria parar?

**Se estiver montando à mão**, salve agora os arquivos de “Arquivos da etapa”, no fim da página, em `aulas/07/`. Mantenha as etapas anteriores.

## Faça o caminho na ordem certa

Em `aulas/07/Program.cs`, encontre `MapGet("/documentos/{codigo:guid}"`. O formato de rota exige um GUID. Isso reduz ambiguidades de interpretação, mas não diz quem conhece o número. O identificador da pessoa surge de `c.User.Identity!.Name!`, depois da exigência de autenticação. O operador `!` informa uma premissa ao compilador. A proteção executável vem de `RequireAuthorization` e da construção da identidade.

```csharp
var titulo = await banco.Titulo(codigo, c.User.Identity!.Name!);
if (titulo == null) return Results.NotFound();
var conteudo = System.Text.Encoding.UTF8.GetBytes(await objetos.Ler(codigo));
```

O título está declarado obrigatório no banco. Por isso o resultado nulo serve para representar a ausência de uma linha acessível. Se o produto passar a aceitar recibos sem título, substitua essa convenção por uma consulta de existência ou por uma projeção com identificador obrigatório. Um detalhe aparentemente cosmético pode fechar a porta para documentos legítimos.

Agora percorra as chamadas.

| Pessoa | Pergunta que o servidor alcança | Resultado |
| --- | --- | --- |
| Visitante sem sessão | Existe uma identidade válida? | 401 |
| Bia com número real de Ana | Existe essa linha no conjunto de Bia? | 404 |
| Bia com número ausente | Existe essa linha no conjunto de Bia? | 404 |
| Ana com seu número | É possível abrir o objeto autorizado? | 200 e conteúdo |

Um 403 seria útil em um diretório compartilhado em que todos já conhecem os itens e precisam solicitar acesso. No balcão, o simples fato de existir um recibo pode ser privado. Escolhemos o mesmo status e corpo vazio para as duas consultas de Bia. Essa aproximação não demonstra tempos iguais. A [categoria API1 da OWASP](https://api-security.owasp.org/editions/2023/en/0x11-t10/) orienta a pensar em cada operação que recebe um identificador. A mesma discussão voltaria em edição, exclusão e exportação em lote.

## O documento muda de intérprete

Quem lê no próprio balcão também corre risco se o navegador interpretar texto como instrução. XSS acontece quando conteúdo não confiável passa a executar no contexto de uma página. O risco depende do destino. Um texto seguro em um nó de texto pode ganhar outro significado em HTML bruto, script ou URL. A [orientação da OWASP para XSS](https://cheatsheetseries.owasp.org/cheatsheets/Cross_Site_Scripting_Prevention_Cheat_Sheet.html) organiza as defesas por contexto.

Devolvemos os bytes UTF-8 com `text/plain`, uma disposição de anexo e o nome constante `recibo.txt`. `nosniff` orienta o navegador a respeitar o tipo declarado nos usos que ele cobre. `private, no-store` restringe o armazenamento em caches HTTP. Essas decisões reduzem formas de interpretação inesperada. A pessoa que baixa ainda pode guardar e encaminhar o arquivo. Uma futura prévia em HTML exigirá codificação apropriada no ponto de inserção, mesmo que o download atual funcione perfeitamente.

## Dê uma chance à hipótese errada

O programa cria um terceiro cliente anônimo e reaproveita os outros dois. Ele lê o mesmo endereço, compara os dois corpos de 404 e inspeciona o sucesso de Ana, inclusive os cabeçalhos. Antes de executar, escreva um defeito que passaria se só houvesse chamadas de Bia.

```bash
docker compose run --rm -T dev bash montar 07 aula
```

Pelo atalho, `./m aula 07` executa a mesma prova. Procure `OK 07 · 401, dois 404 e download reservado` e saída zero.

Se a rota devolvesse sempre 404, Bia não perceberia a diferença. Ana perceberia. Invoque `./m erro 07`. Agora quem pede na linha “outra pessoa” é a própria dona. Procure `regra outra pessoa esperado 404 obtido 200` e volte com `./m aula 07`. O teste separa as identidades. Para demonstrar também quantas chamadas chegaram ao depósito, seria preciso instrumentar `Ler`. O retorno antecipado está visível no código. Os status sozinhos não medem chamadas internas.

## Oficina de representação

Em `Program.cs` da aula 07, o cliente HTTP confere a resposta do servidor. Ele exige 200 e o texto esperado. Um 201 com o mesmo corpo deve falhar em `regra leitura`. A ausência de `nosniff` ou de uma das duas diretivas de cache deve falhar em `regra saida`. O cliente lê a disposição de anexo no cabeçalho. Só um teste com navegador poderia mostrar como ele lida com o download. Torne explícita também a escolha de nome. No cabeçalho `Content-Disposition`, procure a propriedade `FileName`. O nome pode vir entre aspas. Retire só as aspas das extremidades antes de comparar com `recibo.txt`. Depois de “saida”, acrescente a comparação.

```csharp
var nome = leitura.Content.Headers.ContentDisposition?.FileName?.Trim('"');
Exigir(nome == "recibo.txt", "nome do anexo");
```

Use `./m aula 07`. Mudar o título do recibo não deve mudar o nome do arquivo transmitido. O formato estável simplifica a emissão do cabeçalho, a custo de produzir nomes repetidos na pasta de downloads.

## Uma regra de saída para o extrato

Uma escola quer mostrar só a data de emissão no extrato da turma. A resposta de download completo já está protegida. O extrato pode devolver o mesmo objeto e deixar que o navegador esconda os campos?

**Comentário.** Projete uma resposta com os campos autorizados e teste o corpo recebido, antes da renderização. Uma coluna escondida ainda viaja ao cliente. Na história da cooperativa, Bia não conseguiu abrir o recibo de Ana. Ela ainda pode disputar espaço no serviço. Vamos escolher qual recurso limitar primeiro.

## Arquivos da etapa

Siga o cliente que carrega o cookie até o pedido de download. O que a prova deixa de verificar se você trocar Bia pela própria Ana?

Guarde estes arquivos em `aulas/07/`. O arquivo `defeito` é entrada de `montar`. Não o execute contra os originais.

### Arquivo `aulas/07/Program.cs`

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
await using var app = builder.Build();
app.UseCors("painel");
app.UseAuthentication();
app.UseAuthorization();
var provedor = app.Services.GetRequiredService<IDataProtectionProvider>();
await using var objetos = new Objetos(provedor);
await objetos.Abrir();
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
    Console.WriteLine("OK 07 · 401, dois 404 e download reservado");
}
catch (InvalidOperationException e) when (e.Message.StartsWith("regra "))
{
    Console.Error.WriteLine(e.Message);
    return 42;
}
finally { await app.StopAsync(); }
return 0;
```

### Arquivo `aulas/07/defeito`

```bash
sed -i 's/Http(bia, "GET", rota/Http(ana, "GET", rota/' "$1/Program.cs"
```

---

[A caixa longe do banco](06%20-%20A%20caixa%20longe%20do%20banco.md) · [Sumário](Sum%C3%A1rio.md) · [Duas entregas para a última vaga](08%20-%20Duas%20entregas%20para%20a%20%C3%BAltima%20vaga.md)
