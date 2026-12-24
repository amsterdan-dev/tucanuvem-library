# 8. Duas entregas para a última vaga

Ana já tem um recibo. O plano permite dois. Ela confirma outro envio no balcão e quase ao mesmo tempo confirma pelo celular. Cada pedido carrega texto válido, sessão válida e ficha válida. Se cada um ler o número um, qual deles sabe que deve recuar?

**Se estiver montando à mão**, salve agora os arquivos de “Arquivos da etapa”, no fim da página, em `aulas/08/`. Mantenha as etapas anteriores.

## Distinguir três orçamentos

O tamanho do corpo limita uma unidade de trabalho. A taxa de entrada limita quantas vezes pagamos um custo por período. A cota de documentos limita o que fica depois de atender. Um pedido pequeno em baixa frequência ainda pode consumir toda uma prateleira. Um login inválido pode gastar CPU mesmo sem guardar nada.

Em `aulas/08/Program.cs` ligue `AddRateLimiter` ao serviço e `RequireRateLimiting` ao endpoint de entrada. A janela fixa admite quatro pedidos em cinco minutos, com fila zero e rejeição 429. O tamanho foi escolhido para enxergarmos a borda em poucos passos. A janela é compartilhada nesta instância. Um cliente pode esgotar o orçamento dos outros e duas réplicas podem admitir mais que uma. Compare com uma política particionada, limites na borda e um orçamento coordenado. Cuidado para não criar uma partição sem limite para cada valor arbitrário recebido.

Recupere a contagem desde o início do programa. Bia errou uma vez. Ana entrou. Bia entrou. São três pedidos. O próximo login errado chega ao verificador e recebe 401. O quinto é recusado com 429. Alterar os casos iniciais exige rever a preparação. A [documentação do limitador](https://learn.microsoft.com/en-us/aspnet/core/performance/rate-limit?view=aspnetcore-10.0) permite comparar janela fixa, deslizante e limites de concorrência. Para reduzir picos na virada, uma janela deslizante pode valer o custo de acompanhar segmentos.

## O intervalo perigoso

Escreva duas colunas em papel. Em ambas, faça “contar, decidir, inserir”. Primeiro intercale as duas contagens antes das inserções. Mesmo colocando cada sequência numa transação, em leitura confirmada as duas podem passar pela decisão com a mesma fotografia. A operação precisa de uma fronteira que cubra a leitura decisiva e a confirmação.

Abra `aulas/08/Deposito.cs`. `Enviar` valida o conteúdo de novo, escolhe a dona pela sessão e abre uma transação em `ReadCommitted`. Em seguida aparece esta instrução.

```csharp
await using (var trava = new NpgsqlCommand("SELECT pg_advisory_xact_lock(hashtext($1))", c))
{
    trava.Parameters.AddWithValue(dona);
    await trava.ExecuteNonQueryAsync();
}
```

O [bloqueio consultivo transacional](https://www.postgresql.org/docs/18/explicit-locking.html) é um acordo entre os escritores. A primeira transação ocupa a chave derivada do nome e a segunda espera. O `SELECT count(*)` vem em uma instrução **separada**. Nesse isolamento, a instrução que começa depois da espera pode ver a confirmação anterior. A segunda contagem encontra dois e devolve 409. O descarte da transação libera a trava também no caminho da recusa.

`hashtext` só distribui nomes em chaves de coordenação. Uma colisão pode fazer pessoas distintas esperarem uma pela outra. O predicado da consulta ainda compara o nome completo. Se houver uma linha de conta estável para cada pessoa, bloquear a própria linha ou decrementar um saldo com condição pode tornar a regra mais explícita. Um escritor que ignorar a convenção atual pode violar a cota.

## Quanto tempo seguramos a chave?

Leia o restante de `Enviar`. A operação cria um identificador, registra o título, prepara um evento de aceite, grava o objeto e confirma o banco. Enquanto espera pela rede, ocupa a conexão e a trava. Para recibos pequenos na bancada o caminho é fácil de acompanhar. Para arquivos grandes, considere reservar espaço, expor um estado pendente, enviar o conteúdo fora da transação e finalizar depois. O preço inclui expirar reservas e tratar repetição.

O ensaio primeiro tenta gravar um campo protegido, um pedido sem ficha e um texto grande. Devem continuar um documento de preparação, um objeto e nenhum aceite da API. Em seguida `Task.WhenAll` reúne duas tarefas de envio iniciadas antes da espera conjunta. Não preveja qual será mais rápida.

```bash
docker compose run --rm -T dev bash montar 08 aula
```

Pelo atalho, `./m aula 08` executa a mesma prova. Procure `OK 08 · cota 201 e 409, janela 429, estado 2/2/1` e saída zero.

A comparação ordena os status. O par esperado é 201 e 409. Um terceiro envio recebe 409. Restam dois documentos, dois objetos e um evento porque a primeira linha veio da preparação direta. O ensaio permite sobreposição, mas o escalonador pode executar parte do trabalho em série. Os resultados não demonstram sozinhos que houve espera no banco em toda execução.

Leia o estado `2/2/1` na ordem documentos, objetos e eventos. O código agrupa os dois números que vêm do PostgreSQL. Por isso `banco.Contar() == (2L, 1L)` confere documentos e eventos. O número do meio vem de `objetos.Contar() == 2`.

Execute `./m erro 08`. Na cópia, o limite subiu para três. Duas respostas de sucesso agora violam `regra ultima vaga` de maneira observável mesmo que os pedidos corram em série. Volte com `./m aula 08`. Esse defeito testa a cota. Para medir contenção de verdade, instrumente o instante da trava e segure a primeira transação em um ambiente separado.

## Oficina de contabilidade

Na aula 08, verifique se um envio de Ana criou um documento em nome de Bia. Consulte a coluna `dona` de `documentos`. Por enquanto, deixe a autoria dos eventos de `trilha` para a conciliação da aula 10. Antes de abrir a ficha `passe`, faça uma consulta independente usando o mesmo estilo de parâmetros do capítulo 5.

```csharp
await using var contaBia = banco.Fonte.CreateCommand(
    "SELECT count(*) FROM documentos WHERE dona=$1");
contaBia.Parameters.AddWithValue("bia");
Exigir((long)(await contaBia.ExecuteScalarAsync())! == 0, "cota de bia");
```

O total global de dois continuaria correto se o segundo documento fosse associado à pessoa errada. Agora sua auditoria consegue distinguir quantidade de atribuição.

## A cota atravessa uma transferência?

Ana vai doar uma de suas vagas a Bia. A atualização precisa mexer em duas contas. Escreva a ordem de aquisição se Bia puder simultaneamente fazer o percurso inverso.

**Comentário.** Ordene as chaves de maneira estável, adquira na mesma ordem em todos os fluxos, confira os dois saldos sob proteção e confirme a transferência como unidade. Preveja como repetir uma operação interrompida sem doar duas vezes. A regra central continua a mesma. A observação que autoriza uma mudança precisa valer até a gravação.

## Arquivos da etapa

Conte as vagas depois da primeira entrega. Mudar o limite de duas para três pode aceitar dois envios mesmo com uma trava correta. Separe a regra de capacidade do mecanismo de exclusão.

Guarde estes arquivos em `aulas/08/`. O arquivo `defeito` é entrada de `montar`. Não o execute contra os originais.

### Arquivo `aulas/08/Deposito.cs`

```csharp
using Npgsql;

public sealed class Deposito(Banco banco, Objetos objetos)
{
    public async Task<IResult> Enviar(Recibo r, HttpContext ctx)
    {
        if (!r.Aceitavel()) return Results.UnprocessableEntity();
        var dona = ctx.User.Identity!.Name!;
        await using var c = await banco.Fonte.OpenConnectionAsync();
        await using var tx = await c.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
        await using (var trava = new NpgsqlCommand("SELECT pg_advisory_xact_lock(hashtext($1))", c))
        {
            trava.Parameters.AddWithValue(dona);
            await trava.ExecuteNonQueryAsync();
        }
        await using (var total = new NpgsqlCommand("SELECT count(*) FROM documentos WHERE dona=$1", c))
        {
            total.Parameters.AddWithValue(dona);
            if ((long)(await total.ExecuteScalarAsync())! >= 2) return Results.Conflict();
        }
        var id = Guid.NewGuid();
        await Banco.Registrar(c, id, dona, r.Titulo);
        await using (var evento = new NpgsqlCommand(
            "INSERT INTO trilha(id,pessoa,acao) VALUES ($1,$2,'aceito')", c))
        {
            evento.Parameters.AddWithValue(id);
            evento.Parameters.AddWithValue(dona);
            await evento.ExecuteNonQueryAsync();
        }
        await objetos.Gravar(id, r.Texto);
        await tx.CommitAsync();
        return Results.Created($"/documentos/{id}", id);
    }
}
```

### Arquivo `aulas/08/Program.cs`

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
    Console.WriteLine("OK 08 · cota 201 e 409, janela 429, estado 2/2/1");
}
catch (InvalidOperationException e) when (e.Message.StartsWith("regra "))
{
    Console.Error.WriteLine(e.Message);
    return 42;
}
finally { await app.StopAsync(); }
return 0;
```

### Arquivo `aulas/08/defeito`

```bash
sed -i 's/>= 2/>= 3/' "$1/Deposito.cs"
```

---

[Duas pessoas e um endereço](07%20-%20Duas%20pessoas%20e%20um%20endere%C3%A7o.md) · [Sumário](Sum%C3%A1rio.md) · [O plantão em que trocamos as chaves](09%20-%20O%20plant%C3%A3o%20em%20que%20trocamos%20as%20chaves.md)
