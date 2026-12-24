# 4. Uma saída para duas implementações

A manutenção pediu uma hora para experimentar a nova consulta. Quem atende o cliente não pode instalar outra tela a cada tentativa. Precisamos mudar quem responde à pergunta sem mudar o endereço em que a pergunta chega.

Escreva numa folha a forma mais curta de pedir a decisão. Entra um número inteiro. Volta uma resposta com código e texto. Não precisamos entregar à tela a conexão, o nome da coluna ou uma lista com todas as peças. Essa escolha limita o que os dois lados podem passar a exigir um do outro.

## Abra uma passagem estreita

Um `delegate` em C# descreve a assinatura de uma função que podemos receber como argumento. Em `aulas/04.cs`, faça a rota aceitar uma `Consulta`. O tipo `Task` permite aguardar a leitura do banco. O primeiro fornecedor dessa função será o próprio caminho anterior. Só depois de reproduzir a amostra vamos introduzir o substituto.

Pense na ficha 99. Se o método retornasse apenas um booleano, como distinguir a ausência da negativa? Experimente reduzir as duas respostas a `Nao` e faça a caracterização decidir.

```csharp
using Microsoft.AspNetCore.Http.HttpResults;

static partial class Legado
{
    delegate Task<Resposta> Consulta(int id);

    static void Balcao(WebApplication app, Consulta consultar)
    {
        app.MapGet("/fichas/{id:int}", async Task<Results<ContentHttpResult, NotFound>>
            (int id, HttpResponse resposta) =>
        {
            resposta.Headers.CacheControl = "no-store";
            var r = await consultar(id);
            return r.Codigo == 404 ? TypedResults.NotFound() :
                TypedResults.Text(r.Corpo, statusCode: r.Codigo);
        });
    }

    static Resposta Interpretar(string? selo) =>
        selo is null ? Ausente : selo.TrimEnd(' ') == "P" ? Sim : Nao;

    static async Task<Resposta> Anterior(int id)
    {
        await using var db = await Abrir();
        return Interpretar(await Valor(db,"select selo from ficha where id=$1",id) as string);
    }

    public static async Task Aula04(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Preparar(db);
        await using var app = Servidor();
        Balcao(app, async id =>
        {
            var resposta = await Anterior(id);
            return erro && resposta == Ausente ? Nao : resposta;
        });
        using var tela = await Cliente(app);
        foreach (var id in new[] { 42, 99 })
        {
            using var resposta = await tela.GetAsync($"/fichas/{id}");
            Exigir(resposta.Headers.CacheControl?.NoStore is true,
                "impedir o armazenamento da decisão de retirada");
        }
        int n = await Diferencas(tela,[Nao,Sim,Nao,Nao,Sim,Ausente], erro ? (99, Nao) : null);
        Console.WriteLine($"divergências={n}");
        Exigir(n == 0, "diferenciar ausência e proibição");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 04 aula
docker compose run --rm -T dev bash montar 04 erro

./m aula 04
./m erro 04
docker compose run --rm -T dev bash validar 04
```

Espere zero divergências com `Anterior`. Na falha, apenas a 99 troca um 404 sem corpo por um 200 que diz `NAO`. Isso é suficiente para a tela mandar o atendente esperar por uma peça que nem entrou na loja. Observe também que o programa de turno continua com a conexão direta. Ter uma entrada intercambiável no balcão não mudou o mapa de escrita.

## A decisão que ficou guardada no caminho

Imagine a ficha 42 autorizada às 8h. A peça sai às 8h01. Uma tela que reutiliza o `SIM` das 8h permite outra entrega? Na aula 12 vamos exigir que o banco decida a retirada uma única vez. Até lá podemos pelo menos evitar que um cache HTTP reutilize uma resposta antiga por conta própria. O mesmo risco existe para o 404 de uma ficha que ainda pode ser aberta no turno.

A Minimal API declara [dois tipos de resultado](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/responses?view=aspnetcore-10.0). `TypedResults.Text` mantém o corpo em texto simples e `TypedResults.NotFound` preserva a ausência. O compilador recusa uma terceira forma incompatível. Ele não detecta uma troca de `SIM` por `NAO` e tampouco garante que a política de cache chegaria ao cliente. Por isso medimos código, corpo e cabeçalho na resposta que saiu de Kestrel.

Na cópia, mova a linha do cabeçalho para depois de `var r = await consultar(id);` e acrescente `if (r.Codigo == 200)` antes da atribuição. Rode `./m aula 04`. A variante `erro` também troca o 404 e confundiria as causas. A ficha 42 continua certa. A 99 perde a proteção. Reponha a linha antes da decisão. [`no-store`](https://www.rfc-editor.org/rfc/rfc9111.html#section-5.2.2.5) orienta caches compatíveis a não guardar a resposta. Não apaga uma cópia antiga nem invalida uma tela que já está aberta. O método de retirada ainda precisa conferir o estado ao gravar.

## Por que começar dentro do processo

A técnica de [substituição por uma abstração](https://martinfowler.com/bliki/BranchByAbstraction.html) permite instalar a passagem, mover o consumidor e comparar fornecedores em momentos separados. Aqui a unidade de substituição é uma função. Criar outro serviço agora acrescentaria entrega, rede e uma nova classe de falhas à investigação do espaço em branco.

A [substituição gradual de um sistema](https://martinfowler.com/bliki/StranglerFigApplication.html) pode acontecer também em uma fachada diante de dois serviços. O que importa para nosso exercício é conseguir deslocar uma parte identificável do atendimento e medir seu resultado. Não implementamos um gateway. Os dois servidores de teste usam a mesma rota em execuções isoladas.

**Faça o desenho para uma agenda.** Um horário inexistente e um horário ocupado impedem a reserva. A primeira situação pede corrigir o identificador. A segunda pede escolher outra hora. Se os consumidores precisam tomar decisões diferentes, preserve essa distinção na passagem. O menor contrato útil é determinado pelo que a próxima pessoa terá de decidir.

---

[O espaço que faz parte da resposta](03%20-%20O%20espa%C3%A7o%20que%20faz%20parte%20da%20resposta.md) · [Sumário](Sum%C3%A1rio.md) · [O que se perde na tradução](05%20-%20O%20que%20se%20perde%20na%20tradu%C3%A7%C3%A3o.md)
