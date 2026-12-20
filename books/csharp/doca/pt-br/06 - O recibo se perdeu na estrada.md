# 6. O recibo se perdeu na estrada

O telefone de Lia perdeu o sinal depois do envio. O atendimento vê CX9 no quadro. Se o aplicativo repetir o pedido, o que permite reconhecer a primeira tentativa?

Repetir uma solicitação com o mesmo efeito durável é uma propriedade chamada idempotência. Nosso acordo usa a carga como identidade da operação no dia. Exigimos que hora e transportadora também coincidam. Repetir pode mudar a resposta HTTP. O que queremos preservar é um compromisso só.

A versão 2 tenta gravar antes de investigar uma disputa. Se recebeu 409, consulta os três campos. Um pedido idêntico recebe 200. A empresa diferente mantém o conflito. A leitura adicional é segura sob a hipótese atual de que ninguém altera a identidade nem remove a linha. Com exclusão física concorrente, essa hipótese cai. Um registro próprio com a chave da solicitação e seu resultado seria mais forte.

### Arquivo `aulas/06Reenvio.cs`

```csharp
public sealed class Reenvio() : Etapa(6, "201,200,409", "201,200,200")
{
    public static async Task<int> Reservar(Banco db, Pedido p)
    {
        var codigo = await new Programar(new AgendaSql(db)).Executar(p);
        if (codigo != 409) return codigo;
        var igual = await db.Ler("""
            select 1 from agenda where carga=$1 and hora=$2 and empresa=$3
            """, p.Carga, p.Hora, p.Empresa);
        return igual == "1" ? 200 : 409;
    }

    public override void Mapear(WebApplication app, Banco db)
    {
        app.MapPost("/v2/turnos", async (Pedido p) => Results.StatusCode(await Reservar(db,p)));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var p = new Pedido(9, "CX9", "Sol");
        var a = await mesa.Post("/v2/turnos", p);
        var b = await mesa.Post("/v2/turnos", p);
        var c = await mesa.Post("/v2/turnos", p with { Empresa = risco ? "Sol" : "Lua" });
        return $"{a},{b},{c}";
    }
}
```

## Faça a prova

Compare as três tentativas. Na última, a contraprova conserva Sol e elimina a diferença. Um sistema que tratasse toda colisão como sucesso deixaria a empresa Lua acreditar que obteve a vaga de outra pessoa. Não devolvemos os dados do titular para justificar a recusa.

```bash
docker compose run --rm -T dev bash montar aula 06
docker compose run --rm -T dev bash montar erro 06
docker compose run --rm -T dev bash montar aula 06
```

```text
06 OK | 201,200,409 | alvo 201,200,409
06 DIVERGIU | 201,200,200 | alvo 201,200,409
06 OK | 201,200,409 | alvo 201,200,409
```

Com o atalho, rode `./m aula 06`, depois `./m erro 06` (saída 42) e novamente `./m aula 06`.

## Agora é com você

A reserva foi cancelada. Uma repetição da solicitação original deveria reativá-la? Verifique o filtro da consulta.

## Uma forma de conferir

A consulta não olha o estado. Responde 200 à repetição da identidade, sem reativar a vaga. Isso serve para reconhecer recebimento, mas o cliente precisa consultar a situação atual. Um novo compromisso exigiria outra identidade e uma política explícita para a hora cancelada.

[O que outra transação consegue ver](https://www.postgresql.org/docs/18/transaction-iso.html) · [Como evitar o efeito duplicado de uma mensagem](https://learn.microsoft.com/pt-br/dotnet/architecture/microservices/multi-container-microservice-net-applications/subscribe-events)

---

[O substituto que aceita demais](05%20-%20O%20substituto%20que%20aceita%20demais.md) · [Sumário](Sum%C3%A1rio.md) · [A última fração de minuto](07%20-%20A%20%C3%BAltima%20fra%C3%A7%C3%A3o%20de%20minuto.md)
