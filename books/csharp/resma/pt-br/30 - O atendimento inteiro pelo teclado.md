# 30. O atendimento inteiro pelo teclado

“Uma caixa com dez resmas.” Clara recebe a sugestão “dez caixas” e aperta Tab. Em qual lugar deve parar para corrigir a quantidade? Se a resposta abriu sobre a conversa e o preço ficou seis linhas abaixo, comparar o pedido com a cobrança já exige memória. Vamos aproximar essas informações e fechar a venda interna sem encostar no mouse.

## A revisão tem de caber na tela

Abra a mesa do capítulo 29. Com o pedido ainda visível, encontre o trecho citado, a embalagem e o total. Conte quantas vezes precisa subir e descer. Repita essa pequena medição no fim da aula. A unidade de comparação é a tarefa inteira.

| Lugar | Pergunta de Clara | Quem responde |
| --- | --- | --- |
| Recentes | Qual atendimento estou retomando? | A consulta limitada à empresa da sessão |
| Pedido do cliente | O que a pessoa escreveu? | A conversa salva e as alterações ainda no navegador |
| Assistente | Que parte merece atenção? | Uma proposta, a evidência e as perguntas |
| Produtos | Quanto custaria a escolha atual? | A prévia local e a cotação do servidor ao salvar |
| Revisão | O que estou prestes a aprovar? | O retrato do capítulo 26 |
| Histórico | O que de fato aconteceu? | Os eventos e o comprovante da empresa |

![Orçamento de Ipê no Resma. A mensagem pede uma caixa de papel A4 75 g. A linha escolhida custa R$ 300 e contém dez resmas. Ao lado, a IA cita o trecho e separa a pergunta sobre sexta-feira.](imagens/mesa-resma.png)

A captura acima veio da mesa do Resma com dados fictícios e o modelo local. Leia de um lado ao outro. O cliente escreveu “1 caixa”. Clara selecionou a embalagem que contém dez resmas. A IA localizou o trecho e a pergunta. Onde está a prova de que a escola aceitou o prazo? Ela não existe nessa mensagem. A marca de conferência registra uma ação de Clara. Você ainda precisa obter a confirmação antes de dá-la por resolvida.

Faça o trabalho em três passagens. Primeiro, monte a página que o servidor consegue entregar sozinho. Depois ligue os eventos e a apresentação das respostas. Por último, cubra com um teste a falha que a página bonita ainda pode esconder. Pare A antes de trocar os arquivos. Conserve `Pages/_ViewImports.cshtml` e o restante do capítulo anterior. Todos os caminhos a seguir partem da raiz.

## Entrar, sair e encontrar o pedido

No estudo, mostre os nomes fictícios e peça apenas o nome. Em outro ambiente, peça também a senha. A decisão precisa estar nos dois lados. Esconder o campo sem testar o ambiente no servidor abriria uma entrada por nome em qualquer instalação.

**Reescreva `src/Resma.Web/Pages/Entrar.cshtml.cs` por inteiro**

```csharp
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

public class EntrarModel(SignInManager<Usuario> login, IWebHostEnvironment ambiente) : PageModel
{
    public bool Estudo => ambiente.IsDevelopment();
    public string? Erro { get; set; }

    public async Task<IActionResult> OnPostSairAsync()
    {
        await login.SignOutAsync();
        return Redirect("/entrar");
    }

    public async Task<IActionResult> OnPostAsync(string nome, string? senha)
    {
        if (!string.IsNullOrWhiteSpace(nome))
        {
            if (Estudo)
            {
                var u = await login.UserManager.FindByNameAsync(nome.Trim());
                if (u != null)
                {
                    await login.SignInAsync(u, false);
                    return Redirect("/mesa");
                }
            }
            else if ((await login.PasswordSignInAsync(nome.Trim(), senha ?? "", false, true)).Succeeded)
                return Redirect("/mesa");
        }
        Response.StatusCode = 401;
        Erro = Estudo ? "Escolha um dos nomes de estudo." : "Confira seu nome e sua senha.";
        return Page();
    }
}
```

O formulário de entrada usa `OnPostAsync`. O de saída, que fica na lista lateral, indicará `Sair` para chegar a `OnPostSairAsync`. Uma visita por link não deve encerrar uma sessão. O formulário gera o campo de verificação que você já examinou no capítulo 12.

**Reescreva `src/Resma.Web/Pages/Entrar.cshtml` por inteiro**

```cshtml
@page
@model EntrarModel
<!doctype html>
<html lang="pt-BR">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>Entrar · Resma</title>
<link rel="stylesheet" href="/mesa.css" asp-append-version="true">
</head>
<body class="entrada">
<main>
    <div class="marca">Resma</div>
    <form method="post">
        <h1>Mesa de orçamentos</h1>
        @if (Model.Erro != null) { <p role="alert">@Model.Erro</p> }
        <label>Nome<input name="nome" autocomplete="username" required autofocus></label>
        @if (Model.Estudo)
        {
            <p>Ambiente de estudo. Entre sem senha.</p>
            <dl>
                <dt>Clara ou Davi</dt><dd>Vendas · Aurora</dd>
                <dt>Nara</dt><dd>Consulta · Aurora</dd>
                <dt>Bia</dt><dd>Vendas · Maré</dd>
            </dl>
        }
        else
        {
            <label>Senha<input name="senha" type="password" autocomplete="current-password" required></label>
        }
        <button class="principal">Entrar</button>
    </form>
</main>
</body>
</html>
```

A aplicação lista até trinta orçamentos recentes. Filtre primeiro, ordene depois e só então limite a consulta. Se inverter os dois extremos, uma empresa muito ativa pode ocupar todas as vagas da outra. `AsNoTracking` deixa claro que a lista serve à leitura. Buscamos a ficha aberta separadamente, inclusive quando ficou fora dos trinta resultados.

O próximo número é uma sugestão. Imagine Clara e Davi abrindo uma ficha nova ao mesmo tempo. Ambos podem receber o mesmo número. O primeiro grava. O segundo precisa recuperar a própria digitação e comparar com a ficha existente. Veja onde preservamos `Rascunho` e por que uma resposta 409 ou 412 impede nova gravação nessa tela.

Antes de escrever, antecipe o resultado de dois endereços. Teste ao concluir a tela. `/mesa` sem parâmetro deve chegar à ficha 7. `/mesa?id=1e1` precisa avisar sobre o número inválido. Um campo numérico de HTML aceita notação científica, mas o identificador usa apenas dígitos. Leia o valor bruto uma vez, recuse duplicatas e só use 7 na ausência do parâmetro. Um erro de endereço não deve abrir outra compra.

**Reescreva `src/Resma.Web/Pages/Mesa.cshtml.cs` por inteiro**

```csharp
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

public class MesaModel(ResmaDb db, Sessao sessao, Relogio tempo) : PageModel
{
    public string Empresa => sessao.Empresa;
    public string Contexto => sessao.Contexto;
    public string Nome => sessao.Pessoa.UserName!;
    public bool PodeCriar => sessao.Pessoa.Vende;
    public bool Vende => PodeCriar && F?.Aprovada != true && Response.StatusCode is 200 or 422;
    public Recibo? Comprovante { get; set; }
    public Retrato? Fixado { get; set; }
    public Ficha? F { get; set; }
    public Pedido P { get; set; } = null!;
    public int Numero { get; set; }
    public int Proximo { get; set; }
    public Ficha[] Recentes { get; set; } = [];
    public Pedido? Rascunho { get; set; }
    public string? EntradaInvalida { get; set; }
    public string? Erro { get; set; }
    public DateTimeOffset Agora { get; } = tempo.Agora;
    public Conta? Conta => Fixado?.Conta ?? Precos.Cotar(Empresa, P, Precos.Versao(Agora));
    public Previsao? Estimativa => Fixado == null ?
        Prazo.Calcular(Empresa, P.Bairro, Agora) : Fixado.Prazo;

    static bool NumeroValido(Microsoft.Extensions.Primitives.StringValues valores, out int id)
    {
        id = 0;
        return valores.Count == 1 && int.TryParse(valores[0], System.Globalization.NumberStyles.None,
            System.Globalization.CultureInfo.InvariantCulture, out id) && id > 0;
    }

    public async Task OnGetAsync()
    {
        int id = 7;
        if (Request.Query.TryGetValue("id", out var valores) && !NumeroValido(valores, out id))
        {
            Response.StatusCode = 400;
            return;
        }
        await Carregar(id);
    }

    async Task Carregar(int id)
    {
        Numero = id;
        var minhas = db.Fichas.AsNoTracking().Where(f => f.Empresa == Empresa);
        Recentes = await minhas.OrderByDescending(f => f.Alterada).ThenByDescending(f => f.Id)
            .Take(30).ToArrayAsync();
        var maior = await minhas.MaxAsync(f => (int?)f.Id) ?? 0;
        if (maior < int.MaxValue) Proximo = maior + 1;
        else
        {
            long livre = 1;
            await foreach (var n in minhas.OrderBy(f => f.Id).Select(f => f.Id).AsAsyncEnumerable())
            {
                if (n < livre) continue;
                if (n != livre) break;
                livre++;
            }
            Proximo = livre > int.MaxValue ? 0 : (int)livre;
        }
        F = await minhas.SingleOrDefaultAsync(f => f.Id == Numero);
        if (F?.Aprovada == true)
        {
            Comprovante = await db.Set<Recibo>().SingleAsync(r => r.Empresa == Empresa && r.Ficha == Numero);
            var doc = await db.Set<Documento>().SingleAsync(d =>
                d.Empresa == Empresa && d.Ficha == Numero && d.Id == Comprovante.Documento);
            Fixado = System.Text.Json.JsonSerializer.Deserialize<Retrato>(doc.Corpo)
                ?? throw new InvalidDataException("Retrato ausente");
        }
        P = F?.Ler() ?? new(Empresa == "Aurora" ? "Ipê" : "Sol", [], []);
    }

    public async Task<IActionResult> OnPostAsync(int id, int revisao, string comprador,
        string? texto, string? bairro, bool completo, string?[] codigo, int[] quantidade)
    {
        if (!NumeroValido(Request.Form["id"], out var numero) || numero != id)
        {
            Response.StatusCode = 400;
            return Page();
        }
        if (!ModelState.IsValid || codigo.Length != 10 || quantidade.Length != 10)
        {
            await Carregar(id);
            Erro = "Confira os dados enviados. Copie a tentativa antes de reabrir a ficha.";
            EntradaInvalida = string.Join("\n", new[] { comprador, bairro, completo ? "Conferido" : "Sem conferência", texto }
                .Concat(Request.Form["codigo"].Select((c, i) =>
                     $"Linha {i+1} · {c} × {Request.Form["quantidade"].ElementAtOrDefault(i)}")));
            Response.StatusCode = 400;
            return Page();
        }
        var itens = Enumerable.Range(0, 10).Where(i => !string.IsNullOrEmpty(codigo[i]))
            .Select(i => new Item(i+1, codigo[i]!, quantidade[i])).ToArray();
        var p = new Pedido(comprador, (texto ?? "").Replace("\r", "").Trim().Split('\n'), itens, bairro, completo);
        var status = await Edicao.Salvar(db, sessao, id, p, revisao == 0 ? null : revisao);
        if (status is 200 or 201) return Redirect("/mesa?id=" + id);
        await Carregar(id);
        if (status == 422 && (F?.Aprovada == true || (F?.Revisao ?? 0) != revisao))
            status = revisao == 0 || F?.Aprovada == true ? 409 : 412;
        Response.StatusCode = status;
        Erro = status != 422 ?
            "Outra pessoa alterou este orçamento. Compare sua edição com a versão salva antes de continuar." :
            string.IsNullOrWhiteSpace(texto) ? "Informe a mensagem do cliente." :
            p.Mensagens.Any(string.IsNullOrWhiteSpace) ? "Remova as linhas em branco entre as mensagens." :
            p.Mensagens.Length > 50 ? "Use no máximo 50 mensagens, uma por linha." :
            "Confira os produtos, as quantidades e o bairro.";
        if (status == 422) P = p;
        else Rascunho = p;
        return Page();
    }
}
```

Imagine duas mensagens separadas por uma linha vazia. Em que ponto de `Edicao.Salvar` o pedido volta com o código 422? Por que mostrar “outra pessoa alterou” seria uma pista ruim? O método `Aceita` recusa o conteúdo antes da consulta ao banco. A mensagem precisa continuar disponível para correção. Já um conflito mantém o pedido salvo e a cópia da tentativa separados. O que ocorre quando há os dois problemas? Se você abriu a revisão 2 e a consulta agora devolve 3, juntar seu texto à versão 3 daria autorização para apagar o trabalho de quem acabou de salvar. Por isso a divergência prevalece sobre o erro de preenchimento, inclusive quando o número livre acabou de ser ocupado. A nova consulta sem rastreamento também evita ler do próprio contexto os valores que o banco acabou de rejeitar. Um botão que repetisse a gravação com a nova revisão poderia sobrescrever o colega.

## Um documento dividido em partes

Uma vista parcial é um trecho de Razor renderizado pelo servidor dentro da página. Ela recebe um modelo e devolve marcação. Compartilhamos a ficha carregada pela página em vez de consultar o banco de novo a cada seção. Veja a [documentação das vistas parciais no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/mvc/views/partial?view=aspnetcore-10.0).

Comece pelo vocabulário dos controles. Cada desenho tem um identificador. `use` referencia o desenho, enquanto o texto ou `aria-label` no botão informa a ação a quem não vê o ícone. Tente distinguir duas lixeiras ouvindo somente “Remover”. O número do item faz diferença.

**Arquivo `src/Resma.Web/Pages/_Icones.cshtml`**

```cshtml
<svg aria-hidden="true" style="display:none" xmlns="http://www.w3.org/2000/svg">
    <symbol id="mais" viewBox="0 0 24 24"><path d="M12 5v14M5 12h14"/></symbol>
    <symbol id="buscar" viewBox="0 0 24 24"><circle cx="10" cy="10" r="6.8"/><path d="m15 15 6 6"/></symbol>
    <symbol id="sair" viewBox="0 0 24 24"><path d="M10 4H4v16h6m1-8h10m-4-4 4 4-4 4"/></symbol>
    <symbol id="tempo" viewBox="0 0 24 24"><path d="M3 5v5h5M3 10a9 9 0 1 1 1 7m8-10v5l4 2"/></symbol>
    <symbol id="salvo" viewBox="0 0 24 24"><path d="M4 3h13l4 4v14H3V3zM8 3v6h8V3M7 21v-7h10v7"/></symbol>
    <symbol id="remover" viewBox="0 0 24 24"><path d="M3 6h18M6 6l1 15h10l1-15M9 6V3h6v3m-5 4v7m4-7v7"/></symbol>
    <symbol id="caminhao" viewBox="0 0 24 24"><path d="M4 17H2V5h13v12H8m7-9h4l3 5v4h-2m-5 0h1"/><circle cx="6" cy="18" r="2"/><circle cx="18" cy="18" r="2"/></symbol>
    <symbol id="brilho" viewBox="0 0 24 24"><path d="M10 4q1 8 8 9-7 1-8 9-1-8-8-9 7-1 8-9Zm9-2v6m-3-3h6"/></symbol>
    <symbol id="seta" viewBox="0 0 24 24"><path d="M4 12h16m-6-6 6 6-6 6"/></symbol>
    <symbol id="fechar" viewBox="0 0 24 24"><path d="M6 6l12 12M6 18 18 6"/></symbol>
</svg>
```

Na lateral, `aria-current` indica o orçamento aberto. A lista tem a mesma ordem com e sem cor. O estado vem escrito em cada entrada. Em telas estreitas, o controle nativo `details` deixa a navegação recolhida até a pessoa pedir os orçamentos.

**Arquivo `src/Resma.Web/Pages/_Lista.cshtml`**

```cshtml
@model MesaModel
<details id="menu" open>
    <summary>Orçamentos</summary>
    <nav aria-label="Orçamentos">
        <div class="marca">Resma</div>
        @if (Model.PodeCriar && Model.Proximo > 0)
        {
            <a class="novo" href="/mesa?id=@Model.Proximo"><svg><use href="#mais"/></svg>Novo orçamento</a>
        }
        <form method="get">
            <input aria-label="Número do orçamento" placeholder="Ir para o número" name="id" type="text"
                   inputmode="numeric" pattern="[0-9]+" title="Use apenas os algarismos do número" required>
            <button aria-label="Abrir orçamento"><svg><use href="#buscar"/></svg></button>
        </form>
        <h2>Recentes</h2>
        <div class="recentes">
            @if (Model.Recentes.Length == 0) { <p>Seus orçamentos salvos vão aparecer aqui.</p> }
            @foreach (var f in Model.Recentes)
            {
                var p = f.Ler();
                var estado = f.Aprovada ? "Aprovado" : p.Completo ? "Conferido" : "Rascunho";
                <a href="/mesa?id=@f.Id" aria-current="@(f.Id == Model.Numero ? "page" : null)">
                    <b>@p.Comprador</b><span>#@f.Id.ToString("D3")</span>
                    <small class="@estado">@estado</small>
                </a>
            }
        </div>
        <form method="post" asp-page="/Entrar" asp-page-handler="Sair" class="pessoa">
            <span>@Model.Nome[0]</span>
            <div><b>@Model.Nome</b><small>@Model.Empresa · @(Model.PodeCriar ? "Vendas" : "Consulta")</small></div>
            <button title="Sair" aria-label="Sair"><svg><use href="#sair"/></svg></button>
        </form>
    </nav>
</details>
```

## Uma caixa ocupa uma linha

No catálogo da escola, P75-R é uma resma de R$ 30. P75-C é uma caixa de R$ 300 com dez resmas. Se o seletor exibir apenas “Papel A4 75 g”, escolher bem é uma questão de sorte. Use o nome e a embalagem. Deixe o código para a conferência.

Experimente o que aconteceria com `type="number"`. O navegador pode ler `1e1` como dez, mostrar o preço de dez e enviar literalmente `1e1`. O conversor de `int[]` do servidor recusa essa escrita e sobra uma posição a menos. Desde o capítulo 14, `inputmode="numeric"` sugere o teclado e `pattern` exige de um a três algarismos, começando por 1 a 9. A tela deve marcar “A conferir” para `1e1` e `1.0` e impedir o envio. O servidor continua validando a entrada.

Mantenha os dez pares de campos da edição. Ao remover o primeiro item, limparemos seu código e voltaremos a quantidade para 1 antes de esconder a linha. Assim o segundo par continua representando a posição 2 no servidor. `hidden` muda a apresentação. Desabilitar apenas a quantidade ou apagar apenas um elemento do par quebraria o alinhamento.

**Arquivo `src/Resma.Web/Pages/_Itens.cshtml`**

```cshtml
@model MesaModel
@{
    var conta = Model.Conta;
    var precos = Precos.Versao(Model.Agora);
    var opcoes = Precos.Lista(Model.Empresa, Model.P.Comprador, precos);
    var ipe = Precos.Lista(Model.Empresa, "Ipê", precos).ToDictionary(p => p.Codigo);
    var cedro = Precos.Lista(Model.Empresa, "Cedro", precos).ToDictionary(p => p.Codigo);
    string Reais(int n) => "R$ " + (n / 100m).ToString("N2", new System.Globalization.CultureInfo("pt-BR"));
    string Embalagem(Produto p) => p.Unidade == "resma" ? "Resma" :
        p.Gramas != null ? $"Caixa com {p.Conteudo} resmas" : $"Caixa com {p.Conteudo} canetas";
}
<div class="faixa">
    <h2>Produtos</h2>
    @if (Model.Vende) {
        <button type="button" id="incluir" class="texto" hidden><svg><use href="#mais"/></svg>Adicionar item</button>
    }
</div>
<div class="rotulos" aria-hidden="true"><span>Produto e embalagem</span><span>Qtd.</span><span>Subtotal</span></div>
@for (var i = 1; i <= 10; i++)
{
    var item = Model.P.Itens.SingleOrDefault(x => x.Numero == i);
    var parte = conta?.Parcelas.SingleOrDefault(x => x.Numero == i);
    if (!Model.Vende && item == null) continue;
    <div class="linha">
        <div>
            @if (Model.Vende)
            {
                <select name="codigo" aria-label="Produto @i">
                    <option value="">Selecione um produto</option>
                    @foreach (var produto in opcoes)
                    {
                        <option value="@produto.Codigo" selected="@(produto.Codigo == item?.Codigo)"
                                data-unidade="@Embalagem(produto).ToLowerInvariant()" data-preco="@produto.Preco" data-ipe="@ipe.GetValueOrDefault(produto.Codigo)?.Preco" data-cedro="@cedro.GetValueOrDefault(produto.Codigo)?.Preco">
                            @produto.Nome · @Embalagem(produto)
                        </option>
                    }
                </select>
            }
            else if (parte != null)
            {
                <b>@parte.Produto.Nome · @Embalagem(parte.Produto)</b>
            }
            <small>@(parte == null ? "" : $"{parte.Produto.Codigo} · {Reais(parte.Produto.Preco)} por {Embalagem(parte.Produto).ToLowerInvariant()}")</small>
        </div>
        <label><span>Qtd.</span><input type="text" inputmode="numeric" name="quantidade" aria-label="Quantidade @i" pattern="[1-9][0-9]{0,2}" title="Digite de 1 a 999, sem zeros à esquerda" value="@(item?.Quantidade ?? 1)" required></label>
        <b class="parcial">@(parte == null ? "—" : Reais(parte.Linha.Total))</b>
        @if (Model.Vende)
        {
            <button type="button" aria-label="Remover item @i" class="excluir" hidden><svg><use href="#remover"/></svg></button>
        }
    </div>
}
<div class="faixa soma">
    <span>@(Model.Fixado == null ? "Total estimado" : "Total aprovado")</span>
    <strong id="total">@(conta == null ? "—" : Reais(conta.Total))</strong>
</div>
```

Siga o preço de P75-R. A opção carrega preços de dois compradores da Aurora que a vendedora pode atender. Para a Maré, as consultas desses compradores são vazias e usamos a tabela de Sol. Essa escolha cabe no catálogo fictício. Com milhares de produtos ou acesso restrito por comprador, carregue somente a cotação autorizada quando o cliente mudar. Tudo que está no HTML pode ser lido.

## Onde a IA pode ajudar

Chame a operação de **Analisar pedido**. Deixe também o resultado da regra disponível para comparação. Mostre o prazo calculado mesmo quando o modelo está desligado. As duas variáveis locais indicam que hoje oferecemos as duas leituras. No capítulo 35 elas virão da configuração.

**Arquivo `src/Resma.Web/Pages/_Apoio.cshtml`**

```cshtml
@model MesaModel
@{ var assistido = true; var regras = true; }
@if (Model.Vende && regras)
{
    var regra = PorRegras.ComDicionario(string.Join("\n", Model.P.Mensagens));
    <section class="assistente">
        <svg class="aviao" viewBox="0 0 118 78" aria-hidden="true">
            <path stroke="#609784" stroke-dasharray="3 4" d="M2 66Q51 45 36 39C18 34 21 70 69 46"/>
            <path fill="#19775d" d="m30 25 78-22-39 62-7-25z"/>
            <path fill="#90c7a4" d="m30 25 78-22-46 37z"/>
            <path fill="#3a9575" d="m67 43 41-40-17 59z"/>
            <path fill="#104737" d="m67 43 2 22 8-14z"/>
        </svg>
        @if (assistido)
        {
            <h2>Assistente de IA</h2>
            @if (Model.F == null)
            {
                <p>Salve o pedido para identificar itens e dúvidas.</p>
            }
            else
            {
                <p>Identifique produtos e dúvidas na mensagem do cliente.</p>
                <button id="sugerir" class="principal"><svg><use href="#brilho"/></svg>Analisar pedido</button>
                <div id="analise" role="status"></div>
            }
        }
        else { <h2>Leitura por regras</h2> }
        @if (Model.F != null)
        {
            <details open="@(!assistido)">
                <summary>Primeira leitura do papel</summary>
                <p>Quantidade · @(regra.Quantidade?.ToString() ?? "A confirmar")<br>
                Unidade · @regra.Unidade<br>
                Gramatura · @(regra.Gramatura is int g ? $"{g} g/m²" : "A confirmar")</p>
                <small>Confira se a regra reconheceu o pedido atual.</small>
            </details>
        }
    </section>
}
<section class="entrega">
    <h2><svg><use href="#caminhao"/></svg>Entrega</h2>
    @if (Model.Estimativa is { } e)
    {
        <p>@Model.P.Bairro · Previsão</p>
        <strong>@e.Entrega.ToString("dddd, dd 'de' MMMM", new System.Globalization.CultureInfo("pt-BR"))</strong>
        <p>Entrada em @e.Entrada.ToString("dd/MM"). Corte às 12h. Prazo sujeito a confirmação.</p>
        <small>Fonte · @e.Fonte</small>
    }
    else if (Model.Empresa == "Maré" && Model.P.Bairro == "Centro")
    {
        <p>Retirada no balcão mediante confirmação.</p>
    }
    else { <p>Confirme o bairro e a modalidade para consultar o prazo.</p> }
    @if (Model.Comprovante == null)
    {
        <small>Consulta em @Model.Agora.ToString("dd/MM/yyyy 'às' HH:mm"). Atualize antes de responder.</small>
    }
    @if (Model.Vende && Model.F != null && assistido)
    {
        <button id="regra">Consultar política de entrega</button>
        <div id="politica" role="status"></div>
    }
</section>
```

Agora reúna as partes. Procure o botão **Salvar** no cabeçalho. `form="edicao"` o liga ao formulário sem precisar aninhar outros formulários. Procure também o ponto em que a conversa aprovada vira um parágrafo. Uma caixa de texto desabilitada e com altura limitada pode esconder o fim do pedido de quem só tem o teclado.

**Reescreva `src/Resma.Web/Pages/Mesa.cshtml` por inteiro**

```cshtml
@page
@model MesaModel
@{
    var estado = Model.Numero == 0 ? "" : Model.Comprovante != null ? "Aprovado" :
        Model.P.Completo ? "Conferido" : "Rascunho";
    var numero = Model.Numero.ToString("D3");
    var clientes = Model.Empresa == "Aurora" ? new[] { "Ipê", "Cedro" } : new[] { "Sol" };
}
<!doctype html>
<html lang="pt-BR">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>@(Model.Numero == 0 ? "Número inválido" : $"Orçamento #{numero}") · @Model.Empresa · Resma</title>
<link rel="stylesheet" href="/mesa.css" asp-append-version="true">
</head>
<body class="mesa">
<partial name="_Icones"/>
<partial name="_Lista" model="Model"/>
<main>
@if (Model.Numero == 0)
{
    <h1>Número inválido</h1>
    <p role="alert">Informe um número inteiro de 1 a 2147483647 em Orçamentos.</p>
}
else
{
    <header>
        <div class="grupo">
            <h1>Orçamento <span>#@numero</span></h1>
            <span class="estado @estado">@estado</span>
        </div>
        <div class="grupo">
            @if (Model.F != null)
            {
                <button id="historico"><svg><use href="#tempo"/></svg>Histórico</button>
            }
            @if (Model.Vende)
            {
                <button form="edicao" id="salvar"><svg><use href="#salvo"/></svg>Salvar</button>
            }
        </div>
    </header>
    @if (Model.Erro != null)
    {
        <p role="alert">@Model.Erro <a target="_blank" rel="noopener" href="/mesa?id=@Model.Numero">Abrir versão salva em outra aba</a></p>
    }
    @if (Model.EntradaInvalida != null)
    {
        <details open class="recibo"><summary>Tentativa não salva</summary>
            <p class="conversa">@Model.EntradaInvalida</p>
        </details>
    }
    @if (Model.Rascunho is { } rascunho)
    {
        <details open class="recibo">
            <summary>Sua edição não salva · copie antes de sair</summary>
            <p>@rascunho.Comprador · @rascunho.Bairro · @(rascunho.Completo ? "Conferido" : "Sem conferência")</p>
            <p class="conversa">@string.Join("\n", rascunho.Mensagens)</p>
            @foreach (var i in rascunho.Itens) { <p>Linha @i.Numero · @i.Codigo × @i.Quantidade</p> }
        </details>
    }
    @if (!Model.PodeCriar && Model.F == null)
    {
        <p>Orçamento não encontrado. Escolha outro número ou consulte os recentes.</p>
    }
    else
    {
        <p id="aviso" role="status"></p>
        <div class="colunas">
            <section class="folha" aria-label="Orçamento">
                <form method="post" id="edicao" data-contexto="@Model.Contexto" data-erro="@(Model.Erro != null ? "sim" : "nao")">
                    <input type="hidden" name="id" value="@Model.Numero">
                    <input type="hidden" name="revisao" value="@(Model.F?.Revisao ?? 0)">
                    <fieldset disabled="@(!Model.Vende)">
                        <div class="faixa">
                            <h2>Pedido do cliente</h2>
                            <small>@(Model.F == null ? "Novo" : $"Revisão {Model.Comprovante?.Revisao ?? Model.F.Revisao}")</small>
                        </div>
                        <div class="dados">
                            <div><label for="cliente">Cliente</label>
                                <select id="cliente" name="comprador">
                                    @foreach (var c in clientes) { <option selected="@(c == Model.P.Comprador)">@c</option> }
                                </select>
                            </div>
                            <label>Bairro<input name="bairro" value="@Model.P.Bairro" maxlength="80" placeholder="A confirmar"></label>
                        </div>
                        @if (Model.Vende)
                        {
                            <label for="mensagem">Mensagem do cliente</label>
                            <textarea id="mensagem" name="texto" rows="3" maxlength="4000" required
                                      placeholder="Cole a conversa, uma mensagem por linha.">@string.Join("\n", Model.P.Mensagens)</textarea>
                        }
                        else
                        {
                            <h3>Mensagem do cliente</h3>
                            <p class="conversa">@string.Join("\n", Model.P.Mensagens)</p>
                        }
                        <partial name="_Itens" model="Model"/>
                        @if (Model.Vende)
                        {
                            <label class="check">
                                <input type="checkbox" name="completo" value="true" checked="@Model.P.Completo">
                                Conferi todos os itens e tirei as dúvidas
                            </label>
                        }
                    </fieldset>
                </form>
                @if (Model.Vende)
                {
                    <div class="fim">
                        <small id="situacao">@(Model.F == null ? "Salve o orçamento para revisar." : "A aprovação é interna e não reserva estoque.")</small>
                        <button id="salvarAbaixo" form="edicao" class="principal" hidden>Salvar alterações</button>
                        <button id="rever" class="principal" disabled="@(Model.F == null)">Revisar proposta<svg><use href="#seta"/></svg></button>
                    </div>
                }
                @if (Model.Comprovante is { } r)
                {
                    <div class="recibo"><b>Comprovante de aprovação</b>
                    <p>Revisão @r.Revisao · @r.Em.ToOffset(TimeSpan.FromHours(-3)).ToString("dd/MM/yyyy HH:mm zzz") · Sem reserva de estoque</p>
                    <small>@r.Id</small></div>
                }
                else if (!Model.PodeCriar) { <p>Somente leitura</p> }
            </section>
            <aside aria-label="Apoio ao atendimento">
                <partial name="_Apoio" model="Model"/>
            </aside>
        </div>
    }
    <dialog aria-labelledby="titulo">
        <div class="faixa">
            <h2 id="titulo">Histórico</h2>
            <form method="dialog"><button aria-label="Fechar"><svg><use href="#fechar"/></svg></button></form>
        </div>
        <div id="proposta" role="status"></div>
        <div id="retorno" role="status"></div>
        @if (Model.Vende && Model.F != null)
        {
            <button id="aprovar" class="principal" hidden>Aprovar internamente</button>
        }
    </dialog>
    <script type="module" src="/mesa.js" asp-append-version="true"></script>
}
</main>
</body>
</html>
```

O teste que retrocede a tabela no capítulo 29 procurava a escrita antiga do total. Preserve os dois lados da experiência. Ele deve encontrar R$ 141,00 no documento aprovado e recusar a regressão para R$ 138,00. Uma asserção sobre o valor do recibo no banco, sozinha, aceitaria uma página recalculada.

**Em `tests/Resma.Tests/Fluxo.cs`, substitua**

```csharp
        Assert.Contains("141 reais", tela);
        Assert.DoesNotContain("138 reais", tela);
```

**Por**

```csharp
        Assert.Contains("R$ 141,00", tela);
        Assert.DoesNotContain("R$ 138,00", tela);
```

## O que sai da API e o que chega a Clara

Antes de escrever o código, desenhe o resultado para “dez resmas”. A hipótese diz quantidade 10 e unidade caixa. A evidência diz “dez resmas”. A fonte de um erro fica visível quando você apresenta as duas informações sem corrigir uma pela outra. Se o trecho só contém uma das duas embalagens conhecidas e a proposta aponta a outra, acrescente um aviso.

Agora tente derrubar essa regra com “uma caixa com dez resmas”. As duas unidades aparecem. Não há base para resolver a relação usando só presença de palavras. A ausência de alerta não significa aprovação. Mantenha o trecho, a função que pode exercer e a mensagem completa à disposição de quem vende.

O módulo abaixo recebe dados, cria elementos e preenche seu [conteúdo textual](https://dom.spec.whatwg.org/#dom-node-textcontent). Um texto como `<img src=x>` precisa aparecer literalmente. Tanto os nomes das marcas HTML quanto a estrutura vêm do programa. Um modelo que escolhesse o tipo do elemento receberia poder desnecessário.

**Arquivo `src/Resma.Web/wwwroot/leitura.js`**

```javascript
export const reais = n => (n / 100).toLocaleString("pt-BR", {style:"currency", currency:"BRL"})

export function linha(pai, tag, texto) {
  const no = document.createElement(tag)
  no.textContent = texto
  pai.append(no)
  return no
}

export function leitura(painel, dados) {
  painel.replaceChildren()
  if (dados.aviso) return linha(painel, "p", "Leitura incompleta. Confira a mensagem inteira.")
  if (!dados.itens.length) linha(painel, "p", "Nenhum produto identificado. Confira o pedido.")
  for (const {proposta: p, apoio} of dados.itens) {
    const item = linha(painel, "article", "")
    linha(item, "h3", p.descricao || "Produto a confirmar")
    const caixa = /\bcaixas?\b/i.test(apoio.trecho)
    const resma = /\bresmas?\b/i.test(apoio.trecho)
    if (apoio.inicio != null && caixa !== resma && p.unidade && p.unidade !== (caixa ? "caixa" : "resma"))
      linha(item, "strong", "Confira a unidade. A embalagem sugerida difere do trecho.")
    const partes = [
      p.quantidade == null ? "Quantidade a confirmar" : "Quantidade · " + p.quantidade,
      p.unidade ? "Unidade · " + p.unidade : "Unidade a confirmar"
    ]
    if (p.gramatura != null) partes.push("Gramatura · " + p.gramatura + " g/m²")
    if (p.conteudoInformado != null) partes.push("Conteúdo por embalagem · " + p.conteudoInformado)
    linha(item, "p", partes.join("\n"))
    if (apoio.inicio == null) {
      linha(item, "small", "Trecho ausente ou repetido. Releia a mensagem.")
    } else {
      linha(item, "q", apoio.trecho)
      const origem = apoio.mensagem > 1 ? "Mensagem " + apoio.mensagem : "Trecho do pedido"
      linha(item, "small", origem + " · " + apoio.papel)
    }
  }
  if (dados.perguntas.length) {
    linha(painel, "h3", "Perguntas para conferir")
    const lista = linha(painel, "ul", "")
    for (const pergunta of dados.perguntas) linha(lista, "li", pergunta)
  }
  linha(painel, "small", "Compare com o pedido original. A IA pode errar ou deixar itens de fora.")
}

export function politica(painel, dados) {
  painel.replaceChildren()
  if (dados.usada) {
    linha(painel, "h3", "Resumo da IA")
    linha(painel, "p", dados.usada.frase)
  }
  linha(painel, "strong", dados.aviso)
  if (dados.disponivel) {
    linha(painel, "h3", "Política original · " + dados.disponivel.id)
    linha(painel, "p", dados.disponivel.texto)
  }
}

export function historico(painel, dados) {
  painel.replaceChildren()
  const lista = linha(painel, "ol", "")
  for (const e of dados.eventos.toReversed()) {
    const evento = linha(lista, "li", "")
    linha(evento, "b", e.acao.replace(/^Sugestão .*? \/ itens-v1 /, "Sugestão da IA · "))
    linha(evento, "small", "Revisão " + e.revisao + " · " + (e.nome ?? "Usuário indisponível") +
      " · " + new Date(e.em).toLocaleString("pt-BR"))
  }
  if (dados.recibo) linha(painel, "strong", "Comprovante · " + reais(dados.recibo.total))
}

export function revisao(painel, d) {
  painel.replaceChildren()
  const f = d.foto
  linha(painel, "p", f.comprador + " · " + f.bairro + " · Revisão " + d.revisao)
  for (const {produto: p, linha: l} of f.conta.parcelas) {
    const parte = linha(painel, "article", "")
    linha(parte, "b", p.nome + " · " + p.codigo)
    linha(parte, "p", l.quantidade + " × " + p.unidade + (p.conteudo > 1 ? " com " + p.conteudo + (p.gramas ? " resmas" : " canetas") : "") +
      " · " + reais(p.preco) + " cada")
    linha(parte, "strong", reais(l.total))
  }
  linha(painel, "h3", "Total · " + reais(f.conta.total))
  linha(painel, "p", d.diferenca == null ? "Primeira revisão" :
    "Variação desde a última revisão · " + reais(d.diferenca))
  linha(painel, "p", f.prazo ? "Previsão de entrega · " +
    f.prazo.entrega.split("-").reverse().join("/") : "Retirada no balcão")
  linha(painel, "small", "A aprovação encerra a edição, sem enviar a proposta ou reservar estoque.")
}
```

Leia agora as quatro funções de trás para frente. A revisão usa o retrato. O histórico apresenta atos já registrados. A política separa a redação sugerida do documento original. A leitura nunca escreve nos campos de venda.

## O instante em que uma resposta perde a validade

Deixe duas abas abertas. Na primeira, a edição no navegador invalida a leitura antes de qualquer envio. Na segunda, outra pessoa pode ter gravado uma revisão mais recente. São sinais distintos.

| Mudança | Sinal observado | Decisão |
| --- | --- | --- |
| Digitação na própria tela | `editado` | Retirar o prazo anterior, a sugestão e a confirmação |
| Nova revisão no servidor | Revisão da sugestão ou da política | Pedir a reabertura |
| Histórico aberto enquanto voltava uma revisão | `rodada` do diálogo | Ignorar a revisão antiga |
| Retorno perdido após aprovar | Documento e chave ainda na aba | Repetir a mesma intenção ou consultar o histórico |

As duas consultas devolvem a revisão que leram. O servidor ainda confere a ficha na aprovação. A mesma revisão em duas empresas não significa o mesmo pedido. Por isso `api` envia o contexto da página também ao buscar o token. O servidor compara com a sessão atual a cada requisição. Abra a mesma conta em duas abas e troque de empresa em uma delas. O que deve acontecer quando a outra pedir o histórico?

O prazo do navegador inclui a busca do token e a leitura da resposta. Se expirar depois de enviar a aprovação, pode já existir um recibo. Nunca invente outra chave para tentar descobrir o que aconteceu. Repita o mesmo par ou abra o histórico. No próximo capítulo limitaremos também o trabalho de inferência no servidor.

**Reescreva `src/Resma.Web/wwwroot/mesa.js` por inteiro**

```javascript
import {reais, leitura, politica, historico, revisao} from "./leitura.js"

const obter = id => document.getElementById(id)
const estreita = matchMedia("(max-width: 56rem)")
function menu() { obter("menu").open = !estreita.matches }
estreita.onchange = menu
menu()
const form = obter("edicao")
const versao = Number(form?.elements.revisao.value)
const raiz = "/orcamentos/" + form?.elements.namedItem("id").value
const janela = document.querySelector("dialog")
const painel = obter("proposta")
const retorno = obter("retorno")
const aprovar = obter("aprovar")
const ajuda = [obter("sugerir"), obter("regra")].filter(Boolean)
let editado = false
let intencao
let envio = false, rodada = 0

class SessaoMudou extends Error {}
class AntesDoEnvio extends Error {}

async function api(caminho, metodo = "POST", dados) {
  const signal = AbortSignal.timeout(30000)
  const headers = {"X-Resma-Contexto":form.dataset.contexto, "Content-Type":"application/json"}
  try {
    const sessao = await fetch("/sessao", {headers, signal, cache:"no-store"})
    if ([401,403,409].includes(sessao.status)) {
      const aviso = "A sessão mudou ou expirou. Reabra a mesa antes de continuar."
      obter("aviso").textContent = aviso
      throw new SessaoMudou(aviso)
    }
    if (!sessao.ok) throw new Error()
    headers["X-CSRF"] = (await sessao.json()).token
  } catch (erro) {
    if (erro instanceof SessaoMudou) throw erro
    throw new AntesDoEnvio("Não foi possível conferir a sessão.")
  }
  if (caminho === "/sugestoes" || caminho === "/respostas") headers["If-Match"] = `"${versao}"`
  return fetch(raiz + caminho, {method:metodo, headers, signal, cache:"no-store", body:JSON.stringify(dados)})
}

function recalcular() {
  let total = 0, itens = 0, invalido = false
  const cliente = form.elements.comprador.value
  for (const grupo of form.querySelectorAll(".linha")) {
    const produto = grupo.querySelector("select")
    const opcao = produto.selectedOptions[0]
    const d = opcao.dataset
    const preco = Number(cliente === "Ipê" ? d.ipe : cliente === "Cedro" ? d.cedro : d.preco)
    const campo = grupo.querySelector("input")
    if (!campo.validity.valid) invalido = true
    const valor = produto.value && campo.validity.valid ? Number(campo.value) * preco : 0
    if (valor) { itens++; total += valor }
    grupo.querySelector("small").textContent = produto.value ?
      produto.value + " · " + reais(preco) + " por " + d.unidade : ""
    grupo.querySelector(".parcial").textContent = valor ? reais(valor) : "—"
  }
  obter("total").textContent = invalido ? "A conferir" : itens ? reais(total) : "—"
}

function alterar(evento) {
  if (evento?.target !== form.elements.completo) form.elements.completo.checked = false
  editado = true
  intencao = null
  document.querySelector(".estado").className = "estado Rascunho"
  document.querySelector(".estado").textContent = "Não salvo"
  for (const b of ajuda) b.disabled = true
  for (const id of ["analise","politica"]) obter(id)?.replaceChildren()
  obter("rever").hidden = true
  obter("salvarAbaixo").hidden = false
  obter("salvar").className = "principal"
  obter("aviso").textContent = "Salve as alterações para atualizar o prazo e revisar a proposta."
  obter("situacao").textContent = "Alterações não salvas"
  const regra = document.querySelector(".assistente")
  if (regra && !obter("sugerir")) regra.hidden = true
  document.querySelector(".entrega").hidden = true
  document.querySelector(".assistente details")?.remove()
  recalcular()
}

if (obter("incluir")) {
  const grupos = [...form.querySelectorAll(".linha")]
  const incluir = obter("incluir")
  function atualizar() {
    incluir.hidden = grupos.every(g => !g.hidden)
  }
  for (const grupo of grupos) {
    const remover = grupo.querySelector(".excluir")
    grupo.hidden = !grupo.querySelector("select").value
    remover.hidden = false
    remover.onclick = () => {
      grupo.querySelector("select").value = ""
      grupo.querySelector("input").value = 1
      grupo.hidden = true
      atualizar()
      incluir.focus()
      alterar()
    }
  }
  incluir.onclick = () => {
    const g = grupos.find(g => g.hidden)
    g.hidden = false
    atualizar()
    g.querySelector("select").focus()
  }
  if (grupos.every(g => g.hidden)) grupos[0].hidden = false
  atualizar()
  form.oninput = alterar
  if (!versao) { obter("rever").hidden = true; obter("salvarAbaixo").hidden = false }
  if (form.dataset.erro === "sim") alterar()
  window.onbeforeunload = e => { if (editado) { e.preventDefault(); e.returnValue = true } }
  form.onsubmit = () => { window.onbeforeunload = null }
}

async function consultar(caminho, destino, mostrar) {
  if (editado) return
  const area = obter(destino)
  area.textContent = "Consultando a IA…"
  area.setAttribute("aria-busy", "true")
  for (const b of ajuda) b.disabled = true
  try {
    const r = await api(caminho)
    if (r.status === 429) {
      if (!editado) area.textContent = "Há outra análise em andamento. Tente novamente em instantes."
      return
    }
    if (!r.ok && r.status !== 412) throw new Error()
    const d = r.ok ? await r.json() : null
    const atual = d?.revisao === versao
    if (editado) return
    if (!atual) area.textContent = "O orçamento mudou. Reabra antes de analisar."
    else mostrar(area, destino === "politica" ? d : d.resultado)
  } catch {
    if (!editado) area.textContent = "A consulta falhou. Continue manualmente ou tente de novo."
  } finally {
    area.removeAttribute("aria-busy")
    for (const b of ajuda) b.disabled = editado
  }
}
obter("sugerir")?.addEventListener("click", () => consultar("/sugestoes", "analise", leitura))
obter("regra")?.addEventListener("click", () => consultar("/respostas", "politica", politica))

function abrir(titulo) {
  obter("titulo").textContent = titulo
  painel.textContent = "Carregando…"
  retorno.textContent = ""
  if (aprovar) {
    aprovar.hidden = true
    aprovar.textContent = "Aprovar internamente"
  }
  intencao = null
  janela.showModal()
  return ++rodada
}

obter("historico")?.addEventListener("click", async () => {
  const vez = abrir("Histórico do orçamento")
  try {
    const r = await api("/historico", "GET")
    if (!r.ok) throw new Error()
    const dados = await r.json()
    if (janela.open && vez === rodada) historico(painel, dados)
  } catch (erro) {
    if (vez === rodada) painel.textContent = erro instanceof SessaoMudou ?
      erro.message : "Histórico indisponível. Tente novamente."
  }
})

obter("rever")?.addEventListener("click", async () => {
  if (editado) return
  const vez = abrir("Confira antes de aprovar")
  try {
    const r = await api("/revisoes?revisao=" + versao)
    if (vez !== rodada) return
    if (!r.ok) {
      const motivo = r.status === 422 ? await r.json() : null
      if (vez !== rodada || !janela.open) return
      painel.textContent = motivo ?? "Reabra o orçamento e confira a versão salva."
      return
    }
    const d = await r.json()
    if (vez !== rodada || !janela.open || editado) return
    revisao(painel, d)
    intencao = {documento:d.id, chave:d.chave}
    aprovar.hidden = false
  } catch (erro) {
    if (vez === rodada) painel.textContent = erro instanceof SessaoMudou ?
      erro.message : "Não foi possível revisar. Tente novamente."
  }
})

janela.oncancel = e => { if (envio) e.preventDefault() }
aprovar?.addEventListener("click", async () => {
  if (!intencao || editado || envio) return
  envio = true
  retorno.textContent = "Confirmando…"
  aprovar.disabled = true
  const fechar = janela.querySelector("button")
  fechar.disabled = true
  try {
    const r = await api("/aprovacoes", "POST", intencao)
    if (r.ok) { location.reload(); return }
    if (r.status >= 500) throw new Error()
    intencao = null
    aprovar.hidden = true
    painel.replaceChildren()
    retorno.textContent = "A aprovação foi recusada. Confira sua conta, reabra o orçamento e consulte o histórico."
  } catch (erro) {
    if (erro instanceof SessaoMudou) {
      intencao = null
      aprovar.hidden = true
      painel.replaceChildren()
      retorno.textContent = erro.message + " Esta tentativa não foi enviada. Confira o histórico da conta original."
      return
    }
    retorno.textContent = erro instanceof AntesDoEnvio ?
      erro.message + " Esta tentativa não foi enviada. Tente novamente aqui." :
      "Não recebemos a confirmação. Repita aqui com os mesmos dados ou consulte o histórico."
    aprovar.textContent = "Repetir confirmação"
  } finally {
    envio = false
    fechar.disabled = aprovar.disabled = false
  }
})
```

Observe três decisões enquanto percorre o código.

1. `recalcular` trabalha em centavos. O navegador estima o total. Nenhum preço escolhido pelo cliente é argumento de `Edicao.Salvar`. Experimente mudar o preço de uma opção com as ferramentas do navegador e conferir a diferença depois de salvar.
2. `consultar` atualiza uma região de estado sem roubar o lugar de quem está digitando. Marque a região como ocupada durante a troca e libere-a em `finally`. Consulte a [orientação sobre mensagens de estado](https://www.w3.org/WAI/WCAG22/Understanding/status-messages.html).
3. A revisão merece interromper o fluxo porque a próxima ação encerra a edição. `showModal()` abre um [diálogo nativo](https://html.spec.whatwg.org/multipage/interactive-elements.html#the-dialog-element). Durante o envio, evitamos fechar a janela e perder o contexto do clique. Se a resposta se perder, **Repetir confirmação** mantém a mesma chave. Se fechar, consulte o histórico antes de iniciar outra revisão.

## Dar espaço para a decisão

Leia a folha de estilo em três passagens. Comece pelas cores. A propriedade `color-scheme` permite acompanhar a escolha de claro ou escuro do sistema. Cada cor tem uma função. Depois procure `.mesa` e `.colunas`. A primeira grade separa a navegação. A segunda mantém a cotação e a consulta próximas no computador. Por fim, localize as regras de largura. A embalagem ganha uma linha inteira antes de o nome e a quantidade disputarem espaço.

**Arquivo `src/Resma.Web/wwwroot/mesa.css`**

```css
:root {
  color-scheme: light dark;
  --papel: light-dark(#f5f5ef, #111d1b);
  --folha: light-dark(#fffefa, #1c2b28);
  --campo: light-dark(white, #162421);
  --tinta: light-dark(#182f2b, #eef5ed);
  --suave: light-dark(#55665f, #b6c7bd);
  --fio: light-dark(#dce2da, #354a43);
  --borda: light-dark(#84958e, #738e81);
  --verde: light-dark(#16624e, #9bdfc4);
  --botao: light-dark(#14614d, #a9e7c7);
  --sobre: light-dark(white, #10382e);
  --menta: light-dark(#e1f1e7, #203e34);
  --areia: light-dark(#fbefcf, #493b1a);
  --ocre: light-dark(#80520c, #ffdc8e);
  --alerta: light-dark(#9b332a, #ffa79d);
  --noite: #102f29;
  --lima: #d5ef9c;
  --serifa: Georgia, "Times New Roman", serif;
  accent-color: var(--botao);
  caret-color: var(--verde);
  scrollbar-color: var(--borda) transparent;
  font: 100%/1.48 "Segoe UI", "Helvetica Neue", Arial, sans-serif;
}
* { box-sizing: border-box; min-width: 0 }
body { margin: 0; background: var(--papel); color: var(--tinta); font-variant-numeric: tabular-nums }
::selection { background: #cdecae; color: #10382e }
[hidden] { display: none !important }
:is(small, [role=status]):empty { display: none }
:focus-visible { outline: 3px solid var(--verde); outline-offset: 3px }
a { color: inherit; text-underline-offset: .2em }
h1, h2, h3, p, ul, dl, dd, ol { margin: 0 }
h1, h2, h3 { line-height: 1.2; letter-spacing: -.025em; text-wrap: balance }
h1 { font: bold 2.15rem/1.2 var(--serifa) }
h1 span { color: var(--suave); font-weight: 400 }
h2 { font-size: 1.23rem }
nav b, button, .novo { letter-spacing: -.01em }
h3 { font-size: 1rem }
h1, h2, h3, small, p, q, li, b, strong { overflow-wrap: anywhere }
small { display: block; color: var(--suave); font-size: .82rem }
svg { width: 1.2rem; height: 1.2rem; stroke: currentColor; stroke-width: 1.8; fill: none;
      stroke-linecap: round; stroke-linejoin: round; flex: none }
button, .novo, input, select, textarea {
  border-radius: .55rem; font: inherit; color: inherit; border: 1px solid var(--borda);
  background: var(--campo); min-height: 2.75rem
}
button, .novo {
  display: inline-flex; align-items: center; justify-content: center; gap: .48rem;
  cursor: pointer; text-decoration: none; font-size: .9rem; font-weight: 700;
  padding: .55rem 1rem; border-color: var(--fio);
  transition: background-color .16s, border-color .16s, color .16s
}
button:hover:enabled, select:hover:enabled, input:hover:enabled, textarea:hover:enabled { border-color: var(--verde) }
button:hover:enabled { background: var(--menta); color: var(--verde) }
button:active:enabled { transform: translateY(1px) }
button:disabled { cursor: default; color: var(--suave); background: var(--papel); border-color: var(--fio) }
.principal { background: var(--botao); color: var(--sobre); border-color: transparent }
.principal:hover:enabled { background: light-dark(#0a4637, #cef4dd); color: var(--sobre) }
button.texto, .excluir, dialog form button { color: var(--verde); background: none; border-color: transparent; padding: .48rem }
.excluir { color: var(--suave); width: 2.75rem }
.excluir:hover:enabled { color: var(--alerta); border-color: currentColor; background: var(--campo) }
label, .rotulos { font-size: .88rem; font-weight: 600 }
input, select, textarea { display: block; width: 100%; padding: .6rem .72rem; font-size: .96rem; font-weight: 400 }
label :is(input, select, textarea), label + select, label + textarea { margin-top: .4rem }
textarea { field-sizing: content; max-height: 20rem; resize: vertical; line-height: 1.55; min-height: 6rem }
input::placeholder, textarea::placeholder { color: var(--suave); opacity: 1 }
select, summary, .check { cursor: pointer }
fieldset { border: 0; margin: 0; padding: 0 }
fieldset:disabled :is(input, textarea, select) { color: inherit; opacity: 1; background: var(--papel); cursor: default }
.mesa { display: grid; grid-template-columns: 16.4rem 1fr; align-items: start }
nav input { appearance: textfield }
#menu { position: sticky; top: 0; color: #f8fdf4; background: var(--noite) }
#menu summary { padding: 1rem 1.4rem; font-weight: 700 }
#menu :focus-visible { outline-color: var(--lima) }
nav { padding: 1.65rem 1rem 1rem; display: flex; flex-direction: column; height: 100dvh; gap: .9rem }
.marca { display: flex; gap: .77rem; align-items: center; font: bold 2rem/1 var(--serifa);
         letter-spacing: -.035em; color: #f8fdf4 }
.marca::before {
  content: ""; display: block; width: 1.78rem; height: 1.15rem; background: var(--lima);
  transform: skew(-24deg) rotate(-10deg); border-radius: 2px; margin: 0 .25rem .55rem;
  box-shadow: 0 3px var(--noite), 0 6px #a5d8a8, 0 9px var(--noite), 0 12px #68b49d
}
nav .marca { padding: .2rem .65rem 1.1rem }
.novo { background: var(--lima); color: var(--noite); border: none }
.novo:hover { background: #e6ffb7 }
nav form { display: flex; align-items: center }
nav input { background: #1d4038; border: 1px solid #47665a; padding-right: 2.9rem;
            caret-color: var(--lima); font-size: .9rem; color-scheme: dark }
nav input::placeholder, nav p, nav small, nav a span, nav h2 { color: #b8d1c8 }
nav input:hover:enabled { border-color: var(--lima) }
nav button { background: none; border: none; width: 2.75rem; flex: none; padding: .4rem }
nav input + button { margin-left: -2.75rem }
nav h2 { font-size: .86rem; letter-spacing: 0; padding: .7rem .8rem 0 }
.recentes { overflow-y: auto; flex: 1; padding: .3rem; scrollbar-width: thin }
.recentes a { display: grid; grid-template-columns: 1fr auto; gap: .15rem .35rem;
              text-decoration: none; padding: .67rem .8rem; border-radius: .6rem; margin-bottom: .25rem }
.recentes a:hover { background: #1e423a }
.recentes a[aria-current] { background: #295549 }
.recentes a[aria-current] span { color: var(--lima) }
.recentes a span { font-size: .86rem }
.recentes small, .estado { display: flex; align-items: center; gap: .43rem }
.recentes small::before, .estado::before { content: ""; width: .45rem; height: .45rem; border-radius: 50%; background: currentColor }
.recentes .Aprovado::before { background: var(--lima) }
.recentes .Conferido::before { background: #8bdbcc }
.recentes .Rascunho::before { background: #f7cd73 }
.pessoa { gap: .68rem; border-top: 1px solid #416358; padding: 1rem .35rem .2rem }
.pessoa > span { display: grid; place-items: center; color: #11362e; background: #bbdecd;
                 width: 2.4rem; height: 2.4rem; border-radius: 50%; font-weight: 700 }
.pessoa button { margin-left: auto }
.mesa main { width: min(100%, 81rem); margin: 0 auto; padding: 2.3rem 3.3% }
header, .grupo, .faixa, .fim, .check, .entrega h2 { display: flex; align-items: center; gap: .72rem }
header, .faixa, .fim { justify-content: space-between }
header, .grupo { flex-wrap: wrap }
header { margin-bottom: 1.65rem }
.estado { border-radius: 1.5rem; font-weight: 700; font-size: .82rem; background: var(--menta);
          color: var(--verde); padding: .32rem .7rem }
.estado.Rascunho { color: var(--ocre); background: var(--areia) }
.colunas { display: grid; grid-template-columns: minmax(0, 2.1fr) minmax(19rem, 1fr);
           gap: 1.5rem; align-items: start }
.folha, aside section, .entrada form { background: var(--folha); border: 1px solid var(--fio);
                                       border-radius: 1rem; padding: 1.55rem }
.dados { display: grid; grid-template-columns: 1fr 1fr; gap: 1rem; margin: 1.3rem 0 1rem }
:is(textarea,.conversa) + .faixa { margin-top: 1.5rem; padding-top: 1.1rem; border-top: 1px solid var(--fio) }
.linha, .rotulos { display: grid; align-items: start; gap: .7rem;
                   grid-template-columns: 1fr 4.7rem 6.5rem 2.75rem; margin-top: .8rem }
.rotulos { color: var(--suave); font-size: .82rem }
.rotulos :nth-child(3), .parcial { text-align: right }
.linha small:not(:empty) { margin: .35rem 0 0 .1rem }
.linha label { display: flex; align-items: center; gap: .4rem; font-weight: 400 }
.linha label span { display: none }
.linha input { margin: 0 }
.parcial { line-height: 2.75rem; font-size: .95rem }
.soma { background: var(--papel); padding: .9rem 1rem; margin: 1.35rem 0 1rem; border-radius: .65rem;
        font-weight: 550; flex-wrap: wrap }
.soma strong { font-size: 1.45rem; letter-spacing: -.03em }
.check { min-height: 2.75rem; font-weight: 500 }
.check input { height: 1.2rem; width: 1.2rem; min-height: 0; margin: 0; flex: none }
.fim { margin-top: 1.1rem; flex-wrap: wrap }
.fim small { max-width: 28ch }
aside { display: grid; gap: 1.25rem }
aside section { padding: 1.35rem }
#aviso { font-size: .93rem }
.linha select { text-overflow: ellipsis }
.assistente { background: var(--menta); border-color: transparent; color: var(--verde) }
.aviao { width: 5.2rem; height: auto; float: right; stroke: none; margin: -.35rem -.5rem 0 .1rem }
aside p, .entrada p { color: var(--suave); margin: .75rem 0; font-size: .92rem }
aside button, #aprovar, .entrada button { width: 100%; margin-top: .55rem }
.assistente p { color: var(--tinta) }
.assistente details { margin-top: 1rem; font-size: .88rem }
summary { font-weight: 600 }
.entrega h2 svg { color: var(--verde); width: 1.4rem; height: 1.4rem }
.entrega > strong { font-size: 1.35rem; letter-spacing: -.02em }
.entrega > p:first-of-type { margin-bottom: .2rem }
.entrega button { margin-top: 1.1rem }
aside [role=status]:not(:empty) { margin-top: 1rem; font-size: .92rem; color: var(--tinta) }
article, ol li { padding: .85rem 0; border-block: 1px solid var(--borda) }
article + article, ol li + li { border-top: 0 }
article p, .conversa { white-space: pre-wrap }
.conversa { margin-top: .65rem }
q { display: block; padding: .7rem; border-radius: .45rem; background: var(--folha); margin-bottom: .4rem }
h3:not(:first-child), #proposta p, aside [role=status] > small { margin-top: .85rem }
ul, ol { padding-left: 1.2rem; margin-block: .65rem }
ol { padding: 0; list-style: none }
#aviso:not(:empty), #retorno:not(:empty), [role=alert], .recibo { padding: .9rem; background: var(--areia);
                                            color: var(--ocre); border-radius: .6rem; margin-block: 1rem }
.recibo { background: var(--menta); color: var(--verde) }
dialog { background: var(--folha); color: var(--tinta); border: 0; border-radius: 1rem;
         padding: 1.5rem; width: min(29rem, 94vw); max-height: 90dvh; overflow: auto }
dialog::backdrop { background: #031c18a8 }
dialog article { margin-top: .75rem }
dialog small { margin-top: .45rem }
.entrada { display: grid; min-height: 100dvh; place-items: center; background: var(--noite); padding: 1rem }
.entrada main { width: min(25rem, 100%) }
.entrada .marca { justify-content: center; margin-bottom: 2rem }
.entrada form { padding: 2rem; border: 0 }
.entrada h1 { font-size: 1.8rem; margin-bottom: 1.5rem }
.entrada label { display: block; margin-bottom: 1rem }
dl { display: grid; grid-template-columns: auto 1fr; gap: .42rem .65rem; font-size: .9rem; margin-bottom: 1rem }
dt { font-weight: 600 }
dd { text-align: right }
@media (max-height: 52rem) and (min-width: 74.01rem) {
  .mesa main { padding-block: 1.25rem }
  header { margin-bottom: 1.1rem }
  .folha { padding: 1.15rem 1.4rem }
  .dados, .soma,  :is(textarea,.conversa) + .faixa, .fim { margin-top: .75rem }
   :is(textarea,.conversa) + .faixa { padding-top: .6rem }
  .rotulos, .linha { margin-top: .45rem }
}
@media (min-width: 56.01rem) { #menu[open] summary { display: none } }
@media (max-width: 74rem) {
  .mesa { grid-template-columns: 14rem 1fr }
  .colunas { gap: 1rem; grid-template-columns: 1fr 17rem }
  .aviao { width: 4rem }
  .folha, aside section { padding: 1.1rem }
  .linha, .rotulos { grid-template-columns: 1fr 4rem 5.5rem 2.6rem; gap: .45rem }
  .linha > div { grid-column: 1 / -1 }
  .linha label { grid-column: 1 }
  .linha label span { display: block }
  .linha input { max-width: 5rem }
  .linha .parcial { grid-column: 2 / 4 }
  .rotulos { display: none }
}
@media (max-width: 56rem) {
  .mesa { display: block }
  #menu { position: static }
  #menu summary::after { content: "Resma"; float: right; font: bold 1.3rem var(--serifa) }
  nav { height: auto; max-height: 84dvh }
  nav .marca { display: none }
  .mesa main { padding: 1.4rem 1rem }
  .colunas { grid-template-columns: 1fr }
  input, textarea, select { font-size: 1rem }
  .aviao { width: 5rem }
}
@media (max-width: 36rem) {
  h1 { font-size: 1.63rem }
  .dados { grid-template-columns: 1fr; gap: .65rem; margin: 1rem 0 .7rem }
  header { margin-bottom: 1rem }
  .folha, aside section, .entrada form { padding: 1rem }
  .faixa { flex-wrap: wrap; gap: .3rem }
  .fim button, header > .grupo, header button { flex: 1 1 auto }
  .fim small { max-width: none }
  .linha { grid-template-columns: 6.6rem 1fr 2.65rem }
  .linha .parcial { grid-column: 2 }
  .soma strong { font-size: 1.18rem }
  .linha select { text-overflow: ellipsis }
}
@media (prefers-reduced-motion: no-preference) {
  dialog[open] { animation: entrar .18s ease-out }
  @keyframes entrar { from { opacity: 0; transform: translateY(.6rem) } }
}
@media (prefers-reduced-motion: reduce) { button, .novo { transition: none } }
```

Rode `./m banco` e `./m web`. Entre como Clara e abra **Novo orçamento**. Cole duas mensagens separadas por uma linha vazia e escolha **Salvar**. Agora dá para observar a recusa prevista no início da aula. A página deve pedir que você remova a linha em branco, conservar as duas mensagens e manter a ficha fora de **Recentes**. Se aparecer um aviso de conflito, confira o ramo do código 422 em `OnPostAsync`.

Substitua o texto. Digite “3 resmas de papel A4 75 g e 2 caixas de canetas azuis. Chega sexta?”, selecione Ipê e informe Centro. Escolha a resma, indique 3 e use **Adicionar item**. Escolha a caixa de canetas e indique 2. Em R$ 138,00 há R$ 90 de papel e R$ 48 de canetas. Troque o cliente para Cedro. Preveja o novo total antes de olhar.

**Conferência.** Cedro paga R$ 2 a mais por resma. A diferença é R$ 6. Volte a Ipê e salve. Peça a leitura com o serviço de texto ligado. Confira a pergunta sem esperar as mesmas palavras em todas as máquinas. Edite um item. As sugestões anteriores devem desaparecer e o formulário precisa pedir nova conferência. Pare A antes do ensaio isolado.

**Um defeito que cabe em uma linha.** Na cópia de ensaio, retire só a declaração que esconde `[hidden]`. A regra de grade de `.linha` pode trazer as posições vazias de volta. Compare quantas linhas aparecem e quantos pares o formulário envia. O primeiro teste visual abaixo exige uma só linha visível ao criar a ficha. Restaure a declaração e repita a prova depois de montar o navegador.

## Um banco só para o navegador

O atalho de preparação abaixo só existe no ambiente de desenvolvimento e recusa qualquer outro nome de banco. No Compose de testes, reutilize o serviço `testes` como base, sem iniciar o executor de integração ao mesmo tempo. O navegador acessa a aplicação pela rede privada.

**Em `src/Resma.Web/Program.cs`, substitua**

```csharp
app.UseStaticFiles();
```

**Por**

```csharp
if (args.Contains("ensaiar"))
{
    using var escopo = app.Services.CreateScope();
    var db = escopo.ServiceProvider.GetRequiredService<ResmaDb>();
    if (!app.Environment.IsDevelopment() || db.Database.GetDbConnection().Database != "provas")
        throw new InvalidOperationException("Use o banco descartável.");
    await db.Database.MigrateAsync();
    await Sessao.Preparar(app.Services, true);
}
app.UseStaticFiles();
```

**Em `compose.test.yaml`, substitua**

```yaml
    command: dotnet run --project tests/Resma.Tests
```

**Por**

```yaml
    command: dotnet run --project tests/Resma.Tests
  aplicacao:
    extends: {service: testes}
    command: dotnet run --project src/Resma.Web -- ensaiar
    healthcheck:
      test: ["CMD", "curl", "-fsS", "http://localhost:8080/turno"]
      interval: 3s
      retries: 100
  browser:
    image: mcr.microsoft.com/playwright:v1.66.1-noble
    depends_on:
      aplicacao: {condition: service_healthy}
    working_dir: /tmp/prova
    volumes: ["./tests/Resma.Browser:/casos:ro"]
    command: ["bash","-ec","npm install --no-audit --no-fund --ignore-scripts playwright@1.66.1 && cp /casos/turno.mjs . && node turno.mjs"]
```

O navegador simula as duas primeiras respostas de sugestão. Elas testam a reação da página e **não gravam eventos no servidor**. Uma interceptação de `/sessao` falha antes do envio. A interceptação da aprovação seguinte encaminha o pedido real e descarta a primeira resposta. A tentativa de leitura na outra aba chega à API real. Os demais envios atravessam cookies, formulário e banco. A chave vem do servidor, inclusive na rede HTTP interna do teste. A implantação usará HTTPS.

O primeiro retorno simulado contém um erro plausível e uma pergunta com aparência de marcação. Se o teste só verificasse que a palavra “resmas” apareceu, uma impressão do objeto inteiro também passaria. Vamos exigir a quantidade legível, o aviso, o trecho e a ausência dos nomes internos. Na segunda chamada atrasamos a resposta para mudar a quantidade antes da chegada. O bloqueio da edição e a checagem de conteúdo precisam passar juntos.

**Arquivo `tests/Resma.Browser/turno.mjs`**

```javascript
import {chromium} from "playwright"
import assert from "node:assert/strict"
const origem = "http://aplicacao:8080"
const navegador = await chromium.launch()
async function entrar(nome) {
  const contexto = await navegador.newContext({viewport:{width:320,height:760}})
  const p = await contexto.newPage()
  p.setDefaultTimeout(10000)
  await p.goto(origem + "/entrar")
  await p.getByLabel("Nome").fill(nome)
  await p.getByLabel("Nome").press("Enter")
  await p.waitForURL("**/mesa")
  return p
}
try {
  const p = await entrar("Clara")
  const botao = nome => p.getByRole("button",{name:nome, exact:true})
  const campo = nome => p.getByLabel(nome,{exact:true})
  const texto = campo("Mensagem do cliente")
  const fechar = () => botao("Fechar").press("Enter")
  const esperar = (seletor, trecho) => p.locator(seletor).filter({hasText:trecho}).waitFor()
  const salvar = async () => {
    const volta = p.waitForNavigation()
    await botao("Salvar").press("Enter")
    await volta
    await texto.waitFor()
  }
  const outra = await p.context().newPage()
  const abrir = async numero => {
    await outra.goto(origem + "/mesa?id=" + numero)
    await p.goto(origem + "/mesa?id=" + numero)
  }
  const concorrer = async (numero, vencedor, esperado) => {
    await abrir(numero)
    await outra.getByLabel("Mensagem do cliente").fill(vencedor)
    await outra.getByRole("button",{name:"Salvar",exact:true}).click()
    await outra.getByText("Revisão", {exact:false}).first().waitFor()
    await campo("Produto 1").selectOption("P75-R")
    await texto.fill("Meu pedido\n\nQuebra inválida")
    const resposta = p.waitForResponse(r => r.request().method() === "POST")
    await botao("Salvar").click()
    assert.equal((await resposta).status(), esperado)
    await esperar(".conversa", vencedor)
    await esperar(".recibo", "Meu pedido")
    await esperar(".recibo", "Linha 1 · P75-R")
    assert.equal(await botao("Salvar").count(),0)
  }
  for (const valor of ["1e1", "10.0", "0", "2147483648", "", "7&id=10"]) {
    assert.equal((await p.goto(origem + "/mesa?id=" + valor)).status(),400)
    await esperar("[role=alert]","número inteiro")
    assert.equal(await p.locator("#edicao").count(),0)
  }
  await p.goto(origem + "/mesa?id=10")
  await esperar("h1","#010")
  await concorrer(73, "Primeira criação",409)
  await concorrer(73, "Edição vencedora",412)
  await p.goto(origem + "/mesa?id=7")
  const largura = async () => assert.ok(await p.evaluate(() =>
    document.documentElement.scrollWidth <= innerWidth))
  await texto.fill("   ")
  await campo("Bairro").fill("Centro")
  await salvar()
  await esperar("[role=alert]","Informe a mensagem")
  assert.equal(await campo("Bairro").inputValue(),"Centro")
  const total = () => p.locator("#total").innerText()
  assert.equal(await p.locator(".linha:visible").count(),1)
  await texto.fill("Olá!\n\nMe vê 2 de A4 75g.")
  await salvar()
  await esperar("[role=alert]","linhas em branco")
  await texto.fill("Me vê 2 de A4 75g.")
  await salvar()
  await botao("Revisar proposta").press("Enter")
  await esperar("#proposta","Confira os itens")
  await fechar()
  await texto.fill("Na semana passada foram 9 caixas. Hoje quero 3 resmas de A4 75g.")
  await campo("Produto 1").selectOption("P75-R")
  await campo("Quantidade 1").fill("3")
  assert.match(await total(), /90,00/)
  await campo("Cliente").selectOption("Cedro")
  assert.match(await total(), /96,00/)
  await campo("Cliente").selectOption("Ipê")
  await botao("Adicionar item").press("Enter")
  await campo("Produto 2").selectOption("AZ-C")
  await campo("Quantidade 2").fill("2")
  assert.match(await total(), /138,00/)
  for (const q of ["","0","01","1.5","1.0","1e1","1000"]) {
    await campo("Quantidade 2").fill(q)
    await esperar("#total","A conferir")
    assert.equal(await campo("Quantidade 2").evaluate(e => e.checkValidity()),false)
  }
  await campo("Quantidade 2").fill("2")
  assert.match(await total(), /138,00/)
  await largura()
  await texto.focus()
  await p.keyboard.press("Tab")
  assert.equal(await botao("Adicionar item").evaluate(b => b === document.activeElement),true)
  await botao("Remover item 2").press("Enter")
  await salvar()
  assert.match(await total(), /90,00/)
  await texto.fill("Uma caixa com dez resmas de A4")
  await salvar()
  const dado = {revisao:3,resultado:{itens:[{
    proposta:{descricao:"PAPELA4-" + "ABC1234567".repeat(6),quantidade:10,unidade:"caixa"},
    apoio:{trecho:"dez resmas",inicio:14,papel:"possível conteúdo"}
  }],perguntas:["Qual a gramatura?", "<img src=x>"]}}
  await p.route("**/sugestoes", route => route.fulfill({json:dado}))
  await botao("Analisar pedido").press("Enter")
  await esperar("#analise","Qual a gramatura?")
  const analise = await p.locator("#analise").innerText()
  assert.match(analise, /Quantidade · 10/)
  await largura()
  assert.match(analise, /dez resmas/)
  assert.match(analise, /Confira a unidade/)
  assert.match(analise, /<img src=x>/)
  assert.doesNotMatch(analise, /[{}]|conteudoInformado|null|undefined|\[object/)
  assert.equal(await p.locator("#analise img").count(),0)
  assert.equal(await campo("Quantidade 1").inputValue(),"3")
  let liberar
  const espera = new Promise(resolve => { liberar = resolve })
  await p.route("**/sugestoes", async route => {
    await espera
    await route.fulfill({json:dado})
  })
  const chamada = p.waitForRequest("**/sugestoes")
  await botao("Analisar pedido").press("Enter")
  await chamada
  await campo("Quantidade 1").fill("1")
  await p.locator("#edicao").evaluate(f => {
    f.addEventListener("submit", e => e.preventDefault(), {once:true})
    f.requestSubmit()
  })
  liberar()
  await p.locator("#analise[aria-busy]").waitFor({state:"detached"})
  assert.equal(await campo("Quantidade 1").inputValue(),"1")
  assert.equal(await campo("Quantidade 1").evaluate(e => e === document.activeElement),true)
  assert.equal(await p.locator("#analise").innerText(),"")
  await esperar("#aviso","Salve")
  await campo("Produto 1").selectOption("P75-C")
  await texto.fill("Uma caixa com dez resmas de A4\n75 g, Centro")
  await campo("Bairro").fill("Centro")
  await p.getByRole("checkbox").press("Space")
  await salvar()
  assert.equal(await p.getByRole("checkbox").isChecked(),true)
  await botao("Revisar proposta").press("Enter")
  await esperar("#proposta","300,00")
  assert.doesNotMatch(await p.locator("#proposta").innerText(), /[{}]|chave|documento/)
  await p.keyboard.press("Escape")
  await p.locator("dialog").waitFor({state:"hidden"})
  assert.equal(await botao("Revisar proposta").evaluate(b => b === document.activeElement),true)
  await botao("Revisar proposta").press("Enter")
  await esperar("#proposta","300,00")
  const antiga = await p.context().newPage()
  const intervalo = await p.context().newPage()
  for (const aba of [antiga, intervalo]) {
    await aba.goto(origem + "/mesa?id=7")
    await aba.getByRole("button",{name:"Revisar proposta"}).click()
    await aba.getByRole("button",{name:"Aprovar internamente"}).waitFor()
    assert.match(await aba.locator("#proposta").innerText(), /300,00/)
  }
  const revisada = await p.locator('#edicao input[name="revisao"]').inputValue()
  assert.match(await p.locator("#proposta").innerText(), new RegExp("Revisão " + revisada + "\\b"))
  await outra.goto(origem + "/mesa?id=7")
  let par
  await p.route("**/aprovacoes", async rota => {
    const tentativa = rota.request().postData()
    if (!par) {
      par = tentativa
      const gravada = await rota.fetch()
      assert.equal(gravada.status(),201)
      await rota.abort()
    } else {
      assert.equal(tentativa,par)
      await rota.continue()
    }
  })
  const retrato = await p.locator("#proposta").innerText()
  assert.match(retrato, /Ipê/)
  assert.match(retrato, /caixa com 10 resmas/)
  assert.match(retrato, /12\/03\/2027/)
  await p.route("**/sessao", r => r.abort(), {times:1})
  await botao("Aprovar internamente").press("Enter")
  await esperar("#retorno","Esta tentativa não foi enviada")
  assert.equal(par,undefined)
  assert.equal(await p.locator("#proposta").innerText(),retrato)
  await botao("Repetir confirmação").press("Enter")
  await esperar("#retorno","Não recebemos")
  assert.ok(par)
  assert.equal(await p.locator("#proposta").innerText(),retrato)
  const volta = p.waitForNavigation()
  await botao("Repetir confirmação").press("Enter")
  await volta
  await p.getByText("Comprovante de aprovação").waitFor()
  assert.equal(await p.locator("#edicao .faixa small").first().innerText(), "Revisão " + revisada)
  await esperar(".recibo","Revisão " + revisada)
  await esperar(".conversa","75 g, Centro")
  await botao("Histórico").press("Enter")
  await esperar("#proposta","Aprovação")
  await esperar("#proposta","Clara")
  assert.ok((await p.locator("#proposta li small").first().innerText()).startsWith("Revisão " + revisada + " ·"))
  assert.ok(await p.evaluate(() => document.documentElement.scrollWidth <= innerWidth))
  await fechar()
  await p.reload()
  assert.match(await total(), /300,00/)
  assert.equal(await botao("Salvar").count(),0)
  await outra.getByRole("button",{name:"Analisar pedido"}).click()
  await outra.locator("#analise").filter({hasText:"O orçamento mudou"}).waitFor()
  await outra.getByLabel("Mensagem do cliente").fill("Antiga\n\nInválida")
  await outra.getByRole("button",{name:"Salvar",exact:true}).click()
  await outra.getByText("Comprovante de aprovação").waitFor()
  assert.match(await outra.locator(".folha .conversa").innerText(), /75 g, Centro/)
  await intervalo.route("**/sessao", async rota => {
    const verificada = await rota.fetch()
    assert.equal(verificada.status(),200)
    await outra.goto(origem + "/entrar")
    await outra.getByLabel("Nome").fill("Bia")
    await outra.getByLabel("Nome").press("Enter")
    await outra.waitForURL("**/mesa")
    await rota.fulfill({response:verificada})
  },{times:1})
  const recusada = intervalo.waitForResponse("**/aprovacoes")
  await intervalo.getByRole("button",{name:"Aprovar internamente"}).click()
  assert.equal((await recusada).status(),409)
  await intervalo.locator("#retorno").filter({hasText:"Confira sua conta"}).waitFor()
  assert.equal(await intervalo.locator("#aprovar").isVisible(),false)
  assert.equal(await intervalo.locator("#proposta").innerText(),"")
  await intervalo.close()
  let enviadas = 0
  antiga.on("request", r => { if (r.url().endsWith("/aprovacoes")) enviadas++ })
  await antiga.getByRole("button",{name:"Aprovar internamente"}).click()
  await antiga.locator("dialog").filter({hasText:"Esta tentativa não foi enviada"}).waitFor()
  assert.equal(enviadas,0)
  assert.equal(await antiga.locator("#aprovar").isVisible(),false)
  assert.equal(await antiga.locator("#proposta").innerText(),"")
  await antiga.close()
  await botao("Histórico").press("Enter")
  await esperar("#aviso","sessão mudou")
  await esperar("#proposta","sessão mudou")
  const b = await entrar("Bia")
  assert.equal(await b.getByLabel("Mensagem do cliente").inputValue(),"")
  assert.equal(await b.locator(".recentes a").count(),0)
  const n = await entrar("Nara")
  assert.match(await n.locator("#total").innerText(),/300,00/)
  assert.equal(await n.locator("#salvar, #aprovar, #sugerir").count(),0)
  console.log("Mesa 320 · preços · leitura · teclado · atraso · recibo · isolamento")
} finally { await navegador.close() }
```

Na raiz do projeto, garanta a pasta de trabalho com `mkdir -p .perfil .entrega` e `chmod 700 .entrega`. Crie outro `TESTE="resma-teste-$RANDOM-$RANDOM"` e exporte `DONO` como no capítulo 15. Use `docker compose -p "$TESTE" -f compose.test.yaml run --rm -T browser`. Confira o nome e desmonte só essa prova com `docker compose -p "$TESTE" -f compose.test.yaml down -v`.

**Em `m`, substitua**

```bash
  integrar)
```

**Por**

```bash
  navegador)
    TESTE="resma-teste-$RANDOM-$RANDOM"
    prova() { dc -p "$TESTE" -f compose.test.yaml "$@"; }
    echo "Banco descartável $TESTE"
    trap 'prova down -v' EXIT
    prova run --rm -T browser ;;
  integrar)
```

Aprovar a revisão 2 incrementa a versão interna da ficha para 3, invalidando edições pendentes. Clara conferiu a 2. Guarde o número lido antes do clique e procure o mesmo número no pedido reaberto, no comprovante e no primeiro evento do histórico. A versão interna continua no campo oculto para o controle de concorrência. A aba antiga envia `If-Match` quando pede ajuda. Experimente pedir uma sugestão nela depois de aprovar na primeira. Espere o aviso de reabertura, sem criar um evento acima da aprovação.

Num conflito, confira a posição de cada item no rascunho, além de produto e quantidade. Duas linhas iguais podem ter origens diferentes. Teste também um título sem espaços retornado pela IA. Ele precisa caber nos 320 pixels.

Abra uma terceira aba no mesmo perfil para simular uma troca de conta depois de abrir a revisão. Quando `/sessao` indica que a pessoa mudou, o diálogo deve explicar que essa tentativa parou antes do envio, sem sugerir nova confirmação. Quando falha a comunicação antes de confirmar a sessão, o pedido de aprovação nem sai. Uma resposta perdida depois de `/aprovacoes` é diferente. A tentativa pode ter chegado ao banco. O teste força as duas falhas, nessa ordem. O aviso em `retorno` fica separado da proposta em `proposta`. Em toda tentativa que permitir repetir, confira a permanência do cliente, da embalagem, do total e da data. Se a conta mudou, esconda o retrato e não permita repetir.

A aba `intervalo` guarda uma resposta válida de `/sessao` até a outra aba entrar como Bia. O envio seguinte chega com a conta nova e o contexto antigo. O servidor responde 409. Uma recusa também pode vir de um conflito comercial. Por isso, diante de uma recusa definitiva, retiramos a proposta e orientamos a conferir a conta e o histórico. Seria errado afirmar que a tentativa parou antes do envio. Essa frase fica reservada à aba `antiga`, em que a troca aconteceu antes da consulta à sessão.

Ao enviar a edição, desligue apenas o aviso de saída. Mantenha `editado` até a navegação substituir a página. Se zerar o marcador no envio, uma sugestão atrasada pode reaparecer enquanto o servidor salva. No teste, `preventDefault` segura a navegação de um único envio. Soltamos a resposta antiga e verificamos o painel vazio. A gravação seguinte percorre a rota real.

O teste começa com duas abas no mesmo perfil. Na primeira disputa o número parecia livre. Na segunda as duas abas conhecem a mesma revisão. Force a linha vazia nos dois casos. A tentativa fica separada e o botão de salvar desaparece. Durante a aprovação, o servidor confirma a gravação e o teste descarta a resposta de propósito. Repare no par de dados enviado outra vez. Ao trocar Clara por Bia em uma aba, a outra precisa pedir a reabertura sem trazer eventos da nova sessão.

Rode `./m navegador`. Procure o resumo `Mesa 320` e o código de saída zero. Em uma cópia, substitua temporariamente `else mostrar(area, destino === "politica" ? d : d.resultado)` por `else area.textContent = JSON.stringify(d)`. A pergunta continua no texto. A comparação com “Quantidade · 10” deve falhar. Restaure e rode de novo. Agora retire somente o `if (editado) return` que aparece **depois** do cálculo de `atual`. A verificação do painel vazio deve falhar mesmo que a quantidade continue 1. Restaure e confirme a passagem.

**Faça a passagem humana.** Use Tab desde a entrada. Como a porta está em `127.0.0.1`, use a emulação de celular nas ferramentas do navegador no próprio computador, com 320 pixels de largura. Abra **Orçamentos** e confira se pode voltar à mensagem. Amplie o texto, experimente uma mensagem comprida e compare os dois temas. Com um leitor de tela, confira o anúncio da análise e o retorno do foco ao fechar a revisão com Escape. O seletor por papel no teste não demonstra como alguém ouve a página.

**Sem ajuda.** Um pedido de manutenção traz “trocar o filtro de três aparelhos na recepção, sem tocar nos cinco do depósito”. O modelo devolve “oito filtros”. Que informação apresentar e que ação impedir?

**Uma resposta defensável.** Mantenha o local e o trecho junto da quantidade proposta. Uma soma correta pode cobrar um serviço recusado. Permita corrigir a quantidade. Exija que alguém confira o escopo antes da aprovação. A próxima falha atinge até quem revisa com cuidado. Quanto tempo o atendimento deve esperar pelo modelo?

[Sumário](Sum%C3%A1rio.md) · [O atendimento não pode esperar para sempre](31%20-%20O%20atendimento%20n%C3%A3o%20pode%20esperar%20para%20sempre.md)
