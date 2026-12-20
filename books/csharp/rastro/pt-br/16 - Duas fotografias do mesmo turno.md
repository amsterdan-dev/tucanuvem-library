# 16. Duas fotografias do mesmo turno

O supervisor abre um relatório com zero atrasos. Enquanto ele imprime a primeira página, Nara registra uma ocorrência. A segunda página mostra uma linha. O relatório está certo?

Para o balcão, mostrar a informação mais recente a cada clique pode ser a escolha adequada. Para um documento que compara totais e detalhes, precisamos de um corte consistente. Uma transação dá contexto às leituras. O nível de isolamento determina quais mudanças de outras transações ficam visíveis.

![A escrita ocorre entre duas leituras da mesma transação. O isolamento define a visibilidade na última linha.](imagens/aula16.png)

A escrita ocorre entre duas leituras da mesma transação. O isolamento define a visibilidade na última linha.

O teste abre uma conexão e faz a primeira contagem. Uma segunda conexão grava e confirma a notícia de C16. O mesmo comando de contagem roda outra vez na primeira conexão, ainda dentro da transação. Em Read Committed, cada comando enxerga o que estava confirmado ao começar. Em Repeatable Read do PostgreSQL, as duas leituras usam o mesmo retrato.

### Arquivo `aulas/16Corte.cs`

```csharp
public sealed class Corte() : Etapa(16, "0,0", "0,1")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        await using var c=await db.Abrir();
        await using var t=await c.BeginTransactionAsync(risco ?
            System.Data.IsolationLevel.ReadCommitted : System.Data.IsolationLevel.RepeatableRead);
        await using var cmd=Banco.Comando(c,"select count(*) from diario where carga='C16'");
        var antes=await cmd.ExecuteScalarAsync();
        await Diario.Gravar(db,Relogio.Marco("corte","C16",800,"via"));
        var durante=await cmd.ExecuteScalarAsync();
        await t.CommitAsync();
        var depois=await db.Ler("select count(*) from diario where carga='C16'");
        Console.WriteLine($"após encerrar o relatório: {depois}");
        Mesa.Exigir(depois=="1","a segunda gravação não ficou visível");
        return $"{antes},{durante}";
    }
}
```

## Na bancada

Compare 0 e 0 com 0 e 1. A segunda combinação é adequada para uma tela que se atualiza. Ela contraria a finalidade particular do relatório. Manter retratos antigos por muito tempo também retarda o descarte de versões antigas de linhas pelo banco. Dê ao relatório uma duração limitada.

```bash
docker compose run --rm -T dev bash montar aula 16
docker compose run --rm -T dev bash montar erro 16
docker compose run --rm -T dev bash montar aula 16
```

```text
16 OK | 0,0 | alvo 0,0
16 DIVERGIU | 0,1 | alvo 0,0
16 OK | 0,0 | alvo 0,0
```

Com o atalho, rode `./m aula 16`, depois `./m erro 16` (saída 42) e novamente `./m aula 16`.

## Agora é com você

A segunda conexão ainda conseguiria confirmar a notícia enquanto o supervisor lê? Como verificar a existência depois do relatório?

## Uma forma de conferir

Sim. A leitura do exemplo não pede bloqueio de escrita para a linha nova. Veja a linha `após encerrar o relatório`. A confirmação explícita encerra o retrato antes de o método devolver o par de contagens. A nova consulta encontra uma notícia nos dois cenários. Ela precisa acontecer ali. Quando o processo terminar, o esquema de ensaio será removido e `./m sql` já não poderá consultá-lo. A estabilidade do retrato em uma transação não significa que a base inteira parou.

[O que outra transação consegue ver](https://www.postgresql.org/docs/18/transaction-iso.html)

---

[O contador que perde um caminhão](15%20-%20O%20contador%20que%20perde%20um%20caminh%C3%A3o.md) · [Sumário](Sum%C3%A1rio.md) · [A fronteira do meio-dia](17%20-%20A%20fronteira%20do%20meio-dia.md)
