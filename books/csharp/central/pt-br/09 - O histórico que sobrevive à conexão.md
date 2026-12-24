# 9. O histórico que sobrevive à conexão

Duas atendentes respondem ao mesmo tempo. A primeira tenta mandar “Oi”, perde a confirmação e aperta enviar novamente. A segunda manda “Olá”. Ao abrir o histórico, Bia deveria encontrar duas saudações ou três?

O texto não identifica a intenção. Duas pessoas podem escrever exatamente a mesma frase. Uma única pessoa pode tentar enviar a mesma solicitação duas vezes. Vamos dar um identificador ao pedido e uma posição ao resultado confirmado.

Confira o nome anotado com `echo "$COMPOSE_PROJECT_NAME"` e verifique `db` com `docker compose ps`. Só prossiga na sua bancada de treinamento. As aulas 9, 11, 12, 13 e 14 recriam os dados das duas salas com `Preparar` a cada execução. Guarde as observações antes de avançar.

## Separe dois tipos de unicidade

| Chave | Pergunta respondida |
| --- | --- |
| Sala e pedido | Já aceitei esta intenção? |
| Sala e posição | Qual mensagem ocupa este lugar no histórico? |

Cada sala guarda o último número utilizado. Ao escrever, bloqueamos a linha daquela sala, procuramos uma repetição e só então reservamos a posição seguinte. O incremento e a mensagem ficam na mesma transação. Uma reversão retira os dois. Uma sala recebe uma ordem local de gravação. Salas diferentes podem avançar independentemente.

Por que evitar simplesmente calcular `max(posicao) + 1`? Imagine duas conexões lendo 41 antes que qualquer uma grave. As duas proporiam 42. A chave primária protegeria o banco, mas alguém precisaria tratar o conflito. Preferimos coordenar os escritores da mesma sala no momento da escolha.

## Dispute o mesmo pedido

Em `aulas/09.cs`, `Preparar` reinicia apenas as duas tabelas descartáveis. `Registrar` abre uma conexão própria por chamada. `FOR UPDATE` mantém a exclusão entre escritores até o fim da transação. A busca por repetição também compara o texto. Reutilizar o pedido com conteúdo diferente provoca conflito de unicidade e reversão. Uma API deve traduzir esse conflito para um erro claro, sem divulgar o detalhe interno do banco.

```csharp
static partial class Central
{
    static async Task Preparar()
    {
        await using var db = await Abrir();
        await Alterar(db, """
            CREATE TABLE IF NOT EXISTS salas(id text PRIMARY KEY, ultima bigint NOT NULL);
            CREATE TABLE IF NOT EXISTS mensagens(
                sala text REFERENCES salas(id), posicao bigint, pedido text NOT NULL, texto text NOT NULL,
                PRIMARY KEY(sala,posicao), UNIQUE(sala,pedido));
            TRUNCATE mensagens,salas;
            INSERT INTO salas VALUES ('azul',0),('verde',0);
            """);
    }

    static async Task<long> Registrar(string sala, string pedido, string texto)
    {
        await using var db = await Abrir();
        await using var tx = await db.BeginTransactionAsync();
        await Valor(db, "SELECT ultima FROM salas WHERE id=$1 FOR UPDATE", sala);
        if (await Valor(db, "SELECT posicao FROM mensagens WHERE sala=$1 AND pedido=$2 AND texto=$3",
                        sala, pedido, texto) is long repetida) return repetida;
        long p = (long)(await Valor(db, "UPDATE salas SET ultima=ultima+1 WHERE id=$1 RETURNING ultima",
                                   sala))!;
        await Alterar(db, "INSERT INTO mensagens VALUES($1,$2,$3,$4)", sala, p, pedido, texto);
        await Valor(db, "SELECT pg_notify('central',$1)", sala);
        await tx.CommitAsync();
        return p;
    }

    static async Task<Mensagem[]> Ler(string sala, long apos)
    {
        await using var db = await Abrir();
        await using var cmd = Comando(db, """
            SELECT posicao,texto FROM mensagens WHERE sala=$1 AND posicao>$2 ORDER BY posicao
            """, sala, apos);
        await using var r = await cmd.ExecuteReaderAsync();
        List<Mensagem> lista = [];
        while (await r.ReadAsync()) lista.Add(new(sala, r.GetInt64(0), r.GetString(1)));
        return lista.ToArray();
    }

    public static async Task Aula09(bool erro, string[] args)
    {
        await Preparar();
        var gravadas = await Task.WhenAll(Registrar("azul", "a", "Oi"),
            Registrar("azul", erro ? "c" : "a", "Oi"), Registrar("azul", "b", "Olá"));
        var linhas = await Ler("azul", 0);
        // Primeiro confira a disputa entre as duas intenções.
        Console.WriteLine($"posições={string.Join(",", gravadas)} linhas={linhas.Length}");
        foreach (var m in linhas) Console.WriteLine($"{m.Posicao} {m.Texto}");
        Exigir(gravadas[0] == gravadas[1] && gravadas[0] != gravadas[2] &&
               linhas.Select(m => m.Posicao).SequenceEqual([1L,2L]), "reenvio com nova chave");
        if (linhas.Single(m => m.Posicao == gravadas[0]).Texto != "Oi" ||
            linhas.Single(m => m.Posicao == gravadas[2]).Texto != "Olá")
            throw new Exception("texto em outra posição");
        try { await Registrar("azul", "a", "Outro texto"); throw new Exception("pedido reaproveitado"); }
        catch (PostgresException e) when (e.SqlState == "23505" &&
                                           e.ConstraintName == "mensagens_sala_pedido_key") { }
        if (!(await Ler("azul", 0)).SequenceEqual(linhas) ||
            await Registrar("azul", "d", "Depois") != 3 ||
            await Registrar("verde", "a", "Outra sala") != 1)
            throw new Exception("posição ou sala alterada");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 09 aula
docker compose run --rm -T dev bash montar 09 erro

./m aula 09
./m erro 09
```

Pare logo depois do comando de erro, seja ele o completo ou o atalho `./m erro 09`. Não rode a validação ainda. Ela apagaria os dados que queremos inspecionar.

Iniciamos três chamadas sem esperar a anterior terminar. A prova verifica o resultado sem exigir que uma transação tenha esperado pela outra. Os dois pedidos `a` precisam retornar o mesmo número, o `b` precisa retornar outro e o conjunto ordenado deve conter 1 e 2. A ordem de chegada dos participantes pode variar. Na contraprova a repetição ganha outro identificador. Agora o banco registra três intenções válidas. O problema está antes da escrita. Escolha uma das duas formas da consulta a seguir e procure as chaves `a` e `c`, ambas com o texto “Oi”.

```bash
docker compose exec -T db psql -U postgres -d conversas -v ON_ERROR_STOP=1 -c 'SELECT sala,posicao,pedido,texto FROM mensagens ORDER BY sala,posicao'
./m sql -c 'SELECT sala,posicao,pedido,texto FROM mensagens ORDER BY sala,posicao'
```

Agora valide a aula. A sequência termina com uma execução correta.

```bash
docker compose run --rm -T dev bash validar 09
```

Procure `RECUPERADA 09` e repita a consulta anterior antes de avançar para outra aula.

Compare a saída das três passagens com as posições na tabela recuperada. Dois envios de `a` com a mesma intenção recebem a mesma posição. O pedido `b` ocupa a outra. A ordem entre “Oi” e “Olá” pode mudar. No modo defeituoso a nova chave `c` faz “Oi” aparecer duas vezes em posições distintas. Procure `FALHA 09 reenvio com nova chave`.

Ao consultar o banco depois da execução correta, você verá também uma terceira mensagem azul e a primeira verde. A linha `linhas=2` conta o que existia no fim da disputa inicial. Acompanhe agora a tentativa já escrita no bloco `try` de mandar o pedido `a` com outro texto. Na mesma sala ele precisa esbarrar na restrição do par sala e pedido. Até a posição que a transação tentou reservar volta a ficar disponível para “Depois”. Em outra sala, o mesmo identificador inicia uma conversa diferente.

Conferimos o código `23505` e o nome da restrição criada neste esquema. Uma colisão da posição também daria `23505` e teria outra causa. Um servidor exposto ao cliente precisa traduzir o conflito de intenção para uma resposta compreensível sem divulgar detalhes do banco.

## O custo de uma ordem estrita

A linha da sala fica concorrida quando muitos escritores usam o mesmo atendimento. Mantenha a transação curta. Não aguarde uma chamada de rede enquanto segura o bloqueio. `pg_notify` participa da transação do PostgreSQL e será explicado no capítulo 11. A credencial administrativa está limitada ao ensaio. Um serviço real precisa de privilégios restritos e autorização por sala antes da escrita.

Em uma bilheteria, duas filas de atendimento podem ter senhas número 1. Se houver uma única ordem de embarque para ambas, a unidade que precisa ordenar deixa de ser a fila local. A regra do domínio indica onde concentrar o custo.

---

[Quem pode entrar na sala](08%20-%20Quem%20pode%20entrar%20na%20sala.md) · [Sumário](Sum%C3%A1rio.md) · [Mensagens que chegam fora de ordem](10%20-%20Mensagens%20que%20chegam%20fora%20de%20ordem.md)
