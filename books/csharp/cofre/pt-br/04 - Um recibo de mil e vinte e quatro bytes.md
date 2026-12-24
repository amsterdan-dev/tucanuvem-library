# 4. Um recibo de mil e vinte e quatro bytes

O balcão anuncia “até 1.024”. Bia envia 513 letras e recebe uma recusa. O formulário contou letras, o banco reservou bytes e a equipe de redes mediu o pedido inteiro. Quem precisa corrigir o contador?

Marque no desenho do primeiro capítulo onde o byte é medido. Primeiro passam cabeçalhos e corpo JSON. Depois que o JSON vira um objeto, sobram duas cadeias relevantes. Só uma contém o texto a guardar.

**Se estiver montando à mão**, salve agora os arquivos de “Arquivos da etapa”, no fim da página, em `aulas/04/`. Mantenha as etapas anteriores.

## Escolha o contrato mais estreito que resolve o caso

A cooperativa só precisa de declarações de texto. Um arquivo multimídia exigiria outro projeto de validação, isolamento e distribuição. Em `aulas/04/Recibo.cs`, leia primeiro a declaração do tipo e seus atributos. Depois examine o predicado. Os dois já fazem parte do arquivo completo.

```csharp
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record Recibo(string Titulo, string Texto)
```

O atributo instrui o desserializador a rejeitar propriedades desconhecidas. Assim a tentativa de escolher `dona` recebe 400. A alternativa de ignorar campos extras facilita clientes mais novos falando com servidores antigos. Aqui preferimos descobrir cedo que um cliente acredita ter permissão para escolher outra pessoa. É preciso coordenar a evolução do contrato. A decisão final continua em quem grava o registro.

Outro pedido traz `url`. A cooperativa quer “facilitar” permitindo indicar um documento remoto. Ao buscar esse endereço o servidor emprestaria sua posição na rede a uma escolha externa. Esse é o problema de SSRF. Neste produto, retire a faculdade de escolher o destino. Não há cliente de importação remota, e o endereço do depósito virá da configuração interna. Uma sequência que parece um endereço ainda pode ser guardada como texto inerte.

Se a importação virar requisito, desenhe outro fluxo, com conectores aprovados, destino determinado pela aplicação, política de saída, controle de redirecionamentos e limites de resposta. A [orientação da OWASP sobre SSRF](https://cheatsheetseries.owasp.org/cheatsheets/Server_Side_Request_Forgery_Prevention_Cheat_Sheet.html) ajuda a distinguir esse produto daquele que estamos construindo.

## Qual dos dois lotes chegou?

Imagine que a tela de conferência leia a primeira ocorrência de cada nome. Um único recibo chega assim ao balcão.

```json
{"titulo":"via","texto":"lote 31","texto":"lote 32"}
```

A tela mostra o lote 31. Se a API escolher a última ocorrência, a pessoa vai conferir um lote e guardar outro. Os dois textos cabem no limite e o nome `texto` pertence ao contrato. Qual verificação ainda pode distinguir as entradas depois que sobra apenas uma string?

A [seção 4 da RFC 8259](https://www.rfc-editor.org/rfc/rfc8259.html#section-4) recomenda nomes únicos e descreve diferenças entre leitores de JSON. No .NET 10, [`AllowDuplicateProperties`](https://learn.microsoft.com/dotnet/api/system.text.json.jsonserializeroptions.allowduplicateproperties?view=net-10.0) permite repetições por padrão. Veja onde o construtor de `Laboratorio`, em `aulas/01/Base.cs`, escolhe a política da nossa API.

```csharp
Config.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.AllowDuplicateProperties = false);
```

Essa configuração vale para a [leitura de JSON nas APIs mínimas](https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis/parameter-binding?view=aspnetcore-10.0#configure-json-deserialization-options-globally). Ao encontrar os dois valores, o desserializador sinaliza um erro e a rota responde 400 antes de chamar `Aceitavel`. A regra alcança também a entrada de usuários. Outra chamada a `JsonSerializer.Deserialize` com opções próprias precisa tomar sua própria decisão.

Em `aulas/04/Program.cs`, procure `duplo`. O teste envia o JSON escrito à mão. Se criássemos um `Recibo` e o serializássemos para testar, a repetição já teria desaparecido. Na sua cópia de estudo, troque somente o `false` dessa opção por `true` e execute no Bash da raiz dessa mesma cópia, onde fica `compose.yaml`.

```bash
docker compose run --rm -T dev bash montar 04 aula
```

Procure `regra texto duplo esperado 400 obtido 204` e saída 42. Esse 204 demonstra que o pedido passou. A prévia não devolve o texto, portanto o código sozinho não identifica qual valor venceu. Restaure `false` em `aulas/01/Base.cs` e repita a aula 04. Repor apenas a pasta 04 deixaria a alteração ativa. Quando abrirmos a rota de gravação, enviaremos os mesmos bytes com a ficha válida e contaremos os registros e objetos que restaram.

## Faça duas contas à mão

`Aceitavel` rejeita texto vazio e caracteres de controle, exceto a quebra de linha LF no conteúdo. O limite do título usa `Length`, ou seja, unidades UTF-16. Um nome com emoji pode consumir mais de uma unidade por símbolo percebido. O limite do conteúdo usa `Encoding.UTF8.GetByteCount`. A letra `á` precomposta do teste ocupa dois bytes em UTF-8.

| Entrada em `Texto` | Conta | Decisão depois da leitura do JSON |
| --- | --- | --- |
| 512 cópias de `á` | 512 × 2 = 1.024 | Cabe |
| 512 cópias de `á` e um `a` | 512 × 2 + 1 = 1.025 | Excede |
| 513 cópias de `á` | 513 × 2 = 1.026 | Excede |
| Uma linha só com espaços | Pequena | Falta informação |

No transporte, a mesma letra pode viajar representada por uma sequência JSON escapada. Por isso o Kestrel em `Base.cs` tem uma barreira separada de 16.384 bytes no corpo. Ela atua antes que um campo enorme consuma a memória destinada à leitura normal. Em um serviço exposto, alinhe esse orçamento ao do proxy e considere tempo, cabeçalhos e número de requisições. Veja como a [OWASP trata o recebimento de arquivos](https://cheatsheetseries.owasp.org/cheatsheets/File_Upload_Cheat_Sheet.html). Para um PDF, verificar somente a extensão deixaria sem resposta o problema do conteúdo ativo.

## Antecipe a primeira recusa

No `Program.cs` desta aula, `POST /validar` devolve 204 quando o contrato é aceito e 422 quando o objeto foi lido e falhou na regra. Não há gravação ainda. O cliente `Corpo(17000)` atravessa a primeira barreira de tamanho antes da regra de negócio. A expectativa para esse caso é 413. Já `extra` e `remoto` falham ao transformar JSON em `Recibo` e recebem 400.

```bash
docker compose run --rm -T dev bash montar 04 aula
```

Pelo atalho, `./m aula 04` executa a mesma prova. Procure `OK 04 · campos, URL, 1024 bytes e limite HTTP` e saída zero.

A resposta 204 da prévia não reserva espaço e não concede licença para gravar depois. A rota de gravação precisará repetir a política. Teste o desvio de dois bytes com `./m erro 04`. O limite passa temporariamente para 1.026 e a entrada de 513 letras escapa. Veja `regra bytes esperado 422 obtido 204` e refaça `./m aula 04`.

## O mesmo símbolo, duas medidas

Em `aulas/04/Program.cs`, localize `Limite`. Antes de rodar a aula outra vez, cubra os códigos de resposta de `titulo exato` e `titulo excedente`. A primeira etiqueta leva 58 letras a e o símbolo 🐾. A segunda leva 59 e o mesmo símbolo. Qual delas passa?

O símbolo ocupa duas unidades UTF-16. Os comprimentos medidos por `Length` são 60 e 61. A primeira passa com `204` e a segunda recebe `422`. O leitor vê apenas uma pegada no fim de cada sequência. Especificar “sessenta caracteres” no formulário deixaria a equipe sem saber como reproduzir a medida.

Agora procure `quebra no corpo`. Um texto pode ocupar duas linhas. Um título que carregamos para uma única linha da lista não admite essa quebra. A bancada troca o lugar do mesmo caractere de controle, o LF, e exige `204` no texto e `422` no título. O limite de bytes do corpo continua valendo nas duas situações.

## Oficina de fronteiras

O caso `umAMais` acrescenta um único `a` ao lote de 512 letras `á`. Se a regra aceitasse até 1.025 bytes, o caso de 513 letras ainda receberia 422. O novo caso receberia 204 e a prova pararia em `regra byte excedente esperado 422 obtido 204`.

Agora investigue o erro oposto. Alguém decide recusar qualquer texto com mais de 512 unidades UTF-16. Qual texto válido essa decisão barraria? Escreva uma prova logo depois da chamada que usa `Corpo(513)`. Use apenas a letra `a` e ocupe todos os bytes disponíveis.

```csharp
var vizinho = new Recibo("via", new string('a', 1024));
var json = System.Text.Json.JsonSerializer.Serialize(vizinho);
await Http(ana, "POST", "/validar", 204, "mil e vinte e quatro letras", json, ta);
```

Repita com `./m aula 04`. O cliente envia 1.024 letras de um byte e espera 204. Na sua cópia de `Recibo.cs`, acrescente `Texto.Length <= 512 &&` antes de `Encoding.UTF8.GetByteCount(Texto) <= 1024`. A nova prova deve acusar `regra mil e vinte e quatro letras esperado 204 obtido 422`. Desfaça a restrição adicional e repita a aula. O lote de 512 letras acentuadas e o de 1.024 letras simples devem caber.

## Decida o que mostrar a Bia

Uma versão mobile conta cada tecla para mostrar o espaço restante. Dê um exemplo de erro sem usar acentos. Depois escolha entre cortar o texto e pedir que a pessoa o revise. Que evidência visual ajudaria?

**Comentário.** Um emoji ou uma colagem inteira em um gesto desmonta a contagem de teclas. Meça a codificação do conteúdo atual, apresente o orçamento em bytes, explique a divergência e preserve o rascunho. Cortar silenciosamente pode alterar o valor de uma declaração. O servidor mantém a palavra final. Um texto aceito ainda precisa atravessar SQL sem que um apóstrofo mude a conversa.

## Arquivos da etapa

As quatro comparações de título e quebra de linha são específicas desta aula. Ao trocar `Program.cs`, você mantém a regra em `Recibo.cs`, mas a aula 10 sozinha não repete essas quatro provas. Para repeti-las no fim, use `./m validar`.

Tente prever o resultado para 1.025 bytes. Localize o ponto em que a margem de dois bytes muda a resposta.

Guarde estes arquivos em `aulas/04/`. O arquivo `defeito` é entrada de `montar`. Não o execute contra os originais.

### Arquivo `aulas/04/Program.cs`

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
await using var app = builder.Build();
app.UseCors("painel");
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/pronto", () => Results.NoContent());
app.MapGet("/ficha", (HttpContext c, IAntiforgery a) => Results.Text(a.GetAndStoreTokens(c).RequestToken!));
var entrar = app.MapPost("/entrar", identidade.Entrar).AddEndpointFilter(Identidade.Origem);
app.MapGet("/quem", (HttpContext c) => Results.Text(c.User.Identity!.Name!)).RequireAuthorization();
app.MapPost("/confirmar", () => Results.NoContent())
    .RequireAuthorization().AddEndpointFilter(Identidade.Origem);
app.MapPost("/validar", (Recibo r) => r.Aceitavel() ? Results.NoContent() : Results.UnprocessableEntity())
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
    string Limite(string titulo, string texto) =>
        System.Text.Json.JsonSerializer.Serialize(new Recibo(titulo, texto));
    await Http(ana, "POST", "/validar", 204, "titulo exato",
        Limite(new string('a', 58) + "🐾", "linha"), ta);
    await Http(ana, "POST", "/validar", 422, "titulo excedente",
        Limite(new string('a', 59) + "🐾", "linha"), ta);
    await Http(ana, "POST", "/validar", 204, "quebra no corpo",
        Limite("via", "linha 1\nlinha 2"), ta);
    await Http(ana, "POST", "/validar", 422, "quebra no titulo",
        Limite("via\nextra", "linha"), ta);
    await Http(ana, "POST", "/validar", 400, "campo", extra, ta);
    var duplo = """{"titulo":"via","texto":"lote 31","texto":"lote 32"}""";
    await Http(ana, "POST", "/validar", 400, "texto duplo", duplo, ta);
    await Http(ana, "POST", "/validar", 400, "url", remoto, ta);
    await Http(ana, "POST", "/validar", 413, "transporte", Corpo(17000), ta);
    await Http(ana, "POST", "/validar", 204, "titulo literal", bom, ta);
    Console.WriteLine("OK 04 · campos, URL, 1024 bytes e limite HTTP");
}
catch (InvalidOperationException e) when (e.Message.StartsWith("regra "))
{
    Console.Error.WriteLine(e.Message);
    return 42;
}
finally { await app.StopAsync(); }
return 0;
```

### Arquivo `aulas/04/Recibo.cs`

```csharp
using System.Text;
using System.Text.Json.Serialization;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record Recibo(string Titulo, string Texto)
{
    public bool Aceitavel() =>
        !string.IsNullOrWhiteSpace(Titulo) && Titulo.Length <= 60 &&
        !Titulo.Any(char.IsControl) &&
        !string.IsNullOrWhiteSpace(Texto) && Encoding.UTF8.GetByteCount(Texto) <= 1024 &&
        !Texto.Any(c => char.IsControl(c) && c != '\n');
}
```

### Arquivo `aulas/04/defeito`

```bash
sed -i 's/<= 1024/<= 1026/' "$1/Recibo.cs"
```

---

[Um pedido feito em meu nome](03%20-%20Um%20pedido%20feito%20em%20meu%20nome.md) · [Sumário](Sum%C3%A1rio.md) · [O apóstrofo e a segunda chave](05%20-%20O%20ap%C3%B3strofo%20e%20a%20segunda%20chave.md)
