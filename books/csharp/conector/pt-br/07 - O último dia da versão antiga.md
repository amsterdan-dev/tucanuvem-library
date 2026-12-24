# 7. O último dia da versão antiga

Chegou uma carta com duas datas. Em janeiro a equipe passará a recomendar que nenhuma loja comece uma integração nova pelo endereço antigo. Em julho pretende desligar esse endereço. A caixa de uma loja instalada em dezembro deve parar de funcionar em janeiro?

## Escreva o calendário antes do código

A primeira data marca a descontinuação recomendada, também chamada depreciação. A segunda comunica quando se espera retirar o recurso de serviço. O [RFC 9745](https://www.rfc-editor.org/rfc/rfc9745.html) define o campo `Deprecation` e a relação de link para informações de migração. O [RFC 8594](https://www.rfc-editor.org/rfc/rfc8594.html) especifica `Sunset`. Há uma pequena armadilha de formato.

| Campo | Forma usada na loja | Leitura |
| --- | --- | --- |
| Deprecation | `@1798761600` | Data estruturada, em segundos desde a época Unix |
| Sunset | `Thu, 01 Jul 2027 00:00:00 GMT` | Data HTTP em GMT |
| Link | `</migracao>; rel="deprecation"` | Endereço da orientação |

As datas são fictícias e não acionam desligamento automático. Um aviso não garante que o recurso seguirá disponível em qualquer circunstância até aquele instante. A equipe precisa sustentar a janela combinada, monitorar o uso e coordenar a mudança. O atendimento da loja é a prova de que a janela continua valendo hoje.

## Posicione o aviso

Coloque em `aulas/07.cs` uma etapa da requisição antes das rotas. Ela examina o primeiro segmento do caminho e acrescenta os cabeçalhos antes que a resposta comece. `StartsWithSegments` evita confundir `/v1` com `/v10`. No exercício, a intenção é avisar todas as rotas antigas registradas nessa aplicação. Se apenas uma operação estiver sendo retirada, estreite a condição.

```csharp
static partial class Conector
{
    static void Anunciar(WebApplication app, bool cortar = false)
    {
        var marco = new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);
        app.Use(async (contexto, seguir) =>
        {
            if (contexto.Request.Path.StartsWithSegments("/v1"))
            {
                var h = contexto.Response.Headers;
                h["Deprecation"] = $"@{marco.ToUnixTimeSeconds()}";
                h["Sunset"] = marco.AddMonths(6).ToString("R", CultureInfo.InvariantCulture);
                h["Link"] = "</migracao>; rel=\"deprecation\"";
                if (cortar) { contexto.Response.StatusCode = 410; return; }
            }
            await seguir();
        });
        app.MapGet("/migracao", () => "Na v1, totalCentavos é o inteiro 790. Na v2, valor.unidadesMenores é o texto decimal \"790\" e valor.moeda é BRL. Os dois indicam 790 centavos. Leia os dígitos com BigInt, sem passar por Number.");
    }

    public static async Task Aula07(bool erro, string[] args)
    {
        await using var app = Servidor();
        Anunciar(app, erro);
        VersaoUm(app);
        VersaoDois(app, 790);
        using var http = await Cliente(app);
        using var velho = await http.GetAsync("/v1/relatorios/7");
        using var novo = await http.GetAsync("/v2/relatorios/7");
        if (new[] { "Deprecation", "Sunset", "Link" }.Any(nome => novo.Headers.Contains(nome)) ||
            velho.Headers.GetValues("Deprecation").Single() != "@1798761600" ||
            velho.Headers.GetValues("Sunset").Single() != "Thu, 01 Jul 2027 00:00:00 GMT" ||
            velho.Headers.GetValues("Link").Single() != "</migracao>; rel=\"deprecation\"" ||
            !(await http.GetStringAsync("/migracao")).Contains("valor.unidadesMenores"))
            throw new Exception("aviso ausente, deslocado ou incorreto");
        Console.WriteLine($"antigo={(int)velho.StatusCode} sunset={velho.Headers.GetValues("Sunset").Single()}");
        Exigir(velho.StatusCode == HttpStatusCode.OK && velho.Headers.Contains("Deprecation"),
               "retirada precoce");
        await ConferirPares(app.Urls.Single());
    }
}
```

A mensagem de migração indica a relação entre o campo antigo e o novo. A chamada `await seguir()` permite que a operação real responda. No modo defeituoso o programa devolve 410 e encerra o caminho cedo. Até os três cabeçalhos podem estar presentes nessa resposta. Conferir apenas o aviso, portanto, deixaria passar a interrupção do serviço.

```bash
docker compose run --rm -T dev bash montar 07 aula
docker compose run --rm -T dev bash montar 07 erro

./m aula 07
./m erro 07
docker compose run --rm -T dev bash validar 07
```

Confira `antigo=200` e o resultado dos dois consumidores no modo correto. A rota nova não deve herdar `Sunset`. Uma data de encerramento no painel recém-lançado criaria a impressão de que ele também está sendo retirado.

## Como saber que alguém leu

Uma loja pode usar um SDK que devolve só o corpo. O responsável pela compra pode nunca abrir uma ferramenta de HTTP. Mantenha um guia com exemplo antes e depois, identifique o uso remanescente por parceiro e versão sem registrar informações de venda e combine um canal de comunicação. Acompanhe as chamadas antigas por um período que inclua o fechamento mensal.

**Caso para decidir.** A versão antiga ficou sete dias sem chamadas. Você autorizaria o desligamento de uma biblioteca que alguns parceiros usam só para fechar o mês?

**Comentário.** Sete dias podem excluir o único uso importante. Cubra o período de negócio, verifique migração com os responsáveis e preserve uma maneira de reativar o caminho se a troca falhar. Até aqui toda repetição consultava um dado. Na próxima etapa a repetição cria trabalho. Uma resposta perdida passa a ter custo para os dois lados.

---

[Cada parceiro no seu ritmo](06%20-%20Cada%20parceiro%20no%20seu%20ritmo.md) · [Sumário](Sum%C3%A1rio.md) · [Quem pode repetir o pedido](08%20-%20Quem%20pode%20repetir%20o%20pedido.md)
