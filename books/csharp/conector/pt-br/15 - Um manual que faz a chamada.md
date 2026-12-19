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
    const doc = await (await fetch("/contratos/" + versao + ".json")).json()
    const rota = Object.keys(doc.paths).find(p => doc.paths[p].get)
    const url = rota.replace("{id}", String(id))
    const r = await fetch(url)
    saida.textContent = "GET " + url + "\nHTTP " + r.status + "\n" + await r.text()
  } catch {
    saida.textContent = "Falha de comunicação. Confira a bancada e tente novamente."
  } finally { botao.disabled = false }
})
</script>
</html>
```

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

    public static async Task Aula15(bool erro, string[] args)
    {
        bool abrir = args.Contains("portal");
        await using var app = Servidor(abrir);
        Portal(app, erro);
        if (abrir) { await app.RunAsync(); return; }
        using var http = await Cliente(app);
        string pagina = await http.GetStringAsync("/");
        foreach (string versao in new[] { "v1", "v2" })
        {
            string link = $"/contratos/{versao}.json";
            if (!pagina.Contains(link)) throw new Exception("link");
            var doc = await http.GetFromJsonAsync<JsonElement>(link);
            var modelo = doc.GetProperty("paths").EnumerateObject().Single().Name;
            using var r = await http.GetAsync(modelo.Replace("{id}", "7"));
            Console.WriteLine($"{versao}={(int)r.StatusCode}");
            Exigir(r.IsSuccessStatusCode && (await r.Content.ReadAsStringAsync()).Contains("790"),
                   "exemplo fora de data");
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

Confira `v1=200` e `v2=200`. Com o documento antigo a primeira chamada recebe 404. Consultar o texto “790” é uma conferência curta do exemplo. Para a decisão financeira da loja continuamos precisando da comparação dos consumidores reais, do significado do número e das posições no arquivo.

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
