# 15. Um manual que faz a chamada

A loja recebeu um manual com uma bela captura de tela e um endereço que já deixou de funcionar. A imagem continuou perfeita depois que o servidor mudou. Como fazer o próprio manual nos avisar?

## Escolha uma tarefa pequena e inteira

O parceiro quer saber como consultar um fechamento, como conferir a unidade e como interpretar uma ausência. Nosso portal oferece os dois documentos OpenAPI, um guia de mudança e uma consulta real. O usuário escolhe a versão e a identificação. O programa lê o caminho no próprio contrato e o completa com o número digitado.

Abra `portal.html` e implemente a primeira consulta. Se o usuário escolher v1 e escrever 7, o texto precisa mostrar o endereço, o estado HTTP e o corpo recebido. Evite preencher o resultado com um objeto de exemplo fixo. A graça do ensaio é permitir que uma mudança quebre uma expectativa.

```html
<!doctype html>
<html lang="pt-BR">
<meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>Conector · Oficina de relatórios</title>
<style>
:root{color-scheme:light dark;--fundo:light-dark(#faf9ec,#11172d);--tinta:light-dark(#11172d,#fff6d8);
--link:light-dark(#075057,#83f6dd)}
*{box-sizing:border-box}
body{background:var(--fundo);color:var(--tinta);font:1.15rem/1.6 system-ui;margin:0 auto;max-width:44rem;padding:clamp(1rem,5vw,3rem)}
h1{font-size:clamp(2rem,8vw,3.75rem);letter-spacing:-.05em;line-height:1.06;margin:.4em 0}
small{font-weight:800;letter-spacing:.12em;color:var(--link)}
a{color:var(--link);text-underline-offset:.2em}
button,select,input{font:inherit;padding:.45rem .65rem;border:2px solid;border-radius:.45rem}
button{background:var(--tinta);color:var(--fundo);cursor:pointer}
form{display:flex;gap:.9rem;align-items:end;flex-wrap:wrap;margin-block:2rem}
label{display:grid;gap:.2rem}
input{width:6rem}pre{white-space:pre-wrap;overflow-wrap:anywhere;border-left:.25rem solid var(--link);padding:1rem}
:focus-visible{outline:.22rem solid var(--link);outline-offset:.23rem}
</style>
<main>
<small>CONECTOR · LABORATÓRIO</small>
<h1>Confira o fechamento</h1>
<p>O caixa 7 tem três vendas confirmadas e uma pendente. Nas duas versões, confira se o recebimento equivale a R$ 7,90. Experimente o 8 para ver uma ausência.</p>
<nav aria-label="Documentação"><a href="/contratos/v1.json">Acordo v1</a> · <a href="/contratos/v2.json">Acordo v2</a> · <a href="/migracao">Guia de mudança</a></nav>
<form>
<label>Versão<select id="versao"><option>v1</option><option>v2</option></select></label>
<label>Caixa<input id="caixa" type="number" min="1" max="99" step="1" value="7" required></label>
<button>Consultar</button>
</form>
<pre aria-live="polite" id="resposta">A consulta usa somente a loja local.</pre>
</main>
<script>
const form = document.querySelector("form")
const saida = document.querySelector("#resposta")
form.addEventListener("submit", async evento => {
  evento.preventDefault()
  const versao = document.querySelector("#versao").value
  const id = document.querySelector("#caixa").valueAsNumber
  const botao = form.querySelector("button")
  botao.disabled = true
  try {
    const contrato = await fetch("/contratos/" + versao + ".json")
    if (!contrato.ok) {
      saida.textContent = "Contrato indisponível. HTTP " + contrato.status
      return
    }
    const doc = await contrato.json()
    const rotas = Object.entries(doc?.paths ?? {})
    const consulta = rotas[0]?.[1]?.get
    if (rotas.length !== 1 || !consulta || typeof consulta !== "object" || Array.isArray(consulta)) {
      saida.textContent = "Esperava uma única rota com consulta GET no contrato."
      return
    }
    const rota = rotas[0][0]
    if (!/^\/v[0-9]+\/relatorios\/\{id\}$/.test(rota)) {
      saida.textContent = "Rota sem o modelo de caixa esperado."
      return
    }
    const url = rota.replace("{id}", String(id))
    const r = await fetch(url)
    saida.textContent = "GET " + url + "\nHTTP " + r.status + "\n" + await r.text()
  } catch (erro) {
    saida.textContent = erro instanceof SyntaxError
      ? "Contrato com JSON inválido."
      : "Falha de comunicação. Confira a bancada e tente novamente."
  } finally { botao.disabled = false }
})
</script>
</html>
```

Esperamos uma única rota de consulta por documento. Um contrato com POST no lugar de GET e um modelo com o número 7 fixo têm problemas diferentes. O primeiro não oferece a consulta. O segundo devolveria o caixa errado para quem pediu o 8. Validamos o verbo e o espaço reservado `{id}` antes de fazer o pedido. O ensaio em C# consulta os dois números.

O formulário funciona por teclado. Os rótulos identificam os controles e `aria-live` avisa que o resultado mudou. `textContent` exibe os dados como texto. Se a rede falhar, o botão volta a ficar disponível no bloco `finally`. Uma resposta 404 continua sendo uma resposta HTTP e precisa ficar à vista. Em um catálogo maior, selecione a operação por `operationId`. Procurar a primeira consulta só é adequado porque os documentos desta oficina têm uma operação cada um.

## Rode o mesmo exemplo sem a tela

Em `aulas/15.cs` entregue os documentos a partir de uma lista fechada de versões. O teste procura o endereço na página, lê o contrato servido e chama o caminho que encontrou. A versão defeituosa altera o exemplo publicado e deixa a rota da API em paz. Uma suíte que consultasse só o endereço conhecido do código continuaria verde.

```csharp
static partial class Conector
{
    static void Portal(WebApplication app, bool antigo)
    {
        Anunciar(app);
        VersaoUm(app);
        VersaoDois(app, Diario.Where(v => v.Confirmada).Sum(v => (long)v.Centavos));
        app.MapGet("/", () => Results.Content(Arquivo("portal.html"), "text/html; charset=utf-8"));
        app.MapGet("/contratos/{versao}.json", (string versao) =>
        {
            if (versao is not ("v1" or "v2")) return Results.NotFound();
            string doc = Arquivo($"contratos/{versao}.json");
            if (antigo) doc = doc.Replace("/v1/relatorios", "/v0/relatorios");
            return Results.Content(doc, "application/json");
        });
    }

    static bool FechamentoCorreto(JsonElement dado, string versao)
    {
        if (dado.ValueKind != JsonValueKind.Object || !dado.TryGetProperty("id", out var id) ||
            id.ValueKind != JsonValueKind.Number || !id.TryGetInt32(out int caixa) || caixa != 7)
            return false;
        if (versao == "v1")
            return dado.TryGetProperty("totalCentavos", out var total) &&
                total.ValueKind == JsonValueKind.Number && total.TryGetInt32(out int valor) && valor == 790;
        return dado.TryGetProperty("valor", out var dinheiro) && dinheiro.ValueKind == JsonValueKind.Object &&
            dinheiro.TryGetProperty("moeda", out var moeda) && moeda.ValueKind == JsonValueKind.String &&
            moeda.GetString() == "BRL" && dinheiro.TryGetProperty("unidadesMenores", out var unidades) &&
            unidades.ValueKind == JsonValueKind.String && unidades.GetString()!.TrimStart('0') == "790";
    }

    public static async Task Aula15(bool erro, string[] args)
    {
        // O padrão do contrato v2 também permite zeros à esquerda.
        using var zeros = JsonDocument.Parse("""
            {"id":7,"valor":{"moeda":"BRL","unidadesMenores":"0790"}}
            """);
        if (!FechamentoCorreto(zeros.RootElement, "v2") || FechamentoCorreto(zeros.RootElement, "v1"))
            throw new Exception("compatibilidade do exemplo");
        bool abrir = args.Contains("portal");
        await using var app = Servidor(abrir);
        Portal(app, erro);
        if (abrir) { await app.RunAsync(); return; }
        using var http = await Cliente(app);
        string pagina = await http.GetStringAsync("/");
        foreach (string versao in new[] { "v1", "v2" })
        {
            string link = $"/contratos/{versao}.json";
            if (!pagina.Contains($"href=\"{link}\"")) throw new Exception("link");
            var doc = await http.GetFromJsonAsync<JsonElement>(link);
            var rota = doc.GetProperty("paths").EnumerateObject().Single();
            if (!rota.Value.TryGetProperty("get", out var consulta) || consulta.ValueKind != JsonValueKind.Object)
                throw new Exception($"{versao} sem consulta GET");
            var modelo = rota.Name;
            if (!System.Text.RegularExpressions.Regex.IsMatch(modelo, @"^/v[0-9]+/relatorios/\{id\}$"))
                throw new Exception("rota sem o modelo de caixa");
            using var r = await http.GetAsync(modelo.Replace("{id}", "7"));
            Console.WriteLine($"{versao}={(int)r.StatusCode}");
            Exigir(r.StatusCode == HttpStatusCode.OK &&
                   r.Content.Headers.ContentType?.MediaType == "application/json" &&
                   FechamentoCorreto(await r.Content.ReadFromJsonAsync<JsonElement>(), versao),
                   "exemplo fora de data");
            using var outro = await http.GetAsync(modelo.Replace("{id}", "8"));
            if (outro.StatusCode != HttpStatusCode.NotFound)
                throw new Exception("caixa ausente no portal");
        }
    }
}
```

```bash
docker compose run --rm -T dev bash montar 15 aula
docker compose run --rm -T dev bash montar 15 erro

./m aula 15
./m erro 15
docker compose run --rm -T dev bash validar 15
```

Confira `v1=200` e `v2=200`. Com o documento antigo a primeira chamada recebe 404. Agora imagine o contrato v1 apontando por engano para a rota da v2. A resposta também traria os caracteres “790”. Confira o ID e separe os formatos. A v1 traz `totalCentavos` como inteiro. A v2 exige `valor.moeda` igual a `BRL` e `valor.unidadesMenores` como texto decimal. O contrato permite zeros à esquerda. Para estes 790 centavos, `"0790"` e `"790"` têm o mesmo valor. O cliente TypeScript faz a leitura com `BigInt`. Para a decisão financeira da loja continuamos precisando da comparação dos consumidores reais, do significado do número e das posições no arquivo.

O teste em C# confere o endereço no atributo `href` e faz as consultas diretamente. Para avaliar a execução do JavaScript e o uso pelo teclado, precisamos abrir a página.

## Abra a loja no navegador

Em um terminal na pasta do projeto, rode a forma completa. Se o Docker já tiver construído esta imagem e você editar os clientes ou os contratos, reconstrua com `docker compose -f compose.portal.yaml build portal`.

```bash
docker compose -f compose.portal.yaml run --rm -T -p 127.0.0.1:5081:5081 portal bash montar 15 aula portal
```

O arquivo de Compose separado inicia somente o portal de consulta, sem ligação ao banco de exportações. Dentro do contêiner o processo recebe na porta 5081. A publicação associa a porta ao endereço de retorno do computador. Aguarde a compilação. Digite `http://127.0.0.1:5081/` no navegador desse computador. A versão curta para a próxima abertura é `./m portal`. Use Ctrl+C para terminar antes de abrir outra instância.

1. Percorra os links com Tab. Abra a orientação de migração e volte.
2. Consulte o caixa 7 nas duas versões. Localize nos dois corpos o número que corresponde ao recibo.
3. Consulte o caixa 8 em v2 e leia o estado. Volte a 7 e confirme que a interação se recupera.
4. Diminua a janela e use apenas o teclado. O endereço e a resposta devem continuar legíveis.

**Pergunta da equipe.** É seguro aproveitar esse formulário para experimentar em produção a criação de milhares de exportações?

**Resposta.** Aqui só oferecemos consulta local com dados inventados. Separar uma bancada de demonstração protege os dados reais e o orçamento dos parceiros. Para operações com efeitos, defina credenciais restritas, limites, isolamento e limpeza segura. Agora vamos usar os mesmos consumidores durante uma entrega que perde a confirmação no momento mais delicado.

---

[Quantas consultas cabem no minuto](14%20-%20Quantas%20consultas%20cabem%20no%20minuto.md) · [Sumário](Sum%C3%A1rio.md) · [O turno da migração](16%20-%20O%20turno%20da%20migra%C3%A7%C3%A3o.md)
