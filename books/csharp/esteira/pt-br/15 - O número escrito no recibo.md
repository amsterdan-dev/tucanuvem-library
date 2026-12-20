# 15. O número escrito no recibo

O funcionário anotou “até a linha 1” e foi atender o telefone. Quando voltou, encontrou duas ofertas na mesa. A segunda já tinha sido conferida ou ainda estava esperando?

Queremos que essa situação seja impossível no banco após uma parada. A última posição registrada será o nosso marco de retomada. Para entendê-lo, complete a frase “todas as posições de 1 até aqui receberam uma decisão nesta remessa”. Se houver um buraco no meio, o maior número da tabela por si só não serve.

## Desenhe a fronteira

![A primeira transação confirma oferta e recibo. Ao falhar antes do segundo recibo, a transação seguinte desfaz a segunda oferta.](imagens/marco.png)

O recibo precisa identificar a feira, a origem dos dados e a última posição confirmada. Imagine que o fornecedor troque a ordem das linhas e mantenha o nome do arquivo. Pular o primeiro registro do arquivo novo com o recibo do antigo seria uma decisão sem fundamento. Nesta aula chamaremos as duas versões de A e B. Mais adiante calcularemos a identidade a partir dos próprios bytes.

Em `aulas/15.cs` faça `Ultima` devolver zero se ainda não houver recibo e rejeitar uma origem diferente. Em `Gravar` prepare as decisões antes de abrir a transação. A conferência usa só o lote e não ganha nada mantendo o banco ocupado enquanto trabalha.

```csharp
static partial class Esteira
{
    static async Task<int> Ultima(NpgsqlConnection db, int feira, string origem,
                                  CancellationToken token = default)
    {
        await using var cmd = new NpgsqlCommand(
            "SELECT origem, ultima FROM recibo WHERE feira=$1", db);
        cmd.Parameters.AddWithValue(feira);
        await using var leitor = await cmd.ExecuteReaderAsync(token);
        if (!await leitor.ReadAsync(token)) return 0;
        if (leitor.GetString(0) != origem) throw new InvalidDataException("outra remessa");
        return leitor.GetInt32(1);
    }

    static async Task Gravar(NpgsqlConnection db, int feira, string origem, Oferta[] lote,
                             CancellationToken token, bool cair = false, bool separar = false)
    {
        if (lote.Length == 0 || lote[0].Numero < 1) throw new InvalidDataException("ordem");
        for (int i = 1; i < lote.Length; i++)
            if (lote[i].Numero != (long)lote[i - 1].Numero + 1)
                throw new InvalidDataException("ordem");
        var estados = await Conferir(lote, token);
        await using var tx = await db.BeginTransactionAsync(token);
        await Copiar(db, feira, lote, estados, token);
        if (separar) await tx.CommitAsync(token);
        if (cair) throw new IOException("parada antes do recibo");
        const string sql = """
            INSERT INTO recibo(feira,origem,ultima)
            SELECT $1,$2,$3
            WHERE $4 = 0 OR EXISTS (
                SELECT 1 FROM recibo WHERE feira=$1 AND origem=$2 AND ultima=$4
            )
            ON CONFLICT (feira) DO UPDATE SET ultima=excluded.ultima
            WHERE recibo.origem=$2 AND recibo.ultima=$4
            """;
        await using var cmd = new NpgsqlCommand(sql, db);
        cmd.Parameters.AddWithValue(feira);
        cmd.Parameters.AddWithValue(origem);
        cmd.Parameters.AddWithValue(lote[^1].Numero);
        cmd.Parameters.AddWithValue(lote[0].Numero - 1);
        if (await cmd.ExecuteNonQueryAsync(token) != 1) throw new InvalidDataException("ordem");
        await tx.CommitAsync(token);
    }

    public static async Task Aula15(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Preparar(db);
        await using var observador = await Abrir();
        async Task Recusar(int marco, params Oferta[] salto)
        {
            try { await Gravar(db, 15, "A", salto, default); throw new Exception("aceitou salto"); }
            catch (InvalidDataException e) when (e.Message == "ordem") {}
            if (await Ultima(observador, 15, "A") != marco || await Contar(observador, 15) != marco)
                throw new Exception("salto gravado");
        }
        await Recusar(0, new Oferta(2, 790, 6));
        await Recusar(0, new(1, 790, 6), new(3, 890, 2));
        await Gravar(db, 15, "A", [new(1, 790, 6)], default);
        await Recusar(1, new Oferta(3, 890, 2));
        try { await Gravar(db, 15, "A", [new(2, -1, 3)], default, true, erro); }
        catch (IOException e) when (e.Message == "parada antes do recibo") {}
        await using var outro = await Abrir();
        int ultima = await Ultima(outro, 15, "A");
        long total = await Contar(outro, 15);
        Console.WriteLine($"marco={ultima} gravadas={total}");
        Exigir(ultima == 1 && total == 1, "marco separado");
        if (ultima < 2) await Gravar(outro, 15, "A", [new(2, -1, 3)], default);
        if (await Ultima(db, 15, "A") != 2 || await Contar(db, 15) != 2)
            throw new Exception("retomada");
        try { await Gravar(db, 15, "B", [new(3, 890, 2)], default); throw new Exception("gravação de B aceita"); }
        catch (InvalidDataException e) when (e.Message == "ordem") {}
        if (await Ultima(observador, 15, "A") != 2 || await Contar(observador, 15) != 2)
            throw new Exception("outra origem gravada");
        try { await Ultima(db, 15, "B"); throw new Exception("origem não verificada"); }
        catch (InvalidDataException e) when (e.Message == "outra remessa") {}
    }
}
```

## Por que o recibo tem uma condição

Para o lote que começa em 4.097, a última posição anterior precisa ser 4.096. `ON CONFLICT` encontra o recibo da feira se ele existir. O `WHERE` restringe a atualização à origem e ao marco esperados. Um comando que não alterou linha alguma não avançou o recibo. Nesse caso lançamos uma exceção antes da confirmação, desfazendo também a cópia. Experimente apagar o primeiro `WHERE` e o `EXISTS` inteiro. Se a primeira oferta for a de número 2, ainda não existe recibo com que entrar em conflito. O segundo `WHERE` nem chega a ser avaliado. O teste para em `aceitou salto`. Restaure as linhas.

O primeiro `WHERE` deixa passar o início de uma remessa (`$4 = 0`) ou uma continuação com recibo compatível. O segundo protege a atualização se já existir recibo. E o lote com as posições 1 e 3? Ele começa onde deveria e ainda assim deixaria um buraco. Para achá-lo, comparamos vizinhos antes da cópia. Em cada recusa, uma conexão à parte confere tanto a contagem quanto o marco. No próximo capítulo a leitura também verificará a sequência, inclusive o trecho que pulou na retomada.

A chave primária em `(feira, numero)` protege cada posição contra uma segunda inserção. Ela sozinha não explica se uma repetição tem o mesmo conteúdo. Por isso usamos a identidade da remessa como outra condição.

```bash
docker compose run --rm -T dev bash montar 15 aula
docker compose run --rm -T dev bash montar 15 erro

./m aula 15
./m erro 15
docker compose run --rm -T dev bash validar 15
```

Depois do primeiro lote, a aula interrompe o segundo exatamente entre o envio e o recibo. O defeito confirma só a cópia. A outra conexão lê `marco=1 gravadas=2`. Na execução correta ambos marcam um. Repare que a linha impressa descreve o momento da parada. O restante do teste repete a segunda posição e verifica que as duas ficaram registradas.

```bash
./m sql -c 'SELECT feira, origem, ultima FROM recibo'
./m sql -c 'SELECT numero, aceita FROM ofertas ORDER BY numero'
```

Se o arquivo A parou em 2, por que não aceitar a posição 3 de B? As duas sequências podem numerar ofertas diferentes. Tente gravar a terceira posição de B, além de consultar o recibo com a origem errada. Observe pela outra conexão. Precisamos continuar vendo duas ofertas e o marco 2 de A. A linha que a cópia já enviou ao banco deve desaparecer junto com a tentativa recusada.

## E se ninguém ouvir a resposta

Uma queda da conexão no instante do `CommitAsync` pode deixar o cliente em dúvida sobre o resultado. Tratar toda exceção como prova de reversão transforma essa dúvida em risco de repetição. Reabra uma conexão, confira a origem e o recibo e continue a partir do que está visível. Nossa exceção simulada acontece antes da confirmação. Uma falha de rede real durante a confirmação exige um ensaio adicional.

**Problema para levar.** Uma nota fiscal também dispara um e-mail. Anotar o marco junto da nota garante o envio único do e-mail?

**Resposta.** O servidor de e-mail está fora desta transação. Podemos registrar a intenção de enviar no mesmo banco e cuidar da repetição no entregador. Essa é uma ponte para o projeto Avisos. Aqui vamos manter toda a decisão durável dentro do PostgreSQL.

---

[Até onde chegou a gravação](14%20-%20At%C3%A9%20onde%20chegou%20a%20grava%C3%A7%C3%A3o.md) · [Sumário](Sum%C3%A1rio.md) · [Da linha ao lote confirmado](16%20-%20Da%20linha%20ao%20lote%20confirmado.md)
