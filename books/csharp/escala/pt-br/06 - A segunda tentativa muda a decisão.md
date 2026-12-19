# 6. A segunda tentativa muda a decisão

O rádio da entrada toca. “Lia já saiu. O computador pediu para tentar de novo. Posso imprimir o recibo do Rui?” A pergunta parece simples até você imaginar o que está na memória do segundo computador. Ele guarda uma contagem de duas pessoas. Abrir outra transação vai atualizar essa variável?

Desenhe duas respostas para o atendente. Em uma, ele repete os comandos que alteram a presença de Rui e emitem o recibo. Na outra, ele volta ao começo do atendimento, pega a lista atual e decide de novo. Os dois procedimentos podem terminar com `COMMIT`. Só um deixa o portão coberto.

## Que ordem explicaria os dois recibos?

Faça uma simulação sem simultaneidade. Há dois pedidos, uma pessoa por pedido e duas ordens possíveis.

| Ordem | Quem vê duas pessoas | Quem vê somente uma | Quem fica |
| --- | --- | --- | --- |
| Lia, depois Rui | Lia | Rui | Rui |
| Rui, depois Lia | Rui | Lia | Lia |

Se todo pedido respeita a regra e os dois concluem, nenhum resultado dessa tabela tem dois recibos. É assim que vamos avaliar uma história **serializável**. Deve existir alguma ordem de execução, uma transação inteira por vez, que explique os resultados observados. O servidor ainda pode sobrepor operações para aproveitar os recursos disponíveis.

Relembre a disputa anterior. A contou Rui como presente antes da baixa feita por B. Essa leitura exige que A venha antes de B numa explicação em série. Pelo mesmo raciocínio, B contou Lia como presente e precisa vir antes de A. Desenhe as duas setas. Conseguiu ordenar as letras sem contrariar uma delas?

No PostgreSQL, `Serializable` combina uma visão consistente com a observação de dependências entre leituras e escritas. O mecanismo é conhecido como *Serializable Snapshot Isolation*, ou SSI. A leitura de um conjunto pode participar de um conflito mesmo quando ninguém dá `UPDATE` na mesma linha. O servidor pode interromper uma transação ao identificar um padrão perigoso. Essas verificações admitem falsos positivos. Receber um conflito também não prova que o programador escreveu uma regra de negócio correta.

## Provoque um conflito real

Escolha o turno `entrada` para conservar os vestígios do capítulo anterior. Se o banco parou, use `./m up`. Num banco novo, rode `./m inscricao nova` antes desta aula para instalar as tabelas.

Nos dois modos vamos confirmar primeiro a saída de Lia. Depois, o banco precisará arbitrar a tentativa de Rui. Marque em papel as linhas onde uma falha de serialização poderia aparecer e circule a variável que sobrevive ao fim da primeira tentativa.

**Arquivo `Escala/Repeticao.cs`**

```csharp
using System.Data;
using Npgsql;

static class Repeticao
{
    public static async Task<int> Disputar(NpgsqlDataSource fonte, bool reler)
    {
        const string turno = "entrada";
        const IsolationLevel nivel = IsolationLevel.Serializable;
        await using var a = await fonte.OpenConnectionAsync();
        await using var b = await fonte.OpenConnectionAsync();
        await Dados.Preparar(a, turno);

        int anterior;
        await using (var ta = await a.BeginTransactionAsync(nivel))
        await using (var tb = await b.BeginTransactionAsync(nivel))
        {
            int lia = await Dados.Contar(a, turno);
            anterior = await Dados.Contar(b, turno);
            if (lia != 2 || anterior != 2) return 20;
            await Saida.Registrar(a, turno, "Lia");
            await ta.CommitAsync();
            try
            {
                await Saida.Registrar(b, turno, "Rui");
                await tb.CommitAsync();
                return 20;
            }
            catch (PostgresException erro) when (erro.SqlState == "40001")
            {
                Console.WriteLine($"tentativa=1 conflito={erro.SqlState}");
            }
        }

        await using (var nova = await b.BeginTransactionAsync(nivel))
        {
            int baseDaDecisao = reler ? await Dados.Contar(b, turno) : anterior;
            bool permitir = baseDaDecisao > 1;
            if (permitir) await Saida.Registrar(b, turno, "Rui");
            await nova.CommitAsync();
            Console.WriteLine($"tentativa=2 base={baseDaDecisao} autorizada={permitir}");
        }
        return await Cobertura.Auditar(fonte, turno);
    }
}
```

A preparação acontece uma vez, antes da disputa. Recriar as duas presenças a cada tentativa apagaria justamente a evidência que precisamos consultar. As duas transações usam `IsolationLevel.Serializable`. Mantemos A aberta durante a leitura de B e só depois confirmamos A. A ordem é controlada pelo programa para estudar uma intercalação específica. Em produção, qualquer participante pode ter de recomeçar.

O bloco `try` inclui a gravação e a confirmação. O servidor pode comunicar o conflito durante uma instrução ou no fim da transação. O filtro usa o código estável `40001`, sem tentar reconhecer uma mensagem traduzida. Ao sair do escopo de `await using`, o Npgsql descarta a transação e desfaz o que ainda estiver pendente. Só então usamos a mesma conexão para iniciar outra transação. Tentar continuar dentro de uma transação abortada confundiria a falha original com o erro da próxima instrução.

O código `20` denuncia um desvio no experimento. Precisamos partir de duas pessoas e observar o conflito na primeira tentativa de B. Se isso não ocorrer, investigue o nível de isolamento, a posição das leituras e a existência de outra cópia do laboratório usando o mesmo banco.

**Em `Escala/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: acesso papel | inscricao repetir|nova | saida solta|atomica|valida | janelas prever|confirmar|desfazer | cobertura juntas|fila");
```

**Por**

```csharp
if (args is ["repetir", "gravacao" or "decisao"])
    return await Repeticao.Disputar(fonte, args[1] == "decisao");

Console.Error.WriteLine("Uso: acesso papel | inscricao repetir|nova | saida solta|atomica|valida | janelas prever|confirmar|desfazer | cobertura juntas|fila | repetir gravacao|decisao");
```

## O teste da memória antiga

Antes de executar, preencha quatro campos para cada modo. Qual será a segunda contagem usada na decisão? Rui terá autorização? Quantas pessoas ficarão? Quantos recibos existirão?

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Escala -c Release -- repetir gravacao
echo "$?"
docker compose run --rm -T dev dotnet run --project Escala -c Release -- repetir decisao
echo "$?"
```

```text
tentativa=1 conflito=40001
tentativa=2 base=2 autorizada=True
cobertura=0 recibos=2
18
tentativa=1 conflito=40001
tentativa=2 base=1 autorizada=False
cobertura=1 recibos=1
0
```

Nos dois casos houve uma interrupção. Siga o valor de `anterior` no primeiro. O número dois pertencia a uma transação que fracassou. A segunda começa com uma ordem já pronta para retirar Rui. Para o banco, essa nova transação pode perfeitamente ser executada depois da de Lia. Dentro dela ninguém perguntou se ainda havia cobertura. A variável C# que motivou o comando está fora da observação do servidor.

No segundo caso o pedido se mantém. É Rui quem deseja sair. O que precisa ser renovado é a **justificativa**. A nova leitura encontra uma única pessoa e a condição `baseDaDecisao > 1` responde falso. Uma transação sem escrita pode terminar com sucesso. O zero da aplicação atesta a cobertura preservada, mesmo com o pedido recusado. Essa diferença será importante ao desenhar uma resposta HTTP.

## Leve a comparação para o atalho

**Em `m`, substitua**

```bash
  help) echo "init | up | sql | acesso | inscricao | saida | janelas | cobertura | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "init | up | sql | acesso | inscricao | saida | janelas | cobertura | repetir | dotnet | shell | down" ;;
  repetir) escala repetir "$@" ;;
```

```bash
# Máquina A
./m repetir gravacao
echo "$?"
./m repetir decisao
echo "$?"
```

Consulte a lista por outro caminho após o segundo teste.

```bash
# Máquina A
./m sql -c "SELECT p.pessoa, p.ativa, r.motivo FROM presenca p LEFT JOIN recibo r USING (turno,pessoa) WHERE turno='entrada' ORDER BY pessoa;"
```

Lia deve aparecer inativa, com motivo `fim`. Rui continua ativo, sem recibo. Essa conferência detecta uma sutileza que as contagens deixam passar. Uma troca de nomes poderia preservar os dois totais.

## Até quando repetir?

O laboratório concede uma segunda tentativa e deixa uma falha posterior chegar ao chamador. Uma aplicação precisa de um limite de tentativas, de um prazo total e de uma forma de cancelar a espera. Sob disputa intensa, distribua os recomeços com pequenos atrasos aleatórios e registre quantos pedidos esgotam o orçamento. Se todos os atendentes disputam o mesmo turno continuamente, estude a contenção antes de aumentar o limite.

Aplique a política a todas as operações que podem quebrar a regra. Uma rotina administrativa que retire pessoas diretamente ainda pode deixar o turno vazio. E uma confirmação sem resposta por queda de conexão exige investigação própria. Nesse caso o cliente pode desconhecer o resultado da gravação.

## Sua vez

A equipe pede um SMS ao dispensar cada pessoa. Um colega encaixa o envio logo depois de `Saida.Registrar` e antes de `CommitAsync`. Imagine que o conflito só apareça no `COMMIT`. Descreva as mensagens que Rui pode receber e proponha uma fronteira melhor. A mesma repetição serviria para o motivo vazio do capítulo 3?

### Depois da tentativa

Rui pode receber autorização enquanto o servidor rejeita a transação. Imagine que ele já esteja no ônibus quando a nova tentativa o mantenha na escala. Um rollback no PostgreSQL não recolhe o SMS. Grave a intenção de notificar na mesma transação da saída, identificada de forma estável. Um entregador separado processa as intenções confirmadas e precisa tratar reenvios. O livro do projeto Avisos explora essa parte. Um motivo vazio continua inválido na segunda tentativa. O `23514` pede correção da entrada.

Compare o desenho das duas setas com a [explicação de Serializable no PostgreSQL 18](https://www.postgresql.org/docs/18/transaction-iso.html#XACT-SERIALIZABLE) e confira [o que deve ser refeito depois de uma falha de serialização](https://www.postgresql.org/docs/18/mvcc-serialization-failure-handling.html). Agora você consegue explicar por que o atendente precisa consultar a lista outra vez. A próxima pergunta é quem pode impedir uma inscrição depois de encerrado o turno.

## Quem tem de ler outra vez?

O segundo balcão perdeu a disputa. Um colega quer repetir a gravação com a mesma decisão porque o nome no recibo está certo. Que parte da prova do portão isso deixa de fora?

**Resposta comentada.** A decisão dependia de quantas pessoas poderiam ficar. Depois de desfazer a tentativa, releia as presenças e só então decida. Repetir apenas o registro preserva o nome correto e ainda pode esvaziar o portão.

[Voltar ao sumário](Sum%C3%A1rio.md)
