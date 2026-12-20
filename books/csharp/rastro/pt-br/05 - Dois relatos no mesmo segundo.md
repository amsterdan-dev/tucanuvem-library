# 5. Dois relatos no mesmo segundo

Um aparelho com pouca precisão envia duas posições marcadas no mesmo segundo. O painel mostra uma e a exportação mostra a outra. Como reconstruir a mesma decisão em dois dias diferentes?

Uma ordenação por instante sozinho permite empate. Acrescentamos um critério estável para tornar o resultado repetível. A regra de comparação C fornece uma ordem para os identificadores de teste. Escolher o maior identificador em ordem de bytes não prova qual posição ocorreu por último.

O ensaio monta pares B e A em ordens opostas para duas cargas. Cada par tem o mesmo instante. O código de posição acompanha a última letra do identificador. Por essa razão B vence nos dois grupos. A versão defeituosa pega a primeira atribuição da sequência local para o segundo grupo.

### Arquivo `aulas/05Empate.cs`

```csharp
public sealed class Empate() : Etapa(5, "B,B", "B,A")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        foreach (var x in new[]{"1B","1A","2A","2B"})
            await Diario.Gravar(db,Relogio.Marco("e"+x,"E"+x[0],900,x[1..]));
        var um=await Posicao.Atual(db,"E1");
        var dois=risco ? await db.Ler("""
            select ponto from diario where carga='E2' order by numero limit 1
            """) : await Posicao.Atual(db,"E2");
        return $"{um},{dois}";
    }
}
```

## Antes de conferir

O serviço deve produzir B duas vezes. Se inverter a chegada mudar o resultado, verifique se a última coluna do `order by` realmente estabelece ordem entre todos os itens. Um identificador aleatório pode fornecer uma escolha estável e ainda assim ignorar a autoridade do equipamento.

```bash
docker compose run --rm -T dev bash montar aula 05
docker compose run --rm -T dev bash montar erro 05
docker compose run --rm -T dev bash montar aula 05
```

```text
05 OK | B,B | alvo B,B
05 DIVERGIU | B,A | alvo B,B
05 OK | B,B | alvo B,B
```

Com o atalho, rode `./m aula 05`, depois `./m erro 05` (saída 42) e novamente `./m aula 05`.

## Agora é com você

Um relato vem de uma cancela fixa e o outro de GPS. Qual critério pode ser mais importante do que o id?

## Uma forma de conferir

Para a afirmação de que houve saída, uma passagem verificada pela cancela pode ter prioridade no empate. Para posição na estrada, a evidência do GPS tem outro papel. Defina a pergunta para atribuir autoridade e mantenha os dois fatos no histórico.

[Instantes, datas e fusos no PostgreSQL](https://www.postgresql.org/docs/18/datatype-datetime.html) · [O que outra transação consegue ver](https://www.postgresql.org/docs/18/transaction-iso.html)

---

[A posição que resiste ao atraso](04%20-%20A%20posi%C3%A7%C3%A3o%20que%20resiste%20ao%20atraso.md) · [Sumário](Sum%C3%A1rio.md) · [Dois mil caminhões em uma mesa](06%20-%20Dois%20mil%20caminh%C3%B5es%20em%20uma%20mesa.md)
