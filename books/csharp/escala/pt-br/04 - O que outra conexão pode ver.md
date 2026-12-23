# 4. O que outra conexão pode ver?

O balcão imprime uma prévia com uma pessoa restante. No telão do auditório aparecem duas. A equipe de suporte pede para limpar o cache. Antes de fazer isso, proponha uma explicação em que as duas telas consultam o PostgreSQL diretamente e ambas estão corretas.

## O instante da leitura

Na aula anterior consultamos depois de terminar. Agora precisamos de uma fotografia enquanto o bloco está aberto. A conexão A prepara o turno `leitura`, inicia uma transação e registra a saída de Lia. B observa. A pergunta importante é em que momento B faz cada consulta.

| Passo | Conexão A | Conexão B |
| --- | --- | --- |
| 1 | prepara e confirma duas presenças | aberta |
| 2 | começa a transação e registra a saída | aguarda no roteiro |
| 3 | conta as presenças | conta antes da decisão de A |
| 4 | confirma ou desfaz | aguarda no roteiro |
| 5 | continua aberta | conta de novo e verifica recibos |

Não confunda uma conexão aberta com uma transação aberta. Não abrimos um bloco em B. Cada consulta dela é uma instrução independente. E não precisamos rodar duas tarefas .NET ao mesmo tempo. Basta manter o bloco de A aberto ao chamar B. O código funciona como uma pessoa que alterna entre duas janelas de terminal.

## Consulte o servidor

```bash
# Máquina A
docker compose exec -T db sh -ec 'export PGPASSWORD="$ESCALA_CHAVE"; exec psql -X -h 127.0.0.1 -U plantao -d feira -v ON_ERROR_STOP=1 "$@"' sh -c 'SHOW default_transaction_isolation;'
```

A bancada informa `read committed`. É o nível padrão desta instalação. Nesse nível, um `SELECT` comum enxerga os dados confirmados antes de a consulta começar, mais as alterações da própria transação anteriores à consulta. Alterações ainda abertas em outra transação ficam de fora.

O PostgreSQL mantém versões das linhas. Essa é a ideia por trás de MVCC, controle de concorrência por múltiplas versões. Ao atualizar a presença, A produz uma versão nova. O servidor avalia quais versões são visíveis a uma consulta. B pode continuar lendo a versão anterior enquanto a decisão está em aberto. Isso não significa que outro escritor conseguiria alterar a mesma linha imediatamente. Uma leitura comum e uma atualização fazem exigências diferentes ao servidor.

**Arquivo `Escala/Janelas.cs`**

```csharp
using Npgsql;

static class Janelas
{
    public static async Task<int> Observar(NpgsqlDataSource fonte, string modo)
    {
        const string turno = "leitura";
        await using var a = await fonte.OpenConnectionAsync();
        await using var b = await fonte.OpenConnectionAsync();
        if (a.ProcessID == b.ProcessID) return 17;
        await Dados.Preparar(a, turno);
        await using var tx = await a.BeginTransactionAsync();
        await Saida.Registrar(a, turno, "Lia");
        int autora = await Dados.Contar(a, turno);
        int vizinha = await Dados.Contar(b, turno);
        if (modo == "desfazer") await tx.RollbackAsync();
        else await tx.CommitAsync();
        int final = await Dados.Contar(b, turno);
        int recibos = await Dados.Contar(b, turno, true);
        Console.WriteLine($"sessões={a.ProcessID},{b.ProcessID}");
        Console.WriteLine($"A={autora} B_antes={vizinha} B_depois={final} recibos={recibos}");
        if (autora != 1 || vizinha != 2) return 17;
        if ((final, recibos) != (modo == "desfazer" ? (2, 0) : (1, 1))) return 17;
        return modo == "prever" ? 16 : 0;
    }
}
```

`ProcessID` é o identificador do processo do PostgreSQL que atende a conexão nesta bancada. Duas variáveis de C# por si sós não demonstram que usamos duas sessões distintas. Guardamos ambas abertas e conferimos os identificadores. A fonte pode reutilizar conexões depois que as devolvemos. Por isso não exija sempre o mesmo número ao repetir.

**Em `Escala/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: acesso papel | inscricao repetir|nova | saida solta|atomica|valida");
```

**Por**

```csharp
if (args is ["janelas", "prever" or "confirmar" or "desfazer"])
    return await Janelas.Observar(fonte, args[1]);

Console.Error.WriteLine("Uso: acesso papel | inscricao repetir|nova | saida solta|atomica|valida | janelas prever|confirmar|desfazer");
```

## Teste a previsão

O modo `prever` carrega o palpite do suporte, de que os dois lados já deveriam ler a mesma contagem antes da confirmação. O segundo modo preserva a sequência e corrige o critério. No terceiro mudamos apenas a decisão final.

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Escala -c Release -- janelas prever
echo "$?"
docker compose run --rm -T dev dotnet run --project Escala -c Release -- janelas confirmar
echo "$?"
docker compose run --rm -T dev dotnet run --project Escala -c Release -- janelas desfazer
echo "$?"
```

```text
A=1 B_antes=2 B_depois=1 recibos=1
16
A=1 B_antes=2 B_depois=1 recibos=1
0
A=1 B_antes=2 B_depois=2 recibos=0
0
```

Estão omitidos os números das sessões, que variam. Leia a primeira linha de trás para frente. Um recibo sobreviveu. B viu a baixa depois da confirmação. Antes disso B enxergava duas pessoas e A já enxergava uma. A consulta do telão tinha motivo para trazer o número anterior sem recorrer a cache. O código 16 indica que o palpite falhou em uma experiência válida. Por isso conferimos o resultado final antes de devolver 16. Se o modo `prever` desfizer a saída por engano, B ainda verá duas pessoas e nenhum recibo ao fim. O programa deve apontar o desvio com 17, mesmo que a previsão inicial também esteja errada.

Se B fosse capaz de ler o que A ainda podia desfazer, o telão poderia mostrar uma saída que nunca existiu no histórico confirmado. Essa exposição é uma *leitura suja*. No PostgreSQL, pedir o nível `Read Uncommitted` também não a produz. Confira a [tabela de isolamento do PostgreSQL](https://www.postgresql.org/docs/18/transaction-iso.html). Em outro banco, consulte o comportamento da implementação.

**Em `m`, substitua**

```bash
  help) echo "init | up | sql | acesso | inscricao | saida | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "init | up | sql | acesso | inscricao | saida | janelas | dotnet | shell | down" ;;
  janelas) escala janelas "$@" ;;
```

```bash
# Máquina A
./m janelas prever
echo "$?"
./m janelas confirmar
echo "$?"
./m janelas desfazer
echo "$?"
```

## Sua vez

O relatório do auditório tem duas consultas. Primeiro conta as pessoas, depois lista os nomes. B termina a contagem, A confirma a saída e só então B busca os nomes. É possível o cabeçalho dizer “duas pessoas” e o corpo listar só Rui? E se envolvermos as duas consultas de B em uma transação explícita com `Read Committed`?

### Depois da tentativa

Sim nos dois casos. A segunda instrução começa depois da confirmação. Pode receber um retrato mais recente no mesmo bloco. Se o relatório puder sair de uma única consulta, uma função de janela como `count(*) over ()` pode calcular o total com a listagem. Pense também no caso sem linhas, em que não haveria linha para carregar o total. Para vários comandos, vamos precisar escolher o retrato com mais cuidado.

O próximo balcão não vai apenas olhar a escala. Vai tomar uma decisão com base no que viu. Se o outro balcão também decidir antes da primeira confirmação, que promessa cada um terá feito?

[Voltar ao sumário](Sum%C3%A1rio.md)
