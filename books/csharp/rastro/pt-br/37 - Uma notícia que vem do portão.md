# 37. Uma notícia que vem do portão

O celular ficou sem sinal. A cancela viu a saída da carga CX9 às 15h. A central gostaria de receber essa notícia mesmo quando não há uma leitura de temperatura correspondente.

Um aviso de saída afirma uma passagem pelo portão. Ele não mede a temperatura. Inventar zero grau para caber na tabela de sensores alteraria as médias. Preservamos a origem e o significado em uma relação própria. O mapa poderá combinar os relatos sem contaminar o histórico dos aparelhos.

O contrato contém `tipo`, `id`, `carga` e `instante`. A versão `saida.v1` exige uma identidade estável, uma carga e um instante com deslocamento explícito no acordo externo. A aplicação converte para UTC. O identificador de exemplo combina a carga CX9 e a versão 3 de sua passagem. Esta API guarda a identidade como texto opaco, sem depender dessa composição.

### Arquivo `aulas/37Cais.cs`

```csharp
public record Portao(string Id,string Carga,string Tipo,DateTimeOffset Instante);

public sealed class Cais() : Etapa(37, "201,200,400", "201,200,409")
{
    public override string Sql => """
        create table if not exists baixas(
            id text primary key,carga text not null,instante timestamptz not null)
        """;
    public static async Task<int> Importar(Banco db,Portao p)
    {
        if (p.Tipo!="saida.v1" || p.Instante==default || string.IsNullOrWhiteSpace(p.Carga)
            || string.IsNullOrWhiteSpace(p.Id)) return 400;
        var n=await db.Mudar("""
            insert into baixas values($1,$2,$3) on conflict do nothing
            """,p.Id,p.Carga,p.Instante.UtcDateTime);
        if(n==1) return 201;
        return await db.Ler("select 1 from baixas where id=$1 and carga=$2 and instante=$3",
            p.Id,p.Carga,p.Instante.UtcDateTime)=="1" ? 200 : 409;
    }
    public override void Mapear(WebApplication app,Banco db)
    {
        app.MapPost("/doca",async (Portao p) => Results.StatusCode(await Importar(db,p)));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var p=new Portao("CX9:3","CX9","saida.v1",Relogio.Marco("x","CX9",900,"via").Instante);
        var a=await mesa.Post("/doca",p);
        var b=await mesa.Post("/doca",p);
        var c=await mesa.Post("/doca",p with {Tipo=risco?"saida.v1":"saida.v2",Carga="outra"});
        return $"{a},{b},{c}";
    }
}
```

## Confira o relógio no fio

Compare `2026-12-20T15:00:00Z` e `2026-12-20T12:00:00-03:00`. Os dois horários identificam o mesmo instante. Para `2026-12-20T12:00:00` sem indicação de deslocamento, um conversor pode assumir o fuso da máquina. Se a origem for externa, receba a representação original, valide a presença de Z ou do deslocamento permitido e só então converta para a forma canônica. O laboratório usa o tipo temporal já convertido e pressupõe um emissor que segue o acordo, como o Doca.

## Antes de conferir

A primeira entrega produz 201. A seguinte reconhece o mesmo conteúdo com 200. O terceiro pedido muda a carga e a versão do contrato. O tipo desconhecido é rejeitado com 400 antes da escrita. Na contraprova, mantemos o tipo válido e a troca de carga revela um 409. São dois diagnósticos que pedem ações distintas.

```bash
docker compose run --rm -T dev bash montar aula 37
docker compose run --rm -T dev bash montar erro 37
docker compose run --rm -T dev bash montar aula 37
```

```text
37 OK | 201,200,400 | alvo 201,200,400
37 DIVERGIU | 201,200,409 | alvo 201,200,400
37 OK | 201,200,400 | alvo 201,200,400
```

Com o atalho, rode `./m aula 37`, depois `./m erro 37` (saída 42) e novamente `./m aula 37`.

## Agora é com você

Quais limites ainda precisa documentar para receber dados de dois portos independentes?

## Uma forma de conferir

Se ambos puderem emitir CX9:3, guarde também a origem verificada na chave. Defina como os dois sistemas identificam uma mesma viagem. A assinatura de tipo identifica um contrato, sem autenticar o remetente. Nossa rota é aberta na bancada. Antes de operar, proteja o transporte e identifique e autorize a fonte. Valide também o formato de hora na entrada se a ausência do deslocamento precisar ser rejeitada.

[Onde traduzir entre dois modelos](https://learn.microsoft.com/pt-br/azure/architecture/patterns/anti-corruption-layer) · [Como evitar o efeito duplicado de uma mensagem](https://learn.microsoft.com/pt-br/dotnet/architecture/microservices/multi-container-microservice-net-applications/subscribe-events) · [Representação de datas em JSON no .NET](https://learn.microsoft.com/pt-br/dotnet/standard/datetime/system-text-json-support)

---

[A reconstrução que devolve o alarme](36%20-%20A%20reconstru%C3%A7%C3%A3o%20que%20devolve%20o%20alarme.md) · [Sumário](Sum%C3%A1rio.md) · [Duas fontes para um mapa](38%20-%20Duas%20fontes%20para%20um%20mapa.md)
