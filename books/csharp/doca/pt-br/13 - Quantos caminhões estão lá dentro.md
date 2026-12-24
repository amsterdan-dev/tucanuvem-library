# 13. Quantos caminhões estão lá dentro

A chefia quer saber quantas vagas de espera restam. Mandar todas as reservas para uma tela e pedir que ela conte os veículos obriga cada tela a conhecer os nomes dos estados.

Uma visão no PostgreSQL dá um nome à pergunta sobre presença. Ela não guarda uma segunda cópia atualizada por um trabalhador. Cada consulta observa os dados visíveis na sua transação. Ganham-se simplicidade e atualidade. O custo de calcular a pergunta continua nas leituras.

A rota conta linhas da visão. O pátio começa vazio nos dois ensaios, isolado e integrado. Guarde as três leituras, antes da entrada, depois da entrada e depois da tentativa de saída. Se a tela somasse um caminhão inexistente a cada leitura, ela mostraria `1,2,1`. Subtrair a primeira leitura produziria `0,1,0` e esconderia o erro. Por isso comparamos os totais da rota.

### Arquivo `aulas/13Mapa.cs`

```csharp
public sealed class Mapa() : Etapa(13, "0,1,0", "0,1,1")
{
    public override string Sql => """
        create or replace view no_patio as
          select carga,hora,empresa from agenda where estado='patio'
        """;
    public override void Mapear(WebApplication app, Banco db)
    {
        app.MapGet("/patio",async () => await db.Ler("select count(*) from no_patio"));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        var p = new Pedido(14,"H14","Mar");
        Mesa.Exigir(await Reenvio.Reservar(db,p)==201,"reserva");
        var a = await mesa.Http.GetStringAsync("/patio");
        Mesa.Exigir(await Portaria.Mover(db,new Movimento(p.Carga,1,"patio"))==204,"entrada");
        var b = await mesa.Http.GetStringAsync("/patio");
        var saida = await Portaria.Mover(db,new Movimento(p.Carga,risco ? 1 : 2,"saiu"));
        Mesa.Exigir(saida == (risco ? 409 : 204),"versão da saída");
        var c = await mesa.Http.GetStringAsync("/patio");
        return $"{a},{b},{c}";
    }
}
```

## Antes de conferir

Esperamos zero, um e novamente zero. A versão errada na última mudança deixa uma unidade. Antes de culpar a tela, verifique se a gravação foi aceita. Uma consulta perfeitamente atual pode revelar uma situação operacional incorreta.

```bash
docker compose run --rm -T dev bash montar aula 13
docker compose run --rm -T dev bash montar erro 13
docker compose run --rm -T dev bash montar aula 13
```

```text
13 OK | 0,1,0 | alvo 0,1,0
13 DIVERGIU | 0,1,1 | alvo 0,1,0
13 OK | 0,1,0 | alvo 0,1,0
```

Com o atalho, rode `./m aula 13`, depois `./m erro 13` (saída 42) e novamente `./m aula 13`.

## Agora é com você

Se o painel da recepção aceitar até trinta segundos de atraso, quando valeria copiar o resultado para um cache?

## Uma forma de conferir

Meça frequência e custo das leituras, compare o ganho com o custo de atualização e mostre o horário da última medição. A autorização de entrada deve continuar consultando a fonte que decide a ocupação. Um número recente serve para orientar a fila e pode ser insuficiente para reservar.

[O que outra transação consegue ver](https://www.postgresql.org/docs/18/transaction-iso.html) · [Como a Microsoft separa núcleo e infraestrutura](https://learn.microsoft.com/pt-br/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures)

---

[O nome na prancheta](12%20-%20O%20nome%20na%20prancheta.md) · [Sumário](Sum%C3%A1rio.md) · [O minuto de doze reais e cinquenta](14%20-%20O%20minuto%20de%20doze%20reais%20e%20cinquenta.md)
