# 24. O número dois chegou primeiro

A central recebe dois registros. A primeira sessão obtém o número 1 e para antes de confirmar. A segunda obtém o 2 e termina. O leitor marca 2 como último trabalho visto. Qual será a próxima leitura?

Uma sequência entrega números. O banco decide visibilidade por transação. Confundir os dois pode perder mensagens sem perder uma única linha do banco. O problema se esconde em testes com apenas um produtor. Vamos manter duas sessões em uma ordem controlada.

![A sequência numérica não acompanha as confirmações. A linha 1 se torna visível quando o leitor já passou por sua posição.](imagens/aula24.png)

A sequência numérica não acompanha as confirmações. A linha 1 se torna visível quando o leitor já passou por sua posição.

A primeira conexão inclui A numa transação aberta. O auxiliar `Banco` obtém outra conexão para incluir B e confirmar. No esquema novo, o maior número visível é 2. Marcamos B como visto e só então confirmamos A. Em cada execução o programa escolhe uma única pergunta para fechar a conta. No controle, quantas mensagens ainda estão por ler? Na variação, quantas têm número maior que 2? Compare o segundo número de cada saída. As duas execuções começam em esquemas novos e repetem a mesma ordem de confirmações.

### Arquivo `aulas/24Lacuna.cs`

```csharp
public sealed class Lacuna() : Etapa(24, "2,1", "2,0")
{
    public override string Sql => """
        create table if not exists correio(
            seq bigint generated always as identity primary key,
            texto text not null, visto boolean not null default false)
        """;

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        await using var c=await db.Abrir();
        await using var t=await c.BeginTransactionAsync();
        await using var cmd=Banco.Comando(c,"insert into correio(texto) values('A')");
        await cmd.ExecuteNonQueryAsync();
        await db.Mudar("insert into correio(texto) values('B')");
        var ultimo=long.Parse(await db.Ler("select max(seq) from correio"));
        await db.Mudar("update correio set visto=true where texto='B'");
        await t.CommitAsync();
        var n=risco?await db.Ler("select count(*) from correio where seq>$1",ultimo)
            :await db.Ler("select count(*) from correio where not visto");
        return $"{ultimo},{n}";
    }
}
```

## Na bancada

O 2 à esquerda mostra até onde o leitor avançou quando A ainda estava invisível. À direita, o 1 do controle representa A. O zero da variação só diz que nenhum registro passou do número 2. Ninguém apagou A. Foi a pergunta que a deixou de fora.

Por que não esperar até que todos os números menores apareçam? Uma transação pode obter um número e depois desistir da gravação. A lacuna poderia durar para sempre, paralisando o leitor. Usamos a tabela `correio` para isolar essa ordem das confirmações. Na fila do projeto, procure o trabalho que ainda precisa ser feito.

```bash
docker compose run --rm -T dev bash montar aula 24
docker compose run --rm -T dev bash montar erro 24
docker compose run --rm -T dev bash montar aula 24
```

```text
24 OK | 2,1 | alvo 2,1
24 DIVERGIU | 2,0 | alvo 2,1
24 OK | 2,1 | alvo 2,1
```

Com o atalho, rode `./m aula 24`, depois `./m erro 24` (saída 42) e novamente `./m aula 24`.

## Agora é com você

Se a tarefa precisa ser concluída uma vez por destinatário, um campo visto ainda serve?

## Uma forma de conferir

Um campo único não diferencia destinatários. Use uma relação de entregas com chave de mensagem e destino, ou um mecanismo de posições em um diário que realmente assegure a ordem de publicação. Identifique qual garantia o sistema de transporte fornece antes de aplicar uma otimização de leitura.

[O que outra transação consegue ver](https://www.postgresql.org/docs/18/transaction-iso.html) · [O efeito de SKIP LOCKED](https://www.postgresql.org/docs/18/sql-select.html) · [Quando a sequência avança](https://www.postgresql.org/docs/18/functions-sequence.html)

---

[Um líder antigo acorda](23%20-%20Um%20l%C3%ADder%20antigo%20acorda.md) · [Sumário](Sum%C3%A1rio.md) · [A fila que cabe no bolso](25%20-%20A%20fila%20que%20cabe%20no%20bolso.md)
