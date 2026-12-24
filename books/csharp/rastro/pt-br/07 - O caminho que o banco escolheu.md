# 7. O caminho que o banco escolheu

A tela de uma transportadora precisa de seis mensagens recentes e o diário já tem doze mil linhas novas. Quanto trabalho o banco faz para encontrar as seis?

Uma tabela pode ser percorrida inteira ou acessada por um índice. O índice mantém chaves em uma organização que favorece certas perguntas. Acelerar uma leitura custa novas estruturas, mais bytes gravados por inserção e manutenção. A ordem das colunas é uma decisão sobre quais buscas queremos favorecer.

Criamos um índice começando pela carga, depois instante descendente e id. O gerador SQL põe seis amostras em cada grupo. `analyze` atualiza estatísticas para o planejador. `explain analyze` executa a leitura e descreve a árvore. Leia do acesso às linhas até o nó superior. Compare `Plan Rows` com `Actual Rows` e diferencie blocos encontrados no cache do banco de blocos lidos.

### Arquivo `aulas/07Plano.cs`

```csharp
public sealed class Plano() : Etapa(7, "6", "12")
{
    public override string Sql => """
        create index if not exists busca_diario on diario(carga,instante desc,id collate "C" desc)
        """;

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        await db.Mudar("""
            insert into diario(id,carga,instante,ponto,decimos)
            select 'pl/'||i,'PL'||(i%2000),now()+i*interval '1 minute','via',50
            from generate_series(0,11999) i
            """);
        await db.Mudar("analyze diario");
        var filtro=risco ? "carga in ('PL9','PL99')" : "carga='PL9'";
        var consulta="select id from diario where "+filtro+" order by instante desc";
        var json=await db.Ler("explain (analyze,buffers,format json) "+consulta);
        Console.WriteLine(json);
        await using var c=await db.Abrir();
        await using var cmd=Banco.Comando(c,consulta);
        await using var leitor=await cmd.ExecuteReaderAsync();
        var ids=new List<string>();
        while (await leitor.ReadAsync()) ids.Add(leitor.GetString(0));
        Console.WriteLine($"do mais novo ao mais antigo: {string.Join(",",ids)}");
        var esperados=Enumerable.Range(0,12000)
            .Where(i => i%2000==9 || (risco && i%2000==99))
            .Reverse().Select(i => $"pl/{i}");
        Mesa.Exigir(ids.SequenceEqual(esperados),"ordem das leituras");
        using var doc=JsonDocument.Parse(json);
        return doc.RootElement[0].GetProperty("Plan").GetProperty("Actual Rows").GetDecimal().ToString("0.##",System.Globalization.CultureInfo.InvariantCulture);
    }
}
```

## O que observar

Compare também a linha `do mais novo ao mais antigo`. A carga PL9 aparece quando o resto da divisão de `i` por 2.000 é 9. Os seis números, do maior para o menor, são 10009, 8009, 6009, 4009, 2009 e 9. Executamos o mesmo texto SQL outra vez e lemos as linhas na ordem de chegada ao cliente. A sequência esperada é calculada a partir dos números usados para gerar as linhas. Com duas cargas, inclua também o resto 99. Por que seria perigoso ordenar outra vez os resultados antes de comparar? Até uma consulta invertida poderia parecer correta. O ensaio usa dados parados entre as duas execuções. Se a leitura ficar mais rápida depois de mudar o índice, mas as chaves não forem as previstas, ainda não demonstramos uma melhoria.

O topo deve devolver seis linhas e, para duas cargas, doze. A versão do PostgreSQL usada pode imprimir `6.00` no JSON. O código lê decimal e formata o resultado sem zeros supérfluos. Não há asserção sobre o nome do nó. Uma tabela pequena ou uma chave frequente pode favorecer uma varredura. O filtro é escolhido entre dois textos fixos de laboratório. Não concatene filtros vindos do usuário.

```bash
docker compose run --rm -T dev bash montar aula 07
docker compose run --rm -T dev bash montar erro 07
docker compose run --rm -T dev bash montar aula 07
```

```text
07 OK | 6 | alvo 6
07 DIVERGIU | 12 | alvo 6
07 OK | 6 | alvo 6
```

Com o atalho, rode `./m aula 07`, depois `./m erro 07` (saída 42) e novamente `./m aula 07`.

## Agora é com você

Guarde `aulas/07Plano.cs` como `../07Plano.bak`, fora das fontes. No arquivo original, remova apenas a propriedade `Sql` da aula 7, desde a declaração até o fim da cadeia multilinha. Rode `./m aula 07` e compare plano e quantidade com a saída anterior. Restaure o arquivo original a partir do backup. O que precisa permanecer igual?

## Uma forma de conferir

O conjunto lógico de linhas e sua ordem por instante devem permanecer. Procure um acesso sequencial e uma possível ordenação adicional. Não conclua que o índice é melhor por uma execução. Repita com dados maiores e meça também a escrita e o espaço consumido. Restaure o arquivo ao terminar.

[Como ler um plano de consulta](https://www.postgresql.org/docs/18/using-explain.html) · [Páginas de uma árvore B do PostgreSQL](https://www.postgresql.org/docs/18/btree.html)

---

[Dois mil caminhões em uma mesa](06%20-%20Dois%20mil%20caminh%C3%B5es%20em%20uma%20mesa.md) · [Sumário](Sum%C3%A1rio.md) · [Uma estrada de linhas](08%20-%20Uma%20estrada%20de%20linhas.md)
