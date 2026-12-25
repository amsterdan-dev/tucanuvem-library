# 3. A tela que deixa uma dúvida em aberto

“Me vê 2 de A4 75g.” A mão de Clara vai direto ao botão Calcular. Se a primeira opção da lista for caixa, ela acaba de propor R$ 600. Onde, exatamente, a escola escolheu a caixa?

## Uma ida e uma volta

Desenhe o primeiro `GET /mesa` trazendo um formulário vazio. No retorno, `POST /mesa` leva os valores pelo atributo `name`. O servidor monta outra página e precisa devolver os campos que Clara já digitou. Os auxiliares `asp-for` fazem essa ligação. O formulário Razor também emite um campo oculto de verificação contra envios forjados. Preserve-o.

**Em `src/Resma.Web/Program.cs`, substitua**

```csharp
var app = builder.Build();
```

**Por**

```csharp
builder.Services.AddRazorPages();
var app = builder.Build();
app.MapRazorPages();
```

**Arquivo `src/Resma.Web/Pages/_ViewImports.cshtml`**

```cshtml
@addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers
```

**Arquivo `src/Resma.Web/Pages/Mesa.cshtml.cs`**

```csharp
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

public class MesaModel : PageModel
{
    [BindProperty] public string Texto { get; set; } = "";
    [BindProperty] public int Quantidade { get; set; }
    [BindProperty] public string? Unidade { get; set; }
    [BindProperty] public int? Gramatura { get; set; }
    public string Aviso { get; set; } = "Confira a mensagem.";

    public void OnPost()
    {
        var entrada = new Entrada(Quantidade, Unidade, Gramatura);
        Aviso = !ModelState.IsValid || Texto.Length > 4000 ? "Revise os campos."
            : entrada.Calcular() is { } linha
            ? (linha.Total / 100m).ToString("C", new System.Globalization.CultureInfo("pt-BR"))
            : "Confirme quantidade, unidade e gramatura disponível.";
    }
}
```

`[BindProperty]` delimita o que vem do navegador. A letra `m` em `100m` escolhe decimal. A moeda aparece só no último passo. `is { } linha` guarda a linha se ela existe. Procure um campo “total” que pudesse ser alterado pelo cliente.

**Arquivo `src/Resma.Web/Pages/Mesa.cshtml`**

```cshtml
@page
@model MesaModel
<!doctype html>
<html lang="pt-BR">
<meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>Resma · Prévia</title>
<main>
<h1>Conferir papel A4</h1>
<form method="post" action="/mesa" asp-antiforgery="true">
<label>Mensagem <textarea asp-for="Texto" maxlength="4000"></textarea></label>
<label>Quantidade <input asp-for="Quantidade" min="1" max="999"></label>
<label>Unidade <select asp-for="Unidade">
<option value="">Perguntar</option>
<option value="caixa">Caixa</option>
<option value="resma">Resma</option>
</select></label>
<label>Gramatura <input asp-for="Gramatura"></label>
<button>Calcular</button>
</form>
<p role="status">@Model.Aviso</p>
</main>
</html>
```

## Um endereço para cada lado

Mova a porta para o serviço longo. Se no capítulo 1 você trocou 5080 por uma porta livre, use o número escolhido tanto no trecho procurado quanto no novo bloco e nos endereços do navegador do restante do livro. A porta interna continua 8080. `&sdk` dá nome ao bloco e `<<: *sdk` copia suas configurações. `watch` detecta alterações. Aceite reiniciar quando a mudança não couber na recarga. Em um volume que perde notificações, a consulta periódica ajuda.

**Em `compose.yaml`, substitua**

```yaml
    ports: ["127.0.0.1:5080:8080"]
    command: dotnet run --project src/Resma.Web --urls http://0.0.0.0:8080
```

**Por**

```yaml
    environment: &ambiente
      DOTNET_USE_POLLING_FILE_WATCHER: "1"
      ASPNETCORE_ENVIRONMENT: Development
  web:
    <<: *sdk
    ports: ["127.0.0.1:5080:8080"]
    command: dotnet watch --non-interactive --project src/Resma.Web run --urls http://0.0.0.0:8080
```

Em A, `docker compose up --build web`. Em B, `docker compose run --rm -T dev curl -fsS http://web:8080/turno`. O nome `web` existe na rede do Compose. Dentro de `dev`, `localhost` procuraria outro servidor na própria tarefa. Se reabriu os terminais, repita o `export` do capítulo 1 para os comandos longos.

**E se aparecer um erro do observador?** Durante nosso ensaio, `dotnet watch` tentou ler `staticwebassets.development.json` com `obj\Debug` no caminho do Linux. A compilação tinha terminado. Para distinguir um problema de recarga de um servidor parado, espere o anúncio de escuta em A e verifique a frase do turno em B. Abra a mesa. Se uma alteração visual não aparecer, pare A, suba o serviço novamente e recarregue o navegador. Se não houver resposta, investigue primeiro a compilação e a porta. Não crie uma pasta com a barra invertida.

**Em `m`, substitua**

```bash
  preparar) dc build dev ;;
```

**Por**

```bash
  preparar) dc build dev ;;
  web) dc up --build web ;;
  turno) dev curl -fsS http://web:8080/turno ;;
```

Abra [a mesa](http://127.0.0.1:5080/mesa). Cole a mensagem, informe 2 e 75. Envie sem escolher unidade. Confira a frase preservada e o pedido de confirmação. Use Tab e setas para escolher Resma. Espere R$ 60,00. Troque por Caixa e repita. Um valor válido produz a proposta errada para quem queria duas resmas. Deixe Perguntar como primeira opção.

**Prova de resistência.** Envie o JSON do capítulo anterior com caixa e um campo extra `"total":1`. Qual valor vence?

No terminal B, use o serviço que está em execução desde a mudança para Razor. A tarefa `dev` do capítulo anterior já terminou.

```bash
docker compose exec -T web curl -i http://localhost:8080/previas \
  -H 'Content-Type: application/json' -d '{"quantidade":2,"unidade":"caixa","gramatura":75,"total":1}'
```

**Conferência.** A API recalcula 60000. A classe `Entrada` só recebe três valores. O atributo `min` ajuda no navegador, mas um cliente HTTP o ignora. Pare A e rode `./m testar`. Na próxima abertura use `./m web` e `./m turno`. Queremos diminuir a digitação sem repetir a escolha escondida da caixa.

[Sumário](Sum%C3%A1rio.md) · [A regra que escolheu a compra errada](04%20-%20A%20regra%20que%20escolheu%20a%20compra%20errada.md)
