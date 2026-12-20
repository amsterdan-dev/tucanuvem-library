# 11. Duas versões na mesma agenda

Bia fez a reserva na versão azul e perdeu a resposta. O celular repete o pedido alguns segundos depois, já na verde. A oficina passou a registrar se uma reserva veio do balcão ou da web. Se a versão nova exigir essa informação no recibo antigo, Bia receberá um conflito para uma vaga que já é dela.

## Construa uma matriz antes da migração

Queremos guardar a origem operacional sem alterar o contrato público de `Pedido`. Neste exercício, tudo que entra pela versão antiga recebe a classificação convencional `balcao`. A candidata grava `web`. É uma simplificação explícita da oficina, não uma maneira confiável de descobrir o dispositivo do usuário.

| Código | Tabela inicial | Tabela expandida |
| --- | --- | --- |
| Azul, sem coluna na lista de inserção | Funciona | Banco preenche o padrão |
| Verde em modo web | Falta a coluna | Escreve o canal e lê recibos de ambas |

A ordem segura nasce dessa tabela. Expanda a capacidade de armazenamento, permita a coexistência e só depois considere retirar o suporte antigo. A abordagem é conhecida como expandir e contrair. Se precisássemos renomear um campo, poderíamos adicionar outro, manter as escritas compatíveis durante a transição, preencher e conferir os dados antigos e só então mover leitores e remover o campo original.

## A menor mudança no banco

Use o palco da etapa 10. Guarde a imagem azul existente. Construiremos somente a verde. O script de inicialização de um volume novo não migra um banco que já existe. Precisamos de uma operação explícita.

**Arquivo `db/expandir.sql`**

```sql
BEGIN;
SET LOCAL lock_timeout = '2s';
ALTER TABLE agenda ADD COLUMN IF NOT EXISTS canal text NOT NULL DEFAULT 'balcao';
COMMIT;
```

O padrão constante permite que a versão antiga continue omitindo a coluna. Para reservas históricas, afirmar uma origem inventada seria perigoso em uma auditoria. Num sistema que desconhece essa informação, eu escolheria um valor distinto, como `desconhecido`, e preservaria essa incerteza.

Leia as regras de [ALTER TABLE](https://www.postgresql.org/docs/18/sql-altertable.html) e [travas no PostgreSQL](https://www.postgresql.org/docs/18/explicit-locking.html). Mesmo uma operação que evita reescrever cada linha pode precisar de acesso exclusivo. O prazo local limita a espera por uma trava. Ele não estabelece um teto para toda a migração. Se a espera expirar, examine as transações concorrentes antes de reagendar. `IF NOT EXISTS` permite repetir a inclusão, mas não corrige uma coluna já existente com tipo ou padrão errado.

## Faça a candidata reconhecer a dependência

**Em `Virada/Agenda.cs`, substitua**

```csharp
    static async Task<IResult> Pronta(NpgsqlDataSource db, CancellationToken ct)
    {
        try
        {
            await using var cmd = db.CreateCommand("SELECT 1 FROM agenda LIMIT 1");
            await cmd.ExecuteScalarAsync(ct);
            return Results.Ok();
        }
        catch (Exception e) when (e is NpgsqlException or TimeoutException)
        {
            return Results.StatusCode(503);
        }
    }

    static async Task<IResult> Reservar(Pedido p, NpgsqlDataSource db, CancellationToken ct)
    {
        if (p.Oficina == Guid.Empty || p.Id == Guid.Empty ||
            string.IsNullOrWhiteSpace(p.Cliente) || p.Cliente.Length > 60 ||
            p.Horario == default || p.Horario.Ticks % TimeSpan.TicksPerMinute != 0)
            return Results.BadRequest();

        await using var gravar = db.CreateCommand("""
```

**Por**

```csharp
    static async Task<IResult> Pronta(NpgsqlDataSource db, IConfiguration cfg, CancellationToken ct)
    {
        try
        {
            await using var cmd = db.CreateCommand(cfg["CANAL"] == "web"
                ? "SELECT canal FROM agenda LIMIT 1" : "SELECT 1 FROM agenda LIMIT 1");
            await cmd.ExecuteScalarAsync(ct);
            return Results.Ok();
        }
        catch (Exception e) when (e is NpgsqlException or TimeoutException)
        {
            return Results.StatusCode(503);
        }
    }

    static async Task<IResult> Reservar(Pedido p, NpgsqlDataSource db, IConfiguration cfg, CancellationToken ct)
    {
        if (p.Oficina == Guid.Empty || p.Id == Guid.Empty ||
            string.IsNullOrWhiteSpace(p.Cliente) || p.Cliente.Length > 60 ||
            p.Horario == default || p.Horario.Ticks % TimeSpan.TicksPerMinute != 0)
            return Results.BadRequest();

        await using var gravar = db.CreateCommand(cfg["CANAL"] == "web" ? """
            INSERT INTO agenda (oficina, pedido, cliente, horario, canal)
            VALUES ($1, $2, $3, $4, 'web') ON CONFLICT DO NOTHING
            """ : """
```

A verificação de prontidão da verde referencia a coluna mesmo quando não há linhas. O banco precisa resolver o nome para executar a consulta. Uma tabela antiga deve impedir a entrada dessa versão antes que o primeiro cliente descubra o problema.

Mantivemos a consulta de repetição independente do canal. Uma repetição recupera uma intenção já aceita. Incluir a classificação operacional nesse teste faria uma mesma intenção parecer diferente na outra versão. O canal original deve permanecer o da criação.

**Arquivo `Virada/Ponte.cs`**

```csharp
static class Ponte
{
    public static async Task<int> Verificar(string primeira, string segunda)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(6) };
        var p = new Pedido(Guid.NewGuid(), Guid.NewGuid(), "Bia",
            new DateTimeOffset(2030, 1, 5, 12, 0, 0, TimeSpan.Zero));
        using var criar = await http.PostAsJsonAsync(primeira + "/agendamentos", p);
        var local = p with { Horario = p.Horario.ToOffset(TimeSpan.FromHours(-3)) };
        using var repetir = await http.PostAsJsonAsync(segunda + "/agendamentos", local);
        using var nome = await http.PostAsJsonAsync(segunda + "/agendamentos",
            local with { Cliente = "Dora" });
        Console.WriteLine($"troca de cliente={(int)nome.StatusCode}");
        Console.WriteLine($"{p.Oficina} {primeira}={(int)criar.StatusCode} {segunda}={(int)repetir.StatusCode}");
        return (int)criar.StatusCode == 201 && (int)repetir.StatusCode == 200 &&
            (int)nome.StatusCode == 409 &&
            await criar.Content.ReadFromJsonAsync<Pedido>() == p &&
            await repetir.Content.ReadFromJsonAsync<Pedido>() == p ? 0 : 18;
    }
}
```

**Em `Virada/Program.cs`, substitua**

```csharp
if (args is ["servir"])
```

**Por**

```csharp
if (args is ["ponte", var de, var para]) return await Ponte.Verificar(de, para);

if (args is ["servir"])
```

O ensaio usa **o mesmo pedido** nas duas pontas. Compare isso com rodar duas vezes o comando `provar`. Cada execução daquele comando cria uma oficina diferente, portanto poderia passar mesmo que a verde não reconhecesse os recibos da azul.

**Em `compose.palco.yaml`, substitua**

```yaml
  porta:
```

**Por**

```yaml
  verde:
    extends:
      service: azul
    image: ${VERDE:-virada-oficina:verde}
    environment:
      CANAL: web
  fiscal:
    image: ${VERDE:-virada-oficina:verde}
    pull_policy: never
    environment:
      SSL_CERT_FILE: /publica/raiz.crt
    volumes:
      - publica:/publica:ro
  porta:
```

A verde herda o acesso ao banco e a configuração do proxy. A imagem e a variável de canal mudam. O serviço `fiscal` usa a imagem nova como cliente. Sua autoridade pública permite verificar HTTPS sem desligar a validação. Ele não tem acesso à chave da API nesta etapa.

## Passe pelos dois sentidos

```bash
# Máquina A
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml exec -T db psql -X -U postgres -d oficina -v ON_ERROR_STOP=1 < db/expandir.sql
docker build --build-arg REVISAO=verde -t "$VERDE" .
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml up -d --wait --wait-timeout 75 verde
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml run --rm --no-deps -T fiscal ponte http://azul:8080 http://verde:8080
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml run --rm --no-deps -T fiscal ponte http://verde:8080 http://azul:8080
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml exec -T db psql -X -U postgres -d oficina -v ON_ERROR_STOP=1 -c 'SELECT oficina, canal, cliente FROM agenda ORDER BY oficina;'
```

O primeiro comando usa uma sessão administrativa local ao contêiner do banco para alterar o esquema. A conta `balcao` da API continua sem poderes de migração. `ON_ERROR_STOP` evita que o cliente prossiga depois de uma falha. Não entregue essa sessão administrativa ao servidor web.

Procure `troca de cliente=409` nos dois sentidos. Mudamos a forma de escrever o horário antes de repetir. A outra versão tem de reconhecer o mesmo instante e, na terceira tentativa, recusar a troca de Bia por Dora.

Anote os dois identificadores de oficina. Na primeira direção espere `azul:8080=201` e `verde:8080=200`. Na segunda, `verde:8080=201` e `azul:8080=200`. A saída SQL deve mostrar uma linha por identificador, primeiro com `balcao` para quem criou na azul e `web` para quem criou na verde. A ordem exibida é a dos identificadores. O ensaio sai com 18 se o par de respostas ou o recibo divergir.

## Experimente retirar a expansão cedo demais

Somente neste banco descartável, envie **a linha inteira** em uma sessão nova. A transação agrupa a remoção experimental e a leitura. O erro esperado aborta a transação e o encerramento da conexão desfaz a alteração. Não execute a remoção isolada.

```bash
# Máquina A
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml exec -T db psql -X -U postgres -d oficina -v ON_ERROR_STOP=1 -c 'BEGIN; ALTER TABLE agenda DROP COLUMN canal; SELECT canal FROM agenda; ROLLBACK;'
echo "$?"
```

Observamos `column "canal" does not exist` e retorno 1. Confira a restauração com uma nova escrita da verde. A imagem azul ainda atende a entrada HTTPS.

**Em `m`, substitua**

```bash
  help) echo "versao | servir | publicar | subir | conferir | pronta | provar | sql | restaurar | auditar | imagem | inspecionar | conferir-imagem | ci | palco | https | registrar | ambiente | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "versao | servir | publicar | subir | conferir | pronta | provar | sql | restaurar | auditar | imagem | inspecionar | conferir-imagem | ci | palco | https | registrar | ambiente | fiscal | dotnet | shell | down" ;;
  fiscal) exec docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml run --rm --no-deps -T fiscal "$@" ;;
```

```bash
# Máquina A
./m fiscal ponte http://verde:8080 http://azul:8080
./m fiscal provar https://oficina.test:8443
```

Se a segunda versão não iniciar, confira `CANAL`, o resultado da migração e a presença da coluna no mesmo banco que o processo usa. Um contêiner saudável no banco não garante compatibilidade da tabela.

## Sua vez

A equipe quer remover o padrão de `canal` logo após mudar o tráfego para a verde. Uma manhã inteira de observação parece tranquila. Que informação falta antes de aprovar a contração?

### Depois da tentativa

Enquanto o recuo para a azul for uma opção, ela ainda precisa gravar omitindo a coluna. Sem o padrão, a restrição de valor obrigatório pode rejeitar essas inserções. Também verificaria tarefas antigas e consumidores fora da API. Manter a coluna e o padrão por mais tempo custa algum espaço e disciplina de manutenção. Retirá-los cedo pode invalidar o plano de recuperação justamente durante um incidente.

[Voltar ao sumário](Sum%C3%A1rio.md)
