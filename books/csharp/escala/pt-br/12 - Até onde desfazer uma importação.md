# 12. Até onde desfazer uma importação

A última planilha tem duas inscrições obrigatórias e um convite para uma dupla de leitura. Se qualquer integrante da dupla já estiver inscrito, a coordenação prefere rever o convite inteiro. As pessoas obrigatórias precisam entrar juntas, mesmo se o convite for recusado.

Faça o papel do banco. Comece com Lia e Rui na folha. Escreva Ana, trace uma linha a lápis, escreva Bia e tente escrever Lia novamente. Até onde apagar? E se Zeca, a última pessoa obrigatória, também falhar?

| Bloco | Nomes | Regra |
| --- | --- | --- |
| Lista inicial | Lia, Rui | Já confirmada |
| Obrigatório | Ana | Precisa de Zeca |
| Convite opcional | Bia, Lia | Entram as duas ou nenhuma |
| Obrigatório | Zeca | Precisa de Ana |

## Descubra por que o segundo erro engana

Uma transação do PostgreSQL pode ficar em estado de falha depois de uma instrução rejeitada. O controle do programa volta ao `catch` em C#. O servidor, entretanto, ainda considera a transação abortada. Para continuar, precisamos desfazer a transação inteira ou voltar a um ponto válido estabelecido antes do problema.

Vamos usar `SaveAsync` para nomear um ponto dentro do bloco. A tradução em SQL é [SAVEPOINT](https://www.postgresql.org/docs/18/sql-savepoint.html). Ao voltar com `RollbackAsync("convidados")`, descartamos as mudanças posteriores ao ponto. A transação permanece aberta. `ReleaseAsync` libera o ponto quando não precisamos mais voltar a ele. Os métodos pertencem a [NpgsqlTransaction](https://www.npgsql.org/doc/api/Npgsql.NpgsqlTransaction.html).

Um ponto de recuperação não confirma Ana isoladamente. Outro balcão não passa a vê-la por causa dele. Se Zeca falhar e descartarmos a transação externa, Ana desaparece também. Essa é justamente a promessa que dividir a importação em três transações independentes não manteria.

## Localize o início do convite

Continue com o cadastro de turnos e o código de relatório. Antes de copiar, aponte o que aconteceria se movêssemos a criação do ponto para a linha imediatamente anterior à inclusão de Lia.

**Arquivo `Escala/Lote.cs`**

```csharp
using Npgsql;

static class Lote
{
    public static async Task<int> Importar(NpgsqlDataSource fonte, bool ponto)
    {
        await using var c = await fonte.OpenConnectionAsync();
        await Dados.Preparar(c, "lote");
        const string sql = "INSERT INTO presenca(turno,pessoa) VALUES ('lote',$1)";
        string passo = "sem-erro";
        await using (var tx = await c.BeginTransactionAsync())
        {
            await Dados.Gravar(c, sql, "Ana");
            if (ponto) await tx.SaveAsync("convidados");
            try
            {
                await Dados.Gravar(c, sql, "Bia");
                await Dados.Gravar(c, sql, "Lia");
            }
            catch (PostgresException e) when (
                e.SqlState == "23505" && e.ConstraintName == "presenca_pkey")
            {
                Console.WriteLine($"duplicada={e.SqlState}");
                if (ponto)
                {
                    await tx.RollbackAsync("convidados");
                    await tx.ReleaseAsync("convidados");
                    passo = "parcial";
                }
            }
            try
            {
                await Dados.Gravar(c, sql, "Zeca");
                await tx.CommitAsync();
            }
            catch (PostgresException e) when (e.SqlState == "25P02")
            {
                passo = e.SqlState;
                await tx.RollbackAsync();
            }
        }
        await using var fiscal = await fonte.OpenConnectionAsync();
        string pessoas = await Relatorio.Lista(fiscal, "lote");
        Console.WriteLine($"continuação={passo} lista=[{pessoas}]");
        return (passo, pessoas) switch
        {
            ("25P02", "Lia, Rui") => 32,
            ("parcial", "Ana, Lia, Rui, Zeca") => 0,
            _ => 33
        };
    }
}
```

Cada inserção é enviada separadamente para que a de Bia tenha sucesso antes de Lia falhar. Se usássemos um único `INSERT` com duas linhas, a atomicidade da própria instrução já impediria que sobrasse Bia daquele comando rejeitado. Ainda precisaríamos recuperar o bloco externo para seguir com Zeca.

A primeira captura exige o código `23505` **e** o nome da chave de presença. Pular qualquer erro de unicidade poderia deixar passar uma violação de outra regra da feira. E o tratamento fica restrito ao bloco opcional. Se Ana vier duplicada, o erro sai do método e o descarte da transação pendente desfaz a tentativa.

A segunda captura existe para o experimento. No modo `ignorar`, tentamos cadastrar Zeca depois do erro sem ter recuperado a transação. Se aparecer `25P02`, guarde o código anterior. A segunda mensagem descreve a situação do bloco. A primeira diz o que o deixou assim.

**Em `Escala/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: acesso papel | inscricao repetir|nova | saida solta|atomica|valida | janelas prever|confirmar|desfazer | cobertura juntas|fila | repetir gravacao|decisao | turno ausente|fechado|aberto | relatorio movel|fixo | editar cega|versao | fila errada|turno | troca inversa|ordenada");
```

**Por**

```csharp
if (args is ["lote", "ignorar" or "ponto"])
    return await Lote.Importar(fonte, args[1] == "ponto");

Console.Error.WriteLine("Uso: acesso papel | inscricao repetir|nova | saida solta|atomica|valida | janelas prever|confirmar|desfazer | cobertura juntas|fila | repetir gravacao|decisao | turno ausente|fechado|aberto | relatorio movel|fixo | editar cega|versao | fila errada|turno | troca inversa|ordenada | lote ignorar|ponto");
```

## Dois erros, uma causa

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Escala -c Release -- lote ignorar
echo "$?"
docker compose run --rm -T dev dotnet run --project Escala -c Release -- lote ponto
echo "$?"
```

```text
duplicada=23505
continuação=25P02 lista=[Lia, Rui]
32
duplicada=23505
continuação=parcial lista=[Ana, Lia, Rui, Zeca]
0
```

A primeira linha de cada execução confirma que o defeito foi o mesmo. Na primeira, a tentativa com Zeca encontrou a transação abortada. O rollback externo desfez também Ana e Bia. As duas presenças da preparação ficaram porque haviam sido confirmadas antes. Na segunda execução, voltar ao ponto removeu Bia, preservou Ana dentro da transação e permitiu a inclusão de Zeca. O retorno 33 indica uma combinação que a prova não reconhece.

**Em `m`, substitua**

```bash
  help) echo "init | up | sql | acesso | inscricao | saida | janelas | cobertura | repetir | turno | relatorio | editar | fila | troca | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "init | up | sql | acesso | inscricao | saida | janelas | cobertura | repetir | turno | relatorio | editar | fila | troca | lote | dotnet | shell | down" ;;
  lote) escala lote "$@" ;;
```

```bash
# Máquina A
./m lote ignorar
echo "$?"
./m lote ponto
echo "$?"
```

A lista do programa já vem de outra conexão. Confira também as linhas individuais no cliente SQL depois de `ponto`.

```bash
# Máquina A
./m sql -c "SELECT pessoa FROM presenca WHERE turno='lote' ORDER BY pessoa;"
```

Devem aparecer quatro pessoas. Bia é a ausência importante aqui. Colocar o ponto imediatamente antes de Lia conservaria Bia sozinha, violando a regra da dupla. Um verificador que procurasse apenas a presença de Ana e Zeca poderia deixar essa regressão passar.

## Por que não pular as duplicatas?

`ON CONFLICT DO NOTHING` é adequado para certos cadastros independentes em que cada elemento pode ser aceito ou ignorado sozinho. Aplicado aos dois convidados sem verificar o resultado, ele aceitaria Bia e pularia Lia. A unidade de negócio é o par. Poderíamos importar para uma tabela de preparação e validar todos os pares em conjunto antes de promovê-los. Para arquivos grandes, compare esse custo com um ponto e várias viagens ao servidor por grupo.

Também vale calcular o tempo que os demais balcões terão de esperar. Desfazer um trecho não antecipa a confirmação de Ana. Se a aplicação puder processar lotes independentes, limitar o tamanho de cada transação pode ser melhor que uma única transação com milhares de pontos internos.

## Sua vez

Mude a política no papel. Se uma pessoa do convite já existe, a outra agora deve entrar sozinha. Em uma segunda escola, cada convite traz duas pessoas e uma reserva de sala. Um erro na reserva precisa cancelar só aquele convite. Onde você colocaria os pontos? A reserva poderia ser uma mensagem enviada por HTTP dentro desse bloco?

### Depois da tentativa

Na primeira política, as decisões são independentes. Uma inserção tolerante à duplicata na chave correta resolve o caso simples. Na segunda, abra o ponto antes da primeira pessoa e faça as três gravações no mesmo banco e na mesma transação. Depois de um erro previsto, volte ao ponto, libere-o e registre a rejeição onde ela deva permanecer. Veja o efeito de [ROLLBACK TO](https://www.postgresql.org/docs/18/sql-rollback-to.html) sobre o ponto que continua disponível.

Uma chamada HTTP aceita por outro serviço pode sobreviver ao rollback. Para uma reserva externa, trate a intenção persistida, a entrega e a compensação de forma explícita. Na próxima aula o problema atravessa a fronteira na direção contrária. O banco termina a operação, mas o atendente nunca recebe o resultado.

[Voltar ao sumário](Sum%C3%A1rio.md)
