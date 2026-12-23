# 3. A saída que ficou pela metade

Rui abre a tela da oficina de encadernação. O nome de Lia sumiu da lista de plantão, mas o livro de saídas não tem o recibo dela. A equipe diz que não pode ter acontecido. O programa usa a mesma conexão e espera cada comando terminar.

A frase descreve a ordem de execução. Falta saber **quando o banco assumiu o compromisso de manter cada mudança**. Marque esse instante com um traço vertical no papel. Se o traço ficar entre a baixa e o recibo, uma resposta de erro ainda pode deixar uma baixa confirmada.

## Especifique o que precisa ser indivisível

O turno `oficina` começa com duas pessoas e nenhum recibo. Sem pedidos simultâneos por enquanto, temos dois resultados aceitáveis.

| Decisão | Ativas | Recibos |
| --- | --- | --- |
| Autorizar a saída de Lia | 1 | 1 |
| Rejeitar o pedido | 2 | 0 |

O estado 1 e 0 é o incidente. A chave estrangeira não o impede, porque não há recibo inválido para verificar. Para provocar a falha no ponto certo, passe um espaço como justificativa. O `UPDATE` é válido e o banco rejeita o `INSERT`. Assim, o teste precisa lidar com uma escrita que já aconteceu.

## Onde ficam os limites

O PostgreSQL executa uma instrução isolada em uma transação implícita quando não há bloco explícito. Na forma solta, cada comando de `Registrar` vai ao servidor separadamente. Primeiro o servidor confirma o `UPDATE`. A transação que tenta inserir o recibo só pode desfazer o próprio trabalho.

Na segunda forma, `BeginTransactionAsync` abre um bloco na conexão. Com Npgsql, os comandos enviados por essa conexão participam do bloco em andamento. Abrir outra conexão para o recibo quebraria a unidade mesmo se ela viesse da mesma fonte de dados. `CommitAsync` confirma o conjunto. `RollbackAsync` descarta o trabalho do bloco. Veja a [sequência BEGIN, COMMIT e ROLLBACK](https://www.postgresql.org/docs/18/tutorial-transactions.html) e o [contrato do driver](https://www.npgsql.org/doc/basic-usage.html#transactions).

## Encontrar Lia e dar baixa em Lia

Imagine uma distração no primeiro comando. Ele encontra a ficha certa e atribui à coluna `ativa` o valor que ela já tinha. Quantas linhas aparecem no resultado? O [PostgreSQL conta também as linhas alcançadas pelo UPDATE que conservaram o valor](https://www.postgresql.org/docs/18/sql-update.html#SQL-UPDATE-OUTPUTS). Se a única pergunta for “deu um?”, ainda podemos emitir o recibo de uma pessoa que continua no portão.

Na versão 18, [`RETURNING` permite pedir os valores anteriores e novos da mesma alteração](https://www.postgresql.org/docs/18/dml-returning.html). Pense na linha que queremos receber para Lia, na ordem das colunas abaixo. Esperamos verdadeiro, falso, oficina e Lia. Assim conferimos a mudança sem abrir uma janela entre a atualização e uma nova consulta. Em versões anteriores, uma alternativa neste caso seria manter a condição `AND ativa` e conferir o valor posterior com `RETURNING ativa`. Ela depende da condição para deduzir o valor anterior.

**Arquivo `Escala/Saida.cs`**

```csharp
using Npgsql;

static class Saida
{
    private sealed class BaixaInvalida : Exception;

    public static async Task Registrar(NpgsqlConnection c, string turno, string pessoa,
        string motivo = "fim")
    {
        await using var baixa = new NpgsqlCommand("""
            UPDATE presenca SET ativa = false
            WHERE turno = $1 AND pessoa = $2 AND ativa
            RETURNING old.ativa, new.ativa, new.turno, new.pessoa
            """, c);
        baixa.Parameters.AddWithValue(turno);
        baixa.Parameters.AddWithValue(pessoa);
        await using (var r = await baixa.ExecuteReaderAsync())
        {
            if (!await r.ReadAsync() || !r.GetBoolean(0) || r.GetBoolean(1) ||
                r.GetString(2) != turno || r.GetString(3) != pessoa || await r.ReadAsync())
                throw new BaixaInvalida();
        }
        await Dados.Gravar(c, """
            INSERT INTO recibo (turno, pessoa, motivo) VALUES ($1, $2, $3)
            """, turno, pessoa, motivo);
    }

    public static async Task<int> Provar(NpgsqlDataSource fonte, string modo)
    {
        const string turno = "oficina";
        await using var c = await fonte.OpenConnectionAsync();
        await Dados.Preparar(c, turno);
        await using var tx = modo == "solta" ? null : await c.BeginTransactionAsync();
        bool falhou = false;
        try
        {
            await Registrar(c, turno, "Lia", modo == "valida" ? "fim" : " ");
            if (tx != null) await tx.CommitAsync();
        }
        catch (BaixaInvalida)
        {
            Console.WriteLine("Baixa sem a transição esperada");
            if (tx != null) await tx.RollbackAsync();
        }
        catch (PostgresException erro) when (erro.SqlState == "23514")
        {
            if (tx != null) await tx.RollbackAsync();
            if (erro.TableName != "recibo" || erro.ConstraintName != "recibo_motivo_check")
            {
                Console.WriteLine($"Restrição inesperada={erro.TableName}.{erro.ConstraintName}");
                return 15;
            }
            falhou = true;
            Console.WriteLine($"motivo rejeitado={erro.SqlState}");
        }

        await using var auditor = await fonte.OpenConnectionAsync();
        int ativas = await Dados.Contar(auditor, turno);
        int recibos = await Dados.Contar(auditor, turno, true);
        Console.WriteLine($"ativas={ativas} recibos={recibos}");
        return (falhou, ativas, recibos) switch
        {
            (true, 1, 0) => 14,
            (true, 2, 0) when modo == "atomica" => 0,
            (false, 1, 1) when modo == "valida" => 0,
            _ => 15
        };
    }
}
```

Leia o `WHERE` inteiro. Se a pessoa já saiu, o comando afeta zero linhas. Uma segunda execução não deve gerar um recibo novo. O primeiro `ReadAsync` exige uma linha. A posição 0 mostra se estava ativa, a 1 se continua ativa. As posições 2 e 3 identificam a ficha. Um segundo `ReadAsync` só pode devolver falso. A chave primária já limita a uma linha enquanto o filtro estiver correto. A verificação também acusaria um filtro ampliado por engano. Ao sair das chaves de `await using`, fechamos o leitor antes de reutilizar a conexão para inserir o recibo. O método assume que quem chama avaliou a cobertura. Ele próprio ainda não pergunta se alguém ficará.

O `catch` reconhece `23514`, violação de `CHECK`. Só o código não informa qual regra falhou. O primeiro `UPDATE` também poderia violar uma restrição, antes mesmo de tentarmos emitir o recibo. Por isso conferimos a tabela `recibo` e o nome `recibo_motivo_check` que o PostgreSQL atribuiu à regra da coluna. Outra restrição leva ao código 15. O roteiro escolheria mal se tratasse queda de rede como justificativa inválida. Dentro de uma transação, depois de um erro como esse, seguir com outro comando ordinário antes de desfazer o bloco levaria ao estado `25P02`. Aqui desfazemos explicitamente. A saída do escopo também descarta a transação se surgir uma exceção não prevista.

O auditor abre outra conexão enquanto a primeira continua em uso. Isso evita aprovar uma mudança só porque a própria conexão da escrita já consegue enxergá-la.

**Em `Escala/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: acesso papel | inscricao repetir|nova");
```

**Por**

```csharp
if (args is ["saida", "solta" or "atomica" or "valida"])
    return await Saida.Provar(fonte, args[1]);

Console.Error.WriteLine("Uso: acesso papel | inscricao repetir|nova | saida solta|atomica|valida");
```

## Três ensaios, uma alteração por vez

Nos dois primeiros ensaios o motivo é inválido. Muda apenas o limite da transação. Nos dois últimos existe transação. Muda apenas o motivo.

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Escala -c Release -- saida solta
echo "$?"
docker compose run --rm -T dev dotnet run --project Escala -c Release -- saida atomica
echo "$?"
docker compose run --rm -T dev dotnet run --project Escala -c Release -- saida valida
echo "$?"
```

```text
motivo rejeitado=23514
ativas=1 recibos=0
14
motivo rejeitado=23514
ativas=2 recibos=0
0
ativas=1 recibos=1
0
```

O zero no segundo caso quer dizer que a bancada demonstrou a rejeição sem efeito parcial. Não significa que Lia saiu. O terceiro caso é essencial. Uma implementação que sempre desistisse antes de escrever poderia preservar a contagem inicial e nunca conseguir atender ninguém.

**Em `m`, substitua**

```bash
  help) echo "init | up | sql | acesso | inscricao | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "init | up | sql | acesso | inscricao | saida | dotnet | shell | down" ;;
  saida) escala saida "$@" ;;
```

```bash
# Máquina A
./m saida solta
echo "$?"
./m saida atomica
echo "$?"
./m saida valida
echo "$?"
```

Siga a identidade da baixa. Esse detalhe detecta uma troca de pessoa que contagens agregadas deixariam passar.

```bash
# Máquina A
./m sql -c "SELECT p.pessoa, p.ativa, r.motivo FROM presenca p LEFT JOIN recibo r USING (turno,pessoa) WHERE turno='oficina' ORDER BY pessoa;"
```

Lia deve aparecer inativa, com `fim`. Rui continua ativo, sem recibo. O `LEFT JOIN` mantém justamente a linha de Rui, que desapareceria em uma junção interna.

## Faça uma alteração que mantenha a contagem

Na sua cópia de treino, mude só `SET ativa = false` para `SET ativa = ativa` em `Escala/Saida.cs`. Execute `./m saida valida` e consulte `echo "$?"` logo depois. A ficha foi encontrada, mas o par veio verdadeiro e verdadeiro. Procure `Baixa sem a transição esperada`, `ativas=2 recibos=0` e saída 15. Repita a consulta acima. Lia deve continuar ativa. Restaure a atribuição, execute o mesmo comando e confirme uma baixa e um recibo, com saída zero.

A diferença em relação ao motivo inválido é o ponto de interrupção. Desta vez nem chegamos ao `INSERT`. A checagem em C# só permite desfazer uma atualização indevida se a transação ainda estiver aberta. No modo solto, ler o resultado da instrução não dá ao cliente poder de desfazer uma mudança já confirmada.

## O que já vimos de ACID?

**Atomicidade** dá ao grupo a propriedade de acontecer por inteiro ou ser desfeito. **Consistência** exige que a transição preserve as regras definidas. Algumas estão nas restrições, outras ainda dependem das decisões do programa. **Isolamento** trata das interferências possíveis entre transações. **Durabilidade** trata do que uma confirmação bem-sucedida garante diante de falhas, sob as configurações e o armazenamento adotados. O experimento de hoje mediu diretamente a primeira propriedade. Não desligamos a máquina nem disputamos a última vaga.

## Sua vez

Uma mensagem de celular confirma a saída. Se for enviada entre `UPDATE` e `INSERT`, o que acontece no modo `atomica`? Se for enviada logo depois de confirmar, que falha ainda cabe nessa janela? Desenhe uma solução que admita queda do processo em qualquer uma das linhas.

### Depois da tentativa

Desfazer a transação não recolhe uma mensagem já entregue. Esperar o commit evita o aviso da saída rejeitada, mas uma queda depois do commit pode perder o envio. Uma opção é gravar a intenção na mesma transação e dar a outro processo a responsabilidade de entregá-la com identificação de duplicatas. O projeto Avisos trata dessa entrega. Antes de acrescentar um novo processo, descubra o que ele conseguiria ler enquanto o balcão ainda decide.

[Voltar ao sumário](Sum%C3%A1rio.md)
