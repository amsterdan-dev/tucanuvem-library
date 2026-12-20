# 9. Duas cópias chegam à recepção

Dois papéis pedem “Consulta às nove”. Pode ser o mesmo pedido em duas vias ou dois pedidos de pessoas diferentes. Conferir a frase resolve? Nina procura o número do pedido e consulta a lista de envios que a equipe já iniciou.

O número é o ID. A lista precisa sobreviver ao encerramento do programa. Vamos guardá-la em uma tabela chamada `entrada`. Esse registro mantido por quem recebe as mensagens é conhecido como **inbox**. O capítulo anterior mostrou por que vamos consultá-lo inclusive quando `Reentregue` for falso.

## Quem assume o risco de repetir

Acrescente uma tabela. A central chama `Preparar` em cada execução, então a estrutura nova aparece no arquivo existente. `Reservar` tenta inserir o ID antes de enviar. O êxito da inserção autoriza a primeira tentativa. Em caso de conflito, compare o aviso inteiro e consulte o estado registrado.

**Em `src/Fluxo/Banco.cs`, substitua**

```csharp
                id TEXT PRIMARY KEY REFERENCES pedidos(id),
                corpo TEXT NOT NULL, publicado INTEGER NOT NULL DEFAULT 0
            );
            """;
```

**Por**

```csharp
                id TEXT PRIMARY KEY REFERENCES pedidos(id),
                corpo TEXT NOT NULL, publicado INTEGER NOT NULL DEFAULT 0
            );
            CREATE TABLE IF NOT EXISTS entrada(
                id TEXT PRIMARY KEY, texto TEXT NOT NULL, seguro INTEGER NOT NULL,
                estado TEXT NOT NULL
            );
            """;
```

**Arquivo `src/Fluxo/Entrada.cs`**

```csharp
namespace Fluxo;

public sealed record Registro(Aviso Aviso, string Estado);
public sealed class IdentidadeDivergente : Exception;

public sealed partial class Banco
{
    public Registro? Consultar(Guid id)
    {
        using var db = Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT texto,seguro,estado FROM entrada WHERE id=$id";
        cmd.Parameters.AddWithValue("$id", id.ToString());
        using var linha = cmd.ExecuteReader();
        if (!linha.Read()) return null;
        var aviso = new Aviso(id, linha.GetString(0), linha.GetBoolean(1));
        return new Registro(aviso, linha.GetString(2));
    }

    public string Reservar(Aviso aviso)
    {
        using var db = Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            INSERT INTO entrada(id,texto,seguro,estado) VALUES ($id,$texto,$chave,$estado)
            ON CONFLICT(id) DO NOTHING
            """;
        cmd.Parameters.AddWithValue("$id", aviso.Id.ToString());
        cmd.Parameters.AddWithValue("$texto", aviso.Texto);
        cmd.Parameters.AddWithValue("$chave", aviso.ComChave);
        cmd.Parameters.AddWithValue("$estado", aviso.ComChave ? "enviando" : "incerto");
        if (cmd.ExecuteNonQuery() == 1) return "enviar";
        var anterior = Consultar(aviso.Id)!;
        if (anterior.Aviso != aviso) throw new IdentidadeDivergente();
        return anterior.Estado == "enviando" ? "enviar" : anterior.Estado;
    }

    public void Concluir(Guid id)
    {
        using var db = Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "UPDATE entrada SET estado='concluido' WHERE id=$id";
        cmd.Parameters.AddWithValue("$id", id.ToString());
        if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException("Reserva ausente.");
    }
}
```

| Estado encontrado em uma cópia | Próxima ação | Motivo |
| --- | --- | --- |
| `enviando` | Enviar com a mesma chave | O fornecedor reconhece a repetição |
| `incerto` | Interromper o reenvio | O fornecedor pode já ter agido |
| `concluido` | Confirmar a entrega | O sucesso foi gravado |

Sem chave, gravamos `incerto` **antes** da primeira chamada. Uma queda logo depois da reserva pode deixar pendente uma operação que nem saiu. Escolhemos aceitar a investigação manual para evitar duplicatas automáticas.

## Posicione o ACK

Assuma por enquanto que o corpo é um evento nosso. Primeiro reserve, depois chame o provedor. Só grave a conclusão após o sucesso. A seguir confirme a entrega no broker. Uma falha antes do ACK deixa o item disponível para reentrega quando o canal fechar.

**Arquivo `src/Fluxo/Consumidor.cs`**

```csharp
using System.Text.Json;

namespace Fluxo;

public sealed class Consumidor(Banco banco, Fila fila, Transporte transporte)
{
    public async Task<string> Passo(CancellationToken ct, Action<string>? marco = null)
    {
        var entrega = await fila.Obter(fila.Nome, ct);
        if (entrega is null) return "vazio";
        var aviso = JsonSerializer.Deserialize<Evento>(entrega.Corpo)!.Aviso;
        var acao = banco.Reservar(aviso);
        if (acao == "enviar")
        {
            await transporte.Enviar(aviso, ct);
            marco?.Invoke("aceito");
            banco.Concluir(aviso.Id);
            marco?.Invoke("gravado");
            acao = "enviado";
        }
        await fila.Confirmar(entrega, ct);
        return acao;
    }
}
```

**Em `src/Central/Comandos.cs`, substitua**

```csharp
using Fluxo;

```

**Por**

```csharp
using Microsoft.Extensions.DependencyInjection;
using Fluxo;

```

**Em `src/Central/Comandos.cs`, substitua**

```csharp
            return 0;
        }
        return 2;
    }
```

**Por**

```csharp
            return 0;
        }
        var endereco = Environment.GetEnvironmentVariable("Provedor") ?? "http://localhost:5580/";
        using var servicos = new ServiceCollection().AdicionarEnvio(new Uri(endereco)).BuildServiceProvider();
        var transporte = servicos.GetRequiredService<Transporte>();
        if (args is ["consumir"] or ["consumir", "aceito" or "gravado"])
        {
            await using var fila = await Fila.Conectar("avisos", ct);
            var acao = await new Consumidor(banco, fila, transporte).Passo(ct, Cortar);
            Console.WriteLine(acao);
            return 0;
        }
        if (args is ["estado", var valor] && Guid.TryParse(valor, out var chave))
        {
            Console.WriteLine(banco.Consultar(chave)?.Estado ?? "ausente");
            return 0;
        }
        return 2;
    }
```

O auxiliar liga os dois clientes à mesma aplicação de teste. Interrompemos em `aceito`, quando a resposta já chegou, ou em `gravado`, com o estado local concluído. O [consumidor idempotente](https://microservices.io/patterns/communication-style/idempotent-consumer.html) reconhece o que já registrou. Para o intervalo anterior à gravação, precisa da cooperação do fornecedor ou de uma decisão explícita de parar.

**Arquivo `tests/Checks/Parceiro.cs`**

```csharp
using System.Net.Http.Json;
using Fluxo;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

public sealed class Parceiro : IDisposable
{
    private readonly WebApplicationFactory<Program> host = new();
    private readonly ServiceProvider servicos;
    public Transporte Transporte => servicos.GetRequiredService<Transporte>();

    public Parceiro()
    {
        servicos = RedeDeTeste.Ligar(host);
    }

    public async Task<Historico> Conferir(Guid id, CancellationToken ct)
    {
        using var http = host.CreateClient();
        return (await http.GetFromJsonAsync<Historico>($"/historico/{id}", ct))!;
    }

    public void Dispose()
    {
        servicos.Dispose();
        host.Dispose();
    }
}
```

**Arquivo `tests/Checks/EntradaTests.cs`**

```csharp
using Fluxo;
using Xunit;

public class EntradaTests
{
    [Theory]
    [InlineData(true, "aceito", 2, "concluido")]
    [InlineData(true, "gravado", 1, "concluido")]
    [InlineData(false, "aceito", 1, "incerto")]
    [InlineData(false, "gravado", 1, "concluido")]
    public async Task InterrupcaoAntesDoAck(bool chave, string ponto, int tentativas, string estado)
    {
        var ct = TestContext.Current.CancellationToken;
        using var lab = new Laboratorio();
        using var parceiro = new Parceiro();
        await using var mq = await Corretor.Criar(ct);
        var a = lab.Novo(chave);
        lab.Banco.Registrar(a);
        await new Publicador(lab.Banco, mq.Fila).Passo(ct);
        var cliente = new Consumidor(lab.Banco, mq.Fila, parceiro.Transporte);
        await Assert.ThrowsAsync<Interrupcao>(() => cliente.Passo(ct, marco =>
        {
            if (marco == ponto) throw new Interrupcao();
        }));
        await mq.Reabrir(ct);
        var volta = new Consumidor(new Banco(lab.Caminho), mq.Fila, parceiro.Transporte);
        using var prazo = CancellationTokenSource.CreateLinkedTokenSource(ct);
        prazo.CancelAfter(TimeSpan.FromSeconds(8));
        while (await volta.Passo(prazo.Token) == "vazio")
            await Task.Delay(50, prazo.Token);
        Assert.Equal("vazio", await volta.Passo(ct));
        Assert.Equal(estado, lab.Banco.Consultar(a.Id)!.Estado);
        var h = await parceiro.Conferir(a.Id, ct);
        Assert.Equal(tentativas, h.Tentativas);
        Assert.Equal(1, h.Efeitos);
    }

    [Fact]
    public async Task UmaSoReservaSemChaveAutorizaEnvio()
    {
        using var lab = new Laboratorio();
        var ct = TestContext.Current.CancellationToken;
        var inicio = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var aviso = lab.Novo(false);
        async Task<string> Reservar()
        {
            var banco = new Banco(lab.Caminho);
            await inicio.Task.WaitAsync(ct);
            return banco.Reservar(aviso);
        }

        var primeira = Reservar();
        var segunda = Reservar();
        inicio.SetResult();
        var resultados = await Task.WhenAll(primeira, segunda);
        Assert.Equal(new[] { "enviar", "incerto" }, resultados.Order(StringComparer.Ordinal));
        Assert.Equal("incerto", new Banco(lab.Caminho).Reservar(aviso));
    }

    [Fact]
    public void MesmoIdComOutroTextoFalha()
    {
        using var lab = new Laboratorio();
        var a = lab.Novo();
        Assert.Equal("enviar", lab.Banco.Reservar(a));
        Assert.Throws<IdentidadeDivergente>(() => lab.Banco.Reservar(a with { Texto = "Troca" }));
        lab.Banco.Concluir(a.Id);

        var volta = new Banco(lab.Caminho);
        Assert.Equal("concluido", volta.Reservar(a));
        Assert.Throws<IdentidadeDivergente>(() => volta.Reservar(a with { Texto = "Troca" }));
        Assert.Throws<IdentidadeDivergente>(() => volta.Reservar(a with { ComChave = false }));
        Assert.Equal(new Registro(a, "concluido"), volta.Consultar(a.Id));
    }
}
```

```bash
# Máquina
./m only EntradaTests
./m test
```

Espere 37 casos. Em `UmaSoReservaSemChaveAutorizaEnvio`, duas pessoas chegam ao balcão com cópias do mesmo aviso. Cada uma abre sua própria conexão. O sinal de partida libera as duas tentativas. O teste aceita que qualquer uma chegue primeiro. Exige uma única autorização para enviar e uma indicação de dúvida. Uma terceira tentativa num processo de leitura simulado com outro `Banco` ainda precisa encontrar `incerto`. O sinal aproxima os inícios, sem garantir que as duas instruções SQL rodem ao mesmo tempo. Observe a combinação com chave e queda em `aceito`. A segunda chamada de HTTP chega. O efeito continua único.

## Veja o histórico ao vivo

Quando o processo para antes de confirmar a leitura, o broker precisa perceber a desconexão. Na volta, um `vazio` momentâneo não prova que a mensagem se perdeu. A prova espera até oito segundos e repete somente a sondagem vazia. Assim que encontra uma mensagem, confere o estado e o histórico.

Retome as duas cópias do capítulo anterior. Se partiu de fila vazia, refaça o roteiro do capítulo 8 antes de continuar. Abra duas sessões no mesmo projeto Compose. Em A, inicie o servidor com recarga. `--urls` usa todas as interfaces do contêiner para alcançar o mapeamento local. Aguarde o anúncio da porta. O SDK desta bancada pode avisar que não encontrou o manifesto de arquivos estáticos. A API só expõe rotas de dados. Confirme o funcionamento de `/pronto` antes de prosseguir. Se surgir um aviso sobre a substituição da porta 8080, confira que o endereço efetivo termina em 5580.

```bash
# Máquina A
docker compose exec dev dotnet watch --project src/Provedor run --no-launch-profile -- --urls http://0.0.0.0:5580
```

```bash
# Máquina B
docker compose exec dev curl -fsS http://localhost:5580/pronto
./m central consumir
docker compose exec dev curl -fsS http://localhost:5580/historico/10000000-0000-0000-0000-000000000001
./m central consumir
./m shell
```

```bash
# dev
curl -fsS http://localhost:5580/historico/10000000-0000-0000-0000-000000000001 | jq .
curl -fsS http://localhost:5580/pronto
exit
```

Espere `enviado` e depois `concluido`. Compare os dois históricos. Na bancada sem atraso, a primeira leitura registra uma tentativa e um efeito. A segunda deve conservar os dois números.

E se já aparecerem duas tentativas na **primeira** consulta? A segunda cópia ainda está na fila. Volte à política do capítulo 3. Se a resposta levar mais de um segundo, o cliente com chave pode tentar de novo mesmo quando o primeiro pedido chegou. Observamos isso com o provedor iniciando sob carga. Compare os horários dos dois POSTs registrados em A. Uma tentativa a mais no transporte não é uma entrega a mais. Se o total de efeitos subir para dois, investigue a chave antes de continuar.

Altere `Results.Ok("avisos")` para `Results.Ok("teste")` em `Program.cs`. Consulte `/pronto` de novo em `./m shell`. Restaure o arquivo e confirme a volta de “avisos”. Essa experiência pode reiniciar o servidor e zerar o histórico. Use Ctrl+C em A.

Acrescente o atalho e volte a iniciar o servidor em A. Deixe-o ativo para a conciliação.

**Em `m`, substitua**

```bash
        dev dotnet test --project tests/Checks --filter-class "$1" --minimum-expected-tests 1 ;;
    central) dev dotnet run --project src/Central -- "$@" ;;
    help|-h|--help)
        cat <<'HELP'
```

**Por**

```bash
        dev dotnet test --project tests/Checks --filter-class "$1" --minimum-expected-tests 1 ;;
    central) dev dotnet run --project src/Central -- "$@" ;;
    provedor) fixed "$@"; dev dotnet watch --project src/Provedor run --no-launch-profile -- --urls http://0.0.0.0:5580 ;;
    help|-h|--help)
        cat <<'HELP'
```

**Em `m`, substitua**

```bash
  only Classe         Executar uma classe e exigir pelo menos um teste
  central [argumentos]  Rodar a central de avisos
HELP
        ;;
```

**Por**

```bash
  only Classe         Executar uma classe e exigir pelo menos um teste
  central [argumentos]  Rodar a central de avisos
  provedor              Acompanhar o servidor HTTP na porta interna 5580
HELP
        ;;
```

```bash
# Máquina A
./m provedor
```

**Desafio.** Se outro corpo reutilizar o ID concluído, basta responder `concluido`?

**Resposta comentada.** Não. Isso esconderia uma intenção diferente. `MesmoIdComOutroTextoFalha` exige a identificação do conflito. Por enquanto ele interrompe o comando. No capítulo 11 daremos um destino separado a esse corpo.

## Um pedido com a mesma frase

O pedido 42 terminou com a proteção de uma chave de repetição. Uma nova cópia mantém 42 e o texto, mas pede que a central trabalhe sem essa proteção. O que se perde se a comparação considerar só o texto? E se chegar o pedido 43 com a mesma frase?

**Resposta comentada.** Com 42, devolver `concluido` esconderia a mudança de contrato. Compare o aviso inteiro antes de aproveitar a resposta. No teste, a tentativa é recusada e a leitura seguinte ainda mostra o aviso original concluído. Com 43, a reserva tem identidade própria. Agrupar as duas mensagens pela frase apagaria um pedido legítimo.

**A seguir** · [10. O recibo que chegou tarde](10%20-%20O%20recibo%20que%20chegou%20tarde.md)
