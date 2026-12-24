# 37. Uma notícia que vem do portão

O celular ficou sem sinal. A cancela viu a saída da carga CX9 às 15h. A central gostaria de receber essa notícia mesmo quando não há uma leitura de temperatura correspondente.

Um aviso de saída afirma uma passagem pelo portão. Ele não mede a temperatura. Inventar zero grau para caber na tabela de sensores alteraria as médias. Preservamos a origem e o significado em uma relação própria. O mapa poderá combinar os relatos sem contaminar o histórico dos aparelhos.

O contrato contém `tipo`, `id`, `carga` e `instante`. A versão `saida.v1` exige uma identidade estável, uma carga e um instante com deslocamento explícito no acordo externo. A aplicação converte para UTC. O identificador de exemplo combina a carga CX9 e a versão 3 de sua passagem. Esta API guarda a identidade como texto opaco, sem depender dessa composição. O identificador passa pelo mesmo teste de texto da aula 2. Um `\0` recebe 400 antes de qualquer escrita.

### Arquivo `aulas/37Cais.cs`

```csharp
using System.Text.Json.Serialization;

public record Portao(string Id,string Carga,string Tipo,
    [property: JsonConverter(typeof(RelogioJson))] DateTimeOffset Instante);

public sealed class Cais() : Etapa(37, "201,200,400", "201,200,409")
{
    public override string Sql => """
        create table if not exists baixas(
            id text primary key,carga text not null,instante timestamptz not null)
        """;
    public static async Task<int> Importar(Banco db,Portao p)
    {
        if (p.Tipo!="saida.v1" || !Diario.InstanteValido(p.Instante) || !Diario.CargaValida(p.Carga)
            || !Diario.TextoValido(p.Id)) return 400;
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
        Mesa.Exigir(await mesa.Post("/doca",p with {Id="CX9:3\0"})==400,"id com caractere nulo");
        var a=await mesa.Post("/doca",p);
        var b=await mesa.Post("/doca",p with { Instante=p.Instante.ToOffset(TimeSpan.FromHours(-3)) });
        var semFuso=new { p.Id,p.Carga,p.Tipo,instante="2026-12-20T15:00:00" };
        Mesa.Exigir(await mesa.Post("/doca",semFuso)==400,"portão sem fuso");
        Mesa.Exigir(await mesa.Post("/doca",p with {Carga="A/B"})==400,"código fora do contrato");
        Mesa.Exigir(await mesa.Post("/doca",p with {Instante=p.Instante.AddTicks(1)})==400,
            "precisão do portão");
        Mesa.Exigir(await mesa.Post("/doca",p with {Instante=p.Instante.AddSeconds(1)})==409,
            "mesma identidade, outro instante");
        var c=await mesa.Post("/doca",p with {Tipo=risco?"saida.v1":"saida.v2",Carga="outra"});
        return $"{a},{b},{c}";
    }
}
```

## Confira o relógio no fio

Compare `2026-12-20T15:00:00Z` e `2026-12-20T12:00:00-03:00`. Os dois textos representam o mesmo instante. Já `2026-12-20T15:00:00` deixa a origem do relógio em aberto. Um conversor comum poderia assumir o fuso da máquina. Aplicamos ao campo `Instante` de `Portao` o mesmo `RelogioJson` usado no sensor. O teste envia o texto sem sufixo e exige 400. Também recusa precisão maior que a do diário e códigos de carga que dividiriam o caminho da consulta.

## Antes de conferir

A primeira entrega produz 201. A repetição com outro fuso reconhece o mesmo instante e produz 200. Se somarmos um segundo, o mesmo identificador passará a representar outro fato e precisa haver conflito. Esse controle adicional recebe 409. Na última chamada da sequência impressa, mudamos a carga e a versão do contrato. O tipo desconhecido é rejeitado com 400 antes da escrita. Na contraprova mantemos o tipo válido e a troca de carga revela um 409.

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

Se ambos puderem emitir CX9:3, guarde também a origem verificada na chave. Defina como os dois sistemas identificam uma mesma viagem. A assinatura de tipo identifica um contrato, sem autenticar o remetente. Nossa rota é aberta na bancada. Antes de operar, proteja o transporte e identifique e autorize a fonte.

[Onde traduzir entre dois modelos](https://learn.microsoft.com/pt-br/azure/architecture/patterns/anti-corruption-layer) · [Como evitar o efeito duplicado de uma mensagem](https://learn.microsoft.com/pt-br/dotnet/architecture/microservices/multi-container-microservice-net-applications/subscribe-events) · [Representação de datas em JSON no .NET](https://learn.microsoft.com/pt-br/dotnet/standard/datetime/system-text-json-support)

---

[A reconstrução que devolve o alarme](36%20-%20A%20reconstru%C3%A7%C3%A3o%20que%20devolve%20o%20alarme.md) · [Sumário](Sum%C3%A1rio.md) · [Duas fontes para um mapa](38%20-%20Duas%20fontes%20para%20um%20mapa.md)
