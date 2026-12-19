# 5. Duas saídas, nenhum plantonista

A placa no portão diz que a entrada precisa de pelo menos uma pessoa enquanto a feira estiver aberta. Lia e Rui estão presentes. Os dois recebem um chamado para ajudar no auditório. O balcão de Lia pergunta quantas pessoas estão ativas. O balcão de Rui faz a mesma pergunta.

No lugar de cada atendente, você autorizaria a saída vendo duas pessoas? Suponha que cada atendente faça a consulta e as duas gravações dentro de uma transação, sempre no mesmo banco primário. Ainda falta alguma proteção?

## Escreva antes a regra de aprovação

Para este ensaio há duas pessoas diferentes, cada uma pede uma única vez e a feira exige uma pessoa no portão. A condição para aprovar é que, depois de retirar a solicitante, ainda reste pelo menos uma presença. Sabemos que a solicitante faz parte da contagem. Se estivesse ausente, o `UPDATE` protegido de `Registrar` detectaria a tentativa. Para uma escala real também teríamos de autenticar quem fez o pedido e validar a qual turno pertence.

Verifique o resultado de duas formas.

- **Integridade de cada saída.** Cada pessoa que saiu tem exatamente um recibo correspondente. Já testamos a gravação do par no capítulo 3.
- **Cobertura coletiva.** O número de pessoas ativas no portão precisa continuar maior ou igual a um. Com dois pedidos independentes e válidos, esperamos ainda que uma das duas saia. Negar sempre preservaria a cobertura à custa do atendimento.

Um teste que só contasse recibos poderia chamar de sucesso o incidente que abriu o livro.

![Dois balcões leem duas presenças antes de autorizar as saídas. Se o segundo contar só depois da primeira saída, verá uma pessoa e recusará o pedido.](imagens/portao.png)

## Mude um único instante

Na versão `juntas`, a leitura de B ocorre antes de A alterar qualquer linha. Em `fila` ela acontece depois da confirmação de A. Nos dois casos começamos as duas transações antes de consultar a lista e mantemos o isolamento padrão da aula anterior.

## Um recibo e uma pessoa ainda podem estar errados

Lia saiu. Rui ficou. A impressora registrou a saída em nome de Rui. Conte a equipe. Conte os recibos. Os totais parecem bons. Qual linha está errada?

| Pessoa | Continua ativa? | Tem recibo de saída? | O que investigar |
| --- | --- | --- | --- |
| Lia | Não | Não | Falta o recibo |
| Rui | Sim | Sim | Há um recibo indevido |

As duas linhas estão erradas. Para uma presença correta, as duas respostas são opostas. Por isso a igualdade entre `ativa` e a existência do recibo conta **erros**. A junção pela esquerda, `LEFT JOIN`, mantém Lia na consulta mesmo sem recibo. Com uma junção que exigisse os dois lados, perderíamos justamente a pessoa que saiu sem comprovante.

Repare nas duas contagens. `count(r.pessoa)` deixa de fora as linhas em que falta o recibo. `count(*) FILTER` conta as linhas que obedecem à condição. Vamos calcular tudo na mesma consulta para examinar o mesmo instante. Contamos com as chaves do capítulo 2 para ter no máximo um recibo por pessoa e turno.

**Arquivo `Escala/Cobertura.cs`**

```csharp
using Npgsql;

static class Cobertura
{
    public static async Task<int> Comparar(NpgsqlDataSource fonte, bool juntas)
    {
        const string turno = "portao";
        await using var a = await fonte.OpenConnectionAsync();
        await using var b = await fonte.OpenConnectionAsync();
        await Dados.Preparar(a, turno);

        await using var ta = await a.BeginTransactionAsync();
        await using var tb = await b.BeginTransactionAsync();
        int viuA = await Dados.Contar(a, turno);
        int viuB = juntas ? await Dados.Contar(b, turno) : -1;

        if (viuA > 1) await Saida.Registrar(a, turno, "Lia");
        await ta.CommitAsync();

        if (!juntas) viuB = await Dados.Contar(b, turno);
        if (viuB > 1) await Saida.Registrar(b, turno, "Rui");
        await tb.CommitAsync();

        Console.WriteLine($"Lia viu={viuA} Rui viu={viuB}");
        return await Auditar(fonte, turno);
    }

    public static async Task<int> Auditar(NpgsqlDataSource fonte, string turno)
    {
        await using var c = await fonte.OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand("""
            SELECT count(*) FILTER (WHERE p.ativa), count(r.pessoa),
                   count(*) FILTER (WHERE p.ativa = (r.pessoa IS NOT NULL))
            FROM presenca p LEFT JOIN recibo r USING (turno, pessoa)
            WHERE p.turno = $1
            """, c);
        cmd.Parameters.AddWithValue(turno);
        await using var leitura = await cmd.ExecuteReaderAsync();
        await leitura.ReadAsync();
        long ativas = leitura.GetInt64(0);
        long recibos = leitura.GetInt64(1);
        long divergencias = leitura.GetInt64(2);
        Console.WriteLine($"cobertura={ativas} recibos={recibos}");
        if (divergencias != 0)
        {
            Console.WriteLine($"pares incorretos={divergencias}");
            return 19;
        }
        return (ativas, recibos) switch { (0, 2) => 18, (1, 1) => 0, _ => 19 };
    }
}
```

O valor `-1` é uma marca local de “ainda não lemos”. A decisão de B só vem depois de substituí-lo pela contagem real. Em `juntas` guardamos o número e não perguntamos novamente. Durante esse intervalo, A pode alterar a premissa sobre a qual B decidiu.

Há duas transações em andamento, ainda que o programa só aguarde um comando por vez. Essa execução dirigida é uma maneira de reproduzir um intercalamento possível. Ela testa uma propriedade lógica. Não mede o tempo que um banco real leva para processar uma rajada.

**Em `Escala/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: acesso papel | inscricao repetir|nova | saida solta|atomica|valida | janelas prever|confirmar|desfazer");
```

**Por**

```csharp
if (args is ["cobertura", "juntas" or "fila"])
    return await Cobertura.Comparar(fonte, args[1] == "juntas");

Console.Error.WriteLine("Uso: acesso papel | inscricao repetir|nova | saida solta|atomica|valida | janelas prever|confirmar|desfazer | cobertura juntas|fila");
```

## Quem cometeu o erro?

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Escala -c Release -- cobertura juntas
echo "$?"
docker compose run --rm -T dev dotnet run --project Escala -c Release -- cobertura fila
echo "$?"
```

```text
Lia viu=2 Rui viu=2
cobertura=0 recibos=2
18
Lia viu=2 Rui viu=1
cobertura=1 recibos=1
0
```

Reconstrua a primeira execução.

1. A conta Lia e Rui. B também. Ninguém leu um valor ainda não confirmado.
2. A altera a linha de Lia e cria o recibo de Lia. As duas gravações são confirmadas.
3. B usa o número que guardou. O `UPDATE` encontra Rui ainda ativo e afeta uma linha. O recibo de Rui tem chave diferente. B confirma.
4. Ao chegarmos ao portão há dois recibos corretos e zero pessoas. O código 18 é a assinatura desse resultado. Uma combinação inesperada retorna 19.

Por que o filtro `AND ativa` não nos salvou? Ele protegeu a presença de Rui contra uma segunda baixa de Rui. Quem mudou foi Lia. A regra dependia de um conjunto de registros mais amplo do que a linha que B escreveu. Esse padrão de leituras sobrepostas e escritas em linhas distintas que quebram uma regra é conhecido como *write skew*, ou desvio de escrita.

Em uma execução serial, um pedido inteiro terminaria antes de começar o outro. Se Lia sair primeiro, Rui conta um. Se Rui sair primeiro, Lia conta um. Nenhuma dessas ordens explica o resultado de zero. Esse raciocínio dá um critério melhor do que “parece haver uma corrida”. Mostramos que o resultado não tem explicação serial.

**Em `m`, substitua**

```bash
  help) echo "init | up | sql | acesso | inscricao | saida | janelas | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "init | up | sql | acesso | inscricao | saida | janelas | cobertura | dotnet | shell | down" ;;
  cobertura) escala cobertura "$@" ;;
```

```bash
# Máquina A
./m cobertura juntas
echo "$?"
./m cobertura fila
echo "$?"
```

Use uma leitura externa para conferir as identidades. Repita `./m cobertura juntas` antes da consulta e depois restaure o controle com `./m cobertura fila`.

```bash
# Máquina A
./m cobertura juntas
./m sql -c "SELECT p.pessoa, p.ativa, r.motivo FROM presenca p LEFT JOIN recibo r USING (turno,pessoa) WHERE turno='portao' ORDER BY pessoa;"
./m cobertura fila
```

## Provoque a troca de nome

Numa cópia do projeto, procure em `Saida.Registrar` a última chamada de `Dados.Gravar`. Somente na inserção do recibo, substitua o argumento `pessoa` por `"Rui"`. Preveja as três contagens e execute `./m cobertura fila`. Confira o código com `echo "$?"` imediatamente depois.

**Resposta comentada.** O total continua em uma pessoa e um recibo. Agora aparecem `pares incorretos=2` e retorno 19. A referência a Rui é válida porque ele existe naquele turno. A chave estrangeira sozinha não sabe que Lia pediu a saída. Restaure o argumento, rode o mesmo comando e espere zero. No ensaio `juntas` as identidades estão certas e a cobertura continua errada. São duas perguntas independentes.

## Colocar na fila é uma solução?

O modo `fila` é um controle experimental. Ele prova que, se o segundo observar o primeiro a tempo, o código responde como desejamos. Num sistema com várias instâncias, ninguém garante esse roteiro só porque o teste passou. Uma trava local protegeria apenas a instância que a possui. Recontar duas vezes reduziria uma janela sob certas cargas. Ainda seria possível enfileirar as duas últimas leituras antes da primeira confirmação.

## Sua vez

Acrescente Bia no papel. Agora três pessoas estão presentes e a cobertura mínima é duas. Lia e Rui pedem para sair. Escreva a condição sem usar o número mágico `1`. Seria suficiente substituir o nível padrão por um retrato estável, que mostrasse sempre as mesmas três pessoas a cada balcão?

### Depois da tentativa

A condição é `ativas - 1 >= minimo` para uma pessoa ativa que pede saída. Os dois balcões podem ver três e ambos aceitar. Bia ficará sozinha. Um retrato estável pode manter as duas leituras perfeitamente coerentes com o passado e ainda permitir escritas incompatíveis. No PostgreSQL, `Repeatable Read` pode ter anomalias de serialização. Compare as garantias na [documentação de isolamento](https://www.postgresql.org/docs/18/transaction-iso.html). Na próxima aula o servidor vai interromper uma decisão. Nossa responsabilidade será descobrir onde recomeçar.

[Voltar ao sumário](Sum%C3%A1rio.md)
