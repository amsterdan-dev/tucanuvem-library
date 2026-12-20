# 28. Quando a temperatura cruza a linha

A caixa chegou fria. O analista quer saber se em algum momento o sensor ultrapassou oito graus. Responder com o valor atual seria suficiente?

A pergunta se refere ao conjunto de observações processadas, e não apenas à última. Usamos um limite fictício para exercitar a regra de comparação. A visão guarda a definição de quais linhas qualificam. Não enviamos avisos a pessoas nem adotamos aqui uma norma de segurança alimentar.

O filtro exige mais de 80 décimos. Antes de consultar a rota pense em duas cargas. Da primeira não recebemos notícia alguma. Da segunda recebemos 9,2 °C, mas o trabalhador ainda não leu a fila. Contar só as linhas da visão daria zero para as duas. Seria justo afirmar que a temperatura foi normal?

A consulta testa as condições abaixo na ordem da tabela. A primeira que se aplica decide a resposta. Cada `exists` precisa encontrar apenas uma linha que responda à pergunta.

| O que o banco consegue demonstrar agora | Resposta |
| --- | --- |
| Há pelo menos uma leitura já processada acima do limite | `alarme` |
| Ainda há trabalho para essa carga e nenhum excesso foi confirmado | `pendente` |
| Existe medição processada, sem excesso conhecido e sem tarefa na fila | `normal` |
| Nenhuma das anteriores | `sem_dados` |

Um alarme confirmado continua aparecendo mesmo se uma leitura nova estiver na fila. Já `normal` vale só para o que recebemos e conseguimos processar. Uma pane que impediu o sensor de enviar dados exige outra pergunta, a do intervalo entre medições, que estudaremos no capítulo 33.

### Arquivo `aulas/28Alerta.cs`

```csharp
public sealed class Alerta() : Etapa(28, "alarme,1", "normal,0")
{
    public override string Sql => """
        create or replace view alertas as
            select id,carga,instante,decimos from processado where decimos>80
        """;
    public override void Mapear(WebApplication app,Banco db)
    {
        app.MapGet("/alertas/{carga}",async (string carga) =>
            await db.Ler("""
                select case
                  when exists(select from alertas where carga=$1) then 'alarme'
                  when exists(select from pendente join diario using(id) where carga=$1) then 'pendente'
                  when exists(select from processado where carga=$1) then 'normal'
                  else 'sem_dados'
                end
                """,carga));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        Task<string> Ler() => mesa.Http.GetStringAsync("/alertas/T28");
        Mesa.Exigir(await Ler()=="sem_dados","normal sem medição");
        var leitura=Relogio.Marco("q28","T28",835,"via",risco ? 80:81);
        Mesa.Exigir(await Diario.Gravar(db,leitura)==201,"a medição não entrou");
        Mesa.Exigir(await Ler()=="pendente","normal antes de processar");
        Mesa.Exigir(await Consumidor.Avancar(db,"T28")==1,"primeiro lote");
        Mesa.Exigir(await Consumidor.Avancar(db,"T28")==0,"lote repetido");
        var status=await mesa.Http.GetStringAsync("/alertas/T28");
        Mesa.Exigir(await Diario.Gravar(db,Relogio.Marco("extra28","T28",836,"via",40))==201,
            "a segunda medição não entrou");
        Mesa.Exigir(await Ler()==(risco ? "pendente" : "alarme"),"prioridade do alerta");
        await Consumidor.Avancar(db,"T28");
        Mesa.Exigir(await Ler()==status,"perda do histórico");
        return $"{status},{await db.Ler("select count(*) from alertas where carga='T28'")}";
    }
}
```

## Na bancada

Com 81 décimos, acompanhe `sem_dados`, `pendente` e `alarme`. Insira mentalmente uma nova leitura de 40 décimos. Mesmo antes de processá-la, o alarme anterior continua válido. Se a primeira leitura fosse 80, a sequência seria `sem_dados`, `pendente` e `normal`. A leitura nova faria o painel voltar a `pendente` até o consumo. O teste verifica cada passagem e imprime a decisão final com o número de excessos que a justificam.

```bash
docker compose run --rm -T dev bash montar aula 28
docker compose run --rm -T dev bash montar erro 28
docker compose run --rm -T dev bash montar aula 28
```

```text
28 OK | alarme,1 | alvo alarme,1
28 DIVERGIU | normal,0 | alvo alarme,1
28 OK | alarme,1 | alvo alarme,1
```

Com o atalho, rode `./m aula 28`, depois `./m erro 28` (saída 42) e novamente `./m aula 28`.

## Agora é com você

Se a política exigir dez minutos contínuos acima do limite, esta visão basta?

## Uma forma de conferir

Não. Seria preciso ordenar eventos por tempo, decidir o intervalo máximo sem leitura e calcular períodos de permanência. Duas medições isoladas acima do limite não garantem o que aconteceu entre elas. Decida também se o alerta pode ser revisto depois de uma observação atrasada.

[O custo de manter uma visão pronta para consulta](https://learn.microsoft.com/pt-br/azure/architecture/patterns/materialized-view) · [Tempo do evento e tolerância a atraso](https://learn.microsoft.com/pt-br/azure/stream-analytics/stream-analytics-time-handling)

---

[Um lote sai por inteiro](27%20-%20Um%20lote%20sai%20por%20inteiro.md) · [Sumário](Sum%C3%A1rio.md) · [A hora que começa às quinze](29%20-%20A%20hora%20que%20come%C3%A7a%20%C3%A0s%20quinze.md)
