# 3. A primeira porta para fora

Outra agência quer contratar a mesma pousada. O recepcionista toparia instalar no computador dela uma cópia do cadastro de todos os hóspedes? Basta oferecer uma forma de pedir uma reserva, consultar o que aconteceu e solicitar a liberação.

Aqui aparece um motivo concreto para extrair a hospedagem. A pousada precisa atender consumidores diferentes e alterar suas próprias regras sem coordenar um lançamento de todos os programas. Se a única agência fosse a nossa e as equipes sempre entregassem juntas, uma interface no processo custaria menos.

## Traduza a conversa para HTTP

Dê um endereço ao compromisso. `PUT /quartos/V7` pede o estado reservado para aquela viagem. `GET` consulta o estado. `DELETE` pede liberação. Na bancada a pousada guarda uma linha com o estado livre para poder reconhecer uma repetição. O endereço representa a reserva vinculada à viagem. A escolha de um quarto físico fica com a pousada.

| Situação | Resposta da escrita | Leitura esperada |
| --- | --- | --- |
| Primeira confirmação | 201 | reservado |
| Repetição da mesma confirmação | 200 | reservado |
| Pedido de teste chamado lotado | 409 | ausente |

No contrato simplificado `lotado` é a entrada que provoca recusa. Em uma reserva real a disponibilidade precisaria ser decidida sob controle de concorrência para o quarto e as datas solicitadas.

## Passe por uma porta de verdade

Em `aulas/03.cs`, `Servidor` cria um servidor ASP.NET Core em uma porta livre da interface local. `Cliente` espera o servidor iniciar e descobre a porta escolhida. O teste atravessa o Kestrel com HTTP. Ainda estamos dentro de um mesmo processo. Assim isolamos primeiro os efeitos do protocolo. No fim do livro outro processo fará a chamada.

```csharp
static partial class Viagem
{
    static WebApplication Hotel(bool erro = false, Action<HttpContext>? depois = null)
    {
        var app = Servidor();
        app.MapPut("/quartos/{id}", async (HttpContext ctx, string id) =>
        {
            if (id == "lotado" && !erro) return Results.Conflict();
            bool novo = await Iniciar("hotel", id, "reservado");
            depois?.Invoke(ctx);
            if (novo) return Results.Created("/quartos/" + id, new { id });
            return await Estado("hotel", id) == "reservado" ? Results.Ok(new { id }) : Results.Conflict();
        });
        app.MapGet("/quartos/{id}", async (string id) => Results.Text(await Estado("hotel", id)));
        app.MapDelete("/quartos/{id}", async (string id) =>
        {
            await using var db = await Abrir("hotel");
            await Alterar(db, "UPDATE mov SET estado='livre' WHERE id=$1 AND estado='reservado'", id);
            return await Estado("hotel", id) == "livre" ? Results.NoContent() : Results.NotFound();
        });
        return app;
    }

    public static async Task Aula03(bool erro, string[] args)
    {
        await Preparar();
        await using var app = Hotel(erro);
        using var http = await Cliente(app);
        using var a = await http.PutAsync("/quartos/V7", null);
        using var b = await http.PutAsync("/quartos/lotado", null);
        var estado = await http.GetStringAsync("/quartos/lotado");
        Console.WriteLine($"{(int)a.StatusCode} {(int)b.StatusCode} {estado}");
        if (erro && ((int)a.StatusCode != 201 || (int)b.StatusCode != 201 || estado != "reservado" ||
                     await http.GetStringAsync("/quartos/V7") != "reservado"))
            throw new Exception("controle da lotação");
        Exigir((int)a.StatusCode == 201 && (int)b.StatusCode == 409 && estado == "ausente"
               && await http.GetStringAsync("/quartos/V7") == "reservado", "reserva inventada");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 03 aula
docker compose run --rm -T dev bash montar 03 erro

./m aula 03
./m erro 03
docker compose run --rm -T dev bash validar 03
```

A saída `201 409 ausente` protege o pedido bom e o recusado. Na contraprova a pousada afirma que havia espaço e cria uma reserva indevida. Imagine outra implementação que devolvesse 409 depois de gravar por engano. Qual parte do teste a detectaria? A consulta do estado por uma requisição independente. A reserva repetida com resposta 200 será verificada na aula 04, depois de perder a resposta da primeira chamada.

A função `depois` está vazia por enquanto. Observe a posição exata onde ela será chamada. O banco já decidiu a inclusão. O cliente ainda não recebeu os dados. Essa pequena distância temporal custará uma segunda chamada no próximo capítulo.

## O preço da nova porta

Uma chamada interna costuma entregar uma resposta ou lançar uma exceção no mesmo fluxo. Uma conexão pode acabar antes de o cliente receber a conclusão. O serviço passa a precisar de tempo limite, observação das chamadas e um contrato de repetição. Também serão necessários autenticação entre sistemas, proteção do transporte e autorização por reserva. A bancada usa apenas dados sintéticos e conexões locais.

Em uma locadora, o cliente muda o horário de devolução e repete a solicitação anterior. O identificador da reserva é suficiente? Guarde também a versão ou identidade da alteração. De outro modo, uma tentativa antiga pode desfazer um acordo mais recente.

---

[Três donos dentro do mesmo programa](02%20-%20Tr%C3%AAs%20donos%20dentro%20do%20mesmo%20programa.md) · [Sumário](Sum%C3%A1rio.md) · [O comprovante que se perdeu no caminho](04%20-%20O%20comprovante%20que%20se%20perdeu%20no%20caminho.md)
