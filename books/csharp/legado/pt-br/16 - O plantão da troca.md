# 16. O plantão da troca

Às oito, a lavanderia tinha duas peças prontas, uma entregue e duas que precisavam continuar na loja. No fim do turno, Joana afirma que entregou a 42 e depois a 41. Durante a troca, uma tela chegou a liberar uma peça que já tinha saído. É seguro abrir o balcão amanhã?

Você vai responder sem recriar o início do expediente entre uma operação e outra. Pode trocar o servidor. O banco tem de atravessar o plantão inteiro.

## Prepare as previsões antes de executar

No caderno, anote a situação das cinco peças ao final. A 41 fica pronta no decorrer do turno. A 44 passa pela conferência manual e permanece na lavagem. A 45 não foi buscada. Quantas peças devem aparecer como entregues? E quantas entregas novas foram feitas?

Em `aulas/16.cs`, chame a preparação apenas uma vez. Dê baixa na 42 pela rota protegida e introduza a consulta que confunde uma entrega com autorização. Exija prova de que o desvio ocorreu. Desligue a candidata e tente retirar de novo. No exercício de erro, omita o recuo.

Para a segunda metade, registre a conclusão da lavagem da 41 pelo último gravador antigo. Compare as respostas corrigidas antes de avançar. Inverta a escrita, instale o servidor novo e dê baixa na 41. Confira ainda pela consulta antiga. Só então retire a coluna e repita as verificações pelo mesmo servidor novo.

```csharp
static partial class Legado
{
    static async Task Incidente(bool voltar)
    {
        var painel = new Painel();
        painel.Ligar(true);
        await using var app = Servidor();
        Balcao(app,Escolher(painel.Ativa,async id => (await Par(id,true)).Sombra));
        app.MapPost("/retiradas/{id:int}", async (int id) => Results.StatusCode(await Retirar(id)));
        using var cliente = await Cliente(app);
        Exigir(await Pedir(cliente,42) == 204, "entregar a primeira peça");
        var alerta = await Desvios(true);
        Exigir(alerta.Contains(42) && await Ler(cliente,42) == Sim,"reproduzir o incidente");
        if (voltar) painel.Ligar(false);
        Console.WriteLine($"alerta={string.Join(",",alerta)} volta={(await Ler(cliente,42)).Corpo}");
        Exigir(await Ler(cliente,42) == Nao && await Pedir(cliente,42) == 409,
            "preservar as duas entregas do plantão");
    }

    public static async Task Aula16(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Migrar(db);
        await Incidente(!erro);
        await Turno(41,"P ");
        Exigir((await Desvios(false)).Length == 0,"comparar depois do conserto");
        await Inverter(db);
        await using var novo = Servidor();
        Atual(novo);
        using var tela = await Cliente(novo);
        Exigir(await Pedir(tela,41) == 204 && await Anterior(41) == Nao,
            "refletir a segunda entrega");
        await Contrair(db);
        var finais = await Diferencas(tela,[Nao,Nao,Nao,Nao,Sim,Ausente]);
        var linhas = (string)(await Valor(db,"""
            select string_agg(id||'='||estado,',' order by id) from ficha
            """))!;
        Console.WriteLine(linhas);
        Exigir(finais == 0 && await Pedir(tela,42) == 409 && await Pedir(tela,41) == 409 &&
            linhas == "41=entregue,42=entregue,43=entregue,44=lavando,45=pronta",
            "preservar as duas entregas do plantão");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 16 aula
docker compose run --rm -T dev bash montar 16 erro

./m aula 16
./m erro 16
docker compose run --rm -T dev bash validar 16
```

A comparação anuncia 42 e 43. Ambas já saíram. Apenas a 42 faz parte do grupo par. O alcance da falha na tela é menor que o conjunto de divergências encontrado nos bastidores. No erro lemos `volta=SIM` e interrompemos o plantão antes da retirada da coluna. No caminho recuperado lemos `volta=NAO`.

## Confira por outra entrada

```bash
./m sql -c "select id,estado from ficha order by id"
./m sql -c "select column_name from information_schema.columns where table_schema='public' and table_name='ficha' order by ordinal_position"
./m sql -c "select count(*) from information_schema.triggers where event_object_table='ficha'"
```

| Ficha | Fim do plantão | Evidência necessária |
| --- | --- | --- |
| 41 | entregue | turno antigo, baixa nova, repetição recusada |
| 42 | entregue | baixa antes do recuo, ainda recusada depois da troca |
| 43 | entregue | já tinha saído na abertura |
| 44 | lavando | decisão do registro da máquina |
| 45 | pronta | ainda pode sair |

Três entregues e duas entregas novas. Restam `id` e `estado`, sem gatilho. Contar três não bastaria. Trocar a 42 pela 45 manteria o total e prejudicaria dois clientes. O teste compara a identidade e a situação de cada peça.

## Feche o plantão

```bash
docker compose run --rm -T dev bash validar
docker compose down
```

A verificação completa começa de novo e reconstrói cada aula. Espere 16 marcas de recuperação. `down` preserva os volumes. Se o nome do projeto ainda for o exclusivo desta instalação e você quiser descartar os dados da bancada, use `docker compose down --volumes`.

Em seu próximo sistema, procure uma pergunta que possa ser desviada e uma gravação que tenha de sobreviver ao desvio. Antes de autorizar a mudança, escreva o último momento em que ainda pode recuar com uma simples troca de leitura. Para a lavanderia, essa saída acabou quando retiramos o selo. O que nos permite abrir amanhã é conseguir explicar o destino de cada peça mesmo depois de perder o caminho antigo.

---

[A última consulta da versão anterior](15%20-%20A%20%C3%BAltima%20consulta%20da%20vers%C3%A3o%20anterior.md) · [Sumário](Sum%C3%A1rio.md)
