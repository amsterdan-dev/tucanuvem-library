# 33. Uma coluna atravessa duas versões

O arquivo do operador antigo ainda chama a empresa de empresa. O painel novo procura transportadora. Uma troca instantânea de nome quebraria quem estiver executando a versão antiga.

Separe a expansão do contrato da retirada da forma antiga. Adicione a coluna compatível, prepare a convivência, copie dados antigos em lotes e confira as leituras. Só remova a coluna anterior quando todos os consumidores tiverem migrado e o plano de retorno deixar de precisar dela.

Na mesa `legado`, uma inserção sem lista de colunas preenche as duas primeiras posições e deixa a nova vazia. Mantemos essa fragilidade de propósito para representar o cliente antigo. A cópia procura registros ainda sem valor e segue a ordem da chave. A expressão `coalesce` mostra como uma leitura pode continuar parecendo correta enquanto a cópia está incompleta.

### Arquivo `aulas/33Mudanca.cs`

```csharp
public sealed class Mudanca() : Etapa(33, "2,2", "2,1")
{
    public override string Sql => """
        create table if not exists legado(id int primary key, empresa text not null);
        alter table legado add column if not exists transportadora text
        """;

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        await db.Mudar("insert into legado values(1,'Lua'),(2,'Sol') on conflict do nothing");
        await db.Mudar("""
            update legado set transportadora=empresa
            where id in (select id from legado where transportadora is null order by id limit $1)
            """,risco ? 1 : 2);
        return await db.Ler("""
            select count(empresa) || ',' || count(transportadora) from legado
            where empresa=coalesce(transportadora,empresa)
            """);
    }
}
```

## Antes de conferir

Dois nomes na primeira coluna e apenas um na nova expõem uma migração parcial. O teste cobre dados parados. Se o cliente antigo editar uma empresa depois da cópia, buscar apenas nulos já não basta. Antes da virada, compare também as diferenças com `is distinct from` e coordene as escritas.

```bash
docker compose run --rm -T dev bash montar aula 33
docker compose run --rm -T dev bash montar erro 33
docker compose run --rm -T dev bash montar aula 33
```

```text
33 OK | 2,2 | alvo 2,2
33 DIVERGIU | 2,1 | alvo 2,2
33 OK | 2,2 | alvo 2,2
```

Com o atalho, rode `./m aula 33`, depois `./m erro 33` (saída 42) e novamente `./m aula 33`.

## Agora é com você

As contagens iguais bastam para retirar a coluna antiga? Construa um caso com dois nomes que enganaria uma simples contagem.

## Uma forma de conferir

Troque Sol e Lua na nova coluna. A quantidade não muda. A condição de igualdade usada na prova elimina as linhas incorretas, mas uma auditoria melhor compara o total da origem, ausências e divergências explicitamente. Verifique ainda leitores antigos e o procedimento de retorno.

[Substituição gradual em sistemas existentes](https://learn.microsoft.com/pt-br/azure/architecture/patterns/strangler-fig) · [O que outra transação consegue ver](https://www.postgresql.org/docs/18/transaction-iso.html)

---

[O painel que parece rápido](32%20-%20O%20painel%20que%20parece%20r%C3%A1pido.md) · [Sumário](Sum%C3%A1rio.md) · [O quadro desapareceu](34%20-%20O%20quadro%20desapareceu.md)
