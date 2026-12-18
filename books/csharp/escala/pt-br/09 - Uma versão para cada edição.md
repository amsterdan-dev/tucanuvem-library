# 9. Uma versão para cada edição

O plantão de Lia na mesa termina às 18h. Uma atendente recebe autorização para antecipar a saída em uma hora. Outro atendente, olhando para a mesma ficha, recebe uma solicitação de duas horas. Ambos apertam Salvar. O sistema responde “uma linha alterada” para cada um e a ficha termina às 16h.

Faça a pergunta que o código sozinho não consegue responder. Eram dois descontos acumuláveis ou duas propostas de horário que precisam de aprovação? Se forem descontos, talvez você espere 15h. Se forem propostas, aceitar automaticamente a última pode apagar uma decisão da coordenação. Vamos implementar a segunda interpretação. Uma alteração só vale se a ficha ainda for a que a pessoa leu.

## Onde se perde uma atualização

| Passo | Atendente A | Atendente B | Horário gravado |
| --- | --- | --- | --- |
| 1 | Lê 18 | Lê 18 | 18 |
| 2 | Calcula 18 − 1 | Calcula 18 − 2 | 18 |
| 3 | Escreve 17 | Aguarda | 17 |
| 4 | | Escreve 16 | 16 |

O PostgreSQL pode ordenar as duas escritas perfeitamente e ainda assim receber 16 como valor absoluto. A informação “calculei a partir de 18” ficou na memória do segundo programa. Cada leitura já terminou quando chega o pedido de edição. Manter uma transação aberta enquanto alguém conversa com Lia custaria uma conexão e talvez travas por tempo indeterminado.

Vamos entregar junto da ficha um comprovante da versão lida. O programa guarda esse valor e o devolve no momento de salvar. O banco compara e escreve na **mesma instrução**. Essa estratégia é conhecida como controle otimista de concorrência. Ela pressupõe que conflitos sejam raros o suficiente para valer a pena tratar os casos que aparecem.

## Faça a versão acompanhar a linha

Continue depois de `./m turno aberto`. O capítulo 7 já deixou o projeto preparado para copiar novos scripts de `db/`.

**Arquivo `db/versao.sql`**

```sql
CREATE SEQUENCE IF NOT EXISTS numero_edicao;
ALTER TABLE presenca
    ADD COLUMN IF NOT EXISTS fim integer NOT NULL DEFAULT 18 CHECK (fim BETWEEN 1 AND 24),
    ADD COLUMN IF NOT EXISTS versao bigint NOT NULL DEFAULT nextval('numero_edicao');

CREATE OR REPLACE FUNCTION trocar_versao() RETURNS trigger
LANGUAGE plpgsql AS $$
BEGIN
    NEW.versao := nextval('numero_edicao');
    RETURN NEW;
END $$;

CREATE OR REPLACE TRIGGER nova_versao BEFORE UPDATE ON presenca
FOR EACH ROW EXECUTE FUNCTION trocar_versao();
```

`fim` é uma hora inteira dentro do dia deste exercício, com 24 representando o limite final. Um agendamento real precisa de data, fuso e precisão adequados à operação. A regra de intervalo impede que nossa pequena conta invente uma hora impossível.

O valor padrão de `versao` dá uma marca a cada linha, inclusive às antigas ao instalar a coluna. O gatilho troca a marca a cada atualização, mesmo se vier do cliente SQL. Isso evita esquecer o incremento em um caminho de edição. O custo é que uma mudança independente, como dar baixa na presença, também invalida uma tela de horários. Para a feira é desejável. Uma aplicação com várias partes independentes talvez prefira versões por parte.

Por que usar uma sequência? `Dados.Preparar` apaga e reinsere as pessoas. Se toda linha nova começasse em 1, uma tela aberta antes da remoção poderia coincidir com a versão inicial da nova Lia. A [sequência do PostgreSQL](https://www.postgresql.org/docs/18/functions-sequence.html) fornece valores distintos no nosso uso normal, mesmo com pedidos concorrentes. Valores consumidos podem deixar lacunas após uma falha. Compare por igualdade. Não interprete a diferença como contagem de edições ou ordem de confirmação.

**Arquivo `Escala/Edicao.cs`**

```csharp
using Npgsql;

static class Edicao
{
    static async Task<(int Fim, long Versao)> Ler(NpgsqlConnection c)
    {
        await using var cmd = new NpgsqlCommand("""
            SELECT fim,versao FROM presenca WHERE turno='mesa' AND pessoa='Lia'
            """, c);
        await using var r = await cmd.ExecuteReaderAsync();
        if (!await r.ReadAsync()) throw new InvalidOperationException("Falta Lia");
        return (r.GetInt32(0), r.GetInt64(1));
    }

    static async Task<int> Alterar(NpgsqlConnection c, int fim, long lida, bool conferir)
    {
        await using var cmd = new NpgsqlCommand("""
            UPDATE presenca SET fim=$1
            WHERE turno='mesa' AND pessoa='Lia' AND (NOT $2 OR versao=$3)
            """, c);
        cmd.Parameters.AddWithValue(fim);
        cmd.Parameters.AddWithValue(conferir);
        cmd.Parameters.AddWithValue(lida);
        return await cmd.ExecuteNonQueryAsync();
    }

    public static async Task<int> Editar(NpgsqlDataSource fonte, bool conferir)
    {
        await using var a = await fonte.OpenConnectionAsync();
        await using var b = await fonte.OpenConnectionAsync();
        await Turnos.Migrar(a, "versao.sql");
        await Dados.Preparar(a, "mesa");
        var x = await Ler(a);
        var y = await Ler(b);
        if (x != y || x.Fim != 18) return 27;
        int linhasA = await Alterar(a, x.Fim - 1, x.Versao, conferir);
        int linhasB = await Alterar(b, y.Fim - 2, y.Versao, conferir);
        var atual = await Ler(b);
        Console.WriteLine($"A={linhasA} B={linhasB} fim={atual.Fim} mudou={atual.Versao != y.Versao}");
        return (linhasA, linhasB, atual.Fim, atual.Versao != y.Versao) switch
        {
            (1, 1, 16, true) => 26,
            (1, 0, 17, true) => 0,
            _ => 27
        };
    }
}
```

No comando de escrita, `$1` é a proposta, `$2` liga a conferência e `$3` traz a versão original. Com `conferir` falso, `NOT $2` basta para tornar a condição verdadeira. É a falha deliberada. Em uma operação de negócio ficaria apenas o filtro pela versão, sem permitir ao cliente desativá-lo.

A comparação ocorre no instante da alteração. Uma consulta de versão seguida de uma atualização por nome reabriria a janela do capítulo 7. Sob `Read Committed`, se o `UPDATE` precisar esperar uma escrita concorrente na mesma linha, o PostgreSQL volta a avaliar a condição na versão atualizada. Aqui nem precisamos da espera. O programa fixa uma ordem que produz o problema toda vez.

**Em `Escala/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: acesso papel | inscricao repetir|nova | saida solta|atomica|valida | janelas prever|confirmar|desfazer | cobertura juntas|fila | repetir gravacao|decisao | turno ausente|fechado|aberto | relatorio movel|fixo");
```

**Por**

```csharp
if (args is ["editar", "cega" or "versao"])
    return await Edicao.Editar(fonte, args[1] == "versao");

Console.Error.WriteLine("Uso: acesso papel | inscricao repetir|nova | saida solta|atomica|valida | janelas prever|confirmar|desfazer | cobertura juntas|fila | repetir gravacao|decisao | turno ausente|fechado|aberto | relatorio movel|fixo | editar cega|versao");
```

## Conte as linhas antes de olhar a hora

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Escala -c Release -- editar cega
echo "$?"
docker compose run --rm -T dev dotnet run --project Escala -c Release -- editar versao
echo "$?"
```

```text
A=1 B=1 fim=16 mudou=True
26
A=1 B=0 fim=17 mudou=True
0
```

O 26 demonstra a perda. O 27 indica uma premissa ou resultado inesperado. Observe o segundo zero de `B=0`. Não houve exceção. Nenhuma linha satisfez simultaneamente identidade e versão. Em um sistema real a linha pode ter sido removida. Releia antes de dizer ao usuário qual foi a causa. A [contagem de UPDATE](https://www.postgresql.org/docs/18/sql-update.html) mede as linhas atingidas, inclusive quando o valor proposto já era o valor presente.

**Em `m`, substitua**

```bash
  help) echo "init | up | sql | acesso | inscricao | saida | janelas | cobertura | repetir | turno | relatorio | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "init | up | sql | acesso | inscricao | saida | janelas | cobertura | repetir | turno | relatorio | editar | dotnet | shell | down" ;;
  editar) escala editar "$@" ;;
```

```bash
# Máquina A
./m editar cega
echo "$?"
./m editar versao
echo "$?"
```

## Confira outra semântica

Após `versao`, consulte as duas presenças. Faça agora uma operação que a coordenação confirmou ser **adicional**. Execute a segunda instrução uma vez.

```bash
# Máquina A
./m sql -c "SELECT pessoa,fim,versao FROM presenca WHERE turno='mesa' ORDER BY pessoa;"
./m sql -c "UPDATE presenca SET fim = fim - 2 WHERE turno='mesa' AND pessoa='Lia' RETURNING fim,versao;"
```

A primeira consulta mostra 17 para Lia e 18 para Rui. O comando relativo usa o valor presente na linha. `RETURNING` devolve 15 e uma marca diferente. Se você repetir, descontará mais duas horas. Para voltar ao controle, execute `./m editar versao`. O recomeço repõe as duas fichas.

Essa experiência separa três necessidades. Uma soma autorizada pode ser expressa diretamente no banco. Uma proposta baseada em uma tela antiga pede comparação e resolução. Uma instrução que precisa ser aplicada uma única vez exige identificar o pedido. Guardar a versão de uma linha não identifica quem solicitou a mudança.

## Sua vez

Uma pessoa volta o horário de 17 para 18 antes de B salvar. Seria suficiente comparar apenas o horário original? E se o sistema resolvesse o conflito buscando a nova versão e reenviando automaticamente a proposta de B?

### Depois da tentativa

O horário seria novamente 18 e a comparação do valor aceitaria a proposta. Houve decisões intermediárias que a marca ainda detecta. Trocar a marca em silêncio e reenviar eliminaria essa proteção. Mostre ao atendente a proposta, a ficha atual e a possibilidade de desistir. Se a intenção for uma operação relativa que pode ser recalculada, documente-a e refaça as verificações necessárias.

Ainda há um problema na feira. Lia e Rui podem tentar sair em **linhas diferentes**. A versão da ficha de Rui não muda quando Lia sai. Onde os dois atendentes poderiam encontrar a mesma trava?

[Voltar ao sumário](Sum%C3%A1rio.md)
