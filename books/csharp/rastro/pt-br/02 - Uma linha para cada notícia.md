# 2. Uma linha para cada notícia

Nara telefona e conta que a caixa aqueceu no caminho. O quadro agora mostra 4,5 °C. Se guardarmos só o número mais recente, o que sobrará para investigar a viagem?

O diário representa observações recebidas. Uma linha não substitui a anterior. Essa escolha conserva dados para novas perguntas e custa espaço, manutenção de índices e uma política de retenção. O modelo do exercício permite de menos 80 a mais 80 graus por escolha da faixa fictícia do equipamento. É um limite de entrada, sem recomendação sobre transporte real.

O endereço de escrita recebe uma leitura. O banco gera uma sequência e registra o instante de chegada com `clock_timestamp()`. A sequência é um número atribuído no momento de inserir, sem promessa de ordem de confirmação entre sessões. O identificador externo é a chave de repetição. Gravar tempos em UTC facilita a comparação. Reservamos a palavra vazia e o sinal de ausência do laboratório fora do vocabulário de posições.

## Quando falta a temperatura

Um sensor envia uma leitura `zero` às 14h. O horário e a posição chegaram, mas o campo `decimos` ficou de fora. Se o programa preencher o inteiro com zero, teremos inventado uma medição de 0 °C. Há uma segunda consequência. Quando o sensor reenviar a temperatura real, a primeira versão já terá ocupado o identificador.

Vamos exigir que o primeiro pedido receba 400. Depois, usando o mesmo identificador, enviamos o valor zero explicitamente e esperamos 201. O segundo resultado demonstra que o erro inicial não consumiu a chave. A faixa de temperaturas é outra decisão. Um valor presente ainda pode estar fora do intervalo aceito pelo aparelho.

O código da carga será parte de uma URL. Para que uma carga aceita também possa ser encontrada, admitimos entre 1 e 64 letras latinas sem acento, dígitos, hífen ou sublinhado. O identificador da observação tem outra função e pode conter uma barra. Reservamos `saiu` para a informação do portão e `-` para a ausência de resultado. O identificador da leitura e o nome do ponto podem conter outros caracteres. Devem ter conteúdo e não podem incluir o caractere nulo (`\0` no C#), que a coluna de texto do PostgreSQL não representa. Exigimos 400 nos dois casos e conferimos que a leitura válida ainda entra.

`InstanteValido` recusa o instante padrão e dados mais precisos que um microssegundo. A razão ficará visível quando repetirmos uma leitura. Use horários com `Z` ou deslocamento explícito nos exemplos para que computadores em fusos diferentes interpretem a mesma hora.

### Arquivo `aulas/02Diario.cs`

```csharp
public sealed class Diario() : Etapa(2, "201,400", "201,201")
{
    public override string Sql => """
        create table if not exists diario(
          id text primary key, carga text not null, instante timestamptz not null,
          ponto text not null, decimos int not null check(decimos between -800 and 800),
          recebido timestamptz not null default clock_timestamp(),
          numero bigint generated always as identity unique);
        create table if not exists identidades(
            id text constraint identidade_unica primary key);
        create or replace function lembrar() returns trigger language plpgsql as $$
        begin
          insert into identidades values(new.id);
          return new;
        end $$;
        create or replace trigger lembrar after insert on diario
          for each row execute function lembrar()
        """;
    public static bool TextoValido(string? valor) =>
        !string.IsNullOrWhiteSpace(valor) && !valor.Contains('\0');
    public static bool CargaValida(string? carga) =>
        carga is { Length: >= 1 and <= 64 } &&
        carga.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');

    public static bool InstanteValido(DateTimeOffset instante) =>
        instante != default && instante.Ticks % TimeSpan.TicksPerMicrosecond == 0;

    public static async Task<int> Gravar(Banco db,Leitura l)
    {
        if (!TextoValido(l.Id) || !CargaValida(l.Carga) ||
            !TextoValido(l.Ponto) || l.Ponto is "-" or "saiu" || !InstanteValido(l.Instante) ||
            l.Decimos is < -800 or > 800) return 400;
        try
        {
            var n=await db.Mudar("""
                insert into diario(id,carga,instante,ponto,decimos)
                values($1,$2,$3,$4,$5) on conflict(id) do nothing
                """,l.Id,l.Carga,l.Instante.UtcDateTime,l.Ponto,l.Decimos);
            if (n==1) return 201;
        }
        catch(PostgresException e) when (e.SqlState==PostgresErrorCodes.UniqueViolation
            && e.ConstraintName=="identidade_unica")
        {
            return 410;
        }
        var igual=await db.Ler("""
            select 1 from diario where id=$1 and carga=$2 and instante=$3
            and ponto=$4 and decimos=$5
            """,l.Id,l.Carga,l.Instante.UtcDateTime,l.Ponto,l.Decimos);
        return igual=="1" ? 200 : 409;
    }

    public override void Mapear(WebApplication app,Banco db)
    {
        app.MapPost("/leituras",async (Leitura l) => Results.StatusCode(await Gravar(db,l)));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var x=Relogio.Marco("d1","R2",840,"patio");
        var sem = new { id="zero",carga="Z2",ponto="via",instante=x.Instante };
        Mesa.Exigir(await mesa.Post("/leituras",sem)==400,"temperatura ausente virou zero");
        Mesa.Exigir(await mesa.Post("/leituras",x with {Id="zero",Carga="Z2",Decimos=0})==201,
            "zero explícito é válido");
        Mesa.Exigir(await mesa.Post("/leituras",x with {Carga="A/B"})==400,"carga fora do contrato");
        Mesa.Exigir(await mesa.Post("/leituras",x with {Ponto="saiu"})==400,"saída sem portão");
        Mesa.Exigir(await mesa.Post("/leituras",x with {Id="d1\0"})==400,"id com caractere nulo");
        Mesa.Exigir(await mesa.Post("/leituras",x with {Ponto="via\0"})==400,"ponto com caractere nulo");
        var a=await mesa.Post("/leituras",x);
        var b=await mesa.Post("/leituras",x with { Id="d2",Decimos=risco?50:5000 });
        return $"{a},{b}";
    }
}
```

## O bilhete que não volta a circular

Imagine que a equipe descarte uma observação depois de gerar seu relatório. A chave primária do diário deixa de proteger aquele identificador. Uma nova leitura com o mesmo código poderia entrar como se fosse inédita. A análise ainda conheceria o resultado anterior.

A tabela `identidades` guarda os códigos já consumidos. Um gatilho é uma ação do banco associada a uma escrita. Aqui ele registra o código após a inserção efetiva, na mesma transação. Quando a linha ainda existe, o conflito tratado no `insert` impede uma nova inserção e o gatilho não é chamado. A aplicação pode comparar os campos. Já um código retirado encontra espaço no diário, mas colide com a chave `identidade_unica` no registro de códigos. A instrução inteira é revertida. Só essa restrição recebe o tratamento 410, indicando que a identidade foi encerrada.

Isso custa uma escrita e um índice adicionais, além de espaço pela duração do acordo. O projeto começa do zero. Num sistema antigo, primeiro seria preciso recuperar as identidades conhecidas e coordenar a ativação do gatilho com os produtores.

## Faça a prova

Um valor de 45 representa 4,5 graus. A segunda requisição envia 5000, fora da faixa. A contraprova envia 50 e ganha uma nova linha. Validar somente na API deixaria o banco exposto a outro escritor, por isso o intervalo aparece também como restrição. O caminho de importação em lote terá de respeitar as demais regras.

```bash
docker compose run --rm -T dev bash montar aula 02
docker compose run --rm -T dev bash montar erro 02
docker compose run --rm -T dev bash montar aula 02
```

```text
02 OK | 201,400 | alvo 201,400
02 DIVERGIU | 201,201 | alvo 201,400
02 OK | 201,400 | alvo 201,400
```

Com o atalho, rode `./m aula 02`, depois `./m erro 02` (saída 42) e novamente `./m aula 02`.

## Agora é com você

Se um aparelho trocar a escala e mandar 45 querendo dizer quarenta e cinco graus, a validação atual percebe?

## Uma forma de conferir

Não. O número é plausível nas duas escalas. Um contrato com versão, unidade e testes de calibração reduz a ambiguidade. No diário atual a unidade está no acordo chamado `Decimos`. Uma origem com outra escala precisa de um tradutor antes da gravação.

[Comandos, conexões e parâmetros no Npgsql](https://www.npgsql.org/doc/basic-usage.html) · [Instantes, datas e fusos no PostgreSQL](https://www.postgresql.org/docs/18/datatype-datetime.html)

[Propriedades obrigatórias no System.Text.Json](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/required-properties)

---

[O caminhão que voltou sem dar ré](01%20-%20O%20caminh%C3%A3o%20que%20voltou%20sem%20dar%20r%C3%A9.md) · [Sumário](Sum%C3%A1rio.md) · [O mesmo instante com outro relógio](03%20-%20O%20mesmo%20instante%20com%20outro%20rel%C3%B3gio.md)
