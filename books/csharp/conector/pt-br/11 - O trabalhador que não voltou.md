# 11. O trabalhador que não voltou

Um funcionário pega o relatório, registra metade do trabalho e desaparece. Trinta e um segundos depois a colega assume o turno. Só então ele volta com o arquivo pronto. Se as duas pessoas puderem dizer que terminaram, qual versão vence?

## Tempo para tentar, número para decidir

Uma concessão temporária, ou *lease*, atribui um trabalho por um período e permite que outro participante o recupere depois. O prazo resolve o abandono. Ele sozinho não recolhe uma cópia do pedido que o primeiro trabalhador já carregou para a memória.

Faça um desenho com duas linhas de tempo. A primeira pessoa recebe o número 1. Antes de trinta segundos ninguém pode assumir. Depois, outra pessoa solicita o trabalho e ganha o número 2. O primeiro processo ainda conhece o número 1. Podemos exigir que o número apresentado a cada escrita coincida com o último número concedido pelo banco.

| Relógio do ensaio | Tentativa | Resultado correto |
| --- | --- | --- |
| 12h00min00s | A assume | Geração 1 |
| 12h00min29s | B tenta assumir | Sem alteração |
| 12h00min31s | B assume | Geração 2 |
| Depois | A tenta concluir | Nenhuma linha alterada |
| Depois | B conclui | Arquivo publicado |

## Use uma decisão indivisível

Em `aulas/11.cs`, escreva a condição de prazo e o incremento da geração no mesmo `UPDATE`. O relógio vem do teste em UTC. O documento de [controle de concorrência do PostgreSQL](https://www.postgresql.org/docs/18/transaction-iso.html#XACT-READ-COMMITTED) descreve a reavaliação da condição após uma atualização concorrente. Para um único identificador, a atualização condicional é suficiente para esta disputa. Uma fila de muitos pedidos exige outra decisão de seleção e justiça.

```csharp
static partial class Conector
{
    static async Task<int?> Assumir(int id, DateTime agora)
    {
        await using var db = await Abrir();
        const string sql = """
            UPDATE pedidos SET geracao=geracao+1, ate=$2::timestamptz + interval '30 seconds'
            WHERE id=$1 AND progresso < 100 AND (ate IS NULL OR ate <= $2)
            RETURNING geracao
            """;
        await using var cmd = new NpgsqlCommand(sql, db);
        cmd.Parameters.AddWithValue(id);
        cmd.Parameters.AddWithValue(agora);
        return (int?)await cmd.ExecuteScalarAsync();
    }

    public static async Task Aula11(bool erro, string[] args)
    {
        await Preparar();
        int id = (await Guardar("padaria", "A", 7))!.Value;
        var inicio = new DateTime(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        int a = (await Assumir(id, inicio))!.Value;
        if (!await Avancar(id, 50, a) || await Assumir(id, inicio.AddSeconds(29)) != null)
            throw new Exception("exclusão");
        int b = (await Assumir(id, inicio.AddSeconds(31)))!.Value;
        bool atrasado = await Avancar(id, 100, a, erro);
        Console.WriteLine($"antigo={a} novo={b} aceitouAntigo={atrasado}");
        Exigir(!atrasado && await Andamento(id) == 50, "trabalhador vencido");
        if (!await Avancar(id, 100, b) || await Andamento(id) != 100)
            throw new Exception("sucessor");
    }
}
```

Volte a `Avancar`. O último argumento habilita o defeito que ignora a comparação de geração. A pessoa com a ficha velha ainda conhece o identificador, o caixa e o próximo estado. A única informação capaz de distingui-la do sucessor é a geração.

```bash
docker compose run --rm -T dev bash montar 11 aula
docker compose run --rm -T dev bash montar 11 erro

./m aula 11
./m erro 11
docker compose run --rm -T dev bash validar 11
```

Na falha, `aceitouAntigo=True`. O problema passa despercebido se o teste só conferir o estado final. Os dois programas poderiam deixar cem escrito no banco. Precisamos observar o instante entre as duas tentativas. O progresso deve continuar em cinquenta depois que A tenta escrever. Só depois B pode concluir.

## O que realmente encerra a autoridade

No nosso acordo, o fim do prazo libera outra tentativa de aquisição. Quem invalida a geração antiga é o sucessor que efetivamente adquiriu o trabalho. Uma chamada tardia sem sucessor ainda pode vencer. Se a regra exigir perda imediata de autoridade ao expirar, também compare o prazo ao gravar. Em um serviço distribuído prefira um relógio de referência comum, por exemplo o do banco, e defina como renovar um trabalho longo.

**Questão de transferência.** A impressora já recebeu a ordem de emitir o recibo. O trabalhador perdeu a concessão antes de registrar a conclusão. A comparação no PostgreSQL impede que uma segunda folha saia?

**Comentário.** Não temos controle sobre o efeito físico já solicitado. A impressora ou seu intermediário precisaria reconhecer a identificação da ordem repetida, ou o processo teria de prever conciliação. Nosso próximo efeito também atravessa uma fronteira. Outra empresa receberá um aviso de que o arquivo ficou pronto.

---

[Um pedido que leva minutos](10%20-%20Um%20pedido%20que%20leva%20minutos.md) · [Sumário](Sum%C3%A1rio.md) · [A assinatura do aviso](12%20-%20A%20assinatura%20do%20aviso.md)
