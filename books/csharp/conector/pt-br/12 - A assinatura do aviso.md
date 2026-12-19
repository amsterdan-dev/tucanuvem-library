# 12. A assinatura do aviso

A padaria quer saber quando o relatório ficar pronto, mesmo se ninguém estiver olhando a tela. Ela oferece um endereço para receber um aviso. Se chegar uma mensagem dizendo que o caixa 8 está pronto, como descobrir se o remetente havia escrito 7?

## Quem inicia a conversa agora

Até aqui a loja iniciava as consultas. Um *webhook* é uma chamada HTTP iniciada em resposta a um acontecimento do outro lado. Agora o Conector chama e a loja recebe. No laboratório, ambas as pontas são nossas e se comunicam pelo endereço de retorno do contêiner. O destino é fixo. Nenhuma requisição decide livremente a máquina que o servidor vai visitar.

O receptor precisa limitar o corpo, reconhecer o emissor, verificar se os bytes vieram intactos, rejeitar um aviso antigo e só então considerar o efeito de negócio. Escolhemos um perfil didático inspirado no formato simétrico de [Standard Webhooks](https://github.com/standard-webhooks/standard-webhooks/blob/main/spec/standard-webhooks.md). Ele aceita uma assinatura e um comprimento conhecido. Não cobre todos os formatos e a rotação simultânea de chaves da especificação.

## Escreva exatamente os bytes que serão autenticados

| Parte | De onde vem | Por que entra no cálculo |
| --- | --- | --- |
| Identificador do evento | `webhook-id` | Distinguir o fato comunicado |
| Hora em segundos | `webhook-timestamp` | Limitar a idade da tentativa |
| Corpo original | Bytes da requisição | Detectar uma troca de conteúdo |

Os dois primeiros campos são separados por pontos e há outro ponto antes do corpo. Usamos uma chave de 32 bytes aleatórios gerada no processo de teste e a implementação [HMACSHA256 do .NET](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.hmacsha256.hashdata?view=net-10.0). O resultado é um código de autenticação calculado com segredo compartilhado. Ambas as pontas conseguem produzi-lo. O corpo continua legível para quem consegue observar o tráfego. Em uma integração externa proteja o transporte com HTTPS, isole segredos por destino e prepare rotação e revogação. Não inclua valores de chaves em exemplos ou logs.

Abra `aulas/12.cs`. Antes de olhar o teste, escreva uma requisição correta e, somente depois de calcular o selo, troque o último dígito do caixa. Conserve o mesmo tamanho para eliminar uma pista fácil demais.

```csharp
using System.Security.Cryptography;

static partial class Conector
{
    static readonly byte[] Segredo = RandomNumberGenerator.GetBytes(32);

    static byte[] Assinar(string id, long instante, byte[] corpo)
    {
        byte[] prefixo = Encoding.ASCII.GetBytes($"{id}.{instante}.");
        byte[] entrada = [.. prefixo, .. corpo];
        return HMACSHA256.HashData(Segredo, entrada);
    }

    static HttpRequestMessage Mensagem(string id, long instante, byte[] corpo, byte[]? trocar = null)
    {
        var req = new HttpRequestMessage(HttpMethod.Post, "/avisos");
        req.Headers.Add("webhook-id", id);
        req.Headers.Add("webhook-timestamp", instante.ToString(CultureInfo.InvariantCulture));
        req.Headers.Add("webhook-signature", "v1," + Convert.ToBase64String(Assinar(id, instante, corpo)));
        req.Content = new ByteArrayContent(trocar ?? corpo);
        req.Content.Headers.ContentType = new("application/json");
        return req;
    }

    static void Receber(WebApplication app, Func<string, byte[], HttpContext, Task> aplicar,
                        bool ignorar = false)
    {
        app.MapPost("/avisos", async (HttpContext ctx) =>
        {
            var h = ctx.Request.Headers;
            string id = h["webhook-id"].ToString(), selo = h["webhook-signature"].ToString();
            long agora = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            byte[] recebido = new byte[32];
            if (ctx.Request.ContentLength is null or <= 0 or > 4096 ||
                id.Length is < 1 or > 64 || !id.All(char.IsAsciiLetterOrDigit) ||
                !long.TryParse(h["webhook-timestamp"], NumberStyles.None,
                    CultureInfo.InvariantCulture, out var hora) || hora < agora - 300 || hora > agora + 300 ||
                !selo.StartsWith("v1,", StringComparison.Ordinal) ||
                !Convert.TryFromBase64String(selo[3..], recebido, out int n) || n != recebido.Length)
            {
                ctx.Response.StatusCode = 400;
                return;
            }
            using var dados = new MemoryStream();
            await ctx.Request.Body.CopyToAsync(dados, ctx.RequestAborted);
            byte[] bytes = dados.ToArray();
            if (!ignorar && !CryptographicOperations.FixedTimeEquals(recebido, Assinar(id, hora, bytes)))
            {
                ctx.Response.StatusCode = 401;
                return;
            }
            await aplicar(id, bytes, ctx);
        });
    }

    public static async Task Aula12(bool erro, string[] args)
    {
        await using var app = Servidor();
        int efeitos = 0;
        Receber(app, (_, _, ctx) =>
        {
            Interlocked.Increment(ref efeitos);
            ctx.Response.StatusCode = 204;
            return Task.CompletedTask;
        }, erro);
        using var http = await Cliente(app);
        long hora = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        byte[] corpo = "{\"caixa\":7}"u8.ToArray();
        using var ok = await http.SendAsync(Mensagem("A", hora, corpo));
        using var antigo = await http.SendAsync(Mensagem("B", hora - 600, corpo));
        using var falso = await http.SendAsync(Mensagem("C", hora, corpo, "{\"caixa\":8}"u8.ToArray()));
        Console.WriteLine($"legítimo={(int)ok.StatusCode} antigo={(int)antigo.StatusCode} trocado={(int)falso.StatusCode}");
        if ((int)ok.StatusCode != 204 || (int)antigo.StatusCode != 400) throw new Exception("relógio");
        Exigir((int)falso.StatusCode == 401 && efeitos == 1, "corpo não conferido");
    }
}
```

## Evite reconstruir a mensagem antes de verificar

Dois documentos JSON podem representar exatamente o mesmo objeto com espaços ou ordem de propriedades diferentes. Desserializar e montar outro documento antes da conferência pode alterar os bytes. A [orientação do GitHub para entregas autenticadas](https://docs.github.com/en/webhooks/using-webhooks/validating-webhook-deliveries) também destaca o cuidado com o conteúdo original e a comparação em tempo constante. Aqui limitamos o tamanho declarado, exigimos o formato esperado e comparamos os códigos de mesmo comprimento com `FixedTimeEquals`.

```bash
docker compose run --rm -T dev bash montar 12 aula
docker compose run --rm -T dev bash montar 12 erro

./m aula 12
./m erro 12
docker compose run --rm -T dev bash validar 12
```

O primeiro pedido deve retornar 204. O segundo foi assinado com uma hora dez minutos atrás, fora da janela escolhida de cinco minutos. Ele precisa retornar 400 mesmo com o selo correto. O terceiro é recente, mas teve o corpo alterado. O defeito esquece de comparar o selo e permite o segundo efeito. O caminho corrigido acusa 401 e deixa o total em um.

A autenticação do envelope não valida o negócio inteiro. Antes de ligar o exemplo a ações reais, valide a espécie do evento, a relação entre emissor e recurso, o esquema e o estado atual da operação. No teste o efeito é apenas um contador.

**Exercício.** Um aviso autêntico é entregue de novo trinta segundos depois. A hora e o selo ainda passam. Você pode concluir que houve mais uma venda?

**Comentário.** São duas entregas válidas do mesmo fato. Precisamos conservar memória do que a loja já aplicou. Vamos provocar uma repetição na qual o próprio remetente terá bons motivos para insistir.

---

[O trabalhador que não voltou](11%20-%20O%20trabalhador%20que%20n%C3%A3o%20voltou.md) · [Sumário](Sum%C3%A1rio.md) · [A resposta que se perdeu](13%20-%20A%20resposta%20que%20se%20perdeu.md)
