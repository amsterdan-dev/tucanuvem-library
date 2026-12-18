# 8. O relatório que discorda de si mesmo

A coordenadora recebe uma folha com “Duas pessoas na sala” no cabeçalho e apenas Rui no corpo. O estagiário confere o histórico. Lia tinha mesmo saído. Ele corrige o cabeçalho da folha para uma pessoa e abre um chamado dizendo que o contador está errado.

Volte à pergunta do capítulo 4. E se o contador e a consulta dos nomes estiverem certos? Para decidir, escreva na margem do chamado **em que instante** cada resposta precisa valer.

## Desenhe a linha do tempo

A mesma transação de leitura faz duas perguntas. Uma segunda conexão dá baixa em Lia **entre** elas. As letras indicam sessões do PostgreSQL, não computadores distintos.

| Momento | A, relatório | B, caixa |
| --- | --- | --- |
| 1 | Abre uma transação somente para leitura | |
| 2 | Conta Lia e Rui | |
| 3 | Mantém a transação aberta | Registra a saída de Lia e confirma |
| 4 | Pede os nomes e encerra | |
| 5 | Consulta os nomes novamente, fora do bloco | |

Cubra a última coluna e tente responder às três consultas de A. Agora descubra a coluna e repita a previsão em cada nível. Em qual deles B precisaria esperar A terminar de ler para confirmar a saída?

## O que é um retrato

O PostgreSQL mantém versões das linhas. Uma leitura comum usa regras de visibilidade para decidir quais versões compõem seu retrato, também chamado de *snapshot*. Uma atualização confirmada pode coexistir com uma leitura que ainda precisa enxergar a versão anterior. Essa é uma das consequências do controle de concorrência multiversão, o MVCC.

Em `Read Committed`, cada consulta comum recebe uma visão dos dados confirmados até o início daquela instrução. Abrir uma transação explícita não fixa essa visão para os próximos comandos. Em `Repeatable Read`, o PostgreSQL mantém o retrato estabelecido pela primeira instrução que precisa dele. Aqui é a contagem. Uma saída confirmada antes dessa contagem poderia aparecer nas duas respostas mesmo se viesse depois do `BEGIN`.

As leituras comuns deste exemplo permitem que B atualize a presença. Um relatório que exigisse uma trava sobre a mesma linha seria outro experimento. Vale separar ainda **somente leitura** de **retrato fixo**. `SET TRANSACTION READ ONLY` restringe as escritas que a transação pode fazer. Mantivemos essa restrição nos dois modos.

## Um único programa, uma variável experimental

Continue com o mesmo banco. Se recomeçou sem volume, use `./m up`, `./m inscricao nova` e `./m turno aberto`. A migração do capítulo 7 cadastrou `sala`.

**Arquivo `Escala/Relatorio.cs`**

```csharp
using System.Data;
using Npgsql;

static class Relatorio
{
    public static async Task<string> Lista(NpgsqlConnection c, string turno)
    {
        await using var cmd = new NpgsqlCommand("""
            SELECT coalesce(string_agg(pessoa, ', ' ORDER BY pessoa), '')
            FROM presenca WHERE turno=$1 AND ativa
            """, c);
        cmd.Parameters.AddWithValue(turno);
        return (string)(await cmd.ExecuteScalarAsync())!;
    }

    public static async Task<int> Emitir(NpgsqlDataSource fonte, bool fixo)
    {
        const string turno = "sala";
        await using var leitor = await fonte.OpenConnectionAsync();
        await using var caixa = await fonte.OpenConnectionAsync();
        await Dados.Preparar(caixa, turno);
        var nivel = fixo ? IsolationLevel.RepeatableRead : IsolationLevel.ReadCommitted;
        await using var tela = await leitor.BeginTransactionAsync(nivel);
        await Dados.Gravar(leitor, "SET TRANSACTION READ ONLY");
        int cabecalho = await Dados.Contar(leitor, turno);

        await using (var tx = await caixa.BeginTransactionAsync())
        {
            await Saida.Registrar(caixa, turno, "Lia");
            await tx.CommitAsync();
        }

        string nomes = await Lista(leitor, turno);
        await tela.CommitAsync();
        string agora = await Lista(leitor, turno);
        Console.WriteLine($"cabeçalho={cabecalho} lista=[{nomes}] agora=[{agora}]");
        return (cabecalho, nomes, agora) switch
        {
            (2, "Rui", "Rui") => 24,
            (2, "Lia, Rui", "Rui") => 0,
            _ => 25
        };
    }
}
```

Passe o dedo pelos dois `CommitAsync`. O primeiro torna a baixa visível para novas consultas que possam adotar um retrato recente. O segundo libera a visão do relatório. A leitura `agora` usa a mesma conexão de A fora daquela transação. Assim evitamos atribuir a diferença a outro banco ou a um cache específico do segundo computador.

O `ORDER BY` dentro de `string_agg` fixa a ordem de montagem. Sem ele, duas listas com os mesmos nomes poderiam chegar em sequências diferentes. O `coalesce` transforma em texto vazio o resultado nulo da agregação sem pessoas. Nosso teste depende de ambos os detalhes.

**Em `Escala/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: acesso papel | inscricao repetir|nova | saida solta|atomica|valida | janelas prever|confirmar|desfazer | cobertura juntas|fila | repetir gravacao|decisao | turno ausente|fechado|aberto");
```

**Por**

```csharp
if (args is ["relatorio", "movel" or "fixo"])
    return await Relatorio.Emitir(fonte, args[1] == "fixo");

Console.Error.WriteLine("Uso: acesso papel | inscricao repetir|nova | saida solta|atomica|valida | janelas prever|confirmar|desfazer | cobertura juntas|fila | repetir gravacao|decisao | turno ausente|fechado|aberto | relatorio movel|fixo");
```

## Localize a fronteira

`movel` usa o nível padrão explicitamente. `fixo` altera só o nível de isolamento. Rode um caso de cada vez, porque ambos preparam `sala`.

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Escala -c Release -- relatorio movel
echo "$?"
docker compose run --rm -T dev dotnet run --project Escala -c Release -- relatorio fixo
echo "$?"
```

```text
cabeçalho=2 lista=[Rui] agora=[Rui]
24
cabeçalho=2 lista=[Lia, Rui] agora=[Rui]
0
```

O código 24 registra a divergência. O 25 sinaliza um estado fora das previsões. A prova mais interessante é o último `Rui` da segunda linha de resultados. Se a transação de leitura tivesse impedido B de trabalhar, o programa teria parado no meio, pois A só segue depois da confirmação de B. Se a saída tivesse sumido, a leitura final ainda incluiria Lia.

**Em `m`, substitua**

```bash
  help) echo "init | up | sql | acesso | inscricao | saida | janelas | cobertura | repetir | turno | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "init | up | sql | acesso | inscricao | saida | janelas | cobertura | repetir | turno | relatorio | dotnet | shell | down" ;;
  relatorio) escala relatorio "$@" ;;
```

```bash
# Máquina A
./m relatorio movel
echo "$?"
./m relatorio fixo
echo "$?"
```

## E se couber em uma consulta?

Quando os dois campos pertencem à mesma lista, dá para obter ambos no mesmo comando. Faça o controle abaixo depois do relatório. A primeira consulta deve mostrar `1` e `Rui`. A segunda usa um turno vazio para esta consulta.

```bash
# Máquina A
./m sql -c "SELECT count(*) AS total, coalesce(string_agg(pessoa, ', ' ORDER BY pessoa), '') AS nomes FROM presenca WHERE turno='sala' AND ativa;"
./m sql -c "SELECT count(*) AS total, coalesce(string_agg(pessoa, ', ' ORDER BY pessoa), '') AS nomes FROM presenca WHERE turno='fantasma' AND ativa;"
```

Sem `GROUP BY` a agregação ainda devolve uma linha para o conjunto vazio. O total é zero e o nome vem vazio. Uma solução com `count(*) over ()` associaria o total a cada linha individual. Num resultado sem linhas, a aplicação teria de inferir o zero. Aqui escolhemos uma única linha de saída. Concatenar todos os nomes seria inadequado para uma planilha enorme que precisasse ser transmitida em partes.

Volte ao chamado. Para essa folha pequena, escolha uma consulta. Para um extrato com várias seções que precisam compartilhar uma visão, dê a todas as consultas a mesma transação curta em `Repeatable Read`. Leia os dados e libere a conexão antes de desenhar o PDF ou esperar a impressora. Um retrato antigo mantido por muito tempo pode atrasar a remoção de versões obsoletas. O custo cresce quando a feira recebe muitas atualizações.

## Sua vez

Uma supervisora quer usar o relatório das 18h para dispensar uma pessoa às 18h10. Outra pede uma exportação com total e vinte páginas que precisam concordar. Que experiência deste capítulo ajuda cada uma? Em qual delas você recusaria a solução do retrato fixo?

### Depois da tentativa

A supervisora quer decidir no presente. Até uma folha perfeitamente coerente pode ficar desatualizada antes da assinatura. Volte à transação do pedido e proteja a regra de cobertura. Na exportação, produza as partes numa mesma visão e encerre a transação tão cedo quanto possível. Se o usuário demorar entre páginas, considere materializar o resultado em vez de manter uma conexão reservada.

Leia a comparação de [Read Committed e Repeatable Read](https://www.postgresql.org/docs/18/transaction-iso.html). O relatório ganhou estabilidade. A disputa do capítulo 5 ainda exige raciocinar sobre as escritas. Vamos começar pelo caso em que os dois atendentes abrem **a mesma ficha**.

[Voltar ao sumário](Sum%C3%A1rio.md)
