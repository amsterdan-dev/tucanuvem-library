# 31. A segunda edição do boletim

O analista divulgou uma média de quatro graus. Chega outra medição da mesma hora, de oito graus. Se a central escrever seis no lugar de quatro, como o leitor antigo saberá que o boletim mudou?

Uma publicação sujeita a revisão precisa de identidade estável e de um marcador de mudança. A identidade é a dupla carga e hora. A revisão avança quando o conjunto resumido muda a soma ou a quantidade. Uma nova tentativa de publicar o mesmo resumo deve preservar a revisão.

![A nova observação muda o boletim. A repetição da publicação sem outra observação mantém a segunda revisão.](imagens/aula31.png)

A nova observação muda o boletim. A repetição da publicação sem outra observação mantém a segunda revisão.

O ensaio processa 40 décimos e gera revisão 1. A segunda observação chega depois e tem instante cinco minutos anterior. Passa pelo mesmo consumidor e a visão recalcula a soma da hora. A gravação proposta compara o par quantidade e soma. Só em caso de diferença atualiza o resultado, arredondando a média ao décimo de grau.

Por que comparar a soma e a quantidade, se o leitor recebe uma média? Imagine uma única medição de 40 e depois duas de 40. A média continua 40, mas a base que sustenta o boletim dobrou. Aqui isso merece uma revisão. Se a autoria de cada leitura também importar, dois grupos com os mesmos totais ainda poderão ser diferentes.

Neste ensaio, um único publicador faz as chamadas em sequência. Dois publicadores podem ler versões diferentes do resumo e tentar gravá-las na ordem inversa. Para aceitar escritores concorrentes, seria preciso, por exemplo, serializar a preparação do boletim por carga antes de consultar o resumo. O número da revisão, sozinho, não indica a atualidade dos dados usados para calculá-la.

### Arquivo `aulas/31Correcao.cs`

```csharp
public sealed class Correcao() : Etapa(31, "2,60", "1,40")
{
    public override string Sql => """
        create table if not exists boletim(
          carga text,hora timestamptz,n bigint,soma bigint,media int,revisao int,
          primary key(carga,hora))
        """;
    public static Task<int> Publicar(Banco db,string carga) => db.Mudar("""
        insert into boletim select carga,hora,n,soma,round(soma::numeric/n)::int,1
        from resumo where carga=$1
        on conflict (carga,hora) do update set n=excluded.n,soma=excluded.soma,
          media=excluded.media,revisao=boletim.revisao+1
        where (boletim.n,boletim.soma) is distinct from (excluded.n,excluded.soma)
        """,carga);

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        await Diario.Gravar(db,Relogio.Marco("ca","T31",850,"fila",40));
        await Consumidor.Avancar(db,"T31");
        await Publicar(db,"T31");
        await Diario.Gravar(db,Relogio.Marco("cb","T31",845,"fila",80));
        await Consumidor.Avancar(db,"T31");
        if (!risco) { await Publicar(db,"T31");await Publicar(db,"T31"); }
        return await db.Ler("select revisao||','||media from boletim where carga='T31'");
    }
}
```

## Uma revisão sem regressão

Ao desenhar uma evolução com vários publicadores, simule um cálculo antigo que demora cinco segundos e um cálculo novo que termina em um. Fazer `revisao+1` na ordem de chegada dá o maior número ao resultado mais antigo. Uma geração de origem comparável, verificada pela escrita, impede que uma publicação tardia substitua outra que já incorporou mais fatos. O algoritmo desta aula separa a reexecução idêntica desse segundo problema.

## O que observar

A segunda edição vale 60 décimos. Publicar a correção duas vezes conserva a revisão 2. Omitir a publicação preserva uma linha coerente com o passado, mas desatualizada. Aqui há um único publicador por carga. Concorrência entre cálculos com fotografias diferentes exigiria ordenar as versões de origem para evitar uma regressão.

```bash
docker compose run --rm -T dev bash montar aula 31
docker compose run --rm -T dev bash montar erro 31
docker compose run --rm -T dev bash montar aula 31
```

```text
31 OK | 2,60 | alvo 2,60
31 DIVERGIU | 1,40 | alvo 2,60
31 OK | 2,60 | alvo 2,60
```

Com o atalho, rode `./m aula 31`, depois `./m erro 31` (saída 42) e novamente `./m aula 31`.

## Agora é com você

Se trocarem duas leituras por outras com a mesma soma, conseguiremos saber pelo boletim?

## Uma forma de conferir

Não. O contrato do boletim é estatístico. Para distinguir conjuntos de origem com o mesmo agregado, mantenha uma referência da versão dos dados ou um registro de correções. Se o conjunto ficar vazio, esta inserção também não remove sozinha um boletim antigo. A política de retração precisa ser explícita.

[O custo de manter uma visão pronta para consulta](https://learn.microsoft.com/pt-br/azure/architecture/patterns/materialized-view) · [Conflitos de inserção no PostgreSQL](https://www.postgresql.org/docs/18/sql-insert.html)

---

[Até quando esperar](30%20-%20At%C3%A9%20quando%20esperar.md) · [Sumário](Sum%C3%A1rio.md) · [A média que pesa pouco](32%20-%20A%20m%C3%A9dia%20que%20pesa%20pouco.md)
