# 15. O que o plantão precisa distinguir

Na troca do turno, comece por três fichas sobre a mesa. Uma espera estorno há dezesseis minutos. Outra foi confirmada ontem. A última pediu emissão há dois segundos. Se a equipe começar pela ficha mais velha, vai atender primeiro uma pessoa cuja viagem já foi resolvida.

A primeira decisão do plantão é saber o que ainda exige atenção. A segunda é escolher quanto tempo um caso aberto pode ficar parado antes de chamar alguém.

## Construa um alarme que não premie o silêncio

Na bancada adotamos quinze minutos como limite de exercício. Medimos o tempo desde o último progresso. Se a viagem avançou há dezesseis minutos e alguém acabou de tentar de novo sem avançar, o alarme ainda deve tocar. Uma pendência de estorno antiga entra na lista. Um estado terminal fica fora independentemente da idade. Um registro aberto sem qualquer indicação de progresso merece investigação.

Acrescente quatro casos de controle. V3 e V4 já terminaram. V5 está exatamente no limite. V6 não tem sinal algum.

| Viagem | Situação | Último progresso | Esperada |
| --- | --- | --- | --- |
| V3 | Cancelada | Sem sinal | Não |
| V4 | Recusada | Sem sinal | Não |
| V5 | Liberar | 15 minutos | Não |
| V6 | Cobrar | Sem sinal | Sim |
| V7 | Estornar | 16 minutos | Sim |
| V8 | Confirmada | 1 dia | Não |
| V9 | Embarcar | 2 segundos | Não |

Em `aulas/15.cs` use o relógio do banco para preparar os casos e para comparar os prazos. Ninguém precisa aguardar quinze minutos. A tabela `sinais` representa o último avanço que o coordenador conseguiu confirmar. A junção pela esquerda preserva inclusive o caso sem registro correspondente. A preparação e a consulta usam uma única transação. Assim, `now()` aponta para o mesmo instante. A condição é estrita e V5 só deve entrar quando ultrapassar quinze minutos.

```csharp
static partial class Viagem
{
    public static async Task Aula15(bool erro, string[] args)
    {
        await Preparar();
        await using var db = await Abrir("central");
        await using var tx = await db.BeginTransactionAsync();
        await Alterar(db, """
            CREATE TABLE IF NOT EXISTS sinais(id text PRIMARY KEY, ultimo timestamptz);
            TRUNCATE sinais;
            INSERT INTO mov VALUES ('V7','estornar'),('V8','confirmada'),('V9','embarcar'),
                ('V6','cobrar'),('V5','liberar'),('V4','recusada'),('V3','cancelada');
            INSERT INTO sinais VALUES
                ('V7',now()-interval '16 minutes'),
                ('V8',now()-interval '1 day'),
                ('V9',now()-interval '2 seconds'),('V5',now()-interval '15 minutes');
            """);
        var fila = await Valor(db, """
            SELECT string_agg(m.id,',' ORDER BY m.id)
              FROM mov m LEFT JOIN sinais s ON m.id=s.id
             WHERE m.estado NOT IN ('confirmada','recusada','cancelada')
               AND ($1=false OR m.estado<>'estornar')
               AND (s.ultimo IS NULL OR s.ultimo < now()-interval '15 minutes')
            """, erro) as string;
        await tx.CommitAsync();
        Console.WriteLine($"pedem atenção={fila}");
        if (erro && fila != "V6") throw new Exception("controle da fila sem estorno");
        Exigir(fila == "V6,V7", "pendência invisível");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 15 aula
docker compose run --rm -T dev bash montar 15 erro

./m aula 15
./m erro 15
docker compose run --rm -T dev bash validar 15
```

`pedem atenção=V6,V7` é a resposta inteira. A contraprova ignora estornos e deixa somente V6. A consulta usa `ORDER BY` para que a ordem não dependa do plano escolhido pelo banco. Se nenhuma viagem precisar de atenção, `string_agg` devolve nulo e a conversão com `as string` resulta em `null`.

## Teste a omissão mais traiçoeira

Depois de guardar uma cópia fora de `aulas`, em `aulas/15.cs` retire apenas `('V9',now()-interval '2 seconds'),` do `INSERT INTO sinais`. Preserve V5 e a linha de V9 em `mov`. Rode `./m aula 15`. A lista muda para `V6,V7,V9` e o programa termina com 42. Ajuste a expectativa para `fila == "V6,V7,V9"` e confira o sucesso. Troque `LEFT JOIN` por `INNER JOIN` e observe que as duas fichas sem sinal desapareceram. Restaure os três trechos antes de continuar.

Por isso o sinal que alimenta o prazo deve representar progresso real. Guarde o último sucesso e a última tentativa em campos distintos. Atualize o primeiro junto com a mudança de estado. A bancada monta um recorte fictício para exercitar a consulta. No fluxo de produção, medir a idade do caso mais antigo por etapa e a quantidade parada por intervalo ajuda a identificar concentração de falhas.

## O que dizer ao receber o chamado

Comece pela identidade da viagem e pelo estado pendente. Consulte o sistema responsável antes de ordenar uma repetição. Um rastro pode explicar se o fornecedor respondeu. O registro do fornecedor é a evidência de que o efeito ocorreu. Se a situação estiver ambígua, mantenha a pendência e encaminhe a reconciliação. Um alerta emitido duas vezes jamais deve produzir automaticamente dois estornos.

---

[O caminho da solicitação no Aspire](14%20-%20O%20caminho%20da%20solicita%C3%A7%C3%A3o%20no%20Aspire.md) · [Sumário](Sum%C3%A1rio.md) · [Uma viagem interrompida duas vezes](16%20-%20Uma%20viagem%20interrompida%20duas%20vezes.md)
