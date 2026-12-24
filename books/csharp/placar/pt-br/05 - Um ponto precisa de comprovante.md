# 5. Um ponto precisa de comprovante

A fiscal registra seis pontos para Lago. O celular perde o sinal, a tela não confirma o envio e ela toca no botão de novo. O time tinha 12. Com quantos pontos termina?

Pergunte se a segunda tentativa representa uma nova súmula ou uma segunda entrega da primeira. O número de chamadas ao programa não decide o número de resultados no torneio. Vamos guardar uma identidade para cada decisão da mesa.

## O diário que pode refazer a partida

Cada entrada guarda o recibo, a equipe, a variação, o novo total e um número de versão. Um recibo repetido precisa reconhecer a decisão anterior. Uma correção legítima usa outro recibo e pode somar um valor negativo. O total da equipe deve permanecer não negativo.

Guardar a variação e o total repete informação de propósito. A variação permite recalcular por soma. O total facilita recolocar a equipe em uma projeção sem aplicar duas vezes o mesmo incremento. Uma conferência entre os dois caminhos vai ajudar a detectar uma reconstrução incompleta.

## Coloque duas tentativas na mesma janela

Quando precisar guardar uma observação, anote-a antes de iniciar as aulas 5, 6, 8, 10, 12, 14 e 15. Cada uma chama `Preparar` logo no começo e recria os dados do torneio. Isso também ocorre a cada passagem da validação.

Antes de gravar, rode `echo "$COMPOSE_PROJECT_NAME"` e compare com a anotação da aula 1. Confira `db` e `redis` em `docker compose ps`. Se a bancada não for a sua, volte ao terminal correto.

Em `aulas/05.cs`, `Preparar` cria o diário e limpa só os lançamentos de treinamento. `LanceNovo` adquire o [bloqueio consultivo do PostgreSQL](https://www.postgresql.org/docs/18/explicit-locking.html) de número 19. Todos os escritores deste pequeno torneio obedecem ao mesmo acordo. É uma escolha deliberada de simplicidade para garantir uma ordem de confirmação entre participantes.

```csharp
static partial class Placar
{
    record Lance(long Versao, string Equipe, int Total);

    static async Task Preparar()
    {
        await using var db = await Abrir();
        await Alterar(db, """
            CREATE TABLE IF NOT EXISTS diario(
                versao bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                recibo text UNIQUE NOT NULL, equipe text NOT NULL, delta int NOT NULL,
                total int NOT NULL CHECK(total >= 0));
            TRUNCATE diario RESTART IDENTITY;
            """);
        foreach (var l in Esperado) await LanceNovo("inicio-" + l.Equipe, l.Equipe, l.Pontos);
    }

    static async Task<long> LanceNovo(string recibo, string equipe, int delta)
    {
        await using var db = await Abrir();
        await using var tx = await db.BeginTransactionAsync();
        await Valor(db, "SELECT pg_advisory_xact_lock(19)");
        if (await Valor(db, "SELECT versao FROM diario WHERE recibo=$1 AND equipe=$2 AND delta=$3",
            recibo, equipe, delta) is long antiga) return antiga;
        var v = (long)(await Valor(db, """
            INSERT INTO diario(recibo,equipe,delta,total)
              SELECT $1,$2,$3,coalesce(sum(delta),0)::int+$3 FROM diario WHERE equipe=$2
              RETURNING versao
            """, recibo, equipe, delta))!;
        await tx.CommitAsync();
        return v;
    }

    static async Task<Lance[]> Diario(long apos = 0)
    {
        await using var db = await Abrir();
        return await LerDiario(db, apos);
    }

    static async Task<Lance[]> LerDiario(NpgsqlConnection db, long apos)
    {
        await using var cmd = Comando(db,
            "SELECT versao,equipe,total FROM diario WHERE versao>$1 ORDER BY versao", apos);
        await using var r = await cmd.ExecuteReaderAsync();
        List<Lance> saida = [];
        while (await r.ReadAsync()) saida.Add(new(r.GetInt64(0), r.GetString(1), r.GetInt32(2)));
        return saida.ToArray();
    }

    public static async Task Aula05(bool erro, string[] args)
    {
        await Preparar();
        var v = await Task.WhenAll(LanceNovo("f4", "lago", 6), LanceNovo(erro ? "f5" : "f4", "lago", 6));
        var diario = await Diario();
        Console.WriteLine($"lançamentos={diario.Length} lago={diario[^1].Total}");
        Exigir(v[0] == v[1] && diario.Length == 4 && diario[^1].Total == 18, "súmula em dobro");
        async Task Recusar(string recibo, string equipe, int delta, string codigo)
        {
            try { await LanceNovo(recibo, equipe, delta); throw new Exception("alteração aceita"); }
            catch (PostgresException e) when (e.SqlState == codigo) { }
            if (!(await Diario()).SequenceEqual(diario)) throw new Exception("alterou o diário");
        }
        await Recusar("f4", "duna", 6, "23505");
        await Recusar("f4", "lago", 7, "23505");
        await Recusar("negativo", "lago", -19, "23514");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 05 aula
docker compose run --rm -T dev bash montar 05 erro

./m aula 05
./m erro 05
docker compose run --rm -T dev bash validar 05
```

A preparação registrou três resultados. Os dois envios de `f4` terminam com a mesma versão e `lançamentos=4 lago=18`. Na contraprova, mudar o identificador para `f5` produz cinco lançamentos e 24 pontos. Usar o mesmo recibo com outro conteúdo também merece tratamento. Na bancada a restrição de unicidade interrompe a tentativa. Uma API poderia informar conflito e permitir a consulta do recibo original.

```bash
docker compose exec -T db psql -U postgres -d pontos -v ON_ERROR_STOP=1 -c 'SELECT versao,recibo,equipe,delta,total FROM diario ORDER BY versao'
./m sql -c 'SELECT versao,recibo,equipe,delta,total FROM diario ORDER BY versao'
```

Acompanhe as três chamadas de `Recusar` no caminho correto, mantendo os envios de `Task.WhenAll` intactos. A primeira troca só a equipe do recibo `f4`. A segunda conserva a equipe e troca só a quantidade de pontos. Nos dois casos queremos uma recusa por conflito (`23505`). Devolver a versão antiga para qualquer papel marcado `f4` esconderia que a intenção mudou. No terceiro ensaio o recibo é novo. Retirar 19 de quem tem 18 viola o limite de pontos (`23514`). A cada recusa comparamos a versão, a equipe e o total de cada linha. A consulta acima permite conferir também os recibos e as variações. Se você repetir `f4` com uma retirada de 19, esse pedido viola duas regras ao mesmo tempo. Para identificar o motivo da recusa, deixe apenas uma condição inválida em cada tentativa.

Uma tentativa recusada pode consumir um número da sequência do PostgreSQL. Exigimos que o diário permaneça igual, sem prometer que a próxima versão será contígua.

As duas tarefas de `Task.WhenAll` podem se sobrepor ou uma delas pode terminar antes da outra. O exercício verifica o resultado da repetição nos dois casos. Ele não mede o tempo de espera pela trava.

Observe a divisão entre `Diario` e `LerDiario`. O primeiro cuida da abertura e do fechamento da conexão. O segundo recebe uma conexão que já está aberta e lê os lançamentos a partir do corte. Na aula 14 vamos usar essa separação para terminar uma publicação mesmo com outros pedidos na fila.

## Por que o bloqueio vem antes da versão?

Sem coordenação, uma transação poderia receber o número 4 e demorar para confirmar. Outra recebe 5 e termina antes. Um reconstrutor que visse 5 e buscasse apenas números posteriores perderia 4. A sequência numérica sozinha não dá uma ordem de confirmação. Usaremos o mesmo bloqueio no instante final da reconstrução.

Somar o histórico de uma equipe para cada escrita e serializar todo o torneio limita a vazão. Em uma liga grande, avalie um acumulador atualizado na transação, partições por competição e uma fonte de mudanças com posição de confirmação confiável. Não divida o bloqueio sem rever a regra de retomada. A garantia que perderíamos aqui só faria falta muitos capítulos depois.

---

[Oito empates cabem numa página?](04%20-%20Oito%20empates%20cabem%20numa%20p%C3%A1gina.md) · [Sumário](Sum%C3%A1rio.md) · [A leitura que evita o banco](06%20-%20A%20leitura%20que%20evita%20o%20banco.md)
