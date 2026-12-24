# 10. Uma caixa a mais no inventário

O monitor mostrou 503 para o envio de Bia. A tela continuou com a contagem anterior. A equipe de armazenamento encontrou um objeto novo. Quem tem razão?

Comece sem o código. Num papel, divida a mesa em três colunas. Uma para documentos confirmados, uma para objetos e uma para eventos de aceite confirmados. A primeira linha do ensaio veio diretamente do banco e tem um objeto, sem evento. Ana ocupou a segunda vaga pela API. Antes da tentativa de Bia, escreva **2, 2, 1**.

**Se estiver montando à mão**, salve agora os arquivos de “Arquivos da etapa”, no fim da página, em `aulas/10/`. Mantenha as etapas anteriores.

## A fronteira de uma promessa

Em `aulas/10/Deposito.cs` há uma variante do envio do capítulo 8. O ponto de ensaio `SimularInterrupcao` é controlado pelo programa de testes. Não há campo HTTP para acioná-lo. Procure o trecho imediatamente depois da gravação no depósito e antes da confirmação do banco.

```csharp
if (SimularInterrupcao)
{
    await tx.RollbackAsync();
    await objetos.Remover(id);
    return Results.StatusCode(503);
}
```

Percorra a história devagar. A inclusão do documento e a inserção em `trilha` usam a mesma conexão e a mesma transação. Outra conexão não vê nenhum deles ainda. A escrita no S3 já terminou. Por um instante, as três colunas que uma pessoa de fora observaria são **2, 3, 1**. O rollback descarta o trabalho do banco. O terceiro objeto continua lá. Só a exclusão explícita o retira.

Chamamos essa segunda operação de compensação. Ela usa o identificador recém-gerado para aquela tentativa, jamais um nome de arquivo fornecido pela pessoa. Se outra tentativa pudesse reutilizar a mesma chave, precisaríamos distinguir versões antes de remover. Esta compensação cabe num caso estreito. A aplicação ainda está viva, sabe que não confirmou a transação e consegue conversar com o depósito.

![Após a gravação do objeto, a falha simulada desfaz a transação e remove o objeto criado. Conferimos se ficaram os dois documentos anteriores. Quando o resultado da confirmação é desconhecido, é preciso conciliá-lo.](imagens/recibos.png)

## Quando remover seria o segundo erro

Troque um detalhe. O banco recebeu o pedido de confirmação e a conexão caiu antes da resposta. É possível que a transação tenha sido confirmada. Apagar o objeto ao capturar qualquer exceção pode deixar uma linha legítima sem conteúdo. Devolver sucesso sem verificar também pode prometer um documento que não foi guardado.

Para lidar com esse cenário, eu mudaria o contrato antes de acrescentar uma repetição automática. Daria à intenção um identificador estável associado à dona e ao conteúdo. Uma tentativa repetida com a mesma intenção consultaria o recibo existente. Registraria o estado pendente de forma durável, reservaria a cota uma vez e usaria uma rotina de conciliação para decidir sobre pendências antigas. Os objetos ficariam inacessíveis até a confirmação. Seria preciso escolher prazo de espera, lidar com resultado desconhecido e guardar evidência das decisões. A bancada atual cria um identificador novo por tentativa. Ela não implementa esse protocolo.

## Qual histórico serve a quem?

A tabela `trilha` registra aceites com identificador, pessoa e ação. Uma chave estrangeira exige um documento correspondente. A chave primária permite um aceite por documento. O modelo é pequeno de propósito. Não cobre uma sequência completa de alterações nem é imutável contra uma conta administrativa.

Para as respostas 404 em `/documentos`, o middleware usa um contador de processo. `Interlocked.Increment` mantém a atualização atômica entre pedidos do mesmo processo. O contador mostra duas recusas anteriores e uma terceira no sentido inverso, sem copiar para o log título, endereço completo, cookie ou texto. Não informa se uma pessoa digitou um número errado. Não sobreviveria a um reinício. Para uma operação real, especifique histórico protegido de recusas, correlação, horário, acesso mínimo, prazo de retenção e destino separado. A [orientação da OWASP sobre logs](https://cheatsheetseries.owasp.org/cheatsheets/Logging_Cheat_Sheet.html) ajuda a revisar tanto as ausências quanto o excesso de informação.

## Por que Bia consegue avançar enquanto Ana espera?

A aula 8 contou os aceites de Ana. Uma fila única para todas as pessoas também passaria naquele teste. Agora queremos observar o custo dessa escolha. Em `aulas/10/Program.cs`, marque a abertura de `guarda` e a linha que desfaz a transação. Entre essas duas linhas, uma conexão independente mantém ocupada a trava usada para a cota de Ana.

1. Ana já preencheu as duas vagas. O novo envio só pode receber `409` depois que o serviço conseguir entrar na seção que confere a cota.
2. A conexão fiscal procura no PostgreSQL uma sessão bloqueada pela conexão de guarda. Se o envio de Ana já terminou, ou se o fiscal não viu a espera dentro do prazo, pare. Encontrar dois documentos no fim ainda permitiria uma fila errada.
3. Com Ana parada, Bia envia a nota. Ativamos a falha conhecida depois da escrita do objeto. Bia recebe `503` e Ana ainda aguarda. **Neste ensaio o erro de Bia é evidência de que ela avançou.** Uma fila geral presa atrás de Ana impediria Bia de chegar a esse ponto.
4. O `finally` libera a trava mesmo se a verificação falhar. Agora a resposta de Ana deve confirmar que a cota já estava completa. Procure `Ana esperou, Bia chegou ao ponto de compensação`. O experimento mede essas duas identidades num banco isolado. Ele não estabelece justiça na fila nem garante que pessoas diferentes jamais compartilhem um valor de hash.

Há dois relógios no ensaio. O fiscal tem até cinco segundos para observar a espera. Se não a vir, procure `regra espera individual`. Já a chamada de Bia usa `WaitAsync` com dez segundos. Uma `TimeoutException` nessa chamada interrompe o ensaio e não equivale à recusa prevista com saída 42. Antes de interpretar os totais, confirme que Bia recebeu 503 e que o programa registrou a chegada à compensação.

## Refaça o plantão

Primeiro veja o defeito. `./m erro 10` omite a retirada do objeto na montagem temporária. Procure `regra compensacao` e saída 42. Os números do banco continuam certos. O terceiro objeto é a diferença que uma prova só de status perderia. Os recursos exclusivos da execução são liberados ao encerrar a bancada. A medição acontece antes da limpeza.

```bash
docker compose run --rm -T dev bash montar 10 aula
```

Pelo atalho, `./m aula 10` executa a mesma prova. Procure `OK 10 · 503, recuperação, três documentos, três objetos, dois eventos e três 404` e saída zero.

| Momento medido | Documentos | Objetos | Aceites |
| --- | --- | --- | --- |
| Disputa de Ana resolvida | 2 | 2 | 1 |
| Bia recebe 503 com compensação | 2 | 2 | 1 |
| Bia repete com sucesso | 3 | 3 | 2 |
| Ana tenta abrir a via de Bia | 3 | 3 | 2 |

O programa usa `textoBia` nas duas tentativas. Compare o conteúdo antes de interpretar a segunda como repetição. A contagem de 3, 3 e 2 é feita logo após o 201 e novamente depois da recusa a Ana. O retorno 503 representa uma falha conhecida antes do commit. O sucesso posterior não prova idempotência se a resposta de um commit já confirmado se perder.

O teste compara ainda o título e o texto do novo identificador e relaciona cada aceite à dona na tabela de documentos. Bia recebe literalmente `<tabela> e recibo`. Ana recebe 404. O corpo de texto não virou uma prévia HTML. Agora podemos responder à pergunta da primeira página nos dois sentidos.

## E se tiverem devolvido a caixa errada?

Feche a coluna dos totais. Digamos que os recibos guardados sejam 12 e 19. Bia envia o 26. Alguém remove o 12 por engano e deixa o 26. Quantas caixas restam? A qual mesa você deve uma explicação?

**Resposta comentada.** Continuam duas. A dona do 12 perdeu o próprio texto. A comparação que interessa agora é entre os números `{12, 19}` e `{19, 26}`. O 12 falta. O 26 sobrou. Contar as caixas responderia “duas” antes e depois.

No programa da aula 10, procure `vencedor`. As duas entregas de Ana disputam a segunda vaga com textos diferentes. A resposta `201` precisa identificar uma via nova. Consultamos esse número como Ana e comparamos o texto recuperado com o envio vencedor. Se o servidor repetir o primeiro número ou guardar o texto do outro pedido, a contagem sozinha não acusará o erro.

Agora procure `originais`. Antes da falha, lemos os identificadores no banco e no depósito. Em `trocados` simulamos a substituição de um número só numa cópia em memória. `SetEquals` recusa a troca mesmo com a mesma quantidade. Depois do 503 exigimos os dois números originais em ambos os serviços. Depois do 201 acrescentamos exatamente o número que Bia recebeu.

Mesmo com os números certos, alguém poderia ter substituído o texto sob um deles. Imagine que a via vencedora de Ana agora diga “outra via”. Quais conjuntos mudariam?

**Resposta comentada.** Os conjuntos seriam idênticos. Para distinguir os dois estados, `ConferirViasDeAna` relê os dois textos e consulta os títulos em nome de Ana. Fazemos isso logo após a compensação e novamente depois do 201 de Bia. Se aparecer `regra vias preservadas compensacao`, examine os recibos logo depois do 503. Se aparecer `regra vias preservadas retomada`, a primeira comparação passou. Investigue a gravação que devolveu 201. Também abrimos a via de Bia e comparamos o texto.

Há um limite de escala. O depósito do ensaio cabe numa resposta de listagem. Num inventário maior precisaríamos percorrer todas as páginas e definir como lidar com mudanças durante a contagem.

## Oficina de conciliação

Há três documentos, três objetos e dois aceites. Mesmo com esses totais, um aceite poderia estar em nome de uma pessoa errada. E se você também precisasse comprovar o instante em que o aceite aconteceu? Escolha uma propriedade que possa provar com o esquema atual. Logo depois da asserção “inventario final” e antes da consulta de auditoria, verifique quem recebeu o aceite do novo documento de Bia.

```csharp
await using var reciboBia = banco.Fonte.CreateCommand(
    "SELECT pessoa FROM trilha WHERE id=$1 AND acao='aceito'");
reciboBia.Parameters.AddWithValue(novo);
Exigir(await reciboBia.ExecuteScalarAsync() as string == "bia", "aceite individual");
```

Rode `./m aula 10`. A chave primária garante no máximo um evento por documento. O valor encontrado revela o titular registrado. A consulta geral que vem depois também detectaria uma atribuição errada. A vantagem da consulta individual antes dela é indicar qual documento investigar.

Na sua cópia de `aulas/10/Deposito.cs`, troque temporariamente `evento.Parameters.AddWithValue(dona);` por `evento.Parameters.AddWithValue("ana");`. Repita a aula. A quantidade de eventos continua correta, mas a prova deve parar em `regra aceite individual`. Restaure a linha e confira a recuperação com `./m aula 10`.

A questão do prazo continua aberta, pois a tabela não grava horário. Uma boa revisão também identifica perguntas que o esquema tornou impossíveis de responder.

## Reconstrua desde o balcão vazio

Na raiz do pacote, execute uma vez a sequência completa. `validar` monta duas cópias novas por capítulo e confere a regra associada ao código 42 antes de aceitar o vermelho. A segunda montagem deve terminar bem. A primeira chamada também precisa das imagens construídas no capítulo 1.

```bash
docker compose run --rm -T dev bash validar
```

Use `./m validar` nas próximas vezes. Espere dez linhas `VERMELHO` e dez linhas `OK`. Para comparar com uma imagem que contém apenas o runtime e a aplicação publicada, ative o perfil de entrega local. `--build` constrói os estágios do Dockerfile, publica em uma pasta da imagem e inicia a bancada final. Nenhum serviço remoto recebe o livro ou a aplicação.

```bash
docker compose --profile entrega run --build --rm -T bancada
```

Espere a mesma linha `OK 10`. É um executável de ensaio que se encerra sozinho. Antes de descartar volumes, confira o nome do projeto que você reservou. Se quiser retornar depois, use `./m parar`.

## Decida sem o roteiro

Um hospital recebe comprovantes fictícios de entrega de equipamento. Duas unidades podem encaminhar a mesma entrega. A equipe quer liberar uma versão que verifica o cookie e conta registros uma vez por noite. Escreva um parecer de seis linhas. Inclua o dano, a fronteira de autorização, uma prova que separa duas falhas, uma alternativa, um custo e a condição de liberação. Só então compare.

**Parecer comentado.** Eu adiaria a abertura. Uma entrega repetida pode tomar duas vagas e um comprovante pode atravessar unidades. A autorização precisa associar pessoa, unidade e entrega. Repetiria a mesma intenção depois de uma resposta perdida e depois tentaria lê-la por outra unidade. Compararia identificadores, conteúdo, registro de aceite e ausência de efeito na segunda unidade. Uma reserva durável com conciliação adiciona estados e trabalho operacional. Uma opção mais simples, para texto pequeno, é manter conteúdo e registro na mesma transação com uma restrição de unicidade para a intenção. Liberaria quando a prova de repetição, as recusas, a restauração e o tratamento de pendências estivessem demonstrados no ambiente escolhido.

O painel verde da abertura continua útil. Agora sabemos que pergunta ele responde e quais perguntas exigem abrir o inventário.

## Arquivos da etapa

Risque a remoção do objeto depois de uma falha e desenhe onde a cópia fica. A contagem de linhas no banco sozinha denunciaria o problema?

Guarde estes arquivos em `aulas/10/`. O arquivo `defeito` é entrada de `montar`. Não o execute contra os originais.

### Arquivo `aulas/10/Deposito.cs`

```csharp
using Npgsql;

public sealed class Deposito(Banco banco, Objetos objetos)
{
    // Ponto de ensaio interno. O contrato HTTP não controla esta opção.
    public bool SimularInterrupcao { get; set; }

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
        if (SimularInterrupcao)
        {
            await tx.RollbackAsync();
            await objetos.Remover(id);
            return Results.StatusCode(503);
        }
        await tx.CommitAsync();
        return Results.Created($"/documentos/{id}", id);
    }
}
```

### Arquivo `aulas/10/Program.cs`

```csharp
using System.Net.Http.Json;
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
var negacoes = 0;
app.Use(async (c, proximo) => {
    await proximo();
    if (c.Response.StatusCode == 404 && c.Request.Path.StartsWithSegments("/documentos"))
        Interlocked.Increment(ref negacoes);
});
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
    async Task<(int Status, Guid Id, string Texto)> Disputar(string texto)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, "/documentos");
        req.Headers.Add("X-Cofre", ta);
        req.Content = JsonContent.Create(new Recibo("segunda via", texto));
        using var r = await ana.SendAsync(req);
        var recebido = (int)r.StatusCode == 201
            ? await r.Content.ReadFromJsonAsync<Guid>() : Guid.Empty;
        return ((int)r.StatusCode, recebido, texto);
    }
    var disputa = await Task.WhenAll(Disputar("entrega da manhã"), Disputar("entrega da tarde"));
    Exigir(disputa.Select(x => x.Status).Order().SequenceEqual(new[] { 201, 409 }), "ultima vaga");
    var vencedor = disputa.Single(x => x.Status == 201);
    Exigir(vencedor.Id != Guid.Empty && vencedor.Id != id &&
        await banco.Titulo(vencedor.Id, "ana") == "segunda via", "id do vencedor");
    Exigir(await Http(ana, "GET", $"/documentos/{vencedor.Id}", 200, "segunda via")
        == vencedor.Texto, "conteudo do vencedor");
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
    Exigir(negacoes == 2, "negacoes");
    var textoBia = """{"titulo":"nota","texto":"<tabela> e recibo"}""";
    async Task<HashSet<Guid>> Documentos()
    {
        await using var consulta = banco.Fonte.CreateCommand("SELECT id FROM documentos");
        await using var leitor = await consulta.ExecuteReaderAsync();
        var ids = new HashSet<Guid>();
        while (await leitor.ReadAsync()) ids.Add(leitor.GetGuid(0));
        return ids;
    }
    var originais = await Documentos();
    Exigir(originais.SetEquals(new[] { id, vencedor.Id }) &&
        originais.SetEquals(await objetos.Identificadores()), "inventario inicial");
    var trocados = new HashSet<Guid>(originais);
    trocados.Remove(id);
    trocados.Add(Guid.Empty);
    Exigir(trocados.Count == originais.Count && !originais.SetEquals(trocados), "mesmo total");

    // O mesmo bloqueio de Ana deve suspender só o envio de Ana.
    await using (var guarda = await banco.Fonte.OpenConnectionAsync())
    await using (var tx = await guarda.BeginTransactionAsync())
    {
        await using var fechar = new Npgsql.NpgsqlCommand(
            "SELECT pg_advisory_xact_lock(hashtext('ana'))", guarda);
        await fechar.ExecuteNonQueryAsync();
        var pendente = Http(ana, "POST", "/documentos", 409, "cota apos espera", bom, ta);
        try
        {
            await using var fiscal = banco.Fonte.CreateCommand("""
                SELECT EXISTS (SELECT FROM pg_stat_activity
                  WHERE datname=current_database() AND usename=current_user
                  AND wait_event_type='Lock' AND $1=ANY(pg_blocking_pids(pid)))
                """);
            fiscal.Parameters.AddWithValue(guarda.ProcessID);
            var prazo = System.Diagnostics.Stopwatch.StartNew();
            bool esperou = false;
            while (!pendente.IsCompleted && prazo.Elapsed < TimeSpan.FromSeconds(5))
            {
                if ((bool)(await fiscal.ExecuteScalarAsync())!) { esperou = true; break; }
                await Task.Delay(20);
            }
            Exigir(esperou, "espera individual");
            deposito.SimularInterrupcao = true;
            await Http(bia, "POST", "/documentos", 503, "falha conhecida", textoBia, tb)
                .WaitAsync(TimeSpan.FromSeconds(10));
            Exigir(!pendente.IsCompleted, "cotas independentes");
        }
        finally
        {
            deposito.SimularInterrupcao = false;
            await tx.RollbackAsync();
            await pendente;
        }
    }
    Console.WriteLine("Ana esperou, Bia chegou ao ponto de compensação");
    Exigir(await banco.Contar() == (2L, 1L) && await objetos.Contar() == 2, "compensacao");

    Exigir(originais.SetEquals(await Documentos()) &&
        originais.SetEquals(await objetos.Identificadores()), "mesmos dois documentos");
    async Task ConferirViasDeAna(string etapa)
    {
        Exigir(await objetos.Ler(id) == "lote 31 recebido" &&
            await objetos.Ler(vencedor.Id) == vencedor.Texto &&
            await banco.Titulo(id, "ana") == "D'Ávila" &&
            await banco.Titulo(vencedor.Id, "ana") == "segunda via", "vias preservadas " + etapa);
    }
    await ConferirViasDeAna("compensacao");
    var resposta = await Http(bia, "POST", "/documentos", 201, "retomada", textoBia, tb);
    Exigir(await banco.Contar() == (3L, 2L) && await objetos.Contar() == 3, "aceite de bia");
    var novo = System.Text.Json.JsonSerializer.Deserialize<Guid>(resposta);

    var finais = new HashSet<Guid>(originais) { novo };
    Exigir(finais.Count == 3 && finais.SetEquals(await Documentos()) &&
        finais.SetEquals(await objetos.Identificadores()), "tres documentos esperados");
    await ConferirViasDeAna("retomada");
    var caminho = $"/documentos/{novo}";
    Exigir(await Http(bia, "GET", caminho, 200, "propria via") == "<tabela> e recibo", "texto fiel");
    await Http(ana, "GET", caminho, 404, "inverso");
    Exigir(negacoes == 3 && await banco.Contar() == (3L, 2L) && await objetos.Contar() == 3, "inventario final");
    await using var auditoria = banco.Fonte.CreateCommand("""
        SELECT count(*) FROM trilha t JOIN documentos d USING (id)
        WHERE t.pessoa=d.dona AND t.acao='aceito' AND t.id<>$1
        """);
    auditoria.Parameters.AddWithValue(id);
    Exigir((long)(await auditoria.ExecuteScalarAsync())! == 2, "auditoria");
    Exigir(await banco.Titulo(novo, "bia") == "nota" && await objetos.Ler(novo) == "<tabela> e recibo", "paridade");
    Console.WriteLine("OK 10 · 503, recuperação, três documentos, três objetos, dois eventos e três 404");
}
catch (InvalidOperationException e) when (e.Message.StartsWith("regra "))
{
    Console.Error.WriteLine(e.Message);
    return 42;
}
finally { await app.StopAsync(); }
return 0;
```

### Arquivo `aulas/10/defeito`

```bash
sed -i '/await objetos.Remover(id);/d' "$1/Deposito.cs"
```

---

[O plantão em que trocamos as chaves](09%20-%20O%20plant%C3%A3o%20em%20que%20trocamos%20as%20chaves.md) · [Sumário](Sum%C3%A1rio.md)
