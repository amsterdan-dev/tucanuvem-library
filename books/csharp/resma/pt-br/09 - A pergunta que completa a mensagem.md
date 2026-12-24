# 9. A pergunta que completa a mensagem

A primeira mensagem pede “2 de A4 75g”. Clara chama o modelo. Enquanto espera, a escola escreve “avulsas”. Se a resposta da primeira chamada aparecer agora com a sugestão “caixa”, o que prova que ela já nasceu velha?

## Dois relógios na página

Um número acompanha cada edição local. Outro marca a revisão que persistiremos depois. Hoje só temos o primeiro. Ao clicar, fotografe o número. Na volta, compare com a edição atual. Eliminar a resposta velha protege o que está na tela. Para preservar também a voz da escola, acrescente a nova mensagem em outra linha do mesmo campo em vez de apagar a anterior.

**Arquivo `src/Resma.Web/Leitura/Pendencias.cs`**

```csharp
public static class Pendencias
{
    public static string Perguntar(Entrada e) => e switch
    {
        { Quantidade: < 1 or > 999 } => "Quantas embalagens ao todo?",
        { Unidade: not ("caixa" or "resma") } => "São caixas ou resmas avulsas?",
        { Gramatura: null } => "Qual a gramatura?",
        _ => "Confira se temos essa apresentação."
    };
}
```

**Em `src/Resma.Web/Pages/Mesa.cshtml.cs`, substitua**

```csharp
            : "Confirme quantidade, unidade e gramatura disponível.";
```

**Por**

```csharp
            : Pendencias.Perguntar(entrada);
```

**Em `src/Resma.Web/Program.cs`, substitua**

```csharp
app.MapPost("/sugestoes", async (string texto, LeitorDeMensagem leitor, CancellationToken ct)
    => await leitor.Ler(texto, ct));
```

**Por**

```csharp
app.UseStaticFiles();
app.MapPost("/sugestoes", async (string[] conversa, LeitorDeMensagem leitor, CancellationToken ct)
    => await leitor.Ler(string.Join("\n", conversa), ct));
```

**Em `src/Resma.Web/Pages/Mesa.cshtml`, substitua**

```cshtml
<p role="status">@Model.Aviso</p>
```

**Por**

```cshtml
<p role="status">@Model.Aviso</p>
<output id="proposta"></output>
<script src="/mesa.js" defer></script>
```

**Arquivo `src/Resma.Web/wwwroot/mesa.js`**

```javascript
const form = document.querySelector("form")
const painel = document.querySelector("#proposta")
let edicao = 0
form.addEventListener("input", () => {
  edicao++
  painel.textContent = ""
})
form.addEventListener("submit", async event => {
  if (!event.submitter?.hasAttribute("formnovalidate")) return
  event.preventDefault()
  const origem = ++edicao
  painel.textContent = "Lendo…"
  try {
    const r = await fetch("/sugestoes", {
      method: "POST", headers: {"Content-Type": "application/json"},
      body: JSON.stringify(form.elements.Texto.value.split("\n"))
    })
    if (!r.ok) throw new Error()
    const proposta = await r.text()
    if (edicao === origem) painel.textContent = proposta
  } catch {
    if (edicao === origem) painel.textContent = "Continue à mão."
  }
})
```

`textContent` apresenta caracteres sem interpretá-los como HTML. O caminho sem JavaScript continua usando o formulário do capítulo 6. Esse atalho HTTP ainda é de bancada e sairá de cena quando houver sessão e fichas.

**Ensaie com um atraso bem visível.** Acrescente temporariamente `await new Promise(resolve => setTimeout(resolve, 4000))` antes da linha `if (!r.ok)`. Com `./m web`, atualize o navegador, preencha texto, 2 e 75, calcule e leia a pergunta. Clique em Sugerir. Acrescente “avulsas”, selecione Resma e aguarde. A proposta antiga precisa desaparecer. Se remover só a comparação de edição no sucesso, ela reaparece quando o servidor responde. Restaure o código todo. Calcule e confira R$ 60. Pare A e execute `./m testar`.

**Uma nova dúvida.** O comprador respondeu “pode dobrar o de ontem”. Qual pergunta fazer antes de preencher o primeiro campo?

**Conferência.** Peça a quantidade final e a unidade ou recupere a compra anterior autorizada e peça confirmação. Sem a base, multiplicar por dois só dá aparência de precisão. Na próxima etapa vamos contar como erro cada adivinhação dessas.

[Sumário](Sum%C3%A1rio.md) · [Qual instrução ganhou?](10%20-%20Qual%20instru%C3%A7%C3%A3o%20ganhou.md)
