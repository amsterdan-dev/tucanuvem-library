# 9. O caso que precisa de uma pessoa

Joana volta com o registro da máquina. A peça 44 está na lavagem. O atendente havia começado a preparar uma etiqueta e parado no meio. Pela primeira vez temos motivo para substituir o selo duvidoso por L.

Há uma armadilha nessa boa notícia. Entre a conferência e a correção alguém pode ter concluído a peça. Se você atualizar apenas pelo número, poderá devolver uma roupa pronta à lista de lavagem.

## Corrija a ficha que foi investigada

No arquivo `aulas/09.cs`, faça a correção depender do número, do selo exato e da lacuna. Exija uma linha alterada. Zero pede outra investigação. A correção é uma decisão específica sobre uma ficha fictícia. A regra para os demais espaços à esquerda continua aberta. O filtro só enxerga os valores atuais. Se o turno trocar a etiqueta por X e depois repuser `[ P]`, a linha volta a cumprir as condições. Para distinguir essas ocorrências seria preciso conferir também uma versão da ficha ou retomar a decisão com Joana.

Depois valide os valores conhecidos, confira o vínculo com o selo e exija preenchimento. Tente instalar a última regra antes de corrigir a 44. Observe qual etapa perde a garantia.

```csharp
static partial class Legado
{
    static async Task ExigirEstado(NpgsqlConnection db)
    {
        await Alterar(db,"""
            alter table ficha validate constraint conhecido;
            alter table ficha add constraint corresponde
              check (estado is not distinct from decifrar(selo)) not valid;
            alter table ficha validate constraint corresponde;
            alter table ficha alter column estado set not null;
            """);
    }

    static Task<int> Corrigir44(NpgsqlConnection db) =>
        Alterar(db,"""
            update ficha set selo='L' where id=44 and selo=' P' and estado is null
            """);

    static async Task Conferir44(NpgsqlConnection db)
    {
        Exigir(await Corrigir44(db) == 1,"conferir o registro original da 44");
    }

    static async Task Migrar(NpgsqlConnection db)
    {
        await Iniciar(db);
        await Varrer(db);
        await Conferir44(db);
        await ExigirEstado(db);
    }

    public static async Task Aula09(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Iniciar(db);
        await Varrer(db);
        await Turno(44,"X");
        int desconhecida = await Corrigir44(db);
        Console.WriteLine($"outra pendência corrigida={desconhecida}");
        Exigir(desconhecida == 0 && await Estado(db,44) is null &&
            await Valor(db,"select selo from ficha where id=44") is "X",
            "preservar até uma mudança sem tradução");
        await Turno(44,"P");
        int corrigidas = await Corrigir44(db);
        Console.WriteLine($"correção atrasada={corrigidas}");
        Exigir(corrigidas == 0 && await Estado(db,44) == "pronta" && await Anterior(44) == Sim,
            "preservar uma decisão posterior à varredura");

        await Iniciar(db);
        await Varrer(db);
        if (!erro) await Conferir44(db);
        var fechamento = await Codigo(() => ExigirEstado(db));
        var turno = await Codigo(() => Turno(41,"X"));
        Console.WriteLine($"restrição={fechamento} selo estranho={turno}");
        if (erro && (fechamento != "23502" || turno != "aceito" || await Pendentes(db) != 2))
            throw new Exception("controle do fechamento pendente");
        if (!erro)
            Exigir(await Valor(db,"""
                select count(*) = 2 and bool_and(convalidated) from pg_constraint
                where conrelid = 'ficha'::regclass and conname in ('conhecido','corresponde')
                """) is true, "validar as duas restrições para as fichas anteriores");
        Exigir(fechamento == "aceito" && turno == "23502" &&
            await Estado(db,44) == "lavando" && await Pendentes(db) == 0, "comprovar a exceção antes de exigir o estado");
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

Na primeira rodada, o turno grava X. O estado continua nulo. Veja `outra pendência corrigida=0`. O selo exato evitou que a correção da etiqueta antiga apagasse a nova dúvida. Depois o turno confirma em outra conexão que a 44 já está pronta. Por que a tela diz `correção atrasada=0`? Tentar impor o parecer anterior apagaria uma notícia mais recente. Zero é uma boa razão para parar e investigar. A prova compara as duas leituras e recomeça com a ficha original. Só nessa segunda rodada esperamos corrigir uma linha.

Com a correção, o fechamento passa. O turno tenta gravar X na ficha 41. O gatilho não consegue traduzir. O campo nulo resulta no código `23502` e a instrução é rejeitada inteira. Sem a correção, o fechamento é que devolve `23502`. A tentativa de gravar X passa. Não use a mera presença de um erro como critério. Identifique quem falhou e por quê. Recusar uma escrita nova prova que as fichas anteriores também foram conferidas? A consulta a `pg_constraint` identifica a tabela e as duas regras pelo nome. Exigimos as duas linhas e o indicador `convalidated` verdadeiro em ambas. Em uma cópia, omita os dois `validate constraint`. O selo X ainda é recusado, mas o teste de validação do histórico falha.

## Duas perguntas diferentes sobre nulos

Na verificação de correspondência, um estado válido e uma tradução ausente precisam ser diferentes. Uma comparação com igualdade comum produziria desconhecido se um dos lados fosse nulo. Um `CHECK` pode aceitar isso. [IS NOT DISTINCT FROM](https://www.postgresql.org/docs/18/functions-comparison.html) considera dois nulos iguais e um nulo diferente de um valor. O `NOT NULL` adicional impede que fiquem ambos ausentes.

```bash
./m aula 09
./m sql -c "select id, '['||selo||']', estado from ficha order by id"
```

A 44 deve ter L. A 41 também continua com L. O texto que vinha com espaço à direita na 42 permanece preservado.

**Decisão de operação.** Passamos a rejeitar um selo que antes cabia no banco. Essa é uma alteração de contrato para os gravadores. Num sistema em uso, confirme o vocabulário com todos os turnos, ofereça tratamento de erro e monitore rejeições antes de endurecer a restrição. Se ainda existir um código legítimo sem tradução, adie a exigência. No histórico de inspeção mantenha a evidência, o responsável e a decisão. O laboratório usa o enunciado como evidência fictícia e não implementa um sistema de auditoria.

---

[As fichas que ficaram para trás](08%20-%20As%20fichas%20que%20ficaram%20para%20tr%C3%A1s.md) · [Sumário](Sum%C3%A1rio.md) · [Uma comparação que pode mentir](10%20-%20Uma%20compara%C3%A7%C3%A3o%20que%20pode%20mentir.md)
