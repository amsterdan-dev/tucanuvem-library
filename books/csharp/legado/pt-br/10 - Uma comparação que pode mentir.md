# 10. Uma comparação que pode mentir

A equipe colocou as duas consultas lado a lado. Às 14h a antiga respondeu SIM. A nova respondeu NAO. No intervalo entre as leituras, Joana entregou a peça. Qual das duas consultas errou?

Nenhuma precisava estar errada. Fizemos duas perguntas parecidas sobre momentos diferentes. Registrar o horário com mais casas decimais ajuda a investigação, mas não põe o casaco de volta no cabide. Precisamos separar uma mudança de verdade de uma mudança no modo de interpretar a ficha.

## Confronte as decisões sobre uma só linha

Em `aulas/10.cs` escreva uma consulta que busque os dois campos juntos. Uma instrução sobre a tabela vê uma versão consistente da linha. No isolamento padrão Read Committed, duas consultas sucessivas podem obter versões diferentes, mesmo na mesma transação. Consulte os [níveis de isolamento do PostgreSQL](https://www.postgresql.org/docs/18/transaction-iso.html).

A decisão atual continua oficial. A candidata trabalha em **modo sombra**, produzindo uma resposta para comparação. Não faz uma segunda retirada nem manda uma segunda mensagem para o cliente. Acrescente um defeito que autorize uma peça já entregue. Preveja os números que aparecerão depois da baixa da 42.

![Uma leitura alimenta os dois cálculos. Só a resposta oficial chega à tela.](imagens/sombra.png)

```csharp
static partial class Legado
{
    static Resposta Decidir(string estado, bool defeito = false) =>
        estado == "pronta" || (defeito && estado == "entregue") ? Sim : Nao;

    static async Task<(Resposta Oficial, Resposta Sombra)> Par(int id, bool defeito)
    {
        await using var db = await Abrir();
        await using var cmd = Comando(db,"select selo,estado from ficha where id=$1",id);
        await using var r = await cmd.ExecuteReaderAsync();
        if (!await r.ReadAsync()) return (Ausente,Ausente);
        return (Interpretar(r.GetString(0)),Decidir(r.GetString(1),defeito));
    }

    static async Task<int[]> Desvios(bool defeito)
    {
        var ids = new List<int>();
        foreach (int id in Amostra)
        {
            var par = await Par(id,defeito);
            if (par.Oficial != par.Sombra) ids.Add(id);
        }
        return ids.ToArray();
    }

    public static async Task Aula10(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Migrar(db);
        var antiga = await Anterior(42);
        await Turno(42,"E");
        var atual = await Par(42,false);
        var desvio = await Desvios(erro);
        Console.WriteLine($"entre instantes={antiga != atual.Sombra} divergentes=[{string.Join(",",desvio)}]");
        if (antiga != Sim || atual != (Nao,Nao) || !(await Desvios(true)).SequenceEqual([42,43]) ||
            (erro && !desvio.SequenceEqual([42,43])))
            throw new Exception("controle da comparação");
        Exigir(desvio.Length == 0, "comparar respostas sobre a mesma versão");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 10 aula
docker compose run --rm -T dev bash montar 10 erro

./m aula 10
./m erro 10
docker compose run --rm -T dev bash validar 10
```

O primeiro indicador vem verdadeiro até no ensaio saudável. Ele compara a antiga observação com a nova. Em seguida, a lista deve ficar vazia. Na versão defeituosa aparecem 42 e 43. A primeira acabou de sair e a outra já tinha saído antes de abrir a loja. Ter os dois exemplos impede que uma investigação se restrinja às peças entregues durante o teste.

## O que fizemos com a mesma versão

Cada par pertence a uma linha em um instante. A varredura toda não é uma fotografia simultânea de todas as fichas. Para comparar o total de peças de uma filial entre duas regras, use uma única leitura apropriada ou uma transação que garanta a fotografia necessária. Avalie o custo de conservá-la.

Antes da estreia, registre a quantidade comparada, o grupo, as divergências por tipo, os erros e o tempo gasto. Falhar ao obter uma comparação não equivale a observar igualdade. Aqui comparamos seis casos e bloqueamos o avanço por uma única divergência de entrega. Numa cotação, fixe ainda a tabela de preços e o instante de referência. Compartilhar uma linha perde valor se um dos dois lados consultar a tarifa da próxima hora.

---

[O caso que precisa de uma pessoa](09%20-%20O%20caso%20que%20precisa%20de%20uma%20pessoa.md) · [Sumário](Sum%C3%A1rio.md) · [A primeira turma no caminho novo](11%20-%20A%20primeira%20turma%20no%20caminho%20novo.md)
