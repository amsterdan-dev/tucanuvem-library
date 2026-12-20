# 11. Dois turnos e um impasse

Lia vai cobrir o sul. Rui faz o caminho de volta. Cada balcão aprendeu a travar o turno antes de dispensar uma pessoa. O problema agora são as duas portas necessárias para uma transferência. O atendente que cuida de Lia reserva o norte primeiro. O que cuida de Rui começa pelo sul.

Na folha de escala há mais duas pessoas. Ivo fica no norte e Bia permanece no sul. Uma transferência pode acontecer mesmo que a outra seja cancelada. Se a feira exigisse uma troca indivisível, seria preciso modelar um único pedido com as duas mudanças dentro da mesma transação. Aqui estamos estudando dois pedidos independentes.

## Uma fila e um ciclo

| Passo | A transfere Lia | B transfere Rui |
| --- | --- | --- |
| 1 | Segura norte | Segura sul |
| 2 | Pede sul e espera B | Pede norte e espera A |
| 3 | Precisa terminar para soltar norte | Precisa terminar para soltar sul |

No capítulo anterior B esperava pelo banco enquanto A deliberadamente aguardava uma tarefa na aplicação. O banco enxergava uma dependência de B para A. Agora o servidor enxerga **as duas esperas em suas próprias travas**. Desenhe uma seta de cada sessão para a sessão de que depende. Como desfazer o ciclo sem executar as duas escritas em uma ordem inválida?

O PostgreSQL detecta o impasse, escolhe uma transação para abortar e sinaliza `40P01`. O momento de investigar depende de `deadlock_timeout`, que vale um segundo nesta bancada. Não use esse parâmetro como um prazo de atendimento. Um `lock_timeout` mais curto poderia interromper a espera antes do diagnóstico. O valor de dois segundos do capítulo anterior era local àquela transação.

## Controle a intercalação

Uma execução ao acaso pode ordenar os pedidos por sorte durante centenas de testes. Precisamos chegar ao passo 1 nas duas conexões antes de seguir para o passo 2. Vamos anunciar a aquisição da primeira trava de cada lado com `TaskCompletionSource`, uma tarefa cuja conclusão o código controla. O modo inverso espera os dois anúncios. O modo ordenado vai dispensar essa barreira. Antes de ler o código, explique por que a barreira seria um erro no segundo modo.

Continue no projeto depois de `fila`. Os cenários preparam `norte` e `sul` novamente. Só transferimos presenças ativas, sem recibos associados, para um turno aberto onde a pessoa ainda não está inscrita.

**Arquivo `Escala/Troca.cs`**

```csharp
using Npgsql;

static class Troca
{
    record Pedido(string Pessoa, string De, string Para);

    static async Task<string> Mover(NpgsqlConnection c, Pedido p, bool ordenar,
        Task inicio, TaskCompletionSource? pronta = null)
    {
        string[] nomes = [p.De, p.Para];
        if (ordenar) Array.Sort(nomes, StringComparer.Ordinal);
        await using var tx = await c.BeginTransactionAsync();
        try
        {
            await Fila.Travar(c, nomes[0]);
            pronta?.TrySetResult();
            await inicio.WaitAsync(TimeSpan.FromSeconds(4));
            await Fila.Travar(c, nomes[1]);
            if (await Dados.Contar(c, p.De) < 2)
                throw new InvalidOperationException("Sem cobertura");
            int n = await Dados.Gravar(c, """
                UPDATE presenca SET turno=$1 WHERE pessoa=$2 AND turno=$3 AND ativa
                """, p.Para, p.Pessoa, p.De);
            if (n != 1) throw new InvalidOperationException("Presença ausente");
            await tx.CommitAsync();
            return "ok";
        }
        catch (PostgresException e) when (e.SqlState == "40P01")
        {
            await tx.RollbackAsync();
            return e.SqlState;
        }
    }

    public static async Task<int> Disputar(NpgsqlDataSource fonte, bool ordenar)
    {
        await using var a = await fonte.OpenConnectionAsync();
        await using var b = await fonte.OpenConnectionAsync();
        await Dados.Preparar(a, "norte");
        await Dados.Preparar(a, "sul");
        await Dados.Gravar(a, "UPDATE presenca SET pessoa='Ivo' WHERE turno='norte' AND pessoa='Rui'");
        await Dados.Gravar(a, "UPDATE presenca SET pessoa='Bia' WHERE turno='sul' AND pessoa='Lia'");
        var lia = new Pedido("Lia", "norte", "sul");
        var rui = new Pedido("Rui", "sul", "norte");
        var sinalA = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var sinalB = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task inicio = ordenar ? Task.CompletedTask : Task.WhenAll(sinalA.Task, sinalB.Task);
        string[] saidas = await Task.WhenAll(
            Mover(a, lia, ordenar, inicio, sinalA),
            Mover(b, rui, ordenar, inicio, sinalB));

        int abortadas = saidas.Count(s => s == "40P01");
        Console.WriteLine($"impasses={abortadas} confirmadas={2 - abortadas}");
        if (abortadas == 1)
        {
            var pendente = saidas[0] == "40P01" ? lia : rui;
            if (await Mover(a, pendente, true, Task.CompletedTask) != "ok") return 31;
        }
        string norte = await Relatorio.Lista(a, "norte");
        string sul = await Relatorio.Lista(a, "sul");
        Console.WriteLine($"norte=[{norte}] sul=[{sul}]");
        if (norte != "Ivo, Rui" || sul != "Bia, Lia") return 31;
        return abortadas switch { 1 => 30, 0 => 0, _ => 31 };
    }
}
```

O objeto `Pedido` preserva a direção do deslocamento. A lista `nomes` determina a ordem de aquisição. Ordenar a lista não troca a origem pela chegada. Tanto na ida quanto na volta, a comparação ordinal põe `norte` antes de `sul`. Todo caminho que precisar dos dois turnos deve adotar a mesma convenção. Sistemas com várias linguagens podem simplificar esse acordo ordenando identificadores numéricos estáveis.

A opção `RunContinuationsAsynchronously` impede que uma continuação seja executada imediatamente dentro da chamada que anuncia a primeira trava. O prazo de quatro segundos protege a espera do programa pela reunião dos participantes. É diferente do tempo que o banco levará para investigar o impasse. No modo ordenado, ambos precisam de `norte` primeiro. Esperar dois anúncios significaria exigir que dois participantes possuíssem ao mesmo tempo uma trava exclusiva incompatível. Teríamos criado um bloqueio na aplicação antes de testar o protocolo.

O `catch` seleciona `40P01` porque sabemos que uma operação inteira foi abortada. A repetição ocorre depois de esperar os dois resultados. Usamos a posição na lista devolvida por `Task.WhenAll`, que corresponde à ordem de entrada das tarefas, mesmo se terminarem na ordem oposta. O pedido interrompido volta com as duas travas em ordem, nova contagem e nova gravação. O exemplo concede uma única segunda chance.

**Em `Escala/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: acesso papel | inscricao repetir|nova | saida solta|atomica|valida | janelas prever|confirmar|desfazer | cobertura juntas|fila | repetir gravacao|decisao | turno ausente|fechado|aberto | relatorio movel|fixo | editar cega|versao | fila errada|turno");
```

**Por**

```csharp
if (args is ["troca", "inversa" or "ordenada"])
    return await Troca.Disputar(fonte, args[1] == "ordenada");

Console.Error.WriteLine("Uso: acesso papel | inscricao repetir|nova | saida solta|atomica|valida | janelas prever|confirmar|desfazer | cobertura juntas|fila | repetir gravacao|decisao | turno ausente|fechado|aberto | relatorio movel|fixo | editar cega|versao | fila errada|turno | troca inversa|ordenada");
```

## Preveja dois momentos diferentes

Faça uma tabela para cada vítima possível. Anote primeiro quem mudou de turno ao fim das duas primeiras tentativas, antes de repetir e depois quem deve estar em cada portão após a recuperação. O programa imprime a primeira contagem de confirmações antes de repetir.

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Escala -c Release -- troca inversa
echo "$?"
docker compose run --rm -T dev dotnet run --project Escala -c Release -- troca ordenada
echo "$?"
```

```text
impasses=1 confirmadas=1
norte=[Ivo, Rui] sul=[Bia, Lia]
30
impasses=0 confirmadas=2
norte=[Ivo, Rui] sul=[Bia, Lia]
0
```

O 30 identifica um impasse observado e recuperado. O resultado final é correto nos dois casos. O 31 reserva uma divergência de composição ou um novo impasse na recuperação. Uma exceção de cobertura insuficiente, por sua vez, exige rever a regra ou a escala preparada. Repetir toda exceção para “estabilizar” o teste esconderia uma causa diferente.

**Em `m`, substitua**

```bash
  help) echo "init | up | sql | acesso | inscricao | saida | janelas | cobertura | repetir | turno | relatorio | editar | fila | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "init | up | sql | acesso | inscricao | saida | janelas | cobertura | repetir | turno | relatorio | editar | fila | troca | dotnet | shell | down" ;;
  troca) escala troca "$@" ;;
```

```bash
# Máquina A
./m troca inversa
echo "$?"
./m troca ordenada
echo "$?"
```

Confira por outro caminho depois de qualquer modo.

```bash
# Máquina A
./m sql -c "SELECT turno, string_agg(pessoa, ', ' ORDER BY pessoa) AS equipe FROM presenca WHERE ativa AND turno IN ('norte','sul') GROUP BY turno ORDER BY turno;"
```

O resultado precisa mostrar Ivo e Rui no norte, Bia e Lia no sul. Contar duas pessoas por turno não bastaria. O estado inicial tinha os mesmos totais. A identidade é parte da prova de que os dois pedidos ocorreram.

## Sua vez

Um terceiro balcão move voluntários entre norte, sul e entrada. Ele reserva primeiro o destino porque isso parece mais importante. Os outros dois continuam usando ordem alfabética. Construa um ciclo com apenas dois pedidos. Seria seguro, em vez de ordenar, tentar de novo para sempre?

### Depois da tentativa

Escolha o pedido que sai do norte para o sul no novo balcão. Ele reserva sul. Um balcão antigo reserva norte para a troca inversa. Cada um ainda precisa do que o outro segura. A ordem comum deve abranger todos os participantes e os três turnos. Em processamento real, estabeleça limite, prazo e dispersão entre repetições. Observe a taxa de impasses e estude quais recursos participaram.

O protocolo diminui os ciclos nessas duas linhas. Índices únicos, verificações de referências e outras tabelas também podem participar de esperas. Consulte a [discussão sobre impasses](https://www.postgresql.org/docs/18/explicit-locking.html#LOCKING-DEADLOCKS) e a [orientação de repetição](https://www.postgresql.org/docs/18/mvcc-serialization-failure-handling.html).

Na troca, perder uma tentativa inteira foi aceitável. A próxima planilha contém uma parte opcional. Até onde queremos voltar se só aquela parte falhar?

[Voltar ao sumário](Sum%C3%A1rio.md)
