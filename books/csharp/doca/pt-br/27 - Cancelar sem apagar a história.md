# 27. Cancelar sem apagar a história

A carga C20 desistiu. A agenda diz cancelada, mas o guindaste continua indisponível. O encarregado consegue devolver o intervalo sem desfazer o que aconteceu no turno?

Uma transação encerrada não volta atrás porque a pessoa mudou de ideia. Precisamos de uma operação nova que compense o efeito antigo segundo a regra atual. A política do cais mantém a hora cancelada no quadro para revisão manual e libera apenas o equipamento. Isso limita a reutilização da vaga no mesmo dia.

O reconciliador procura usos cuja carga está cancelada e remove exatamente esses usos. A junção importa. Liberar pelo horário apenas poderia tocar equipamento já atribuído a outra carga. Uma segunda execução encontra a ausência desejada. O procedimento é seguro sob a premissa de que cancelada é terminal e a carga não se repete no dia.

### Arquivo `aulas/27Compensacao.cs`

```csharp
public sealed class Compensacao() : Etapa(27, "cancelada,0", "cancelada,1")
{
    public static Task<int> Liberar(Banco db) => db.Mudar("""
        delete from equipamento e using agenda a
        where e.carga=a.carga and a.estado='cancelada'
        """);

    public override void Mapear(WebApplication app,Banco db)
    {
        app.MapPost("/reconciliar", () => Liberar(db));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        Mesa.Exigir(await Combo.Marcar(db,new Pedido(20,"C20","Lua"))==201,"combo");
        Mesa.Exigir(await Portaria.Mover(db,new Movimento("C20",1,"cancelada"))==204,"cancelar");
        if (!risco)
        {
            Mesa.Exigir(await Liberar(db)==1 && await Liberar(db)==0,"liberação repetida");
            Mesa.Exigir(await mesa.Post("/guindaste",new Uso(1200,1230,"C20"))==409,
                "uma carga cancelada retomou o guindaste");
            Mesa.Exigir(await mesa.Post("/guindaste",new Uso(1200,1230,"VIZINHA"))==201,
                "o intervalo continuou bloqueado");
        }
        return await db.Ler("""
            select estado || ',' || (select count(*) from equipamento where carga='C20')
            from agenda where carga='C20'
            """);
    }
}
```

## O que observar

Volte ao pedido avulso do capítulo 7. Se o operador repetir a ficha C20 depois da limpeza, o intervalo já estará livre. Autorizar só por esse critério ressuscitaria um atendimento cancelado. Por isso tentamos ocupar 1200 a 1230 duas vezes. C20 deve receber 409, mas VIZINHA precisa receber 201. Se as duas receberem 409, talvez o equipamento continue preso. Se C20 receber 201, a proteção do estado terminal falhou. O teste também confere quantas linhas cada limpeza removeu, primeiro uma e depois nenhuma.

A reserva conjunta inicial precisa dar 201 e a mudança precisa dar 204. A falha omite a compensação. O par cancelada e 1 revela uma obrigação residual. No caminho correto executamos a limpeza duas vezes. Para reservas integralmente locais, uma única transação no cancelamento evitaria o intervalo. A compensação também serve para reparar um atraso já ocorrido.

```bash
docker compose run --rm -T dev bash montar aula 27
docker compose run --rm -T dev bash montar erro 27
docker compose run --rm -T dev bash montar aula 27
```

```text
27 OK | cancelada,0 | alvo cancelada,0
27 DIVERGIU | cancelada,1 | alvo cancelada,0
27 OK | cancelada,0 | alvo cancelada,0
```

Com o atalho, rode `./m aula 27`, depois `./m erro 27` (saída 42) e novamente `./m aula 27`.

## Agora é com você

E se a equipe de guindaste já tivesse iniciado o trabalho na hora da desistência?

## Uma forma de conferir

O comando precisaria consultar uma evidência de início. Uma política plausível interrompe a liberação automática e abre uma decisão de segurança e cobrança. Desfazer uma alocação física pode ser impossível. A reversibilidade pertence ao domínio, não à palavra cancelar.

[O que uma compensação consegue desfazer](https://learn.microsoft.com/pt-br/azure/architecture/patterns/compensating-transaction)

---

[O preço volta para dentro](26%20-%20O%20pre%C3%A7o%20volta%20para%20dentro.md) · [Sumário](Sum%C3%A1rio.md) · [Quem segura o crachá](28%20-%20Quem%20segura%20o%20crach%C3%A1.md)
