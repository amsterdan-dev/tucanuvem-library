# 6. A conexão que mudou de mãos

Pense numa mesa que troca de atendente a cada turno. O primeiro deixa a ficha da Ipê aberta. O segundo senta, consulta a tela e só depois escolhe Maré. No fim do expediente as duas entregas podem estar corretas. Ainda assim, houve um instante em que a pessoa errada leu a ficha.

Qual é a observação que falta se o teste olha apenas o serviço entregue ao final? Precisamos parar a segunda operação antes de ela escolher a empresa.

## Conte três vezes

Uma conexão aberta mantém uma sessão com o PostgreSQL. Uma transação ocupa um trecho dessa sessão. Em `set_config` o terceiro argumento escolhe a duração da mudança. Com `true` a configuração dura até o fim da transação corrente. Com `false` uma mudança confirmada pode sobreviver na sessão. A [descrição das funções de configuração](https://www.postgresql.org/docs/18/functions-admin.html) e as [regras de SET LOCAL](https://www.postgresql.org/docs/18/sql-set.html) explicam por que o valor anterior pode reaparecer.

| Momento | Mudança local | Mudança da sessão |
| --- | --- | --- |
| Dentro da primeira operação, com Ipê | 1 | 1 |
| Na segunda, antes de escolher | 0 | 1 |
| Na segunda, depois de escolher Maré | Revisão | Revisão |

![Duas transações na mesma conexão. Quando o contexto de Ipê termina com a primeira, a segunda começa sem linhas. Quando fica na sessão, a segunda herda uma ficha.](imagens/sessao.png)

## Tire o acaso do experimento

Em `aulas/06.cs` mantenha a mesma conexão aberta de propósito. Guarde o identificador do processo do banco e compare no fim. Fechar uma conexão e pedir outra ao pool introduziria mais variáveis. Um pool guarda conexões para reaproveitá-las, pode limpar estado na devolução e pode escolher uma conexão física diferente. Este ensaio mede exatamente duas transações na mesma sessão.

```csharp
static partial class Condominio
{
    public static async Task Aula06(bool erro, string[] args)
    {
        await Preparar();
        await using var db = await Abrir();
        int processo = db.ProcessID;
        await using (var primeira = await db.BeginTransactionAsync())
        {
            await Definir(db, "ipe", !erro);
            if (await Contar(db) != 1) throw new Exception("primeira oficina");
            await primeira.CommitAsync();
        }
        await using var segunda = await db.BeginTransactionAsync();
        long herdadas = await Contar(db);
        await Definir(db, "mare");
        string? servico = await Valor(db, "SELECT servico FROM fichas WHERE numero=7") as string;
        Console.WriteLine($"mesma sessão={db.ProcessID == processo} herdadas={herdadas} agora={servico}");
        if (erro && (herdadas != 1 || db.ProcessID != processo || servico != "Revisão"))
            throw new Exception("controle da sessão");
        Exigir(herdadas == 0 && db.ProcessID == processo && servico == "Revisão", "sessão contaminada");
        await segunda.CommitAsync();
    }
}
```

```bash
docker compose run --rm -T dev bash montar 06 aula
docker compose run --rm -T dev bash montar 06 erro

./m aula 06
./m erro 06
docker compose run --rm -T dev bash validar 06
```

O detalhe decisivo é `herdadas=0`. No modo defeituoso, `agora=Revisão` continua parecendo perfeitamente normal. Uma equipe que olha apenas a última linha de negócio deixaria a regressão passar. Reproduza o exercício trocando o primeiro `CommitAsync` por `RollbackAsync`. Ao desfazer a transação a mudança daquela configuração também é desfeita. Rode `./m erro 06`. Procure `herdadas=0` e a exceção “controle da sessão”. A reversão eliminou a contaminação que o modo defeituoso precisava reproduzir. Restaure `CommitAsync` e repita. Com `herdadas=1` volta a falha 42.

## Quanto tempo a escolha deve viver?

Se definir a empresa em uma instrução isolada com confirmação automática e abrir a transação só na consulta seguinte, o valor local já terá expirado. Abra a transação, defina a empresa, execute o trabalho e encerre a transação. Em uma repetição após erro, refaça os quatro passos, inclusive a definição.

A reutilização de um `DbContext` é outro ciclo de vida. O [guia de desempenho do EF Core](https://learn.microsoft.com/en-us/ef/core/performance/advanced-performance-topics) discute como atribuir o estado específico do cliente quando a instância retorna de um pool. Nossa bancada prefere um contexto novo por oficina.

Agora divida um relatório em dez lotes independentes. Se cada lote abre uma transação, quantas vezes precisa definir o contexto? Dez. Se precisar ainda que todos vejam exatamente o mesmo instante, teremos de pensar também no recorte de dados. Voltaremos a essa decisão quando a Ipê pedir sua cópia.

---

[Quando alguém esquece o filtro](05%20-%20Quando%20algu%C3%A9m%20esquece%20o%20filtro.md) · [Sumário](Sum%C3%A1rio.md) · [O custo de um banco por empresa](07%20-%20O%20custo%20de%20um%20banco%20por%20empresa.md)
