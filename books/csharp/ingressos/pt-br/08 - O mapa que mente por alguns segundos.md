# 8. O mapa que mente por alguns segundos

O guichê confirmou o 3. A pessoa na fila olha para a tela da entrada e vê o 3 em verde. O que aconteceu com a promessa do primeiro capítulo?

Até aqui cada consulta lia todos os eventos. Agora queremos responder ao mapa lendo uma linha pronta. Vamos atualizar essa linha num passo separado e segurar esse passo com as mãos. Assim o atraso dura o tempo que precisarmos para observá-lo. É uma forma de estudar a [consistência eventual em CQRS](https://learn.microsoft.com/en-us/azure/architecture/patterns/cqrs) sem um teste que dependa de dormir por alguns segundos.

Acompanhe a cadeira 3 nos dois caminhos. O guichê confirma quando o banco aceita o fato. Até o projetor avançar, a tela mostra a versão anterior.

```text
POST comandos ──► Escrita ──► eventos v1 ──► recibo v1
                                  │
                         POST projetar
                                  │
                                  ▼
GET sessão ◄────────────────── mapas v0 → v1
```

## Uma segunda representação

**Arquivo `db/leitura.sql`**

```sql
CREATE TABLE IF NOT EXISTS mapas (
    sessao uuid PRIMARY KEY,
    versao integer NOT NULL CHECK (versao >= 0),
    livres integer[] NOT NULL
);
GRANT SELECT, INSERT, UPDATE ON mapas TO caixa;
```

O mapa guarda a versão que realmente incorporou e os lugares livres. Eventos permanecem no histórico. O usuário da aplicação agora pode atualizar a tabela derivada. Precisamos instalar a tabela também no banco de testes. Como o volume já existe, o inicializador usado na primeira criação não vai executar essa mudança por nós.

```bash
# Máquina
for nome in ingressos provas; do
    docker compose exec -T db psql -v ON_ERROR_STOP=1 -U aluno -d "$nome" < db/leitura.sql
done
```

`-T` permite alimentar `psql` pelo arquivo. `ON_ERROR_STOP` interrompe o script em caso de erro SQL. Automatize o mesmo passo em `up` para permitir tanto a instalação nova quanto a retomada do projeto.

**Em `m`, substitua**

```bash
            printf 'ADMIN_CHAVE=%s\n' "$chave" >> .env
        fi
        docker compose up -d --build --wait ;;
    down) fixed "$@"; docker compose down ;;
    shell) fixed "$@"; dev bash ;;
```

**Por**

```bash
            printf 'ADMIN_CHAVE=%s\n' "$chave" >> .env
        fi
        docker compose up -d --build --wait
        for nome in ingressos provas; do
            docker compose exec -T db psql -v ON_ERROR_STOP=1 -U aluno -d "$nome" < db/leitura.sql
        done ;;
    down) fixed "$@"; docker compose down ;;
    shell) fixed "$@"; dev bash ;;
```

```bash
# Máquina
./m up
```

Na segunda passagem pode aparecer um aviso de que a relação já existe. `IF NOT EXISTS` permite repetir a criação. Evoluir a estrutura de uma tabela existente exigiria uma migração própria.

## Escolha quem paga pela leitura

**Arquivo `src/Api/Projetor.cs`**

```csharp
using Npgsql;

public sealed class Projetor(NpgsqlDataSource fonte, Banco banco)
{
    public async Task<Mapa> Ler(Guid id, CancellationToken ct)
    {
        await using var cmd = fonte.CreateCommand("SELECT versao, livres FROM mapas WHERE sessao = $1");
        cmd.Parameters.AddWithValue(id);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        if (!await r.ReadAsync(ct)) return Consulta.Montar([]);
        return new(r.GetInt32(0), r.GetFieldValue<int[]>(1));
    }

    public async Task<Mapa> Avancar(Guid id, CancellationToken ct)
    {
        var mapa = Consulta.Montar(await banco.Listar(id, ct));
        await using var cmd = fonte.CreateCommand("""
            INSERT INTO mapas(sessao, versao, livres) VALUES ($1, $2, $3)
            ON CONFLICT (sessao) DO UPDATE SET versao = $2, livres = $3
            WHERE mapas.versao <= $2
            """);
        cmd.Parameters.AddWithValue(id);
        cmd.Parameters.AddWithValue(mapa.Versao);
        cmd.Parameters.AddWithValue(mapa.Livres);
        await cmd.ExecuteNonQueryAsync(ct);
        return await Ler(id, ct);
    }
}
```

Um mapa sem linha representa a versão 0. `Avancar` ainda percorre o histórico inteiro. O custo foi transferido para quem prepara a tela. A condição no `UPDATE` impede que uma projeção mais velha sobrescreva outra mais recente. Na próxima etapa queremos aproveitar o trabalho anterior.

**Em `src/Api/Program.cs`, substitua**

```csharp
builder.Services.AddSingleton<Banco>();
builder.Services.AddSingleton<Bilheteria>();
var app = builder.Build();

app.MapGet("/sessoes/{id:guid}", (Guid id, Bilheteria loja, CancellationToken ct) => loja.Ver(id, ct));
app.MapPost("/sessoes/{id:guid}/comandos",
    async (Guid id, Pedido pedido, Bilheteria loja, CancellationToken ct) =>
```

**Por**

```csharp
builder.Services.AddSingleton<Banco>();
builder.Services.AddSingleton<Bilheteria>();
builder.Services.AddSingleton<Projetor>();
var app = builder.Build();

app.MapGet("/sessoes/{id:guid}", (Guid id, Projetor painel, CancellationToken ct) => painel.Ler(id, ct));
app.MapPost("/sessoes/{id:guid}/projetar",
    (Guid id, Projetor painel, CancellationToken ct) => painel.Avancar(id, ct));
app.MapPost("/sessoes/{id:guid}/comandos",
    async (Guid id, Pedido pedido, Bilheteria loja, CancellationToken ct) =>
```

O GET passa a ler `mapas`. O POST em `/projetar` funciona como o botão de atualização da equipe. Em um serviço contínuo, um processo teria de descobrir sessões pendentes, repetir tentativas e medir atraso. Neste projeto o botão deixa o instante da atualização reproduzível. Sem acioná-lo, o atraso pode durar indefinidamente.

## Renegocie o teste com Lia

**Em `tests/Checks/BilheteriaTests.cs`, substitua**

```csharp
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal(new Recibo(p.Operacao, 1), await resposta.Content.ReadFromJsonAsync<Recibo>(ct));
        var depois = await http.GetFromJsonAsync<Mapa>(url, ct);
        Assert.Equal([1, 2, 4], depois!.Livres);
```

**Por**

```csharp
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal(new Recibo(p.Operacao, 1), await resposta.Content.ReadFromJsonAsync<Recibo>(ct));
        using var avancou = await http.PostAsync(url + "/projetar", null, ct);
        avancou.EnsureSuccessStatusCode();
        var depois = await http.GetFromJsonAsync<Mapa>(url, ct);
        Assert.Equal([1, 2, 4], depois!.Livres);
```

A mudança fica explícita no teste de integração do primeiro capítulo. Entre a gravação e a nova consulta há uma ação. Preserve também o caso que observa a tela **antes** dessa ação.

**Arquivo `tests/Checks/PainelTests.cs`**

```csharp
using Xunit;

public class PainelTests
{
    [Fact]
    public async Task LeituraAtrasada()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var banco = new Banco(fonte);
        var id = Guid.NewGuid();
        var painel = new Projetor(fonte, banco);
        var loja = new Bilheteria(banco);
        await loja.Executar(id, new(Guid.NewGuid(), 3, 0), ct);
        Assert.Equal(0, (await painel.Ler(id, ct)).Versao);
        Assert.Null(await loja.Executar(id, new(Guid.NewGuid(), 3, 1), ct));
        Assert.Equal(1, (await painel.Avancar(id, ct)).Versao);
        Assert.DoesNotContain(3, (await painel.Ler(id, ct)).Livres);
        Assert.Single(await banco.Listar(id, ct));
    }

    [Fact]
    public async Task AvancoRepetido()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var banco = new Banco(fonte);
        var painel = new Projetor(fonte, banco);
        var id = Guid.NewGuid();
        var op = Guid.NewGuid();
        await banco.Adicionar(id, new(1, op, 3, null), ct);
        await banco.Adicionar(id, new(2, Guid.NewGuid(), 3, op), ct);
        await painel.Avancar(id, ct);
        var fim = await painel.Avancar(id, ct);
        Assert.Equal(2, fim.Versao);
        Assert.Equal([1, 2, 3, 4], fim.Livres);
    }
}
```

```bash
# Máquina
./m only PainelTests
./m test
```

São 32 casos. O teste de atraso pede de novo o 3 com a versão correta e recebe recusa enquanto o mapa ainda está na versão 0. O escritor continua tomando decisões pelo histórico. A tela tem direito de atrasar. A regra de posse continua valendo.

**Experimente.** Em `Ler`, quando não houver linha, monte o mapa com `Consulta.Montar(await banco.Listar(id, ct))`. O caso `LeituraAtrasada` agora acusa uma leitura que esconde o atraso e aumenta o custo justamente quando falta a projeção. Restaure o mapa inicial. Na próxima aula vamos fazer o botão trabalhar menos.

## Um mapa adiantado no relógio

A tela foi atualizada há um segundo. A reserva foi aceita há dez segundos. Você pode garantir que a cor da cadeira já mudou?

**Resposta comentada.** O relógio diz quando alguém leu a tela. A posição do último evento aplicado diz até onde a tela acompanhou a história. Consulte o número no recibo e compare com a versão do mapa. Se faltar a venda, uma nova tentativa de venda continua sujeita à decisão da escrita.

**A seguir** · [9. Retomar da linha certa](09%20-%20Retomar%20da%20linha%20certa.md)
