# 7. Quando o turno antigo grava de novo

Imagine que você terminou de converter a ficha 41 às oito. Às oito e um o turno anota que a peça ficou pronta. Se só a letra mudar, qual consulta vai mandar o cliente esperar?

Começar pelo preenchimento histórico deixa uma janela aberta para o atraso. Inverta a ordem. Primeiro garanta que cada alteração nova carregue a informação que o próximo programa precisará ler. Depois cuide do passado.

![O banco deriva o estado antes de gravar cada linha. Valores sem tradução continuam nulos.](imagens/ponte.png)

## Uma escrita, duas representações

A segunda seta do nosso mapa explica a escolha. O turno usa SQL diretamente. Uma segunda chamada feita dentro da API não alcançaria esse caminho. Vamos instalar no PostgreSQL uma função acionada antes da gravação de cada linha. Esse mecanismo se chama *trigger* ou gatilho. Consulte o [momento de execução dos gatilhos](https://www.postgresql.org/docs/18/sql-createtrigger.html).

Em `aulas/07.cs`, escreva a tradução SQL. Divida o trabalho em uma função sobre texto e outra que recebe a linha a ser gravada. Em uma função de gatilho, `NEW` representa a nova linha. Modificá-la antes da escrita evita disparar outro `UPDATE` da própria tabela.

```csharp
static partial class Legado
{
    static async Task Ponte(NpgsqlConnection db)
    {
        await Alterar(db,"""
            create or replace function decifrar(text) returns text
            language sql immutable as $$
              select case rtrim($1,' ') when 'L' then 'lavando'
                when 'P' then 'pronta' when 'E' then 'entregue' end
            $$;
            create or replace function espelhar() returns trigger
            language plpgsql as $$
            begin
              new.estado := decifrar(new.selo);
              if tg_op = 'UPDATE' then
                if decifrar(old.selo) = 'entregue' and new.estado is distinct from 'entregue' then
                  raise exception 'peça já entregue' using errcode='23514';
                end if;
              end if;
              return new;
            end $$;
            create trigger manter before insert or update on ficha
              for each row execute function espelhar();
            """);
    }

    static async Task<string?> Estado(NpgsqlConnection db, int id) =>
        await Valor(db,"select estado from ficha where id=$1",id) as string;

    public static async Task Aula07(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Preparar(db);
        await Expandir(db);
        if (!erro)
        {
            await Ponte(db);
            foreach (var selo in new[] { "L ", "P  ", "E ", " P", "X" })
                Exigir((await Valor(db,"select decifrar($1)",selo) as string) == Traduzir(selo),
                    "traduzir as mesmas etiquetas em SQL e C#");
        }
        await Turno(41,"P ");
        var gravado = await Estado(db,41);
        await using var tx = await db.BeginTransactionAsync();
        await Alterar(db,"update ficha set selo='E' where id=41");
        var interno = await Estado(db,41);
        var fora = await Anterior(41);
        await tx.RollbackAsync();
        var final = await Estado(db,41);
        Console.WriteLine($"{gravado} -> {interno} fora={fora.Corpo} -> {final}");
        if (erro && (gravado != null || interno != null || final != null || fora != Sim || await Anterior(41) != Sim))
            throw new Exception("controle da transação sem ponte");
        Exigir(gravado == "pronta" && interno == "entregue" && fora == Sim &&
            final == "pronta" && await Anterior(41) == Sim, "refletir somente gravações confirmadas");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 07 aula
docker compose run --rm -T dev bash montar 07 erro

./m aula 07
./m erro 07
docker compose run --rm -T dev bash validar 07
```

Leia a sequência em voz alta. A conexão do turno confirma P. Na conexão da aula mudamos a letra para E dentro de uma transação aberta. Essa conexão enxerga `entregue`. A consulta de fora ainda responde SIM. Depois do cancelamento o estado observado volta a `pronta`. O banco desfez as duas representações juntas.

Sem a ponte, o texto muda sozinho. Observe os espaços vazios na impressão do estado nulo. A rota antiga ainda funciona. É por isso que o teste abre outra conexão e confere os dois campos antes de aceitar a instalação.

E se a anotação de que uma peça ficou pronta chegar depois da entrega? Para esta lavanderia, uma ficha acompanha uma única passagem pela loja. Uma nova lavagem ganha outra ficha. Na atualização, olhe a letra que estava gravada. Mesmo antes de preencher todos os estados, um E já impede a volta para P ou L. Escolhemos o código `23514` para sinalizar a violação. Ainda é possível escrever E sobre E. No capítulo 12 você vai ver por que isso importa quando dois atendentes autorizam uma retirada.

## O preço da escolha

Agora há duas implementações do significado de um selo. `rtrim` recebe explicitamente um espaço comum. Não trate tabulação como equivalente sem consultar a equipe. Compare a função SQL com os registros da tabela do capítulo 5. Antes de escrever na 41, a prova passa as mesmas cinco etiquetas pelas duas funções. Para `[ P]` e `[X]`, as duas devem devolver um valor nulo. A comparação detecta uma mudança feita de um lado só.

```bash
./m aula 07
./m sql -c "select id, decifrar(selo), estado from ficha order by id"
```

Apenas a linha tocada nesta aula ganhou estado persistido. As demais aguardam o trabalho do próximo capítulo. Se uma equipe controla todos os gravadores, gerar as duas colunas no mesmo comando da aplicação pode ser mais visível. No caso de um pagamento, escrever em dois bancos distintos exigiria outra discussão. Uma transação desta tabela não desfaz uma chamada externa.

---

[Uma coluna que ainda pode faltar](06%20-%20Uma%20coluna%20que%20ainda%20pode%20faltar.md) · [Sumário](Sum%C3%A1rio.md) · [As fichas que ficaram para trás](08%20-%20As%20fichas%20que%20ficaram%20para%20tr%C3%A1s.md)
