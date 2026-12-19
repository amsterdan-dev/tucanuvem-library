# 4. Uma saída para duas implementações

A manutenção pediu uma hora para experimentar a nova consulta. Quem atende o cliente não pode instalar outra tela a cada tentativa. Precisamos mudar quem responde à pergunta sem mudar o endereço em que a pergunta chega.

Escreva numa folha a forma mais curta de pedir a decisão. Entra um número inteiro. Volta uma resposta com código e texto. Não precisamos entregar à tela a conexão, o nome da coluna ou uma lista com todas as peças. Essa escolha limita o que os dois lados podem passar a exigir um do outro.

## Abra uma passagem estreita

Um `delegate` em C# descreve a assinatura de uma função que podemos receber como argumento. Em `aulas/04.cs`, faça a rota aceitar uma `Consulta`. O tipo `Task` permite aguardar a leitura do banco. O primeiro fornecedor dessa função será o próprio caminho anterior. Só depois de reproduzir a amostra vamos introduzir o substituto.

Pense na ficha 99. Se o método retornasse apenas um booleano, como distinguir a ausência da negativa? Experimente reduzir as duas respostas a `Nao` e faça a caracterização decidir.

```csharp
static partial class Legado
{
    delegate Task<Resposta> Consulta(int id);

    static void Balcao(WebApplication app, Consulta consultar)
    {
        app.MapGet("/fichas/{id:int}", async (int id) =>
        {
            var r = await consultar(id);
            return r.Codigo == 404 ? Results.NotFound() :
                Results.Text(r.Corpo,statusCode:r.Codigo);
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
        int n = await Diferencas(tela,[Nao,Sim,Nao,Nao,Sim,Ausente]);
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

## Por que começar dentro do processo

A técnica de [substituição por uma abstração](https://martinfowler.com/bliki/BranchByAbstraction.html) permite instalar a passagem, mover o consumidor e comparar fornecedores em momentos separados. Aqui a unidade de substituição é uma função. Criar outro serviço agora acrescentaria entrega, rede e uma nova classe de falhas à investigação do espaço em branco.

A [substituição gradual de um sistema](https://martinfowler.com/bliki/StranglerFigApplication.html) pode acontecer também em uma fachada diante de dois serviços. O que importa para nosso exercício é conseguir deslocar uma parte identificável do atendimento e medir seu resultado. Não implementamos um gateway. Os dois servidores de teste usam a mesma rota em execuções isoladas.

**Faça o desenho para uma agenda.** Um horário inexistente e um horário ocupado impedem a reserva. A primeira situação pede corrigir o identificador. A segunda pede escolher outra hora. Se os consumidores precisam tomar decisões diferentes, preserve essa distinção na passagem. O menor contrato útil é determinado pelo que a próxima pessoa terá de decidir.

---

[O espaço que faz parte da resposta](03%20-%20O%20espa%C3%A7o%20que%20faz%20parte%20da%20resposta.md) · [Sumário](Sum%C3%A1rio.md) · [O que se perde na tradução](05%20-%20O%20que%20se%20perde%20na%20tradu%C3%A7%C3%A3o.md)
