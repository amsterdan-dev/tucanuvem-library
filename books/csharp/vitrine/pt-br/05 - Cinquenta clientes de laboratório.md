# 5. Cinquenta buscas no laboratório

A implantação de sexta-feira acrescentou uma exigência à segunda loja. Cada produto precisa estar disponível em pelo menos um dos dois depósitos. O primeiro desenho consulta cada posição individualmente. Antes de corrigi-lo, vamos reproduzir a reclamação de Bia.

## Conte as viagens

Cinco códigos, dois depósitos, uma espera por posição. `Simulador` devolve todas as posições depois de 120 ms por chamada. É uma latência artificial para tornar a regressão repetível. O teste dará a cada produto uma situação diferente. O primeiro só existe no depósito 1 e o segundo só no 2. O terceiro existe nos dois, mas deve aparecer uma única vez. O quarto não existe em nenhum. O quinto está no depósito 1. Antes de rodar, escreva a lista de códigos esperada para a loja que depende do estoque. Um erro de lógica não pode desaparecer atrás de uma carga com tudo em estoque.

**Arquivo `src/Api/Estoque.cs`**

```csharp
public record Posicao(int Codigo, int Deposito);

public interface IEstoque
{
    Task<Posicao[]> Disponiveis(Posicao[] pedido, CancellationToken ct);
}

public class Simulador : IEstoque
{
    public async Task<Posicao[]> Disponiveis(Posicao[] pedido, CancellationToken ct)
    {
        await Task.Delay(120, ct);
        return pedido;
    }
}

public sealed class Oferta(IBusca origem, IEstoque estoque) : IBusca
{
    public async Task<Item[]> Ler(int loja, CancellationToken ct)
    {
        var itens = await origem.Ler(loja, ct);
        if (loja == 1) return itens;
        var pedido = itens.SelectMany(i => new[] {
            new Posicao(i.Codigo, 1), new Posicao(i.Codigo, 2)
        }).ToArray();
        var disponiveis = new HashSet<Posicao>();
        foreach (var p in pedido)
            disponiveis.UnionWith(await estoque.Disponiveis([p], ct));
        return itens.Where(i => disponiveis.Contains(new(i.Codigo, 1)) ||
            disponiveis.Contains(new(i.Codigo, 2))).ToArray();
    }
}
```

**Em `src/Api/Program.cs`, substitua**

```csharp
{
    builder.Services.AddSingleton(_ => Catalogo.Abrir(banco));
    builder.Services.AddSingleton<IBusca, Catalogo>();
}
else builder.Services.AddSingleton<IBusca, Amostra>();
```

**Por**

```csharp
{
    builder.Services.AddSingleton(_ => Catalogo.Abrir(banco));
    builder.Services.AddSingleton<Catalogo>();
    builder.Services.AddSingleton<IEstoque, Simulador>();
    builder.Services.AddSingleton<IBusca>(s =>
        new Oferta(s.GetRequiredService<Catalogo>(), s.GetRequiredService<IEstoque>()));
}
else builder.Services.AddSingleton<IBusca, Amostra>();
```

**Arquivo `tests/Checks/OfertaTests.cs`**

```csharp
using Xunit;

public class OfertaTests
{
    private sealed class Depositos : IEstoque
    {
        public int Chamadas { get; private set; }
        public Task<Posicao[]> Disponiveis(Posicao[] pedido, CancellationToken ct)
        {
            Chamadas++;
            return Task.FromResult(pedido.Where(p => p.Codigo switch
            {
                1 => p.Deposito == 1,
                2 => p.Deposito == 2,
                3 => true,
                4 => false,
                _ => p.Deposito == 1
            }).ToArray());
        }
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 10)]
    public async Task ContaViagens(int loja, int esperado)
    {
        var estoque = new Depositos();
        var oferta = new Oferta(new Amostra(), estoque);
        var itens = await oferta.Ler(loja, TestContext.Current.CancellationToken);
        Assert.Equal(esperado, estoque.Chamadas);
        Assert.Equal(loja == 1 ? new[] { 1, 2, 3, 4, 5 } : new[] { 1, 2, 3, 5 },
            itens.Select(i => i.Codigo));
    }

    [Fact]
    public async Task EsperaCancelavel()
    {
        using var fim = new CancellationTokenSource();
        fim.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new Simulador().Disponiveis([new(1, 1)], fim.Token));
    }
}
```

A conexão com o PostgreSQL já voltou ao pool quando a consulta aos depósitos começa. Preveja quanto tempo levarão as dez esperas em série. Se o banco consumisse tempo zero, o que ainda sobraria?

## Controle o ritmo de chegada

O [executor de taxa constante do k6](https://grafana.com/docs/k6/latest/using-k6/scenarios/executors/constant-arrival-rate/) tenta iniciar novas iterações de acordo com o relógio. Um cliente que espera a resposta antes de iniciar a próxima busca diminuiria a pressão justamente durante a lentidão. Aqui preparamos dez usuários virtuais para produzir **50 buscas**, cinco por segundo durante dez segundos. Uma em cada dez escolhe a segunda loja.

`Date.now()` envolve a chamada até o recebimento da resposta. Verificamos o corpo em seguida. Os [limites do ensaio](https://grafana.com/docs/k6/latest/using-k6/thresholds/) cobram quantidade, correção, fração de boas, p95 e nenhuma iteração perdida. A saída personalizada resume os valores numéricos. Proporções aparecem de zero a um. Durações estão em milissegundos.

**Arquivo `carga/busca.js`**

```javascript
import http from 'k6/http'
import exec from 'k6/execution'
import { Counter, Rate, Trend } from 'k6/metrics'

const boas = new Rate('boas')
const corretas = new Rate('corretas')
const tempos = new Trend('tempos', true)
const segunda = new Trend('segunda', true)
const n = new Counter('amostras')
const loja2 = new Counter('amostras_loja2')
const atrasos2 = new Counter('atrasos_loja2')
const porLoja = [1, 2].map(id => ({
  corretas: new Rate('corretas' + id),
  boas: new Rate('boas' + id)
}))
export const options = {
  scenarios: {
    busca: { executor: 'constant-arrival-rate', rate: 5, timeUnit: '1s',
      duration: '10s', preAllocatedVUs: 10, gracefulStop: '5s' }
  },
  thresholds: {
    amostras: ['count==50'], amostras_loja2: ['count==5'], dropped_iterations: ['count==0'],
    corretas: ['rate==1'], boas: ['rate>=0.99'], tempos: ['p(95)<250']
  }
}

export default function () {
  const i = exec.scenario.iterationInTest
  if (i >= 50) return
  const loja = i % 10 === 0 ? 2 : 1
  const inicio = Date.now()
  const r = http.get(__ENV.ALVO + '/busca/' + loja, { timeout: '3s' })
  const ms = Date.now() - inicio
  let ok = false
  try {
    const itens = r.json()
    ok = r.status === 200 && Array.isArray(itens) && itens.length === 5 &&
      itens.every((p, j) => p.codigo === j + 1 && p.centavos === loja * 1000 + j + 1)
  } catch { ok = false }
  n.add(1)
  loja2.add(loja === 2 ? 1 : 0)
  atrasos2.add(loja === 2 && ms >= 250 ? 1 : 0)
  corretas.add(ok)
  const boa = ok && ms < 250
  boas.add(boa)
  porLoja[loja - 1].corretas.add(ok)
  porLoja[loja - 1].boas.add(boa)
  tempos.add(ms)
  if (loja === 2) segunda.add(ms)
}

export function handleSummary({ metrics: m }) {
  const resultado = {
    n: m.amostras.values.count, n2: m.amostras_loja2.values.count,
    atrasos2: m.atrasos_loja2.values.count, corretas: m.corretas.values.rate,
    boas: m.boas.values.rate, media: m.tempos.values.avg,
    p95: m.tempos.values['p(95)'], loja2: m.segunda.values.avg,
    corretas1: m.corretas1?.values.rate ?? null, boas1: m.boas1?.values.rate ?? null,
    corretas2: m.corretas2?.values.rate ?? null, boas2: m.boas2?.values.rate ?? null,
    perdidas: m.dropped_iterations.values.count
  }
  return { stdout: 'VITRINE ' + JSON.stringify(resultado) + '\n' }
}
```

O perfil `medir` deixa o gerador fora da partida comum. Ele lê o script sem permissão de escrita e aponta para `dev`. Dentro do gerador, `localhost` seria o próprio contêiner de carga.

**Em `compose.yaml`, substitua**

```yaml
      timeout: 4s
      retries: 40
volumes:
  dados:
```

**Por**

```yaml
      timeout: 4s
      retries: 40
  carga:
    image: grafana/k6:2.4.0
    profiles: [medir]
    environment:
      ALVO: http://dev:5590
      K6_NO_USAGE_REPORT: "true"
    volumes:
      - ./carga:/scripts:ro
    command: ["run", "--quiet", "/scripts/busca.js"]
volumes:
  dados:
```

## Obtenha um resultado vermelho

Compile antes de usar `--no-build`. Mantenha A em execução até B terminar. Usamos a aplicação sem recarga para reduzir interferência na medição.

```bash
# Máquina A
./m build -warnaserror
./m test --no-build --minimum-expected-tests 21
docker compose exec dev dotnet run --project src/Api --no-build --no-launch-profile -- --urls http://0.0.0.0:5590
```

Depois de o servidor iniciar, abra `./m shell` em B e faça uma busca em cada loja para aquecer os dois caminhos.

```bash
# dev
curl -fsS http://localhost:5590/busca/1 | jq '.[0]'
curl -fsS http://localhost:5590/busca/2 | jq '.[4]'
exit
```

```bash
# Máquina B
docker compose run --rm --no-deps -T carga version
docker compose run --rm --no-deps -T carga || echo "$?"
```

`--rm` remove o gerador ao sair. `--no-deps` deixa o servidor como está e `-T` dispensa o terminal interativo. Espere código 99 por violação de limites. Confira primeiro `n=50`, `n2=5`, `perdidas=0` e `corretas=1`. O contador `amostras_loja2` soma 1 por busca da segunda loja e 0 pela outra. O contador `atrasos_loja2` registra quantas dessas buscas levaram pelo menos 250 ms. Com as dez esperas por busca, espere `atrasos2=5`. Trocar o divisor 10 por 5 levaria dez buscas à loja lenta. Mesmo com os preços certos e código 99, a comparação perderia a validade. No ensaio de referência, todas as respostas estavam corretas, 90% foram boas, a média foi 124,16 ms e o p95 ficou em 1.207,55 ms. Confira `perdidas` e `n` antes de comparar. Falhas de conexão ou volume insuficiente invalidam a interpretação.

Compare as taxas de respostas corretas e de buscas boas em cada loja. Os sufixos em `corretas1`, `boas1`, `corretas2` e `boas2` indicam a loja. O índice no vetor começa em zero. Por isso `porLoja[loja - 1]` seleciona o par de medidores. Sem amostras, investigue a falta de tráfego antes de interpretar uma taxa.

Imagine todas as respostas dentro do prazo e um único preço errado. No conjunto, 49 de 50 buscas são boas. Se o erro aconteceu na loja 1, essa loja teve 44 de 45 boas. Se aconteceu na loja 2, a segunda loja ficou com quatro de cinco, apenas 80%. O total de 98% não permite distinguir os dois incidentes.

Crie a forma curta para repetir o experimento mantendo o código de saída.

**Em `m`, substitua**

```bash
        dev dotnet test --project tests/Checks --filter-class "$1" --minimum-expected-tests 1 ;;
    watch) fixed "$@"; dev dotnet watch --project src/Api run --no-launch-profile -- --urls http://0.0.0.0:5590 ;;
    help|-h|--help)
        cat <<'HELP'
```

**Por**

```bash
        dev dotnet test --project tests/Checks --filter-class "$1" --minimum-expected-tests 1 ;;
    watch) fixed "$@"; dev dotnet watch --project src/Api run --no-launch-profile -- --urls http://0.0.0.0:5590 ;;
    carga) fixed "$@"; docker compose run --rm --no-deps -T carga ;;
    help|-h|--help)
        cat <<'HELP'
```

**Em `m`, substitua**

```bash
  only Classe         Executar uma classe e exigir pelo menos um teste
  watch               Acompanhar a API na porta interna 5590
HELP
        ;;
```

**Por**

```bash
  only Classe         Executar uma classe e exigir pelo menos um teste
  watch               Acompanhar a API na porta interna 5590
  carga               Medir cinquenta buscas com k6
HELP
        ;;
```

```bash
# Máquina B
./m carga || echo "$?"
```

Registre o resultado e encerre A. Os 21 testes funcionais podem passar enquanto o critério de desempenho reprova.

**Desafio.** Se só uma busca em cem fosse lenta, o p95 geral ainda denunciaria a segunda loja?

**Resposta comentada.** Ele poderia continuar baixo. Compare a latência por loja e a fração de buscas boas. Observe quantas amostras existem em cada grupo. Cinco chamadas da loja 2 reproduzem um defeito deliberado, mas não sustentam uma estimativa precisa da cauda de uma operação real.

**A seguir** · [6. Dez viagens para buscar cinco produtos](06%20-%20Dez%20viagens%20para%20buscar%20cinco%20produtos.md)
