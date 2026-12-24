# 3. Dezesseis atendentes

O telefone foi substituído por um formulário. Dezesseis pedidos chegam para as quatro horas. Se a empresa só aceitar o resultado depois de contar os caminhões, o que precisa guardar como prova?

Uma resposta vitoriosa pode ser mentira se o programa anunciou sucesso cedo. Uma linha sozinha também não diz se duas pessoas receberam confirmação. Nosso critério de qualidade combina o que cada cliente observou e o que o próximo turno encontrará. Ele vale mesmo se trocarmos a máquina ou duplicarmos o serviço.

![O teste precisa contar as respostas dos dois ramos e conferir a linha que sobreviveu.](imagens/aula03.png)

O teste precisa contar as respostas dos dois ramos e conferir a linha que sobreviveu.

`Task.WhenAll` espera as dezesseis tarefas. Cada uma tem uma carga diferente para que a hora seja a única fonte de conflito. Contamos os 201, recusamos respostas fora do contrato e abrimos outra consulta para contar gravações. A expressão `like 'D%'` recorta as cargas desse ensaio. Em uma base compartilhada use uma identificação exclusiva da rodada. O vetor de respostas segue a ordem das tarefas de entrada, mesmo que a última termine primeiro. Para cada 201, usamos o mesmo índice no vetor de pedidos. Se D0 receber a confirmação e apenas D1 estiver gravada, as duas contagens dão um. Consultar a hora, a carga e a empresa de D0 revela a troca.

### Arquivo `aulas/03Disputa.cs`

```csharp
public sealed class Disputa() : Etapa(3, "1 de 16", "2 de 16")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var pedidos = Enumerable.Range(0, 16).Select(i =>
            new Pedido(risco ? 4 + i % 2 : 4, $"D{i}", "Lua")).ToArray();
        var codigos = await Task.WhenAll(pedidos.Select(p => mesa.Post("/reservas",p)));
        Mesa.Exigir(codigos.All(c => c is 201 or 409), "resposta inesperada");
        var linhas = await mesa.Db.Ler("select count(*) from agenda where carga like 'D%'");
        Mesa.Exigir(int.Parse(linhas) == codigos.Count(c => c == 201), "promessa sem linha");
        for (var i=0; i<codigos.Length; i++)
        {
            if (codigos[i] != 201) continue;
            var p = pedidos[i];
            Mesa.Exigir(await mesa.Db.Ler("""
                select 1 from agenda where hora=$1 and carga=$2 and empresa=$3
                """,p.Hora,p.Carga,p.Empresa)=="1","confirmação para outro pedido");
        }
        return $"{linhas} de {codigos.Length}";
    }
}
```

## O que observar

Uma vaga dá um vencedor e quinze recusas. Dois horários alternados dão dois vencedores. Os pedidos ficam em andamento juntos, mas a biblioteca de acesso ao banco pode enfileirá-los. Repetir a experiência não prova que todos chegaram ao mesmo ciclo de CPU. A garantia de exclusão vem da chave. O teste verifica se a API a comunica corretamente.

```bash
docker compose run --rm -T dev bash montar aula 03
docker compose run --rm -T dev bash montar erro 03
docker compose run --rm -T dev bash montar aula 03
```

```text
03 OK | 1 de 16 | alvo 1 de 16
03 DIVERGIU | 2 de 16 | alvo 1 de 16
03 OK | 1 de 16 | alvo 1 de 16
```

Com o atalho, rode `./m aula 03`, depois `./m erro 03` (saída 42) e novamente `./m aula 03`.

## Agora é com você

Remova mentalmente a verificação de respostas inesperadas. Uma falha de rede em todos os perdedores passaria?

## Uma forma de conferir

Uma exceção de transporte ainda interromperia `WhenAll`. Já quinze respostas HTTP 500 poderiam passar pela contagem de vencedores. A distinção ajuda a separar um problema de disponibilidade de uma disputa resolvida corretamente.

[O que outra transação consegue ver](https://www.postgresql.org/docs/18/transaction-iso.html) · [Conflitos de inserção no PostgreSQL](https://www.postgresql.org/docs/18/sql-insert.html)

---

[Dois nomes no quadro](02%20-%20Dois%20nomes%20no%20quadro.md) · [Sumário](Sum%C3%A1rio.md) · [Uma segunda porta de entrada](04%20-%20Uma%20segunda%20porta%20de%20entrada.md)
