# 35. O atalho que ficou para trás

A central abre muitas vezes a mesma posição. Um colega guarda a resposta em memória e o painel fica rápido. A primeira viagem depois da mudança termina com o caminhão aparecendo no pátio outra vez.

O padrão cache-aside procura primeiro a cópia e preenche a ausência lendo a origem. O trabalho economizado depende da frequência de repetição, do custo da origem e da validade aceitável. Toda cópia cria uma nova pergunta. Quem a invalida quando chega uma observação?

A função local `Ver` preenche o dicionário ao consultar T35 pela primeira vez. Uma nova gravação muda a posição da origem. O caminho saudável remove a chave depois da escrita. A consulta seguinte precisa ir ao diário antes de guardar estrada. Este dicionário vive apenas no ensaio. A rota do mapa continua consultando o banco.

### Arquivo `aulas/35AtalhoQuente.cs`

```csharp
public sealed class AtalhoQuente() : Etapa(35, "estrada", "patio")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        await Diario.Gravar(db,Relogio.Marco("az","T35",60,"patio"));
        var cache=new Dictionary<string,string>();
        async Task<string> Ver()
        {
            if(!cache.TryGetValue("T35",out var valor))
                cache["T35"]=valor=await Posicao.Atual(db,"T35");
            return valor;
        }
        Mesa.Exigir(await Ver()=="patio","aquecimento");
        await Diario.Gravar(db,Relogio.Marco("bz","T35",65,"estrada"));
        if(!risco) cache.Remove("T35");
        return await Ver();
    }
}
```

## O que observar

Sem a remoção, o programa devolve pátio mesmo com a posição mais recente já confirmada. No cenário concorrente a remoção ainda é insuficiente. Uma leitura iniciada antes da atualização pode acabar depois da invalidação e preencher o cache com o valor velho. O teste é sequencial para isolar o primeiro defeito.

```bash
docker compose run --rm -T dev bash montar aula 35
docker compose run --rm -T dev bash montar erro 35
docker compose run --rm -T dev bash montar aula 35
```

```text
35 OK | estrada | alvo estrada
35 DIVERGIU | patio | alvo estrada
35 OK | estrada | alvo estrada
```

Com o atalho, rode `./m aula 35`, depois `./m erro 35` (saída 42) e novamente `./m aula 35`.

## Agora é com você

Uma expiração em trinta segundos garante que o mapa fique no máximo trinta segundos atrás da realidade?

## Uma forma de conferir

Ela limita a permanência de uma entrada sob regras específicas do cache. O dado pode ter chegado atrasado, sido lido de uma réplica antiga ou recolocado depois de uma corrida. Para uma posição crítica, devolva sua hora, limite a idade aceitável e permita consultar uma fonte mais atual.

[Quando consultar e invalidar a cópia local](https://learn.microsoft.com/pt-br/azure/architecture/patterns/cache-aside) · [O que o PostgreSQL envia a uma réplica](https://www.postgresql.org/docs/18/warm-standby.html)

---

[O índice que pula quarteirões](34%20-%20O%20%C3%ADndice%20que%20pula%20quarteir%C3%B5es.md) · [Sumário](Sum%C3%A1rio.md) · [A reconstrução que devolve o alarme](36%20-%20A%20reconstru%C3%A7%C3%A3o%20que%20devolve%20o%20alarme.md)
