# 14. Uma candidata que dispensa o texto

O turno atualizou seu programa. Agora ele quer escrever `entregue` por extenso. A tela antiga ainda lê E. Qual dos dois valores deve nascer primeiro na próxima entrega?

Faça uma experiência mental com a ponte atual. O gravador escreve `entregue` na ficha 42. O gatilho encontra o velho P e calcula `pronta` por cima da alteração. O banco devolve que uma linha foi atingida. O programa anuncia sucesso e o cliente continua autorizado. A ordem em que mudamos os componentes pode tornar enganoso um 204 perfeitamente válido.

## Troque o responsável pela decisão

Até aqui derivamos o estado do selo. Vamos inverter a direção uma única vez. Exija uma pausa coordenada dos escritores antigos. Aguarde as operações pendentes, confirme a versão de cada consumidor e coloque o novo gravador em uso após instalar a nova função. Nossa bancada executa a passagem em sequência e não demonstra uma troca distribuída sem pausa.

No arquivo `aulas/14.cs`, crie uma baixa que só precise de `estado`. Reaproveite a condição que protege a disputa. A nova função mantém o selo para leitura e recusa uma tentativa de mudar diretamente seu valor. Teste um turno atrasado tentando gravar L depois da entrega.

```csharp
static partial class Legado
{
    static async Task Inverter(NpgsqlConnection db)
    {
        await Alterar(db,"""
            create or replace function espelhar() returns trigger
            language plpgsql as $$
            begin
              if tg_op = 'UPDATE' then
                if new.selo is distinct from old.selo then
                  raise exception 'turno antigo' using errcode='55000';
                end if;
              elsif new.selo is not null then
                raise exception 'inserção antiga' using errcode='55000';
              end if;
              new.selo := case new.estado when 'lavando' then 'L'
                when 'pronta' then 'P' when 'entregue' then 'E' end;
              return new;
            end $$;
            """);
    }

    static async Task<int> Baixar(int id, Encontro? ponto = null)
    {
        await using var db = await Abrir();
        if (ponto != null)
        {
            if (await Estado(db,id) != "pronta") return 409;
            await ponto.Esperar();
        }
        return await Alterar(db,"""
            update ficha set estado='entregue' where id=$1 and estado='pronta'
            """,id) == 1 ? 204 : 409;
    }

    public static async Task Aula14(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Migrar(db);
        if (!erro) await Inverter(db);
        int resposta = await Baixar(42);
        var visto = await Anterior(42);
        string tardio = await Codigo(() => Turno(42,"L"));
        Console.WriteLine($"baixa={resposta} leitura antiga={visto.Corpo} turno={tardio}");
        Exigir(resposta == 204 && visto == Nao && tardio == "55000" &&
            await Estado(db,42) == "entregue" && await Baixar(42) == 409, "proteger a nova autoridade de escrita");

        await using (var tx = await db.BeginTransactionAsync())
        {
            await Alterar(db,"insert into ficha(id,estado) values(46,'pronta')");
            Exigir(await Valor(db,"select selo from ficha where id=46") as string == "P",
                "traduzir a primeira gravação");
            string antigo = await Codigo(() => Alterar(db,"insert into ficha(id,selo) values(47,'P')"));
            Exigir(antigo == "55000","recusar inclusão com selo");
            await tx.RollbackAsync();
        }
        if (await Baixar(41) != 409 || await Estado(db,41) != "lavando")
            throw new Exception("a 41 ainda está na lavagem");
        var junto = new Encontro();
        var dueto = await Task.WhenAll(Baixar(45,junto), Baixar(45,junto));
        Array.Sort(dueto);
        Console.WriteLine($"gravador novo={string.Join(",",dueto)}");
        Exigir(dueto.SequenceEqual([204,409]) && await Estado(db,45) == "entregue" &&
            await Anterior(45) == Nao && (long)(await Valor(db,"select count(*) from ficha"))! == 5,
            "dar baixa uma única vez pela nova coluna");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 14 aula
docker compose run --rm -T dev bash montar 14 erro

./m aula 14
./m erro 14
docker compose run --rm -T dev bash validar 14
```

Na ordem correta vemos `baixa=204 leitura antiga=NAO turno=55000`. Escolhemos explicitamente o código `55000` para a recusa pelo gatilho. No erro a baixa também retorna 204. A leitura antiga entrega a pista decisiva ao responder SIM. A escrita tardia ainda é aceita. Uma contagem de sucessos HTTP não revelaria a perda.

Abra uma ficha nova usando apenas o estado. Antes de confirmar, procure o P que a ponte gerou na 46. A tentativa de criar a 47 pelo caminho antigo aborta a transação com `55000`. Ao desfazer o ensaio, a 46 também desaparece. Devem sobrar cinco fichas.

Tente também a peça 41. Se a condição apenas excluísse as peças entregues, uma peça ainda na lavagem poderia sair do balcão antes de ficar pronta. Procure o conflito e releia `lavando`. Agora dispute a 45. Só o teste fornece `ponto` e reúne as duas conexões após ambas terem visto a peça pronta. Quando elas se soltam, onde o banco decide se ainda pode dar baixa? Retire a condição de estado do `update` uma vez e procure a segunda autorização indevida. Restaure-a antes de prosseguir.

## Qual compatibilidade ainda existe

A função instalada por [CREATE OR REPLACE FUNCTION no fluxo de gatilhos](https://www.postgresql.org/docs/18/sql-createtrigger.html) passa a produzir a forma canônica de cada letra. Se o selo original era `[P ]`, reconstituir P preserva o significado para a consulta. Um exportador que dependesse da largura não teria essa garantia. O mecanismo também não bloqueia a atribuição de um selo idêntico ao anterior. Ele protege contra mudança do valor. Controle de acesso exige privilégios próprios e retirada das credenciais antigas.

Atualize o caderno. Ainda podemos ler o caminho antigo. Não podemos simplesmente religar o gravador antigo. Para voltar a escrever pelo selo seria necessário suspender o novo, conferir que todas as situações ainda têm letra e restabelecer a função anterior com testes. Em reservas, acrescentar um estado como “aguarda pagamento” sem equivalente fecharia essa saída antes mesmo de remover uma coluna.

---

[O botão de volta e a entrega de hoje](13%20-%20O%20bot%C3%A3o%20de%20volta%20e%20a%20entrega%20de%20hoje.md) · [Sumário](Sum%C3%A1rio.md) · [A última consulta da versão anterior](15%20-%20A%20%C3%BAltima%20consulta%20da%20vers%C3%A3o%20anterior.md)
