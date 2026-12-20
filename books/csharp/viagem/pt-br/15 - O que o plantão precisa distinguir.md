# 15. O que o plantão precisa distinguir

Na troca do turno, há três fichas sobre a mesa. Uma espera estorno há dezesseis minutos. Outra foi confirmada ontem. A última pediu emissão há dois segundos. Se a equipe começar pela ficha mais velha, vai atender primeiro uma pessoa cuja viagem já foi resolvida.

A primeira decisão do plantão é saber o que ainda exige atenção. A segunda é escolher quanto tempo um caso aberto pode ficar parado antes de chamar alguém.

## Construa um alarme que não premie o silêncio

Na bancada adotamos quinze minutos como limite de exercício. Uma tentativa recente de embarque ainda está dentro do prazo. Uma pendência de estorno antiga entra na lista. Um estado terminal fica fora independentemente da idade. Um registro aberto sem qualquer indicação de progresso merece investigação.

| Viagem | Situação | Último progresso | Esperada |
| --- | --- | --- | --- |
| V7 | Estornar | 16 minutos | Sim |
| V8 | Confirmada | 1 dia | Não |
| V9 | Embarcar | 2 segundos | Não |

Em `aulas/15.cs` use o relógio do banco para preparar os casos e para comparar os prazos. Ninguém precisa aguardar quinze minutos. A tabela `sinais` representa o último avanço que o coordenador conseguiu confirmar. A junção pela esquerda preserva inclusive o caso sem registro correspondente.

```csharp
static partial class Viagem
{
    public static async Task Aula15(bool erro, string[] args)
    {
        await Preparar();
        await using var db = await Abrir("central");
        await Alterar(db, """
            CREATE TABLE IF NOT EXISTS sinais(id text PRIMARY KEY, ultimo timestamptz);
            TRUNCATE sinais;
            INSERT INTO mov VALUES ('V7','estornar'),('V8','confirmada'),('V9','embarcar');
            INSERT INTO sinais VALUES
                ('V7',now()-interval '16 minutes'),
                ('V8',now()-interval '1 day'),
                ('V9',now()-interval '2 seconds');
            """);
        var fila = await Valor(db, """
            SELECT string_agg(m.id,',' ORDER BY m.id)
              FROM mov m LEFT JOIN sinais s ON m.id=s.id
             WHERE m.estado NOT IN ('confirmada','recusada','cancelada')
               AND ($1=false OR m.estado<>'estornar')
               AND (s.ultimo IS NULL OR s.ultimo < now()-interval '15 minutes')
            """, erro) as string;
        Console.WriteLine($"pedem atenção={fila}");
        Exigir(fila == "V7", "pendência invisível");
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

`pedem atenção=V7` é a resposta inteira. A contraprova retira estornos da consulta. `string_agg` sobre um conjunto vazio produz nulo em SQL. Npgsql entrega `DBNull`. A conversão com `as string` permite que a prova compare a ausência de resultado com a lista esperada. Uma conversão direta que lançasse uma exceção esconderia o motivo comercial da falha.

## Teste a omissão mais traiçoeira

Retire a última linha do `INSERT INTO sinais` e termine a anterior com ponto e vírgula. Preserve V9 em `mov`. Execute a aula. Ela imprime `V7,V9` e termina com 42 porque a comparação ainda espera só V7. Troque temporariamente a condição por `fila == "V7,V9"`, rode de novo e confira a aprovação. Restaure a linha e a comparação originais após a experiência. Se uma junção interna fizer V9 desaparecer, a ausência de observação acaba protegendo justamente os casos que mais precisam de atenção. Agora troque o instante do sinal de V7 para dois segundos atrás a cada tentativa malsucedida. O que acontece com a espera da passageira? Ela continua crescendo enquanto o painel parece saudável.

Por isso o sinal que alimenta o prazo deve representar progresso real. Guarde o último sucesso e a última tentativa em campos distintos. Atualize o primeiro junto com a mudança de estado. A bancada monta um recorte fictício para exercitar a consulta. No fluxo de produção, medir a idade do caso mais antigo por etapa e a quantidade parada por intervalo ajuda a identificar concentração de falhas.

## O que dizer ao receber o chamado

Comece pela identidade da viagem e pelo estado pendente. Consulte o sistema responsável antes de ordenar uma repetição. Um rastro pode explicar se o fornecedor respondeu. O registro do fornecedor é a evidência de que o efeito ocorreu. Se a situação estiver ambígua, mantenha a pendência e encaminhe a reconciliação. Um alerta emitido duas vezes jamais deve produzir automaticamente dois estornos.

---

[O caminho da solicitação no Aspire](14%20-%20O%20caminho%20da%20solicita%C3%A7%C3%A3o%20no%20Aspire.md) · [Sumário](Sum%C3%A1rio.md) · [Uma viagem interrompida duas vezes](16%20-%20Uma%20viagem%20interrompida%20duas%20vezes.md)
