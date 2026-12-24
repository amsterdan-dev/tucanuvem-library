# 2. O endereço e a chave da porta

Lia participa das duas oficinas. Pela manhã abre a página da Ipê e deixa a aba no computador. À tarde recebe um link da Maré. Por distração, alguém copiou o caminho da Maré depois do endereço da Ipê. Lia tem acesso a ambas. Qual oficina o programa deve abrir?

Recusar o endereço contraditório também protege quem tem permissão. Se o cabeçalho da página diz Ipê e a ação vale na Maré, até uma pessoa autorizada pode tomar a decisão errada.

## Reúna três pistas

O endereço `ipe.oficina.test` contém um nome de domínio. O trecho `/lojas/ipe/fichas/7` contém a oficina escolhida na rota. A identidade diz quem pediu a página. A lista de vínculos no servidor diz em quais empresas aquela pessoa trabalha. As [orientações de identidade para aplicações com vários clientes](https://learn.microsoft.com/en-us/azure/architecture/guide/multitenant/approaches/identity) ajudam a separar a entrada de uma pessoa no sistema da escolha de uma organização.

![Lia gerencia Ipê e pode consultar Maré. Rui gerencia Maré. Cada uma das duas oficinas tem sua ficha 7.](imagens/vinculos.png)

No exercício, gere duas credenciais aleatórias na inicialização do processo. O cliente de teste conhece a credencial da pessoa simulada. O servidor reconhece o portador e constrói a identidade. Esse emissor de teste existe apenas no processo local. Em produção a aplicação precisa de autenticação adequada, com validação de origem, público e validade das credenciais. O projeto Cofre se dedica a essa fronteira.

## Resolva a oficina para cada chamada

Abra `Base.cs`. `Servidor` escolhe uma porta livre na interface local. `Cliente` inicia o Kestrel e descobre a porta escolhida. Em `aulas/02.cs` use `Host` para enviar um nome de teste sem configurar DNS no computador. A conexão continua na mesma máquina. O que muda é a informação de destino que o cliente declara no HTTP.

```csharp
static partial class Condominio
{
    record Vinculo(string Pessoa, string Empresa, bool Gerente);
    static readonly Vinculo[] Equipe = [
        new("lia", "ipe", true), new("lia", "mare", false), new("rui", "mare", true)
    ];

    // Emissor local do teste. Os valores vivem só nesta execução.
    static readonly Dictionary<string, string> Sessoes = new()
    {
        ["lia"] = Guid.NewGuid().ToString("N"), ["rui"] = Guid.NewGuid().ToString("N")
    };

    static void Identificar(WebApplication app)
    {
        app.Use(async (ctx, seguir) =>
        {
            string? nome = Sessoes.FirstOrDefault(p =>
                ctx.Request.Headers.Authorization.ToString() == "Bearer " + p.Value).Key;
            if (nome is null) { ctx.Response.StatusCode = 401; return; }
            ctx.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, nome)], "teste"));
            await seguir();
        });
    }

    static Vinculo? Resolver(HttpContext ctx, string loja, bool ignorarHost = false)
    {
        if (!ignorarHost && !ctx.Request.Host.Host.Equals(loja + ".oficina.test",
                                                   StringComparison.OrdinalIgnoreCase)) return null;
        return Equipe.SingleOrDefault(v => v.Pessoa == ctx.User.Identity?.Name && v.Empresa == loja);
    }

    static Task<HttpResponseMessage> Chamar(HttpClient http, string pessoa, string host,
                                           string loja, HttpMethod? metodo = null)
    {
        var req = new HttpRequestMessage(metodo ?? HttpMethod.Get, $"/lojas/{loja}/fichas/7");
        req.Headers.Host = host + ".oficina.test";
        if (Sessoes.TryGetValue(pessoa, out var token)) req.Headers.Authorization = new("Bearer", token);
        return http.SendAsync(req);
    }

    public static async Task Aula02(bool erro, string[] args)
    {
        await using var app = Servidor();
        Identificar(app);
        app.MapGet("/lojas/{loja}/fichas/7", (HttpContext ctx, string loja) =>
            Resolver(ctx, loja, erro) is null ? Results.StatusCode(403) : Results.Ok(loja));
        using var http = await Cliente(app);
        using var ok = await Chamar(http, "lia", "ipe", "ipe");
        using var visitante = await Chamar(http, "x", "ipe", "ipe");
        using var estranho = await Chamar(http, "rui", "ipe", "ipe");
        using var duvida = await Chamar(http, "lia", "ipe", "mare");
        int[] codigos = [(int)ok.StatusCode, (int)visitante.StatusCode,
                         (int)estranho.StatusCode, (int)duvida.StatusCode];
        Console.WriteLine(string.Join(",", codigos));
        if (erro && !codigos.SequenceEqual([200, 401, 403, 200]))
            throw new Exception("controle do domínio");
        Exigir(codigos.SequenceEqual([200, 401, 403, 403]), "contexto incoerente");
    }
}
```

A primeira etapa da requisição procura uma credencial conhecida. Se não a encontrar, devolve 401. Quando encontra, coloca o nome reconhecido em `ctx.User`. `Resolver` confronta o domínio com a rota e só então procura a combinação de pessoa e empresa. Uma chamada reconhecida mas sem contexto válido recebe 403 pela política deste exercício.

```bash
docker compose run --rm -T dev bash montar 02 aula
docker compose run --rm -T dev bash montar 02 erro

./m aula 02
./m erro 02
docker compose run --rm -T dev bash validar 02
```

Leia a sequência de estados da esquerda para a direita. `200,401,403,403` representa Lia na Ipê, uma pessoa sem sessão, Rui tentando entrar na Ipê e Lia com o endereço contraditório. A versão defeituosa ainda recusa Rui. Só a quarta chamada muda, porque Lia pertence às duas empresas. Um teste com uma única empresa por pessoa deixaria a contradição escondida.

## Um endereço também é uma entrada

O cliente consegue fornecer o cabeçalho Host. Fazer os dois nomes concordarem não prova identidade. Em uma implantação real configure os [hosts admitidos pelo servidor](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/servers/kestrel/host-filtering?view=aspnetcore-10.0), mapeie domínios verificados para identificadores internos e confie apenas nos encaminhadores configurados. Nosso exemplo usa dois nomes conhecidos e uma tabela local de vínculos.

**Teste de decisão.** Uma franqueada troca de unidade e abre um favorito da unidade anterior. O domínio e a rota ainda combinam. O que precisa mudar para a página deixar de abrir?

**Conferência.** O servidor precisa deixar de reconhecer o vínculo antigo e as cópias dessa informação precisam respeitar a revogação. Na próxima etapa Lia continua vinculada às duas oficinas. Mesmo assim, uma ação será permitida só em uma delas.

---

[Duas fichas com o mesmo número](01%20-%20Duas%20fichas%20com%20o%20mesmo%20n%C3%BAmero.md) · [Sumário](Sum%C3%A1rio.md) · [A permissão que vale só em uma loja](03%20-%20A%20permiss%C3%A3o%20que%20vale%20s%C3%B3%20em%20uma%20loja.md)
