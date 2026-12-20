# 9. Gravar a decisão antes de anunciá-la

A luz acabou entre anotar o quarto no cadastro e avisar a viação. Quando o hotel voltou, a reserva estava lá. Ninguém sabia se o pedido tinha saído. O que o turno da noite deveria procurar para conseguir continuar?

Uma lista de mensagens a enviar, gravada junto com a reserva, permite responder sem reconstruir a intenção pela memória de alguém. Chamamos essa lista de caixa de saída transacional, ou [transactional outbox](https://microservices.io/patterns/data/transactional-outbox.html).

## Compare as ordens possíveis

| Ordem | Ponto de falha | Resultado |
| --- | --- | --- |
| Confirmar e depois publicar | Depois da confirmação | Quarto sem aviso |
| Publicar antes de confirmar | Depois do aviso | A viação pode agir por um quarto inexistente |
| Gravar reserva e intenção juntas | Depois da confirmação | Um trabalho pendente recuperável |

A terceira ordem cria uma tarefa nova. Um publicador precisa buscar o trabalho pendente, publicar e marcar a linha como enviada. Como o banco e a fila são sistemas diferentes, ainda há um intervalo entre o envio aceito e a atualização da linha.

## Abra o intervalo de propósito

Em `aulas/09.cs` registre a intenção e a reserva na mesma transação. Na primeira passagem, pule a marcação depois de enviar. Na segunda passagem, leia a linha novamente. Acabamos de simular a perda da confirmação local sem derrubar o servidor.

```csharp
static partial class Viagem
{
    static async Task ReservarEAnunciar()
    {
        await using var db = await Abrir("hotel");
        await Alterar(db, "CREATE TABLE IF NOT EXISTS saida(id text PRIMARY KEY, enviado bool); TRUNCATE saida");
        await using var tx = await db.BeginTransactionAsync();
        await Alterar(db, "INSERT INTO mov VALUES ('V7','reservado')");
        await Alterar(db, "INSERT INTO saida VALUES ('V7',false)");
        await tx.CommitAsync();
    }

    public static async Task Aula09(bool erro, string[] args)
    {
        await Preparar();
        await ReservarEAnunciar();
        const string fila = "viagem.saida";
        await Trocar(fila, async c =>
        {
            await using var db = await Abrir("hotel");
            await using var observador = await Abrir("hotel");
            async Task Conferir(bool enviado)
            {
                if (await Valor(observador, "SELECT estado FROM mov WHERE id='V7'") is not "reservado")
                    throw new Exception("aviso sem reserva");
                var marca = await Valor(observador, "SELECT enviado FROM saida WHERE id='V7'");
                var pendentes = await Valor(observador, "SELECT count(*) FROM saida WHERE NOT enviado");
                if (marca is not bool atual || atual != enviado || (long)pendentes! != (enviado ? 0L : 1L))
                    throw new Exception("saída inconsistente");
            }
            await Conferir(false);
            for (int turno = 1; turno <= 2; turno++)
            {
                var id = (string)(await Valor(db, "SELECT id FROM saida WHERE NOT enviado"))!;
                await Enviar(c, fila, id);
                if (turno == 1) { await Conferir(false); continue; }
                if (await Alterar(db, "UPDATE saida SET enviado=true WHERE id=$1 AND NOT enviado", id) != 1)
                    throw new Exception("sem baixa");
                await Conferir(true);
            }
            int efeitos = 0;
            for (int n = 0; n < 2; n++)
            {
                var aviso = await c.BasicGetAsync(fila, false) ?? throw new Exception("sem aviso");
                string id = Encoding.UTF8.GetString(aviso.Body.Span);
                if (await Iniciar("onibus", erro ? id + n : id, "emitida")) efeitos++;
                await c.BasicAckAsync(aviso.DeliveryTag, false);
            }
            Console.WriteLine($"avisos=2 efeitos={efeitos}");
            Exigir(efeitos == 1 && await Estado("onibus", "V7") == "emitida", "duas emissões");
        });
    }
}
```

```bash
docker compose run --rm -T dev bash montar 09 aula
docker compose run --rm -T dev bash montar 09 erro

./m aula 09
./m erro 09
docker compose run --rm -T dev bash validar 09
```

A fila recebeu duas publicações. Cada uma pode aparecer ao consumidor como uma entrega inicial. `Iniciar` usa a chave da viagem na tabela de emissão. A primeira inclusão produz um efeito, a segunda encontra o mesmo identificador e afeta zero linhas. `avisos=2 efeitos=1` conta exatamente o que o compromisso exige.

No defeito, a posição de leitura vira parte da identidade. Observe como fica fácil gerar dois bilhetes com chaves válidas. A duplicidade está no significado comercial, fora do alcance de uma restrição que compara identificadores diferentes.

## Ainda falta alguma coisa para o hotel enviar?

A viação pode ter emitido uma só passagem e, mesmo assim, o hotel estar enviando o mesmo pedido para sempre. Abra outra conexão. Antes da primeira publicação e depois do corte, ela vê uma pendência. Depois da segunda publicação, espera a linha de V7 marcada e nenhuma pendência. Comente o bloco que faz o `UPDATE` e confira que `Conferir(true)` denuncia a diferença. Restaure o bloco.

## Descubra o limite da chave

Uma viagem com ida e volta pode precisar de duas emissões. Usar apenas V7 passaria a bloquear a volta. Escolha uma identidade para cada operação lógica, como viagem, trecho e versão da emissão. Se o efeito exigir alterar várias tabelas, grave um registro de entrada processada e a alteração de negócio na mesma transação. Confirme a entrega depois do commit.

Nossa prova tem um único publicador e uma linha pendente. Com vários publicadores, uma consulta de trabalho pode usar [bloqueio com SKIP LOCKED](https://www.postgresql.org/docs/18/sql-select.html) para evitar esperar por itens que outro processo selecionou. Limite o tempo em que uma linha fica reservada. Um envio concluído antes do vencimento da reserva ainda pode ser repetido depois de uma falha. Preserve a proteção no consumidor.

Leve a ideia para uma farmácia. Separar o mesmo medicamento duas vezes é um risco. Recusar a segunda caixa de uma receita legítima também. A próxima decisão é descobrir quem deve receber cada fato e quando uma negativa precisa desfazer um compromisso anterior.

---

[Uma mensagem que espera pelo leitor](08%20-%20Uma%20mensagem%20que%20espera%20pelo%20leitor.md) · [Sumário](Sum%C3%A1rio.md) · [Quando todos reagem a um fato](10%20-%20Quando%20todos%20reagem%20a%20um%20fato.md)
