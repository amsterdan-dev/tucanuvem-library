# 9. O segundo clique da portaria

Duas telas mostram a versão 1 da carga PX10. Bruno confirma a entrada. Na segunda tela alguém acredita estar confirmando uma saída com informações atuais. A transição agora é permitida. A intenção ainda vale?

A regra sobre estados e a atualidade da decisão são problemas separados. A solução otimista guarda uma versão junto da linha. O operador diz qual versão leu. No instante de escrever, o banco compara e incrementa em uma única instrução. Quando há poucas disputas, evitamos manter bloqueios enquanto a pessoa pensa.

`Mover` consulta a origem e usa a regra anterior. Entre o `select` e o `update` alguém pode agir. Por isso o filtro da atualização repete a origem e compara a versão. Zero linhas significa que a decisão perdeu a base. O cliente precisa recarregar a situação e decidir novamente. Repetir automaticamente com a versão mais nova tiraria essa decisão dele.

### Arquivo `aulas/09Portaria.cs`

```csharp
public record Movimento(string Carga, int Versao, string Destino);

public sealed class Portaria() : Etapa(9, "204,409", "204,204")
{
    public static async Task<int> Mover(Banco db, Movimento m)
    {
        if (string.IsNullOrWhiteSpace(m.Carga)) return 400;
        var de = await db.Ler("select estado from agenda where carga=$1", m.Carga);
        if (de == "-") return 404;
        if (!Fluxo.Permite(de,m.Destino)) return 409;
        var n = await db.Mudar("""
            update agenda set estado=$1, versao=versao+1
            where carga=$2 and estado=$3 and versao=$4
            """,m.Destino,m.Carga,de,m.Versao);
        return n == 1 ? 204 : 409;
    }
    public override void Mapear(WebApplication app, Banco db)
    {
        app.MapPost("/mover", async (Movimento m) => Results.StatusCode(await Mover(db,m)));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var p = new Pedido(10, "PX10", "Sul");
        await Reenvio.Reservar(mesa.Db,p);
        var a = await mesa.Post("/mover", new Movimento(p.Carga,1,"patio"));
        var b = await mesa.Post("/mover", new Movimento(p.Carga,risco ? 2 : 1,"saiu"));
        return $"{a},{b}";
    }
}
```

## Antes de conferir

A entrada com versão 1 recebe 204 e deixa a versão 2. A saída com 1 recebe 409. A contraprova fornece 2 e a saída acontece. A rota é de treinamento. Ela ainda confia em quem conhece o código da carga e será retirada antes da operação final.

```bash
docker compose run --rm -T dev bash montar aula 09
docker compose run --rm -T dev bash montar erro 09
docker compose run --rm -T dev bash montar aula 09
```

```text
09 OK | 204,409 | alvo 204,409
09 DIVERGIU | 204,204 | alvo 204,409
09 OK | 204,409 | alvo 204,409
```

Com o atalho, rode `./m aula 09`, depois `./m erro 09` (saída 42) e novamente `./m aula 09`.

## Agora é com você

Se dois operadores enviarem ao mesmo tempo a mesma entrada com versão 1, que resultados aceitaria?

## Uma forma de conferir

Um 204 e um 409. O perdedor pode descobrir a mudança ao ler ou ao atualizar. Para garantir qual ramo foi percorrido, sincronize dois leitores após o SELECT em outro teste. Apenas iniciar tarefas em conjunto não obriga essa ordem.

[O que outra transação consegue ver](https://www.postgresql.org/docs/18/transaction-iso.html)

---

[Um salto impossível](08%20-%20Um%20salto%20imposs%C3%ADvel.md) · [Sumário](Sum%C3%A1rio.md) · [A vaga presa pelo guindaste](10%20-%20A%20vaga%20presa%20pelo%20guindaste.md)
