# 4. Uma segunda porta de entrada

O turno da noite recebe pedidos por arquivo. A pessoa que cuida da importação quer chamar a rota da equipe da manhã só para reaproveitar a validação. E se o servidor do balcão estiver parado?

Podemos transformar a regra em um caso de uso, uma operação que faz sentido para quem trabalha no porto. A entrada conhece a operação. A operação pede a alguém que tente gravar. Quem fornece o acesso ao PostgreSQL fica do lado de fora. Essa inversão da dependência permite exercitar a operação sem levantar outra API.

![As setas mostram o que o código conhece. Em execução, a chamada passa pela interface e chega ao adaptador que foi entregue a Programar.](imagens/aula04.png)

As setas mostram o que o código conhece. Em execução, a chamada passa pela interface e chega ao adaptador que foi entregue a Programar.

`IAgenda` é a porta de saída, um acordo pequeno. `AgendaSql` é o adaptador que usa o comando existente. `Programar` recebe a porta pelo construtor. Na rota `/turnos` escolhemos a combinação concreta. O código de montagem pode conhecer os dois lados. O domínio ainda carrega números de HTTP. Esta versão é uma transição, com uma dívida identificável para o importador.

### Arquivo `aulas/04Faixa.cs`

```csharp
public interface IAgenda
{
    Task<bool> Tentar(Pedido pedido);
}

public sealed class Programar(IAgenda agenda)
{
    public Task<int> Executar(Pedido p)
    {
        if (!p.Valido()) return Task.FromResult(400);
        return Salvar(p);
    }

    private async Task<int> Salvar(Pedido p) => await agenda.Tentar(p) ? 201 : 409;
}

public sealed class AgendaSql(Banco db) : IAgenda
{
    public async Task<bool> Tentar(Pedido p) => await Reserva.Gravar(db, p) == 1;
}

public sealed class Faixa() : Etapa(4, "400,201", "201,409")
{
    public override void Mapear(WebApplication app, Banco db)
    {
        var caso = new Programar(new AgendaSql(db));
        app.MapPost("/turnos", async (Pedido p) => Results.StatusCode((int)await caso.Executar(p)));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var porta = new Programar(new AgendaSql(mesa.Db));
        var fora = await porta.Executar(new Pedido(6, risco ? "x" : "  ", "Mar"));
        var dentro = await porta.Executar(new Pedido(6, "P6", "Mar"));
        return $"{fora},{dentro}";
    }
}
```

## Registre a primeira decisão

O importador pode chamar `Programar.Executar` sem enviar JSON. Por isso ambos os caminhos usam `Pedido.Valido()`. Ainda existe uma responsabilidade na porta de entrada. Se o arquivo vier sem hora e o importador fabricar um zero, o caso de uso receberá um pedido legítimo para a meia-noite. Preserve a ausência até validar a linha. O teste daqui chama o caso de uso diretamente. A leitura de um arquivo CSV ficaria a cargo de outro adaptador.

No caderno, dê um número à escolha, anote a data, o contexto, duas opções viáveis e uma condição para rever. Esse registro curto é um ADR. Para a agenda, compare usar o mesmo caso de uso dentro de um único programa e chamar uma API interna. Guardar a decisão ao lado da prova preserva o motivo para o próximo turno. Aumentar o número de arquivos por si só não cria uma fronteira de implantação.

## Na bancada

A primeira carga contém espaços. A operação devolve 400 e a vaga continua disponível. Uma letra no lugar dos espaços basta para ocupar a vaga antes de P6. Observe a inversão dos resultados. A segunda resposta revela uma consequência que o primeiro código sozinho não mostraria.

```bash
docker compose run --rm -T dev bash montar aula 04
docker compose run --rm -T dev bash montar erro 04
docker compose run --rm -T dev bash montar aula 04
```

```text
04 OK | 400,201 | alvo 400,201
04 DIVERGIU | 201,409 | alvo 400,201
04 OK | 400,201 | alvo 400,201
```

Com o atalho, rode `./m aula 04`, depois `./m erro 04` (saída 42) e novamente `./m aula 04`.

## Agora é com você

Desenhe uma versão em que o importador possa registrar uma linha recusada sem saber o que significa 409. Onde faria a conversão?

## Uma forma de conferir

Devolva resultados como Inválido, Reservado e Conflito. Converta-os em status no manipulador HTTP e em motivo de rejeição no leitor de arquivo. Manter duas implementações da regra exigiria repetir a alteração nos dois clientes. A rota antiga ainda existe e merece um plano de retirada.

[Como a Microsoft separa núcleo e infraestrutura](https://learn.microsoft.com/pt-br/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures)

---

[Dezesseis atendentes](03%20-%20Dezesseis%20atendentes.md) · [Sumário](Sum%C3%A1rio.md) · [O substituto que aceita demais](05%20-%20O%20substituto%20que%20aceita%20demais.md)
