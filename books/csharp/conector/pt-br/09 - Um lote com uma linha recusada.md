# 9. Um lote com duas recusas

A rede enviou quatro pedidos juntos. A equipe de suporte vê um grande “200” no painel. O segundo caixa recebeu seu arquivo? A resposta depende do que o programa prometeu fazer com o conjunto.

## Um envelope, quatro decisões

Uma transferência entre contas precisa de efeitos coordenados. Já a exportação de um caixa pode seguir mesmo que o número de outro esteja errado. Escolhemos um lote de itens independentes. O estado HTTP da requisição descreve o tratamento do envelope. Dentro da resposta, cada posição recebe sua própria decisão. O cliente só pode encerrar a conferência depois de conferir as duas coisas.

Antes de ler `aulas/09.cs`, faça os quatro pedidos passarem pela tabela do capítulo anterior. As posições da resposta começam em zero.

| Posição | Chave | Caixa | Decisão prevista |
| ---: | --- | ---: | --- |
| 0 | A | 7 | Trabalho aceito |
| 1 | B | 0 | Dado fora do intervalo |
| 2 | A | 8 | Chave já usada com outro caixa |
| 3 | C | 9 | Trabalho aceito |

O exercício testa a admissão de caixas de 1 a 99. Só temos dados para construir o relatório 7. O aceite do pedido 9 registra a intenção. Preveja como a loja pode distinguir esse caso de uma operação ainda em andamento. Na aula seguinte vamos processar o caso 7 até o arquivo e encerrar a consulta do 9 indicando que faltam os dados.

## Preserve o lugar inclusive de quem saiu

```csharp
static partial class Conector
{
    record Linha(string Chave, int Caixa);
    record Destino(int Posicao, int Status, int? Operacao);

    static void Lotes(WebApplication app, bool esconder)
    {
        app.MapPost("/lotes", async (Linha[] linhas) =>
        {
            if (linhas.Length is < 1 or > 20) return Results.BadRequest();
            var recibos = new List<Destino>();
            for (int i = 0; i < linhas.Length; i++)
            {
                var l = linhas[i];
                if (l is null || l.Caixa is < 1 or > 99 || string.IsNullOrEmpty(l.Chave)
                    || l.Chave.Length > 80 || l.Chave.Any(c => !char.IsAsciiLetterOrDigit(c)))
                {
                    if (!esconder) recibos.Add(new(i, 422, null));
                    continue;
                }
                int? id = await Guardar("padaria", l.Chave, l.Caixa);
                recibos.Add(new(i, id is null ? 409 : 202, id));
            }
            return Results.Ok(recibos);
        });
    }

    public static async Task Aula09(bool erro, string[] args)
    {
        await Preparar();
        await using var app = Servidor();
        Lotes(app, erro);
        using var http = await Cliente(app);
        Linha[] lote = [new("A", 7), new("B", 0), new("A", 8), new("C", 9)];
        async Task<Destino[]> Enviar()
        {
            using var r = await http.PostAsJsonAsync("/lotes", lote);
            if (r.StatusCode != HttpStatusCode.OK) throw new Exception("envelope");
            return (await r.Content.ReadFromJsonAsync<Destino[]>())!;
        }
        var recibos = await Enviar();
        Console.WriteLine(string.Join(" ", recibos.Select(r => $"{r.Posicao}={r.Status}")));
        Exigir(recibos.Select(r => r.Status).SequenceEqual([202, 422, 409, 202]) &&
               recibos.Select(r => r.Posicao).SequenceEqual([0, 1, 2, 3]), "recusa escondida");
        if (recibos[0].Operacao is not int primeira || recibos[3].Operacao is not int ultima ||
            primeira == ultima || recibos[1].Operacao != null || recibos[2].Operacao != null)
            throw new Exception("identidade da operação");
        async Task ConferirBanco()
        {
            await using var db = await Abrir();
            await using var cmd = new NpgsqlCommand(
                "SELECT id, parceiro, chave, caixa FROM pedidos ORDER BY chave", db);
            await using var leitor = await cmd.ExecuteReaderAsync();
            foreach (var (id, chave, caixa) in new[] { (primeira, "A", 7), (ultima, "C", 9) })
                if (!await leitor.ReadAsync() || leitor.GetInt32(0) != id ||
                    leitor.GetString(1) != "padaria" || leitor.GetString(2) != chave ||
                    leitor.GetInt32(3) != caixa) throw new Exception("pedido trocado");
            if (await leitor.ReadAsync()) throw new Exception("pedido extra");
        }
        await ConferirBanco();
        var repetidos = await Enviar();
        if (!recibos.SequenceEqual(repetidos)) throw new Exception("efeito repetido");
        await ConferirBanco();
    }
}
```

`Destino` carrega a posição original, um código numérico da decisão e, se houver, o identificador da operação. Os números 422, 409 e 202 aqui são dados do nosso contrato. Só há uma resposta HTTP para o lote. Escolhemos repetir nesse corpo o vocabulário de [estados HTTP](https://www.rfc-editor.org/rfc/rfc9110.html#name-status-codes) para facilitar a leitura. Um documento quebrado ou uma quantidade fora do limite impede avaliar o conjunto e recebe outra resposta.

```bash
docker compose run --rm -T dev bash montar 09 aula
docker compose run --rm -T dev bash montar 09 erro

./m aula 09
./m erro 09
docker compose run --rm -T dev bash validar 09
```

O defeito produz `0=202 2=409 3=202`. O resultado pode parecer útil. Ele até identifica o conflito na posição 2. Falta dizer à loja que o caixa da posição 1 é inválido. Se o cliente associar pela ordem do vetor em vez do campo de posição, atribuirá as decisões seguintes aos pedidos errados.

Cubra com a mão todos os identificadores das operações. Dois papéis sem esses números ainda pareceriam iguais. Como a padaria acompanharia os pedidos? Para A e C, exigimos dois números distintos e procuramos os dois registros no banco antes de repetir a chamada. As recusas precisam vir sem número. Na segunda consulta ao banco, até uma terceira linha com o mesmo caixa denunciaria trabalho novo.

A segunda chamada usa as mesmas chaves e confronta os objetos completos, inclusive os identificadores. Os registros em C# oferecem igualdade por valor para esses campos. Guardamos o resultado do segundo `await` em uma variável antes da comparação. Isso também evita manter uma janela temporária sobre o primeiro vetor atravessando a espera.

## Recupere uma interrupção

`Guardar` confirma cada pedido independentemente. Se o serviço cair depois do primeiro registro, o cliente pode não receber recibo algum. A repetição do lote precisa conservar as chaves. Se receber a resposta completa, pode corrigir o caixa zero e reavaliar o conflito com A antes de criar outra intenção. Reenviar automaticamente os conflitos com chaves novas contornaria uma proteção de negócio.

**Decisão de desenho.** Um parceiro envia cinquenta mil itens em um único corpo. Nosso limite de vinte protege a memória desde o primeiro byte?

**Comentário.** O vetor já foi lido para chegar ao teste de comprimento. Defina um teto de bytes na entrada e no servidor, além da quantidade lógica, e planeje outro fluxo para grandes remessas. Um limite aplicado tarde protege o banco e ainda pode deixar o leitor exposto.

---

[Quem pode repetir o pedido](08%20-%20Quem%20pode%20repetir%20o%20pedido.md) · [Sumário](Sum%C3%A1rio.md) · [Um pedido que leva minutos](10%20-%20Um%20pedido%20que%20leva%20minutos.md)
